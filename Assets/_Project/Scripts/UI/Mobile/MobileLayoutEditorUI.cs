using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Touch control layout editor. Players drag any control inside the safe area, resize the selected
    /// one, set the opacity of all controls, pick a preset, undo, then save, cancel or reset. Works on any IMobileLayoutHost: the live HUD in a match or
    /// MobileLayoutPreview in the main menu. Edits are only written to the store on SAVE.
    /// </summary>
    public class MobileLayoutEditorUI : MonoBehaviour
    {
        // Above the HUD (50) and crosshair (100) canvases. The controls sit between backdrop and handles.
        public const int BackdropOrder = 500;
        public const int ControlsOrder = 501;
        public const int ChromeOrder = 502;

        private const float ToolbarWidth = 1500f;
        private const float ToolbarHeight = 144f;
        private const float ToolbarGap = 12f;
        private const float CardWidth = 604f;
        private const float StatusHeight = 60f;
        private const float ScaleStep = 0.05f;
        private const float OpacityStep = 0.05f;
        private const float HandlePadding = 16f;
        private const float GridStep = 20f;
        private const float AlignDistance = 8f;
        private const float GuideThickness = 4f;
        private const int MaxUndoSteps = 20;
        private const float SliderUndoMergeSeconds = 0.6f; // one slider drag is one undo step

        private class EditableControl
        {
            public MobileControlSpec spec;
            public RectTransform target;
            public MobileControlPlacement placement;
            public bool isInvalid;
            public RectTransform handle;
            public Image fill;
            public Image outline;
            public TMP_Text tag;
        }

        private struct UndoStep
        {
            public MobileControlPlacement[] placements;
            public float opacity;
        }

        private readonly List<EditableControl> controls = new List<EditableControl>();
        private IMobileLayoutHost host;
        private RectTransform area;
        private UITheme theme;
        private EditableControl selected;

        private GameObject overlayRoot;
        private Canvas backdropLayer;
        private Canvas chromeLayer;
        private RectTransform handlesRoot;
        private TMP_Text sizeValueText;
        private TMP_Text statusText;
        private Slider sizeSlider;
        private TMP_Text opacityValueText;
        private Slider opacitySlider;
        private Image saveButtonImage;
        private Image undoButtonImage;
        private Image gridButtonImage;
        private readonly Dictionary<string, Image> presetButtons = new Dictionary<string, Image>();
        private RectTransform verticalGuide;
        private RectTransform horizontalGuide;

        private readonly List<UndoStep> undoSteps = new List<UndoStep>();
        private float opacity;
        private string presetId;
        private bool gridEnabled = true;
        private object lastSliderSubject; // what the last slider edit changed; null starts a new undo step
        private float lastSliderEditTime;

        private Vector2 lastAreaSize;
        private string note;
        private string warning;
        private bool isOpen;
        private bool popupWasOpen;

        /// <summary>The editor that is open right now, or null.</summary>
        public static MobileLayoutEditorUI Active { get; private set; }

        public bool IsOpen => isOpen;

        /// <summary>Raised after the editor closes, whether saved or cancelled.</summary>
        public event Action Closed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Active = null;
        }

        /// <summary>
        /// Opens the editor on the live HUD during a match, or on a preview elsewhere (main menu).
        /// Returns false if neither can be shown.
        /// </summary>
        public static bool OpenEditorAnywhere()
        {
            if (Active != null) return true;
            MobileControlsUI live = MobileControlsUI.Instance;
            if (live != null && live.TryOpenLayoutEditor()) return true;
            return MobileLayoutPreview.Open();
        }

        public void Initialize(IMobileLayoutHost layoutHost, RectTransform safeArea, IEnumerable<(MobileControlSpec spec, RectTransform target)> items)
        {
            host = layoutHost;
            area = safeArea;
            controls.Clear();
            foreach (var item in items)
            {
                if (item.spec == null || item.target == null) continue;
                controls.Add(new EditableControl { spec = item.spec, target = item.target });
            }
        }

        public bool Open()
        {
            if (isOpen) return true;
            if (host == null || area == null || controls.Count == 0 || !isActiveAndEnabled) return false;

            isOpen = true;
            Active = this;
            theme = MobileUiFactory.ResolveTheme();
            note = null;
            popupWasOpen = false;
            undoSteps.Clear();
            lastSliderSubject = null;
            opacity = MobileControlLayoutStore.Opacity;
            MobileInputState.IsEditingLayout = true;

            // Let go of any held control first, then clear what those releases reported.
            host.SetLayoutEditPreview(true);
            MobileInputState.ResetAll();

            BuildChrome();
            for (int i = 0; i < controls.Count; i++)
            {
                controls[i].placement = MobileControlLayoutStore.GetOrDefault(controls[i].spec);
                BuildHandle(controls[i]);
            }
            presetId = FindMatchingPreset() ?? MobileLayoutPresets.Thumbs;
            Select(controls[0]);
            RefreshAll();
            return true;
        }

        public void SaveAndClose()
        {
            if (!isOpen) return;
            if (warning != null)
            {
                note = "Fix the red controls first";
                RefreshStatus();
                return;
            }

            for (int i = 0; i < controls.Count; i++)
            {
                MobileControlLayoutStore.Set(controls[i].spec, controls[i].placement);
            }
            MobileControlLayoutStore.SetOpacity(opacity);
            MobileControlLayoutStore.Save();
            CloseInternal();
            HudEvents.ShowToast("Controls saved");
        }

        public void CancelAndClose()
        {
            if (isOpen) CloseInternal();
        }

        /// <summary>Closes because the match ended. Keeps the edits unless controls overlap.</summary>
        public void CloseForInterruption()
        {
            if (!isOpen) return;
            if (warning == null)
            {
                SaveAndClose();
                return;
            }
            CloseInternal();
            HudEvents.ShowToast("Controls not saved: some overlap");
        }

        public void ResetDefaults()
        {
            if (!isOpen) return;
            ApplyPreset(presetId, MobileControlLayoutStore.DefaultOpacity, "Layout reset. UNDO brings yours back.");
        }

        private void ChoosePreset(string id)
        {
            ApplyPreset(id, opacity, "Preset loaded. UNDO brings yours back.");
        }

        private void ApplyPreset(string id, float newOpacity, string message)
        {
            if (!isOpen) return;
            RecordUndo();
            presetId = id;
            opacity = newOpacity;
            for (int i = 0; i < controls.Count; i++)
            {
                controls[i].placement = MobileLayoutPresets.Get(id, controls[i].spec);
            }
            note = message;
            RefreshAll();
        }

        // The preset the current layout equals, or null for a custom layout.
        private string FindMatchingPreset()
        {
            if (MatchesPreset(MobileLayoutPresets.Thumbs)) return MobileLayoutPresets.Thumbs;
            if (MatchesPreset(MobileLayoutPresets.Claw)) return MobileLayoutPresets.Claw;
            if (MatchesPreset(MobileLayoutPresets.Lefty)) return MobileLayoutPresets.Lefty;
            return null;
        }

        private bool MatchesPreset(string id)
        {
            for (int i = 0; i < controls.Count; i++)
            {
                if (!controls[i].placement.Approximately(MobileLayoutPresets.Get(id, controls[i].spec))) return false;
            }
            return true;
        }

        /// <summary>Remembers the layout as it is now. Call before changing it.</summary>
        private void RecordUndo()
        {
            var placements = new MobileControlPlacement[controls.Count];
            for (int i = 0; i < placements.Length; i++) placements[i] = controls[i].placement;
            if (undoSteps.Count >= MaxUndoSteps) undoSteps.RemoveAt(0);
            undoSteps.Add(new UndoStep { placements = placements, opacity = opacity });
            lastSliderSubject = null;
        }

        /// <summary>Records one undo step for a run of slider changes to the same thing.</summary>
        private void RecordSliderUndo(object subject)
        {
            bool sameDrag = lastSliderSubject == subject
                && Time.unscaledTime - lastSliderEditTime <= SliderUndoMergeSeconds;
            if (!sameDrag) RecordUndo();
            lastSliderSubject = subject;
            lastSliderEditTime = Time.unscaledTime;
        }

        private void Undo()
        {
            if (!isOpen || undoSteps.Count == 0) return;
            UndoStep step = undoSteps[undoSteps.Count - 1];
            undoSteps.RemoveAt(undoSteps.Count - 1);
            for (int i = 0; i < controls.Count; i++) controls[i].placement = step.placements[i];
            opacity = step.opacity;
            lastSliderSubject = null;
            note = null;
            RefreshAll();
        }

        private void ToggleGrid()
        {
            gridEnabled = !gridEnabled;
            note = gridEnabled ? "Grid snap on" : "Grid snap off";
            RefreshStatus();
        }

        /// <summary>Snaps a dragged centre to the grid, then to the centres of nearby controls.</summary>
        private Vector2 Snap(EditableControl dragged, Vector2 center)
        {
            HideGuides();
            if (!gridEnabled) return center;

            // The grid starts at the control's own side edge, matching how positions are stored.
            float width = area.rect.width;
            bool right = center.x > width * 0.5f;
            float fromSide = Mathf.Round((right ? width - center.x : center.x) / GridStep) * GridStep;
            var snapped = new Vector2(right ? width - fromSide : fromSide, Mathf.Round(center.y / GridStep) * GridStep);

            float bestX = AlignDistance;
            float bestY = AlignDistance;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i] == dragged) continue;
                Vector2 other = GetCenter(controls[i]);
                float dx = Mathf.Abs(other.x - center.x);
                float dy = Mathf.Abs(other.y - center.y);
                if (dx <= bestX)
                {
                    bestX = dx;
                    snapped.x = other.x;
                    ShowGuide(verticalGuide, new Vector2(other.x, area.rect.height * 0.5f));
                }
                if (dy <= bestY)
                {
                    bestY = dy;
                    snapped.y = other.y;
                    ShowGuide(horizontalGuide, new Vector2(width * 0.5f, other.y));
                }
            }
            return snapped;
        }

        private static void ShowGuide(RectTransform guide, Vector2 position)
        {
            guide.anchoredPosition = position;
            guide.gameObject.SetActive(true);
        }

        private void HideGuides()
        {
            if (verticalGuide != null) verticalGuide.gameObject.SetActive(false);
            if (horizontalGuide != null) horizontalGuide.gameObject.SetActive(false);
        }

        private void CloseInternal()
        {
            isOpen = false;
            if (Active == this) Active = null;
            MobileInputState.IsEditingLayout = false;

            // Destroyed, not deactivated: this also runs from OnDisable, where SetActive is not allowed.
            if (overlayRoot != null) Destroy(overlayRoot);
            overlayRoot = null;
            selected = null;
            presetButtons.Clear();
            undoSteps.Clear();

            host.SetLayoutEditPreview(false);
            host.ApplySavedLayout();
            MobileInputState.ResetAll();
            Closed?.Invoke();
        }

        private void OnDisable()
        {
            if (isOpen) CloseInternal();
        }

        private void LateUpdate()
        {
            if (!isOpen) return;
            MobileUiFactory.EnsureLayer(backdropLayer, BackdropOrder);
            MobileUiFactory.EnsureLayer(chromeLayer, ChromeOrder);

            // First canvas layout, or the phone was flipped and the notch changed sides.
            if (area.rect.size != lastAreaSize) RefreshAll();

            // Android back = CANCEL, unless that press just closed a popup on top of the editor. The HUD
            // and menu ignore back while editing, and they read it in Update, before this.
            bool backPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool popupHadFocus = popupWasOpen;
            popupWasOpen = AppDialogs.IsPopupOpen;
            if (backPressed && !popupHadFocus) CancelAndClose();
        }

        private void Select(EditableControl control)
        {
            selected = control;
            control.handle.SetAsLastSibling();
            RefreshSelection();
            RefreshHandleColors();
        }

        private Vector2 GetCenter(EditableControl c)
        {
            return MobileLayoutMath.GetCenter(c.placement, c.target, area, c.spec);
        }

        private void MoveTo(EditableControl c, Vector2 center)
        {
            Vector2 areaSize = area.rect.size;
            // Controls stay below the toolbar, otherwise they could not be grabbed again.
            center = MobileLayoutMath.ClampCenter(
                center, areaSize, c.target.rect.size * c.placement.scale, c.spec.MaxTopFraction, ToolbarHeight + ToolbarGap);
            c.placement = MobileLayoutMath.FromCenter(c.spec.Id, center, areaSize, c.placement.scale);
            note = null;
            RefreshControl(c);
            Validate();
        }

        private void SetSelectedScale(float scale)
        {
            if (selected == null) return;
            RecordSliderUndo(selected);
            Vector2 center = GetCenter(selected);
            selected.placement.scale = Mathf.Clamp(scale, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            MoveTo(selected, center);
            RefreshSelection();
        }

        private void StepScale(int direction)
        {
            if (selected == null) return;
            SetSelectedScale(Mathf.Round(selected.placement.scale / ScaleStep + direction) * ScaleStep);
        }

        private void SetOpacity(float value)
        {
            float snapped = Mathf.Clamp(Mathf.Round(value / OpacityStep) * OpacityStep,
                MobileControlLayoutStore.MinOpacity, MobileControlLayoutStore.MaxOpacity);
            if (!Mathf.Approximately(snapped, opacity))
            {
                RecordSliderUndo(opacitySlider);
                opacity = snapped;
                note = null;
                RefreshStatus();
            }
            RefreshOpacity(); // also puts the knob back on its step
        }

        private void RefreshOpacity()
        {
            host.PreviewOpacity(opacity);
            opacitySlider.SetValueWithoutNotify(opacity);
            opacityValueText.text = $"OPACITY (ALL) {Mathf.RoundToInt(opacity * 100f)}%";
        }

        private void RefreshAll()
        {
            lastAreaSize = area.rect.size;
            for (int i = 0; i < controls.Count; i++) RefreshControl(controls[i]);
            RefreshSelection();
            RefreshOpacity();
            Validate();
        }

        private void RefreshControl(EditableControl c)
        {
            host.PlaceControl(c.spec.Id, c.placement);
            c.handle.anchoredPosition = GetCenter(c);
            c.handle.sizeDelta = GetTouchSize(c) + Vector2.one * HandlePadding;
        }

        private void RefreshSelection()
        {
            if (selected == null) return;
            sizeSlider.SetValueWithoutNotify(selected.placement.scale);
            sizeValueText.text = $"{selected.spec.DisplayName} {Mathf.RoundToInt(selected.placement.scale * 100f)}%";
        }

        private Vector2 GetTouchSize(EditableControl c)
        {
            return Vector2.Max(c.target.rect.size * c.placement.scale, theme.minTouchTarget);
        }

        private void Validate()
        {
            warning = null;
            for (int i = 0; i < controls.Count; i++) controls[i].isInvalid = false;

            for (int i = 0; i < controls.Count; i++)
            {
                for (int j = i + 1; j < controls.Count; j++)
                {
                    if (!Overlaps(controls[i], controls[j])) continue;
                    controls[i].isInvalid = true;
                    controls[j].isInvalid = true;
                    if (warning == null) warning = $"{controls[i].spec.DisplayName} overlaps {controls[j].spec.DisplayName}";
                }
            }

            // HUD areas that would hide a control or take its touches.
            Vector2 size = area.rect.size;
            CheckProtected(new Rect(size.x * 0.5f - 200f, size.y * 0.5f - 150f, 400f, 300f), "the crosshair");
            CheckProtected(new Rect(size.x * 0.5f - 350f, size.y - 200f, 700f, 200f), "the score");
            CheckProtected(new Rect(size.x - 160f, size.y - 160f, 160f, 160f), "the pause button");
            CheckProtected(new Rect(size.x * 0.5f - 300f, 0f, 600f, 140f), "the weapon bar");

            RefreshHandleColors();
            RefreshStatus();
        }

        private void CheckProtected(Rect zone, string zoneName)
        {
            for (int i = 0; i < controls.Count; i++)
            {
                EditableControl c = controls[i];
                Vector2 half = GetTouchSize(c) * 0.5f;
                bool hit = c.spec.IsRound
                    ? CircleHitsRect(GetCenter(c), half.x, zone)
                    : zone.Overlaps(new Rect(GetCenter(c) - half, half * 2f));
                if (!hit) continue;
                c.isInvalid = true;
                if (warning == null) warning = $"{c.spec.DisplayName} covers {zoneName}";
            }
        }

        private bool Overlaps(EditableControl a, EditableControl b)
        {
            Vector2 centerA = GetCenter(a);
            Vector2 centerB = GetCenter(b);
            Vector2 halfA = GetTouchSize(a) * 0.5f;
            Vector2 halfB = GetTouchSize(b) * 0.5f;

            if (a.spec.IsRound && b.spec.IsRound)
            {
                float reach = halfA.x + halfB.x;
                return (centerA - centerB).sqrMagnitude < reach * reach;
            }
            if (a.spec.IsRound) return CircleHitsRect(centerA, halfA.x, new Rect(centerB - halfB, halfB * 2f));
            if (b.spec.IsRound) return CircleHitsRect(centerB, halfB.x, new Rect(centerA - halfA, halfA * 2f));
            return new Rect(centerA - halfA, halfA * 2f).Overlaps(new Rect(centerB - halfB, halfB * 2f));
        }

        private static bool CircleHitsRect(Vector2 center, float radius, Rect rect)
        {
            Vector2 nearest = new Vector2(
                Mathf.Clamp(center.x, rect.xMin, rect.xMax),
                Mathf.Clamp(center.y, rect.yMin, rect.yMax));
            return (center - nearest).sqrMagnitude < radius * radius;
        }

        private void RefreshHandleColors()
        {
            for (int i = 0; i < controls.Count; i++)
            {
                EditableControl c = controls[i];
                if (c.handle == null) continue;
                bool isSelected = c == selected;
                Color color = c.isInvalid ? theme.danger : isSelected ? theme.accent : theme.text;

                c.outline.color = MobileUiFactory.WithAlpha(color, isSelected || c.isInvalid ? 1f : 0.55f);
                c.fill.color = MobileUiFactory.WithAlpha(color, c.isInvalid ? 0.45f : isSelected ? 0.28f : 0.06f);
                c.tag.color = color;
                c.tag.text = c.isInvalid ? "BLOCKED" : c.spec.DisplayName;
            }
        }

        private void RefreshStatus()
        {
            if (warning != null)
            {
                statusText.color = theme.danger;
                statusText.text = note != null ? $"{note}: {warning}" : warning;
            }
            else
            {
                statusText.color = theme.text;
                if (note != null) statusText.text = note;
                else statusText.text = host.IsLiveMatch
                    ? "Match is still running. Drag to move."
                    : "Drag a control to move it.";
            }
            saveButtonImage.color = warning != null ? theme.panelLight : theme.success;
            undoButtonImage.color = undoSteps.Count > 0 ? theme.panelLight : theme.bg;
            gridButtonImage.color = gridEnabled ? theme.teamBlue : theme.panelLight;
            string matching = FindMatchingPreset();
            foreach (var entry in presetButtons)
            {
                entry.Value.color = entry.Key == matching ? theme.teamBlue : theme.panelLight;
            }
        }

        private void BuildChrome()
        {
            RectTransform root = MobileUiFactory.CreateStretched("MobileLayoutEditor", area);
            root.SetAsLastSibling();
            overlayRoot = root.gameObject;

            // Reaches past the safe area so it covers the whole screen and blocks every touch below.
            RectTransform backdrop = MobileUiFactory.CreateStretched("Backdrop", root, -600f);
            backdropLayer = MobileUiFactory.AddLayer(backdrop.gameObject, BackdropOrder, receivesTouches: true);
            MobileUiFactory.AddImage(backdrop, null, theme.scrimColor, sliced: false, raycastTarget: true);

            RectTransform chrome = MobileUiFactory.CreateStretched("Chrome", root);
            chromeLayer = MobileUiFactory.AddLayer(chrome.gameObject, ChromeOrder, receivesTouches: true);

            // Handles come first so the toolbar always stays on top of them.
            verticalGuide = BuildGuide("GuideVertical", chrome, new Vector2(GuideThickness, 4000f));
            horizontalGuide = BuildGuide("GuideHorizontal", chrome, new Vector2(4000f, GuideThickness));
            handlesRoot = MobileUiFactory.CreateStretched("Handles", chrome);
            BuildToolbar(chrome);
            BuildSlidersCard(chrome);
        }

        private RectTransform BuildGuide(string objectName, RectTransform parent, Vector2 size)
        {
            RectTransform guide = MobileUiFactory.CreateRect(objectName, parent, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            MobileUiFactory.AddImage(guide, null, theme.accent, sliced: false, raycastTarget: false);
            guide.gameObject.SetActive(false);
            return guide;
        }

        // Sits under the status line, where no preset places a control. It stays this narrow because the
        // Claw preset has buttons on both sides of it on 16:9 screens, so the sliders are stacked.
        private void BuildSlidersCard(RectTransform chrome)
        {
            Vector2 topCenter = new Vector2(0.5f, 1f);
            float rowHeight = theme.minTouchTarget.y;
            RectTransform card = MobileUiFactory.CreateRect("SlidersCard", chrome, topCenter, topCenter, topCenter,
                new Vector2(0f, -(ToolbarHeight + StatusHeight + ToolbarGap * 2f)), new Vector2(CardWidth, rowHeight * 2f + ToolbarGap * 3f));
            MobileUiFactory.AddImage(card, theme.roundedPanelSprite, theme.panel, sliced: true, raycastTarget: true);

            RectTransform sizeRow = BuildCardRow(card, "SizeRow", ToolbarGap);
            float x = 20f;
            AddBarButton(sizeRow, "Smaller", "-", 120f, theme.panelLight, theme.text, () => StepScale(-1), ref x);
            sizeSlider = BuildSlider(NextInBar(sizeRow, "Size", 300f, ref x),
                MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale, SetSelectedScale, out sizeValueText);
            AddBarButton(sizeRow, "Bigger", "+", 120f, theme.panelLight, theme.text, () => StepScale(1), ref x);

            RectTransform opacityRow = BuildCardRow(card, "OpacityRow", rowHeight + ToolbarGap * 2f);
            x = 20f;
            opacitySlider = BuildSlider(NextInBar(opacityRow, "Opacity", CardWidth - 40f, ref x),
                MobileControlLayoutStore.MinOpacity, MobileControlLayoutStore.MaxOpacity, SetOpacity, out opacityValueText);
        }

        private RectTransform BuildCardRow(RectTransform card, string objectName, float top)
        {
            return MobileUiFactory.CreateRect(objectName, card, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                new Vector2(0f, -top), new Vector2(0f, theme.minTouchTarget.y));
        }

        private void AddPresetButton(RectTransform bar, string id, string label, float width, ref float x)
        {
            presetButtons[id] = AddBarButton(bar, "Preset_" + id, label, width, theme.panelLight, theme.text, () => ChoosePreset(id), ref x).image;
        }

        private void BuildToolbar(RectTransform chrome)
        {
            Vector2 topCenter = new Vector2(0.5f, 1f);
            RectTransform bar = MobileUiFactory.CreateRect("Toolbar", chrome, topCenter, topCenter, topCenter, Vector2.zero, new Vector2(ToolbarWidth, ToolbarHeight));
            MobileUiFactory.AddImage(bar, theme.roundedPanelSprite, theme.panel, sliced: true, raycastTarget: true);

            float x = 24f;
            undoButtonImage = AddBarButton(bar, "Undo", "UNDO", 150f, theme.panelLight, theme.text, Undo, ref x).image;
            x += 16f;
            AddPresetButton(bar, MobileLayoutPresets.Thumbs, "THUMBS", 180f, ref x);
            AddPresetButton(bar, MobileLayoutPresets.Claw, "CLAW", 150f, ref x);
            AddPresetButton(bar, MobileLayoutPresets.Lefty, "LEFTY", 155f, ref x);
            x += 16f;
            gridButtonImage = AddBarButton(bar, "Grid", "GRID", 145f, theme.panelLight, theme.text, ToggleGrid, ref x).image;
            AddBarButton(bar, "Reset", "RESET", 160f, theme.panelLight, theme.text, ResetDefaults, ref x);
            AddBarButton(bar, "Cancel", "CANCEL", 185f, theme.danger, theme.text, CancelAndClose, ref x);
            Button save = AddBarButton(bar, "Save", "SAVE", 160f, theme.success, theme.darkTextOnAccent, SaveAndClose, ref x);
            saveButtonImage = save.image;

            RectTransform status = MobileUiFactory.CreateRect("Status", chrome, topCenter, topCenter, topCenter,
                new Vector2(0f, -(ToolbarHeight + ToolbarGap)), new Vector2(CardWidth, StatusHeight));
            MobileUiFactory.AddImage(status, theme.pillSprite, theme.bg, sliced: true, raycastTarget: false);
            statusText = MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Text", status, 6f), theme, theme.minFontSize, theme.text, TextAlignmentOptions.Center, string.Empty);
            statusText.enableAutoSizing = true; // long warnings shrink instead of covering the controls
            statusText.fontSizeMin = 20f;
            statusText.fontSizeMax = theme.minFontSize;
        }

        private RectTransform NextInBar(RectTransform bar, string objectName, float width, ref float x)
        {
            Vector2 left = new Vector2(0f, 0.5f);
            RectTransform rt = MobileUiFactory.CreateRect(objectName, bar, left, left, new Vector2(0.5f, 0.5f),
                new Vector2(x + width * 0.5f, 0f), new Vector2(width, theme.minTouchTarget.y));
            x += width + 12f;
            return rt;
        }

        private Button AddBarButton(RectTransform bar, string objectName, string label, float width, Color background, Color textColor, Action onClick, ref float x)
        {
            return MobileUiFactory.AddPillButton(NextInBar(bar, objectName, width, ref x), theme, label, background, textColor, onClick);
        }

        /// <summary>Builds a slider with its value text above the track.</summary>
        private Slider BuildSlider(RectTransform rt, float min, float max, UnityAction<float> onChanged, out TMP_Text valueText)
        {
            // Invisible full-height image: the whole column is a touch target, not only the thin track.
            MobileUiFactory.AddImage(rt, null, Color.clear, sliced: false, raycastTarget: true);

            Vector2 mid = new Vector2(0.5f, 0.5f);
            RectTransform valueRt = MobileUiFactory.CreateRect("Value", rt, new Vector2(0f, 0.62f), Vector2.one, mid, Vector2.zero, Vector2.zero);
            valueText = MobileUiFactory.AddText(valueRt, theme, theme.minFontSize, theme.text, TextAlignmentOptions.Center, string.Empty);

            RectTransform track = MobileUiFactory.CreateRect("Track", rt, new Vector2(0f, 0.34f), new Vector2(1f, 0.34f), mid, Vector2.zero, new Vector2(0f, 20f));
            MobileUiFactory.AddImage(track, theme.pillSprite, theme.bg, sliced: true, raycastTarget: false);

            RectTransform fillArea = MobileUiFactory.CreateRect("Fill Area", rt, new Vector2(0f, 0.34f), new Vector2(1f, 0.34f), mid, Vector2.zero, new Vector2(0f, 20f));
            RectTransform fill = MobileUiFactory.CreateStretched("Fill", fillArea);
            MobileUiFactory.AddImage(fill, theme.pillSprite, theme.accent, sliced: true, raycastTarget: false);

            RectTransform handleArea = MobileUiFactory.CreateRect("Handle Slide Area", rt, new Vector2(0f, 0.34f), new Vector2(1f, 0.34f), mid, Vector2.zero, new Vector2(-52f, 52f));
            RectTransform knob = MobileUiFactory.CreateRect("Handle", handleArea, Vector2.zero, new Vector2(0f, 1f), mid, Vector2.zero, new Vector2(52f, 0f));
            Image knobImage = MobileUiFactory.AddImage(knob, theme.circleSprite, theme.text, sliced: false, raycastTarget: true);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.targetGraphic = knobImage;
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(onChanged); // last, so building it does not count as an edit
            return slider;
        }

        private void BuildHandle(EditableControl c)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f);
            c.handle = MobileUiFactory.CreateRect($"Handle_{c.spec.Id}", handlesRoot, Vector2.zero, Vector2.zero, mid, Vector2.zero, c.spec.Size);
            c.fill = MobileUiFactory.AddImage(c.handle, theme.roundedPanelSprite, Color.clear, sliced: true, raycastTarget: true);
            c.outline = MobileUiFactory.AddImage(MobileUiFactory.CreateStretched("Outline", c.handle), theme.roundedOutlineSprite, theme.text, sliced: true, raycastTarget: false);

            Vector2 top = new Vector2(0.5f, 1f);
            RectTransform tagRt = MobileUiFactory.CreateRect("Tag", c.handle, top, top, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 38f));
            c.tag = MobileUiFactory.AddText(tagRt, theme, theme.minFontSize, theme.text, TextAlignmentOptions.Center, c.spec.DisplayName);

            c.handle.gameObject.AddComponent<LayoutDragHandle>().Bind(this, c);
        }

        private bool TryGetAreaPoint(PointerEventData eventData, out Vector2 point)
        {
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out point);
            point -= area.rect.min;
            return ok;
        }

        /// <summary>Drags one control by the finger that grabbed it, keeping the grab offset.</summary>
        private class LayoutDragHandle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
        {
            private MobileLayoutEditorUI editor;
            private EditableControl control;
            private int activePointerId = int.MinValue;
            private Vector2 grabOffset;
            private bool undoRecorded;

            public void Bind(MobileLayoutEditorUI ownerEditor, EditableControl editedControl)
            {
                editor = ownerEditor;
                control = editedControl;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (activePointerId != int.MinValue || !editor.TryGetAreaPoint(eventData, out Vector2 point)) return;
                activePointerId = eventData.pointerId;
                undoRecorded = false;
                grabOffset = editor.GetCenter(control) - point;
                editor.Select(control);
            }

            public void OnInitializePotentialDrag(PointerEventData eventData)
            {
                eventData.useDragThreshold = false;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != activePointerId || !editor.TryGetAreaPoint(eventData, out Vector2 point)) return;
                if (!undoRecorded)
                {
                    undoRecorded = true;
                    editor.RecordUndo();
                }
                editor.MoveTo(control, editor.Snap(control, point + grabOffset));
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != activePointerId) return;
                activePointerId = int.MinValue;
                editor.HideGuides();
            }
        }
    }
}
