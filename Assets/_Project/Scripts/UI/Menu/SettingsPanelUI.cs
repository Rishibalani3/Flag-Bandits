using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Tabbed Settings overlay (Controls, Audio, Graphics, Account) per docs/design/UI_DESIGN.md section 5.
    /// Reusable from both Main Menu and In-Game Pause.
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Shell")]
        [SerializeField] private RectTransform card;
        [SerializeField] private UIButtonWidget closeButton;

        [Header("Tabs")]
        [SerializeField] private UIButtonWidget controlsTabButton;
        [SerializeField] private UIButtonWidget audioTabButton;
        [SerializeField] private UIButtonWidget graphicsTabButton;
        [SerializeField] private UIButtonWidget accountTabButton;
        [SerializeField] private GameObject controlsPage;
        [SerializeField] private GameObject audioPage;
        [SerializeField] private GameObject graphicsPage;
        [SerializeField] private GameObject accountPage;

        [Header("Controls")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private UIToggle invertYToggle;

        [Header("Audio")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxValueText;

        [Header("Graphics")]
        [SerializeField] private UIButtonWidget qualityLowButton;
        [SerializeField] private UIButtonWidget qualityMedButton;
        [SerializeField] private UIButtonWidget qualityHighButton;
        [SerializeField] private UIButtonWidget fps30Button;
        [SerializeField] private UIButtonWidget fps60Button;

        [Header("Account")]
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private UIButtonWidget saveNameButton;
        [SerializeField] private UIToast toast;

        private Coroutine popTween;
        private int activeTab;
        private GameObject touchControlsContainer;
        private Slider touchLookSensSlider;
        private TMP_Text touchLookSensValue;
        private Slider touchTurnSpeedSlider;
        private TMP_Text touchTurnSpeedValue;
        private TMP_Text aimAssistBtnText;
        private TMP_Text moveStickBtnText;
        private Slider opacitySlider;
        private TMP_Text opacityValue;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            SettingsStore.EnsureLoaded();
        }

        private void OnEnable()
        {
            if (closeButton != null) closeButton.BindClick(Close);
            if (controlsTabButton != null) controlsTabButton.BindClick(() => SelectTab(0));
            if (audioTabButton != null) audioTabButton.BindClick(() => SelectTab(1));
            if (graphicsTabButton != null) graphicsTabButton.BindClick(() => SelectTab(2));
            if (accountTabButton != null) accountTabButton.BindClick(() => SelectTab(3));

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.RemoveAllListeners();
                sensitivitySlider.onValueChanged.AddListener(v =>
                {
                    SettingsStore.SetMouseSensitivity(v);
                    if (sensitivityValueText != null) sensitivityValueText.text = $"{v:0.0}x";
                });
            }

            if (invertYToggle != null)
            {
                invertYToggle.OnValueChanged -= HandleInvertYChanged;
                invertYToggle.OnValueChanged += HandleInvertYChanged;
            }

            BindVolumeSlider(masterVolumeSlider, masterValueText, SettingsStore.SetMasterVolume);
            BindVolumeSlider(musicVolumeSlider, musicValueText, SettingsStore.SetMusicVolume);
            BindVolumeSlider(sfxVolumeSlider, sfxValueText, SettingsStore.SetSfxVolume);

            if (qualityLowButton != null) qualityLowButton.BindClick(() => { SettingsStore.SetQualityLevel(0); RefreshGraphicsButtons(); });
            if (qualityMedButton != null) qualityMedButton.BindClick(() => { SettingsStore.SetQualityLevel(1); RefreshGraphicsButtons(); });
            if (qualityHighButton != null) qualityHighButton.BindClick(() => { SettingsStore.SetQualityLevel(2); RefreshGraphicsButtons(); });
            if (fps30Button != null) fps30Button.BindClick(() => { SettingsStore.SetTargetFps(30); RefreshGraphicsButtons(); });
            if (fps60Button != null) fps60Button.BindClick(() => { SettingsStore.SetTargetFps(60); RefreshGraphicsButtons(); });

            if (saveNameButton != null) saveNameButton.BindClick(HandleSaveNameClicked);
        }

        public void Open(int initialTab = 0)
        {
            SettingsStore.EnsureLoaded();
            gameObject.SetActive(true);
            EnsureTouchControlsRows();
            SyncValuesFromStore();
            SelectTab(initialTab);
            if (card != null) UITween.PlayPanelPopIn(this, ref popTween, card, theme);
        }

        private void EnsureTouchControlsRows()
        {
            if (controlsPage == null) return;
            bool isTouch = MobileInputState.ShouldShowTouchControls;

            // Hide desktop mouse sensitivity slider on touch devices (7.12)
            if (sensitivitySlider != null)
            {
                var row = sensitivitySlider.transform.parent;
                if (row != null && row != controlsPage.transform) row.gameObject.SetActive(!isTouch);
                else sensitivitySlider.gameObject.SetActive(!isTouch);
            }

            if (!isTouch)
            {
                if (touchControlsContainer != null) touchControlsContainer.SetActive(false);
                return;
            }

            if (touchControlsContainer != null)
            {
                touchControlsContainer.SetActive(true);
                return;
            }

            TMP_FontAsset font = theme != null && theme.bodyExtraBoldFont != null ? theme.bodyExtraBoldFont : TMP_Settings.defaultFontAsset;
            Sprite pill = theme != null ? theme.pillSprite : null;
            Color panelLight = theme != null ? theme.panelLight : new Color(0.23f, 0.25f, 0.46f, 1f);
            Color accent = theme != null ? theme.accent : new Color(1f, 0.79f, 0.24f, 1f);
            Color textCol = theme != null ? theme.text : Color.white;
            Color darkText = theme != null ? theme.darkTextOnAccent : new Color(0.11f, 0.12f, 0.23f, 1f);

            touchControlsContainer = new GameObject("TouchControlsSettings", typeof(RectTransform));
            touchControlsContainer.transform.SetParent(controlsPage.transform, false);
            var rt = touchControlsContainer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0.78f);
            rt.offsetMin = new Vector2(24f, 16f);
            rt.offsetMax = new Vector2(-24f, -8f);

            float y = -28f;
            float step = -74f;

            (touchLookSensSlider, touchLookSensValue) = BuildTouchSliderRow(rt, font, pill, accent, textCol, "Look sensitivity", y, 0.3f, 2.0f,
                v => { SettingsStore.SetTouchLookSensitivity(v); if (touchLookSensValue != null) touchLookSensValue.text = $"{v:0.0}x"; });
            y += step;

            (touchTurnSpeedSlider, touchTurnSpeedValue) = BuildTouchSliderRow(rt, font, pill, accent, textCol, "Aim-stick turn speed", y, 0.5f, 1.5f,
                v => { SettingsStore.SetTouchTurnSpeed(v); if (touchTurnSpeedValue != null) touchTurnSpeedValue.text = $"{v:0.0}x"; });
            y += step;

            aimAssistBtnText = BuildTouchCycleRow(rt, font, pill, panelLight, textCol, "Aim assist", y, () =>
            {
                AimAssistLevel next = (AimAssistLevel)(((int)SettingsStore.AimAssist + 1) % 3);
                SettingsStore.SetAimAssist(next);
                if (aimAssistBtnText != null) aimAssistBtnText.text = next.ToString().ToUpperInvariant();
            });
            y += step;

            moveStickBtnText = BuildTouchCycleRow(rt, font, pill, panelLight, textCol, "Move stick", y, () =>
            {
                MoveStickMode next = SettingsStore.MoveStick == MoveStickMode.Floating ? MoveStickMode.Fixed : MoveStickMode.Floating;
                SettingsStore.SetMoveStickMode(next);
                if (moveStickBtnText != null) moveStickBtnText.text = next.ToString().ToUpperInvariant();
            });
            y += step;

            (opacitySlider, opacityValue) = BuildTouchSliderRow(rt, font, pill, accent, textCol, "Controls opacity", y, 0.2f, 1.0f,
                v => { MobileControlLayoutStore.SetOpacity(v, notify: true); MobileControlLayoutStore.Save(); if (opacityValue != null) opacityValue.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            y += step - 12f;

            var editBtn = BuildTouchButton(rt, font, pill, accent, darkText, "EDIT LAYOUT", new Vector2(0f, y), new Vector2(360f, 84f), () =>
            {
                if (MobileControlsUI.Instance != null)
                {
                    Close();
                    MobileControlsUI.Instance.OpenLayoutEditor();
                }
                else if (toast != null)
                {
                    toast.Show("Open Pause in a match to edit layout");
                }
            });
            editBtn.name = "EditLayoutButton";
        }

        private static (Slider slider, TMP_Text valText) BuildTouchSliderRow(
            RectTransform parent, TMP_FontAsset font, Sprite pill, Color accent, Color textCol,
            string title, float y, float min, float max, System.Action<float> onChanged)
        {
            var lbl = MakeLabel(parent, font, title, 28f, textCol, TextAlignmentOptions.MidlineLeft, new Vector2(-210f, y), new Vector2(320f, 48f));
            lbl.raycastTarget = false;

            var sGo = new GameObject(title + "_Slider", typeof(RectTransform), typeof(Slider));
            sGo.transform.SetParent(parent, false);
            var sRt = sGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 1f);
            sRt.anchorMax = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(95f, y);
            sRt.sizeDelta = new Vector2(280f, 48f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sRt, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.3f); bgRt.anchorMax = new Vector2(1f, 0.7f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var bgImg = bg.GetComponent<Image>(); bgImg.sprite = pill; bgImg.type = pill != null ? Image.Type.Sliced : Image.Type.Simple;
            bgImg.color = new Color(0.10f, 0.12f, 0.22f, 0.9f);

            var fa = new GameObject("FillArea", typeof(RectTransform)); fa.transform.SetParent(sRt, false);
            var faRt = fa.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.3f); faRt.anchorMax = new Vector2(1f, 0.7f);
            faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image)); f.transform.SetParent(faRt, false);
            var fRt = f.GetComponent<RectTransform>(); fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fImg = f.GetComponent<Image>(); fImg.sprite = pill; fImg.type = pill != null ? Image.Type.Sliced : Image.Type.Simple;
            fImg.color = accent;

            var ha = new GameObject("HandleArea", typeof(RectTransform)); ha.transform.SetParent(sRt, false);
            var haRt = ha.GetComponent<RectTransform>(); haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f); haRt.offsetMax = new Vector2(-14f, 0f);

            var h = new GameObject("Handle", typeof(RectTransform), typeof(Image)); h.transform.SetParent(haRt, false);
            var hRt = h.GetComponent<RectTransform>(); hRt.sizeDelta = new Vector2(40f, 40f);
            var hImg = h.GetComponent<Image>(); hImg.color = Color.white;

            var slider = sGo.GetComponent<Slider>();
            slider.fillRect = fRt; slider.handleRect = hRt; slider.targetGraphic = hImg;
            slider.minValue = min; slider.maxValue = max;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            var val = MakeLabel(parent, font, "", 28f, accent, TextAlignmentOptions.MidlineRight, new Vector2(310f, y), new Vector2(110f, 48f));
            return (slider, val);
        }

        private static TMP_Text BuildTouchCycleRow(
            RectTransform parent, TMP_FontAsset font, Sprite pill, Color bgCol, Color textCol,
            string title, float y, System.Action onClick)
        {
            MakeLabel(parent, font, title, 28f, textCol, TextAlignmentOptions.MidlineLeft, new Vector2(-210f, y), new Vector2(320f, 48f)).raycastTarget = false;
            var btn = BuildTouchButton(parent, font, pill, bgCol, textCol, "-", new Vector2(140f, y), new Vector2(260f, 56f), onClick);
            return btn.GetComponentInChildren<TMP_Text>();
        }

        private static GameObject BuildTouchButton(
            RectTransform parent, TMP_FontAsset font, Sprite pill, Color bgCol, Color textCol,
            string label, Vector2 pos, Vector2 size, System.Action onClick)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = pill; img.type = pill != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgCol;
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
            var txt = MakeLabel(rt, font, label, 26f, textCol, TextAlignmentOptions.Center, Vector2.zero, size);
            txt.rectTransform.anchorMin = Vector2.zero; txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero; txt.rectTransform.offsetMax = Vector2.zero;
            return go;
        }

        private static TMP_Text MakeLabel(RectTransform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 dims)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font; tmp.fontSize = size; tmp.color = color; tmp.alignment = align; tmp.text = text;
            return tmp;
        }

        public void Close()
        {
            if (popTween != null)
            {
                StopCoroutine(popTween);
                popTween = null;
            }
            gameObject.SetActive(false);
        }

        private void SelectTab(int index)
        {
            activeTab = index;
            if (controlsPage != null) controlsPage.SetActive(index == 0);
            if (audioPage != null) audioPage.SetActive(index == 1);
            if (graphicsPage != null) graphicsPage.SetActive(index == 2);
            if (accountPage != null) accountPage.SetActive(index == 3);

            StyleTabButton(controlsTabButton, index == 0);
            StyleTabButton(audioTabButton, index == 1);
            StyleTabButton(graphicsTabButton, index == 2);
            StyleTabButton(accountTabButton, index == 3);
        }

        private void StyleTabButton(UIButtonWidget btn, bool active)
        {
            if (btn == null || theme == null) return;
            btn.SetColors(active ? theme.accent : theme.panelLight, active ? theme.darkTextOnAccent : theme.text);
        }

        private void SyncValuesFromStore()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.SetValueWithoutNotify(SettingsStore.MouseSensitivity);
                if (sensitivityValueText != null) sensitivityValueText.text = $"{SettingsStore.MouseSensitivity:0.0}x";
            }
            if (invertYToggle != null)
            {
                invertYToggle.Configure("Invert Y", SettingsStore.InvertY);
            }

            if (touchLookSensSlider != null)
            {
                touchLookSensSlider.SetValueWithoutNotify(SettingsStore.TouchLookSensitivity);
                if (touchLookSensValue != null) touchLookSensValue.text = $"{SettingsStore.TouchLookSensitivity:0.0}x";
            }
            if (touchTurnSpeedSlider != null)
            {
                touchTurnSpeedSlider.SetValueWithoutNotify(SettingsStore.TouchTurnSpeed);
                if (touchTurnSpeedValue != null) touchTurnSpeedValue.text = $"{SettingsStore.TouchTurnSpeed:0.0}x";
            }
            if (aimAssistBtnText != null) aimAssistBtnText.text = SettingsStore.AimAssist.ToString().ToUpperInvariant();
            if (moveStickBtnText != null) moveStickBtnText.text = SettingsStore.MoveStick.ToString().ToUpperInvariant();
            if (opacitySlider != null)
            {
                float op = MobileControlLayoutStore.ActiveOpacity;
                opacitySlider.SetValueWithoutNotify(op);
                if (opacityValue != null) opacityValue.text = $"{Mathf.RoundToInt(op * 100f)}%";
            }

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(SettingsStore.MasterVolume);
                if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(SettingsStore.MasterVolume * 100f)}%";
            }
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(SettingsStore.MusicVolume);
                if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(SettingsStore.MusicVolume * 100f)}%";
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(SettingsStore.SfxVolume);
                if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(SettingsStore.SfxVolume * 100f)}%";
            }

            RefreshGraphicsButtons();

            if (nameInput != null && RoomManager.Instance != null)
            {
                nameInput.text = RoomManager.Instance.PlayerName;
            }
        }

        private void RefreshGraphicsButtons()
        {
            if (theme == null) return;
            StyleOptionButton(qualityLowButton, SettingsStore.QualityLevel == 0);
            StyleOptionButton(qualityMedButton, SettingsStore.QualityLevel == 1);
            StyleOptionButton(qualityHighButton, SettingsStore.QualityLevel == 2);
            StyleOptionButton(fps30Button, SettingsStore.TargetFps == 30);
            StyleOptionButton(fps60Button, SettingsStore.TargetFps == 60);
        }

        private void StyleOptionButton(UIButtonWidget btn, bool selected)
        {
            if (btn == null || theme == null) return;
            btn.SetColors(selected ? theme.success : theme.panelLight, selected ? theme.darkTextOnAccent : theme.text);
        }

        private static void BindVolumeSlider(Slider slider, TMP_Text label, System.Action<float> setter)
        {
            if (slider == null) return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(v =>
            {
                setter?.Invoke(v);
                if (label != null) label.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });
        }

        private static void HandleInvertYChanged(bool value)
        {
            SettingsStore.SetInvertY(value);
        }

        private void HandleSaveNameClicked()
        {
            if (nameInput == null || RoomManager.Instance == null) return;
            RoomManager.Instance.SetPlayerName(nameInput.text);
            if (toast != null) toast.Show("Name saved");
        }
    }
}
