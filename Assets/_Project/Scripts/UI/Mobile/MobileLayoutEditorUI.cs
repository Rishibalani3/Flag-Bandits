using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Control layout editor v2 (UI_DESIGN.md section 7.10):
    /// - Toolbar buttons >= 120 px tall (UNDO, PRESET, GRID, RESET, CANCEL, SAVE)
    /// - 20-step Undo stack
    /// - 20 px grid snap + 8 px center alignment snap with accent guide lines
    /// - Live overlap / SafeArea / protected-zone validation (red + warning icon; SAVE blocked)
    /// - Selection card placed on the opposite half from the selected control (Size slider/-/+ 5%, Opacity)
    /// - Side-relative v2 layout persistence (FB_MobileLayout_v2)
    /// </summary>
    public class MobileLayoutEditorUI : MonoBehaviour
    {
        private const int MaxUndoSteps = 20;
        private const float GridSize = 20f;
        private const float AlignSnapPx = 8f;

        public class EditableControl
        {
            public string id;
            public string displayName;
            public RectTransform target;
            public bool isCircular;
            public RectTransform handleOverlay;
            public Image borderImage;
            public GameObject warningBadge;
            public bool isInvalid;
        }

        private RectTransform safeAreaRect;
        private MobileControlsUI owner;
        private readonly List<EditableControl> controls = new List<EditableControl>();
        private EditableControl selected;

        private GameObject editorOverlayRoot;
        private RectTransform selectionCardRect;
        private TMP_Text selectedLabel;
        private Slider sizeSlider;
        private TMP_Text sizeValueText;
        private Slider opacitySlider;
        private TMP_Text opacityValueText;
        private TMP_Text presetBtnLabel;
        private Image gridBtnBg;
        private TMP_Text matchNoteText;
        private Image saveBtnBg;
        private RectTransform vGuideLine;
        private RectTransform hGuideLine;

        private MobileControlLayoutStore.LayoutSnapshot cancelSnapshot;
        private string startPresetId;
        private readonly List<MobileControlLayoutStore.LayoutSnapshot> undoStack = new List<MobileControlLayoutStore.LayoutSnapshot>();
        private bool gridEnabled = true;
        private bool hasInvalidControls;
        private bool hasEdits;
        private bool presetChosenSinceEdit;
        private bool isOpen;
        private UITheme theme;

        private static readonly string[] PresetCycle = { "thumbs", "claw", "lefty" };

        public bool IsOpen => isOpen;

        public void Initialize(
            MobileControlsUI ownerControls,
            RectTransform safeArea,
            IEnumerable<(string id, string label, RectTransform target, bool isCircular)> items)
        {
            owner = ownerControls;
            safeAreaRect = safeArea;
            theme = UITheme.LoadFallback();
            controls.Clear();

            foreach (var item in items)
            {
                if (item.target == null) continue;
                controls.Add(new EditableControl
                {
                    id = item.id,
                    displayName = item.label,
                    target = item.target,
                    isCircular = item.isCircular
                });
            }

            BuildEditorChrome();
            CloseInternal(restoreSnapshot: false);
        }

        public void Open()
        {
            if (isOpen) return;
            if (theme == null) theme = UITheme.LoadFallback();
            if (editorOverlayRoot == null) BuildEditorChrome();

            MobileControlLayoutStore.EnsureLoaded();
            cancelSnapshot = MobileControlLayoutStore.Snapshot();
            startPresetId = cancelSnapshot.presetId == MobileControlLayoutStore.CustomPresetId
                ? MobileControlLayoutStore.DefaultPresetId
                : cancelSnapshot.presetId;
            undoStack.Clear();
            hasEdits = false;
            isOpen = true;
            MobileInputState.IsEditingLayout = true;
            MobileInputState.ReleaseAll();

            if (owner != null) owner.SetLayoutEditPreview(true);

            editorOverlayRoot.SetActive(true);
            if (matchNoteText != null)
            {
                matchNoteText.gameObject.SetActive(NetworkMatchManager.Instance != null);
            }
            UpdatePresetButtonLabel();
            UpdateOpacityUI();
            RebuildHandles();
            ValidateAllControls();

            if (controls.Count > 0) SelectControl(controls[0]);
        }

        private void PushUndoSnapshot()
        {
            var snap = CaptureCurrentControlsToSnapshot();
            undoStack.Add(snap);
            if (undoStack.Count > MaxUndoSteps)
            {
                undoStack.RemoveAt(0);
            }
            hasEdits = true;
            presetChosenSinceEdit = false;
        }

        private MobileControlLayoutStore.LayoutSnapshot CaptureCurrentControlsToSnapshot()
        {
            var snap = MobileControlLayoutStore.Snapshot();
            if (safeAreaRect != null)
            {
                for (int i = 0; i < controls.Count; i++)
                {
                    var c = controls[i];
                    if (c.target == null) continue;
                    MobileControlsUI.ComputeSideRelativePosition(c.target, safeAreaRect, out ControlSide side, out float x, out float y);
                    snap.entries[c.id] = new MobileControlLayoutStore.ControlEntry
                    {
                        id = c.id,
                        side = (int)side,
                        x = x,
                        y = y,
                        scale = Mathf.Clamp(c.target.localScale.x, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale)
                    };
                }
            }
            return snap;
        }

        public void Undo()
        {
            if (!isOpen || undoStack.Count == 0) return;
            var snap = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            MobileControlLayoutStore.RestoreSnapshot(snap, notify: true);
            SyncHandlesToTargets();
            UpdatePresetButtonLabel();
            UpdateOpacityUI();
            UpdateSelectionCardUI();
            ValidateAllControls();
        }

        public void CyclePreset()
        {
            if (!isOpen) return;
            PushUndoSnapshot();
            string cur = MobileControlLayoutStore.ActivePresetId;
            int idx = Array.IndexOf(PresetCycle, cur);
            string next = PresetCycle[(idx + 1) % PresetCycle.Length];
            MobileControlLayoutStore.ApplyPreset(next, owner != null ? owner.Settings : null, saveImmediately: false);
            presetChosenSinceEdit = true;
            UpdatePresetButtonLabel();
            SyncHandlesToTargets();
            UpdateSelectionCardUI();
            ValidateAllControls();
            HudEvents.ShowToast($"Preset: {char.ToUpperInvariant(next[0])}{next.Substring(1)}");
        }

        public void ToggleGrid()
        {
            gridEnabled = !gridEnabled;
            if (gridBtnBg != null && theme != null)
            {
                gridBtnBg.color = gridEnabled ? theme.accent : theme.panelLight;
            }
        }

        public void SaveAndClose()
        {
            if (!isOpen) return;
            ValidateAllControls();
            if (hasInvalidControls)
            {
                HudEvents.ShowToast("Fix red controls first");
                return;
            }

            if (safeAreaRect != null)
            {
                for (int i = 0; i < controls.Count; i++)
                {
                    var c = controls[i];
                    if (c.target == null) continue;
                    MobileControlsUI.ComputeSideRelativePosition(c.target, safeAreaRect, out ControlSide side, out float x, out float y);
                    MobileControlLayoutStore.Set(
                        c.id, side, x, y, c.target.localScale.x,
                        markCustom: hasEdits && !presetChosenSinceEdit,
                        notify: false);
                }
            }
            MobileControlLayoutStore.Save();
            HudEvents.ShowToast("Controls saved");
            CloseInternal(restoreSnapshot: false);
        }

        public void CancelAndClose()
        {
            if (!isOpen) return;
            CloseInternal(restoreSnapshot: true);
        }

        public void ResetDefaults()
        {
            if (!isOpen) return;
            PushUndoSnapshot();
            string resetTo = string.IsNullOrEmpty(startPresetId) ? MobileControlLayoutStore.DefaultPresetId : startPresetId;
            MobileControlLayoutStore.ApplyPreset(resetTo, owner != null ? owner.Settings : null, saveImmediately: false);
            hasEdits = false;
            presetChosenSinceEdit = true;
            UpdatePresetButtonLabel();
            SyncHandlesToTargets();
            UpdateSelectionCardUI();
            ValidateAllControls();
            HudEvents.ShowToast($"Reset to {resetTo}");
        }

        private void CloseInternal(bool restoreSnapshot)
        {
            isOpen = false;
            MobileInputState.IsEditingLayout = false;
            MobileInputState.ReleaseAll();

            if (restoreSnapshot && cancelSnapshot != null)
            {
                MobileControlLayoutStore.RestoreSnapshot(cancelSnapshot, notify: true);
            }

            if (editorOverlayRoot != null) editorOverlayRoot.SetActive(false);
            HideSnapGuides();
            ClearHandles();
            if (owner != null) owner.SetLayoutEditPreview(false);
        }

        private void OnDisable()
        {
            if (isOpen) CloseInternal(restoreSnapshot: true);
        }

        private void UpdatePresetButtonLabel()
        {
            if (presetBtnLabel == null) return;
            string p = MobileControlLayoutStore.ActivePresetId;
            if (string.IsNullOrEmpty(p)) p = "thumbs";
            presetBtnLabel.text = $"PRESET: {p.ToUpperInvariant()}";
        }

        private void UpdateOpacityUI()
        {
            float op = MobileControlLayoutStore.ActiveOpacity;
            if (opacitySlider != null) opacitySlider.SetValueWithoutNotify(op);
            if (opacityValueText != null) opacityValueText.text = $"{Mathf.RoundToInt(op * 100f)}%";
        }

        private void BuildEditorChrome()
        {
            if (editorOverlayRoot != null || safeAreaRect == null) return;

            if (theme == null) theme = UITheme.LoadFallback();
            Color panelCol = theme != null ? theme.panel : new Color(0.16f, 0.18f, 0.35f, 1f);
            Color panelLight = theme != null ? theme.panelLight : new Color(0.23f, 0.25f, 0.46f, 1f);
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            Color success = theme != null ? theme.success : new Color(0.24f, 0.86f, 0.52f, 1f);
            Color danger = theme != null ? theme.danger : new Color(1f, 0.30f, 0.37f, 1f);
            Color textCol = theme != null ? theme.text : Color.white;
            Color darkOnAccent = theme != null ? theme.darkTextOnAccent : new Color(0.11f, 0.12f, 0.23f, 1f);
            TMP_FontAsset font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            Sprite pillSprite = theme != null ? theme.pillSprite : null;
            Sprite panelSprite = theme != null ? theme.roundedPanelSprite : null;

            editorOverlayRoot = new GameObject("MobileLayoutEditor", typeof(RectTransform), typeof(Image));
            editorOverlayRoot.transform.SetParent(safeAreaRect, false);
            var rootRt = editorOverlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            editorOverlayRoot.transform.SetAsLastSibling();

            var dim = editorOverlayRoot.GetComponent<Image>();
            dim.color = new Color(0.05f, 0.06f, 0.14f, 0.50f);
            dim.raycastTarget = true;

            // Alignment snap guide lines
            vGuideLine = CreateGuideLine("VGuideLine", editorOverlayRoot.transform, accent, true);
            hGuideLine = CreateGuideLine("HGuideLine", editorOverlayRoot.transform, accent, false);

            // Top toolbar (all buttons >= 120 px tall per 7.10)
            var barGo = new GameObject("EditorToolbar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(editorOverlayRoot.transform, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 1f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, -8f);
            barRt.sizeDelta = new Vector2(1580f, 136f);

            var barImg = barGo.GetComponent<Image>();
            barImg.sprite = pillSprite;
            barImg.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            barImg.color = new Color(panelCol.r, panelCol.g, panelCol.b, 0.96f);

            CreateToolbarButton(barRt, "UndoBtn", pillSprite, font, "UNDO", panelLight, textCol,
                new Vector2(-680f, 0f), new Vector2(146f, 120f), Undo);

            var (_, presetTxt) = CreateToolbarButton(barRt, "PresetBtn", pillSprite, font, "PRESET: THUMBS", panelLight, accent,
                new Vector2(-425f, 0f), new Vector2(320f, 120f), CyclePreset);
            presetBtnLabel = presetTxt;

            var (gridImg, _) = CreateToolbarButton(barRt, "GridBtn", pillSprite, font, "GRID", accent, darkOnAccent,
                new Vector2(-175f, 0f), new Vector2(140f, 120f), ToggleGrid);
            gridBtnBg = gridImg;

            CreateToolbarButton(barRt, "ResetBtn", pillSprite, font, "RESET", panelLight, textCol,
                new Vector2(280f, 0f), new Vector2(170f, 120f), ResetDefaults);

            CreateToolbarButton(barRt, "CancelBtn", pillSprite, font, "CANCEL", danger, textCol,
                new Vector2(470f, 0f), new Vector2(180f, 120f), CancelAndClose);

            var (saveImg, _) = CreateToolbarButton(barRt, "SaveBtn", pillSprite, font, "SAVE", success, darkOnAccent,
                new Vector2(665f, 0f), new Vector2(180f, 120f), SaveAndClose);
            saveBtnBg = saveImg;

            // "Match is still running" warning note under toolbar
            matchNoteText = CreateText("MatchNote", editorOverlayRoot.transform, font, 26f, danger, TextAlignmentOptions.Center, "Match is still running");
            matchNoteText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            matchNoteText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            matchNoteText.rectTransform.pivot = new Vector2(0.5f, 1f);
            matchNoteText.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            matchNoteText.rectTransform.sizeDelta = new Vector2(520f, 38f);
            matchNoteText.raycastTarget = false;

            // Selection card (placed on opposite half from selected control)
            var cardGo = new GameObject("SelectionCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(editorOverlayRoot.transform, false);
            selectionCardRect = cardGo.GetComponent<RectTransform>();
            selectionCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            selectionCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            selectionCardRect.sizeDelta = new Vector2(600f, 250f);
            selectionCardRect.anchoredPosition = new Vector2(-360f, 20f);

            var cardImg = cardGo.GetComponent<Image>();
            cardImg.sprite = panelSprite != null ? panelSprite : pillSprite;
            cardImg.type = cardImg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = new Color(panelCol.r, panelCol.g, panelCol.b, 0.96f);

            selectedLabel = CreateText("SelectedLabel", selectionCardRect, font, 32f, accent, TextAlignmentOptions.MidlineLeft, "FIRE / AIM");
            selectedLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            selectedLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            selectedLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            selectedLabel.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            selectedLabel.rectTransform.sizeDelta = new Vector2(-48f, 44f);

            // Size row: label, [-], slider, [+], %
            var sizeTitle = CreateText("SizeTitle", selectionCardRect, font, 26f, textCol, TextAlignmentOptions.MidlineLeft, "SIZE");
            sizeTitle.rectTransform.anchoredPosition = new Vector2(-225f, 18f);
            sizeTitle.rectTransform.sizeDelta = new Vector2(96f, 48f);

            CreateSmallStepButton(selectionCardRect, "SizeMinus", pillSprite, font, "−", panelLight, textCol,
                new Vector2(-130f, 18f), () => AdjustSelectedSize(-0.05f));

            sizeSlider = CreateSlider(selectionCardRect, pillSprite, accent, new Vector2(40f, 18f), new Vector2(230f, 48f));
            sizeSlider.minValue = MobileControlLayoutStore.MinScale;
            sizeSlider.maxValue = MobileControlLayoutStore.MaxScale;
            sizeSlider.onValueChanged.AddListener(HandleSizeSliderChanged);

            CreateSmallStepButton(selectionCardRect, "SizePlus", pillSprite, font, "+", panelLight, textCol,
                new Vector2(200f, 18f), () => AdjustSelectedSize(+0.05f));

            sizeValueText = CreateText("SizeVal", selectionCardRect, font, 26f, textCol, TextAlignmentOptions.MidlineRight, "100%");
            sizeValueText.rectTransform.anchoredPosition = new Vector2(252f, 18f);
            sizeValueText.rectTransform.sizeDelta = new Vector2(92f, 48f);

            // Opacity (all) row
            var opTitle = CreateText("OpacityTitle", selectionCardRect, font, 26f, textCol, TextAlignmentOptions.MidlineLeft, "OPACITY");
            opTitle.rectTransform.anchoredPosition = new Vector2(-200f, -66f);
            opTitle.rectTransform.sizeDelta = new Vector2(146f, 48f);

            opacitySlider = CreateSlider(selectionCardRect, pillSprite, accent, new Vector2(30f, -66f), new Vector2(290f, 48f));
            opacitySlider.minValue = 0.20f;
            opacitySlider.maxValue = 1.00f;
            opacitySlider.onValueChanged.AddListener(HandleOpacitySliderChanged);

            opacityValueText = CreateText("OpacityVal", selectionCardRect, font, 26f, textCol, TextAlignmentOptions.MidlineRight, "60%");
            opacityValueText.rectTransform.anchoredPosition = new Vector2(246f, -66f);
            opacityValueText.rectTransform.sizeDelta = new Vector2(92f, 48f);

            editorOverlayRoot.SetActive(false);
        }

        private void RebuildHandles()
        {
            ClearHandles();
            if (editorOverlayRoot == null) return;

            Sprite ringSprite = theme != null ? theme.roundedOutlineSprite : null;
            Sprite fillSprite = theme != null ? theme.roundedPanelSprite : null;
            TMP_FontAsset font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            Color danger = theme != null ? theme.danger : new Color(1f, 0.30f, 0.37f, 1f);

            for (int i = 0; i < controls.Count; i++)
            {
                var c = controls[i];
                if (c.target == null) continue;

                var hGo = new GameObject($"Handle_{c.id}", typeof(RectTransform), typeof(Image), typeof(LayoutDragHandle));
                hGo.transform.SetParent(editorOverlayRoot.transform, false);

                var hRt = hGo.GetComponent<RectTransform>();
                var bg = hGo.GetComponent<Image>();
                bg.sprite = ringSprite != null ? ringSprite : fillSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(1f, 1f, 1f, 0.55f);
                bg.raycastTarget = true;

                var tag = CreateText("Tag", hRt, font, 22f, accent, TextAlignmentOptions.Center, c.displayName);
                tag.raycastTarget = false;
                tag.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                tag.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                tag.rectTransform.pivot = new Vector2(0.5f, 0f);
                tag.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                tag.rectTransform.sizeDelta = new Vector2(180f, 34f);

                var warnGo = new GameObject("WarnBadge", typeof(RectTransform), typeof(Image), typeof(TextMeshProUGUI));
                warnGo.transform.SetParent(hRt, false);
                Destroy(warnGo.GetComponent<Image>());
                var wTmp = warnGo.GetComponent<TextMeshProUGUI>();
                wTmp.font = font;
                wTmp.fontSize = 40f;
                wTmp.color = danger;
                wTmp.alignment = TextAlignmentOptions.Center;
                wTmp.text = "!";
                wTmp.raycastTarget = false;
                var wRt = warnGo.GetComponent<RectTransform>();
                wRt.anchorMin = new Vector2(1f, 1f);
                wRt.anchorMax = new Vector2(1f, 1f);
                wRt.anchoredPosition = new Vector2(-14f, -14f);
                wRt.sizeDelta = new Vector2(44f, 44f);
                warnGo.SetActive(false);

                c.handleOverlay = hRt;
                c.borderImage = bg;
                c.warningBadge = warnGo;
                hGo.GetComponent<LayoutDragHandle>().Bind(this, c);
            }

            SyncHandlesToTargets();
        }

        private void ClearHandles()
        {
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i].handleOverlay != null)
                {
                    Destroy(controls[i].handleOverlay.gameObject);
                    controls[i].handleOverlay = null;
                    controls[i].borderImage = null;
                    controls[i].warningBadge = null;
                }
            }
        }

        private void SyncHandlesToTargets()
        {
            for (int i = 0; i < controls.Count; i++) SyncSingleHandle(controls[i]);
        }

        private void SyncSingleHandle(EditableControl c)
        {
            if (c == null || c.target == null || c.handleOverlay == null) return;
            c.handleOverlay.anchorMin = new Vector2(0.5f, 0.5f);
            c.handleOverlay.anchorMax = new Vector2(0.5f, 0.5f);
            c.handleOverlay.pivot = new Vector2(0.5f, 0.5f);
            c.handleOverlay.position = c.target.position;
            Vector2 baseSize = c.target.rect.size;
            float scale = Mathf.Max(0.5f, c.target.localScale.x);
            c.handleOverlay.sizeDelta = new Vector2(
                Mathf.Max(120f, baseSize.x * scale + 16f),
                Mathf.Max(120f, baseSize.y * scale + 16f));
        }

        private void SelectControl(EditableControl c)
        {
            selected = c;
            PositionSelectionCardOpposite(c);
            UpdateHandleColors();
            UpdateSelectionCardUI();
        }

        private void PositionSelectionCardOpposite(EditableControl c)
        {
            if (selectionCardRect == null || safeAreaRect == null || c == null || c.target == null) return;
            Vector3 safeLocal = safeAreaRect.InverseTransformPoint(c.target.position);
            bool controlOnRight = safeLocal.x >= safeAreaRect.rect.center.x;
            selectionCardRect.anchoredPosition = new Vector2(controlOnRight ? -360f : 360f, 10f);
        }

        private void UpdateSelectionCardUI()
        {
            if (selected == null || selected.target == null) return;
            if (selectedLabel != null) selectedLabel.text = selected.displayName;
            float s = Mathf.Clamp(selected.target.localScale.x, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            if (sizeSlider != null) sizeSlider.SetValueWithoutNotify(s);
            if (sizeValueText != null) sizeValueText.text = $"{Mathf.RoundToInt(s * 100f)}%";
        }

        private void AdjustSelectedSize(float delta)
        {
            if (selected == null || selected.target == null) return;
            PushUndoSnapshot();
            float next = Mathf.Clamp(selected.target.localScale.x + delta, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            selected.target.localScale = Vector3.one * next;
            UpdateSelectionCardUI();
            SyncSingleHandle(selected);
            ValidateAllControls();
        }

        private void HandleSizeSliderChanged(float value)
        {
            if (selected == null || selected.target == null) return;
            hasEdits = true;
            presetChosenSinceEdit = false;
            float clamped = Mathf.Clamp(value, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            selected.target.localScale = Vector3.one * clamped;
            if (sizeValueText != null) sizeValueText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            SyncSingleHandle(selected);
            ValidateAllControls();
        }

        private void HandleOpacitySliderChanged(float value)
        {
            MobileControlLayoutStore.SetOpacity(value, notify: false);
            if (opacityValueText != null) opacityValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
            // Live preview on handles
        }

        private void HandleDragBegin(EditableControl c)
        {
            PushUndoSnapshot();
            SelectControl(c);
        }

        private void HandleDragEnd()
        {
            HideSnapGuides();
            ValidateAllControls();
            if (selected != null) PositionSelectionCardOpposite(selected);
        }

        private void HandleControlDragged(EditableControl c, Vector2 screenDelta)
        {
            if (c == null || c.target == null || safeAreaRect == null) return;
            Canvas canvas = safeAreaRect.GetComponentInParent<Canvas>();
            float scaleFactor = MobileInputState.GetCanvasScaleFactor(canvas);
            Vector2 localDelta = screenDelta / scaleFactor;

            Vector3 safeLocal = safeAreaRect.InverseTransformPoint(c.target.position);
            Vector2 desired = new Vector2(safeLocal.x, safeLocal.y) + localDelta;

            if (gridEnabled)
            {
                desired.x = Mathf.Round(desired.x / GridSize) * GridSize;
                desired.y = Mathf.Round(desired.y / GridSize) * GridSize;
            }

            // Center alignment snap within 8 px of another control
            bool showV = false, showH = false;
            float snapX = desired.x, snapY = desired.y;
            for (int i = 0; i < controls.Count; i++)
            {
                var other = controls[i];
                if (other == c || other.target == null) continue;
                Vector3 otherLocal = safeAreaRect.InverseTransformPoint(other.target.position);
                if (!showV && Mathf.Abs(desired.x - otherLocal.x) <= AlignSnapPx)
                {
                    snapX = otherLocal.x;
                    showV = true;
                }
                if (!showH && Mathf.Abs(desired.y - otherLocal.y) <= AlignSnapPx)
                {
                    snapY = otherLocal.y;
                    showH = true;
                }
            }

            desired = new Vector2(snapX, snapY);
            if (vGuideLine != null)
            {
                vGuideLine.gameObject.SetActive(showV);
                if (showV) vGuideLine.anchoredPosition = new Vector2(snapX, 0f);
            }
            if (hGuideLine != null)
            {
                hGuideLine.gameObject.SetActive(showH);
                if (showH) hGuideLine.anchoredPosition = new Vector2(0f, snapY);
            }

            c.target.position = safeAreaRect.TransformPoint(new Vector3(desired.x, desired.y, safeLocal.z));
            SyncSingleHandle(c);
            ValidateAllControls();
        }

        private void HideSnapGuides()
        {
            if (vGuideLine != null) vGuideLine.gameObject.SetActive(false);
            if (hGuideLine != null) hGuideLine.gameObject.SetActive(false);
        }

        private void ValidateAllControls()
        {
            if (safeAreaRect == null) return;
            var s = owner != null ? owner.Settings : MobileControlsSettings.LoadFallback();
            Rect safeRect = safeAreaRect.rect;

            // Protected zones (UI_DESIGN.md 7.2)
            Rect crosshairZone = new Rect(safeRect.center.x - 200f, safeRect.center.y - 150f, 400f, 300f);
            Rect scoreZone = new Rect(safeRect.center.x - 350f, safeRect.yMax - 200f, 700f, 200f);
            Rect pauseZone = new Rect(safeRect.xMax - 160f, safeRect.yMax - 160f, 160f, 160f);

            hasInvalidControls = false;
            for (int i = 0; i < controls.Count; i++) controls[i].isInvalid = false;

            for (int i = 0; i < controls.Count; i++)
            {
                var c = controls[i];
                if (c.target == null) continue;
                Vector3 pos = safeAreaRect.InverseTransformPoint(c.target.position);
                float scale = Mathf.Max(0.5f, c.target.localScale.x);
                float hitR = s.ComputeHitRadius(c.id, scale);
                Rect bounds = c.isCircular
                    ? new Rect(pos.x - hitR * 0.72f, pos.y - hitR * 0.72f, hitR * 1.44f, hitR * 1.44f)
                    : new Rect(pos.x - c.target.rect.width * scale * 0.5f - 20f, pos.y - c.target.rect.height * scale * 0.5f - 20f,
                               c.target.rect.width * scale + 40f, c.target.rect.height * scale + 40f);

                // SafeArea containment check (allow move home slightly loose)
                if (bounds.xMin < safeRect.xMin - 4f || bounds.xMax > safeRect.xMax + 4f
                    || bounds.yMin < safeRect.yMin - 4f || bounds.yMax > safeRect.yMax + 4f)
                {
                    c.isInvalid = true;
                }

                if (bounds.Overlaps(crosshairZone) || bounds.Overlaps(scoreZone) || bounds.Overlaps(pauseZone))
                {
                    c.isInvalid = true;
                }

                // Pairwise overlap check
                for (int j = i + 1; j < controls.Count; j++)
                {
                    var o = controls[j];
                    if (o.target == null) continue;
                    // Move home ghost is allowed to be clear of non-overlapping buttons
                    Vector3 oPos = safeAreaRect.InverseTransformPoint(o.target.position);
                    float oScale = Mathf.Max(0.5f, o.target.localScale.x);
                    float oHitR = s.ComputeHitRadius(o.id, oScale);
                    if (c.isCircular && o.isCircular)
                    {
                        float minDist = (hitR + oHitR) * 0.85f;
                        if (Vector2.Distance(new Vector2(pos.x, pos.y), new Vector2(oPos.x, oPos.y)) < minDist)
                        {
                            c.isInvalid = true;
                            o.isInvalid = true;
                        }
                    }
                    else
                    {
                        Rect oBounds = o.isCircular
                            ? new Rect(oPos.x - oHitR * 0.72f, oPos.y - oHitR * 0.72f, oHitR * 1.44f, oHitR * 1.44f)
                            : new Rect(oPos.x - o.target.rect.width * oScale * 0.5f - 20f, oPos.y - o.target.rect.height * oScale * 0.5f - 20f,
                                       o.target.rect.width * oScale + 40f, o.target.rect.height * oScale + 40f);
                        if (bounds.Overlaps(oBounds))
                        {
                            c.isInvalid = true;
                            o.isInvalid = true;
                        }
                    }
                }
            }

            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i].isInvalid) hasInvalidControls = true;
            }
            UpdateHandleColors();

            if (saveBtnBg != null && theme != null)
            {
                Color c = hasInvalidControls ? theme.panelLight : theme.success;
                if (hasInvalidControls) c.a = 0.6f;
                saveBtnBg.color = c;
            }
        }

        private void UpdateHandleColors()
        {
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            Color danger = theme != null ? theme.danger : new Color(1f, 0.30f, 0.37f, 1f);

            for (int i = 0; i < controls.Count; i++)
            {
                var item = controls[i];
                if (item.borderImage != null)
                {
                    if (item.isInvalid) item.borderImage.color = danger;
                    else if (item == selected) item.borderImage.color = accent;
                    else item.borderImage.color = new Color(1f, 1f, 1f, 0.48f);
                }
                if (item.warningBadge != null)
                {
                    item.warningBadge.SetActive(item.isInvalid);
                }
            }
        }

        private static RectTransform CreateGuideLine(string name, Transform parent, Color color, bool vertical)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = vertical ? new Vector2(3f, 1080f) : new Vector2(1920f, 3f);
            var img = go.GetComponent<Image>();
            img.color = new Color(color.r, color.g, color.b, 0.85f);
            img.raycastTarget = false;
            go.SetActive(false);
            return rt;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, string content)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.text = content;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        private static void CreateSmallStepButton(Transform parent, string name, Sprite pillSprite, TMP_FontAsset font, string label, Color bgCol, Color txtCol, Vector2 pos, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(56f, 56f);
            var img = go.GetComponent<Image>();
            img.sprite = pillSprite;
            img.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgCol;
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateText("Label", rt, font, 32f, txtCol, TextAlignmentOptions.Center, label);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
        }

        private static Slider CreateSlider(Transform parent, Sprite pillSprite, Color accent, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(rt, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.3f);
            bgRt.anchorMax = new Vector2(1f, 0.7f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = pillSprite;
            bgImg.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = new Color(0.10f, 0.12f, 0.22f, 0.9f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(rt, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.3f);
            faRt.anchorMax = new Vector2(1f, 0.7f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(faRt, false);
            var fRt = fillGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fImg = fillGo.GetComponent<Image>();
            fImg.sprite = pillSprite;
            fImg.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fImg.color = accent;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(rt, false);
            var haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f);
            haRt.offsetMax = new Vector2(-14f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(haRt, false);
            var hRt = handleGo.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(44f, 44f);
            var hImg = handleGo.GetComponent<Image>();
            hImg.color = Color.white;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            return slider;
        }

        private static (Image bg, TMP_Text label) CreateToolbarButton(
            Transform parent,
            string name,
            Sprite pillSprite,
            TMP_FontAsset font,
            string label,
            Color bgCol,
            Color textCol,
            Vector2 anchoredPosFromCenter,
            Vector2 size,
            Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosFromCenter;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = pillSprite;
            img.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgCol;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txt = CreateText("Label", rt, font, 26f, textCol, TextAlignmentOptions.Center, label);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(6f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-6f, -4f);
            return (img, txt);
        }

        private class LayoutDragHandle : MonoBehaviour,
            IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private MobileLayoutEditorUI editor;
            private EditableControl control;

            public void Bind(MobileLayoutEditorUI ownerEditor, EditableControl ctrl)
            {
                editor = ownerEditor;
                control = ctrl;
            }

            public void OnInitializePotentialDrag(PointerEventData eventData)
            {
                eventData.useDragThreshold = false;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                editor?.HandleDragBegin(control);
            }

            public void OnDrag(PointerEventData eventData)
            {
                editor?.HandleControlDragged(control, eventData.delta);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                editor?.HandleDragEnd();
            }
        }
    }
}
