using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Interactive in-game mobile control layout editor.
    /// Players can drag any button (or the move joystick home position) anywhere inside the safe area,
    /// resize the selected control with a slider, reset to defaults, cancel, or save persistently.
    /// </summary>
    public class MobileLayoutEditorUI : MonoBehaviour
    {
        public class EditableControl
        {
            public string id;
            public string displayName;
            public RectTransform target;
            public Vector2 defaultPos;
            public float defaultScale = 1f;
            public RectTransform handleOverlay;
            public Image borderImage;
        }

        private RectTransform safeAreaRect;
        private MobileControlsUI owner;
        private readonly List<EditableControl> controls = new List<EditableControl>();
        private EditableControl selected;

        private GameObject editorOverlayRoot;
        private TMP_Text selectedLabel;
        private Slider sizeSlider;
        private TMP_Text sizeValueText;

        private Dictionary<string, MobileControlLayoutStore.ControlEntry> cancelSnapshot;
        private bool isOpen;

        public bool IsOpen => isOpen;

        public void Initialize(MobileControlsUI ownerControls, RectTransform safeArea, IEnumerable<(string id, string label, RectTransform target, Vector2 defaultPos)> items)
        {
            owner = ownerControls;
            safeAreaRect = safeArea;
            controls.Clear();

            foreach (var item in items)
            {
                if (item.target == null) continue;
                controls.Add(new EditableControl
                {
                    id = item.id,
                    displayName = item.label,
                    target = item.target,
                    defaultPos = item.defaultPos,
                    defaultScale = 1f
                });
            }

            BuildEditorChrome();
            CloseInternal(restoreSnapshot: false);
        }

        public void Open()
        {
            if (isOpen) return;
            if (editorOverlayRoot == null) BuildEditorChrome();

            MobileControlLayoutStore.EnsureLoaded();
            cancelSnapshot = MobileControlLayoutStore.Snapshot();
            isOpen = true;
            MobileInputState.IsEditingLayout = true;
            MobileInputState.ResetAll();

            // Reveal controls (including ContextButton & Joystick home) so user can arrange them
            if (owner != null) owner.SetLayoutEditPreview(true);

            editorOverlayRoot.SetActive(true);
            RebuildHandles();

            if (controls.Count > 0)
            {
                SelectControl(controls[0]);
            }
        }

        public void SaveAndClose()
        {
            if (!isOpen) return;
            for (int i = 0; i < controls.Count; i++)
            {
                var c = controls[i];
                if (c.target == null) continue;
                MobileControlLayoutStore.Set(c.id, c.target.anchoredPosition, c.target.localScale.x, notify: false);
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
            for (int i = 0; i < controls.Count; i++)
            {
                var c = controls[i];
                if (c.target == null) continue;
                c.target.anchoredPosition = c.defaultPos;
                c.target.localScale = Vector3.one * c.defaultScale;
            }
            SyncHandlesToTargets();
            if (selected != null) UpdateToolbarSelection();
            HudEvents.ShowToast("Reset to default layout");
        }

        private void CloseInternal(bool restoreSnapshot)
        {
            isOpen = false;
            MobileInputState.IsEditingLayout = false;
            MobileInputState.ResetAll();

            if (restoreSnapshot && cancelSnapshot != null)
            {
                MobileControlLayoutStore.RestoreSnapshot(cancelSnapshot);
                if (owner != null) owner.ApplySavedLayout();
            }

            if (editorOverlayRoot != null)
            {
                editorOverlayRoot.SetActive(false);
            }
            ClearHandles();

            if (owner != null) owner.SetLayoutEditPreview(false);
        }

        private void OnDisable()
        {
            if (isOpen)
            {
                CloseInternal(restoreSnapshot: true);
            }
        }

        private void BuildEditorChrome()
        {
            if (editorOverlayRoot != null || safeAreaRect == null) return;

            UITheme theme = UITheme.LoadFallback();
            Color panelCol = theme != null ? theme.panel : new Color(0.16f, 0.18f, 0.35f, 1f);
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            Color success = theme != null ? theme.success : new Color(0.24f, 0.86f, 0.52f, 1f);
            Color danger = theme != null ? theme.danger : new Color(1f, 0.30f, 0.37f, 1f);
            Color textCol = theme != null ? theme.text : Color.white;
            Color darkOnAccent = theme != null ? theme.darkTextOnAccent : new Color(0.11f, 0.12f, 0.23f, 1f);
            TMP_FontAsset font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            Sprite pillSprite = theme != null ? theme.pillSprite : null;

            // Root sits inside SafeArea above MobileControls
            editorOverlayRoot = new GameObject("MobileLayoutEditor", typeof(RectTransform), typeof(Image));
            editorOverlayRoot.transform.SetParent(safeAreaRect, false);
            var rootRt = editorOverlayRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            editorOverlayRoot.transform.SetAsLastSibling();

            // Dim backdrop so controls stand out cleanly
            var dim = editorOverlayRoot.GetComponent<Image>();
            dim.color = new Color(0.05f, 0.06f, 0.14f, 0.52f);
            dim.raycastTarget = true;

            // Compact top toolbar
            var barGo = new GameObject("EditorToolbar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(editorOverlayRoot.transform, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 1f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.anchoredPosition = new Vector2(0f, -12f);
            barRt.sizeDelta = new Vector2(1180f, 136f);

            var barImg = barGo.GetComponent<Image>();
            barImg.sprite = pillSprite;
            barImg.type = pillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            barImg.color = new Color(panelCol.r, panelCol.g, panelCol.b, 0.96f);

            // Label + hint
            selectedLabel = CreateText("SelectedLabel", barRt, font, 30f, accent, TextAlignmentOptions.MidlineLeft, "DRAG TO MOVE: FIRE");
            selectedLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            selectedLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
            selectedLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            selectedLabel.rectTransform.anchoredPosition = new Vector2(36f, -4f);
            selectedLabel.rectTransform.sizeDelta = new Vector2(440f, 52f);

            // Size slider row
            var sizeTitle = CreateText("SizeTitle", barRt, font, 26f, textCol, TextAlignmentOptions.MidlineLeft, "SIZE");
            sizeTitle.rectTransform.anchorMin = new Vector2(0f, 0f);
            sizeTitle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            sizeTitle.rectTransform.pivot = new Vector2(0f, 0.5f);
            sizeTitle.rectTransform.anchoredPosition = new Vector2(36f, 6f);
            sizeTitle.rectTransform.sizeDelta = new Vector2(96f, 44f);

            sizeSlider = CreateSlider(barRt, pillSprite, accent, new Vector2(276f, -28f), new Vector2(290f, 48f));
            sizeSlider.minValue = MobileControlLayoutStore.MinScale;
            sizeSlider.maxValue = MobileControlLayoutStore.MaxScale;
            sizeSlider.value = 1f;
            sizeSlider.onValueChanged.AddListener(HandleSizeSliderChanged);

            sizeValueText = CreateText("SizeVal", barRt, font, 26f, textCol, TextAlignmentOptions.MidlineLeft, "100%");
            sizeValueText.rectTransform.anchorMin = new Vector2(0f, 0f);
            sizeValueText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            sizeValueText.rectTransform.pivot = new Vector2(0f, 0.5f);
            sizeValueText.rectTransform.anchoredPosition = new Vector2(436f, 6f);
            sizeValueText.rectTransform.sizeDelta = new Vector2(110f, 44f);

            // Action buttons on right side (big touch targets)
            CreateToolbarButton(barRt, "ResetBtn", pillSprite, font, "RESET", new Color(0.28f, 0.31f, 0.52f, 1f), textCol,
                new Vector2(215f, 0f), new Vector2(168f, 96f), ResetDefaults);

            CreateToolbarButton(barRt, "CancelBtn", pillSprite, font, "CANCEL", danger, textCol,
                new Vector2(400f, 0f), new Vector2(174f, 96f), CancelAndClose);

            CreateToolbarButton(barRt, "SaveBtn", pillSprite, font, "SAVE", success, darkOnAccent,
                new Vector2(582f, 0f), new Vector2(172f, 96f), SaveAndClose);

            editorOverlayRoot.SetActive(false);
        }

        private void RebuildHandles()
        {
            ClearHandles();
            if (editorOverlayRoot == null) return;

            UITheme theme = UITheme.LoadFallback();
            Sprite ringSprite = theme != null ? theme.roundedOutlineSprite : null;
            Sprite fillSprite = theme != null ? theme.roundedPanelSprite : null;
            TMP_FontAsset font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);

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

                // Subtle label chip above handle
                var tag = CreateText("Tag", hRt, font, 22f, accent, TextAlignmentOptions.Center, c.displayName);
                tag.raycastTarget = false;
                tag.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                tag.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                tag.rectTransform.pivot = new Vector2(0.5f, 0f);
                tag.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                tag.rectTransform.sizeDelta = new Vector2(180f, 34f);

                c.handleOverlay = hRt;
                c.borderImage = bg;

                var drag = hGo.GetComponent<LayoutDragHandle>();
                drag.Bind(this, c, safeAreaRect);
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
                }
            }
        }

        private void SyncHandlesToTargets()
        {
            for (int i = 0; i < controls.Count; i++)
            {
                SyncSingleHandle(controls[i]);
            }
        }

        private void SyncSingleHandle(EditableControl c)
        {
            if (c == null || c.target == null || c.handleOverlay == null) return;
            // Match exact world position & rendered size inside safeArea
            c.handleOverlay.anchorMin = new Vector2(0.5f, 0.5f);
            c.handleOverlay.anchorMax = new Vector2(0.5f, 0.5f);
            c.handleOverlay.pivot = new Vector2(0.5f, 0.5f);
            c.handleOverlay.position = c.target.position;
            Vector2 baseSize = c.target.rect.size;
            float scale = Mathf.Max(0.5f, c.target.localScale.x);
            c.handleOverlay.sizeDelta = new Vector2(Mathf.Max(110f, baseSize.x * scale + 16f), Mathf.Max(110f, baseSize.y * scale + 16f));
        }

        private void SelectControl(EditableControl c)
        {
            selected = c;
            UITheme theme = UITheme.LoadFallback();
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);

            for (int i = 0; i < controls.Count; i++)
            {
                var item = controls[i];
                if (item.borderImage != null)
                {
                    item.borderImage.color = (item == selected)
                        ? accent
                        : new Color(1f, 1f, 1f, 0.48f);
                }
            }
            UpdateToolbarSelection();
        }

        private void UpdateToolbarSelection()
        {
            if (selected == null || selected.target == null) return;
            if (selectedLabel != null)
            {
                selectedLabel.text = $"DRAG: {selected.displayName}";
            }
            float s = Mathf.Clamp(selected.target.localScale.x, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            if (sizeSlider != null)
            {
                sizeSlider.SetValueWithoutNotify(s);
            }
            if (sizeValueText != null)
            {
                sizeValueText.text = $"{Mathf.RoundToInt(s * 100f)}%";
            }
        }

        private void HandleSizeSliderChanged(float value)
        {
            if (selected == null || selected.target == null) return;
            float clamped = Mathf.Clamp(value, MobileControlLayoutStore.MinScale, MobileControlLayoutStore.MaxScale);
            selected.target.localScale = Vector3.one * clamped;
            if (sizeValueText != null) sizeValueText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            SyncSingleHandle(selected);
        }

        private void HandleControlDragged(EditableControl c, Vector2 screenDelta)
        {
            if (c == null || c.target == null || safeAreaRect == null) return;
            var parentRt = c.target.parent as RectTransform;
            if (parentRt == null) return;

            Canvas canvas = safeAreaRect.GetComponentInParent<Canvas>();
            float scaleFactor = (canvas != null && canvas.scaleFactor > 0.01f) ? canvas.scaleFactor : 1f;
            Vector2 localDelta = screenDelta / scaleFactor;

            Vector2 nextPos = c.target.anchoredPosition + localDelta;
            // Keep target inside SafeArea bounds
            Vector3 prevPos = c.target.position;
            c.target.anchoredPosition = nextPos;

            Vector3 safeLocal = safeAreaRect.InverseTransformPoint(c.target.position);
            Rect safeRect = safeAreaRect.rect;
            float halfW = c.target.rect.width * c.target.localScale.x * 0.5f;
            float halfH = c.target.rect.height * c.target.localScale.y * 0.5f;
            float clampedX = Mathf.Clamp(safeLocal.x, safeRect.xMin + halfW, safeRect.xMax - halfW);
            float clampedY = Mathf.Clamp(safeLocal.y, safeRect.yMin + halfH, safeRect.yMax - halfH);

            if (!Mathf.Approximately(clampedX, safeLocal.x) || !Mathf.Approximately(clampedY, safeLocal.y))
            {
                Vector3 targetWorld = safeAreaRect.TransformPoint(new Vector3(clampedX, clampedY, safeLocal.z));
                Vector3 targetParentLocal = parentRt.InverseTransformPoint(targetWorld);
                Vector3 deltaParent = targetParentLocal - parentRt.InverseTransformPoint(c.target.position);
                c.target.anchoredPosition += new Vector2(deltaParent.x, deltaParent.y);
            }

            if (c.target.position != prevPos || c.handleOverlay != null)
            {
                SyncSingleHandle(c);
            }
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

        private static Slider CreateSlider(Transform parent, Sprite pillSprite, Color accent, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject("SizeSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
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

        private static void CreateToolbarButton(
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

            var txt = CreateText("Label", rt, font, 28f, textCol, TextAlignmentOptions.Center, label);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(6f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-6f, -4f);
        }

        private class LayoutDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            private MobileLayoutEditorUI editor;
            private EditableControl control;

            public void Bind(MobileLayoutEditorUI ownerEditor, EditableControl ctrl, RectTransform _)
            {
                editor = ownerEditor;
                control = ctrl;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                editor?.SelectControl(control);
            }

            public void OnDrag(PointerEventData eventData)
            {
                editor?.SelectControl(control);
                editor?.HandleControlDragged(control, eventData.delta);
            }
        }
    }
}
