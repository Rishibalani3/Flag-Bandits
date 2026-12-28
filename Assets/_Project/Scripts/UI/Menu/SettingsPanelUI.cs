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
            SyncValuesFromStore();
            SelectTab(initialTab);
            if (card != null) UITween.PlayPanelPopIn(this, ref popTween, card, theme);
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
