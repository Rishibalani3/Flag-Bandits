using System;
using UnityEngine;

namespace FlagBandits.UI
{
    public enum AimAssistLevel
    {
        Off = 0,
        Light = 1,
        Strong = 2
    }

    public enum MoveStickMode
    {
        Floating = 0,
        Fixed = 1
    }

    /// <summary>
    /// Centralized persistent player settings (Controls, Audio, Graphics) backed by PlayerPrefs.
    /// Per docs/design/UI_DESIGN.md sections 5 and 7.12.
    /// </summary>
    public static class SettingsStore
    {
        private const string KeyMouseSens = "FB_MouseSensitivity";
        private const string KeyInvertY = "FB_InvertY";
        private const string KeyMasterVol = "FB_MasterVolume";
        private const string KeyMusicVol = "FB_MusicVolume";
        private const string KeySfxVol = "FB_SfxVolume";
        private const string KeyQuality = "FB_QualityLevel";
        private const string KeyTargetFps = "FB_TargetFps";

        // Touch controls (UI_DESIGN.md 7.12)
        private const string KeyTouchLookSens = "FB_TouchLookSens";
        private const string KeyTouchTurnSpeed = "FB_TouchTurnSpeed";
        private const string KeyAimAssist = "FB_AimAssist";
        private const string KeyMoveStickMode = "FB_MoveStickMode";
        private const string KeyControlsOpacity = "FB_ControlsOpacity";
        private const string KeyTouchHintsShown = "FB_TouchHintsShown";

        public static float MouseSensitivity { get; private set; } = 1.0f;
        public static bool InvertY { get; private set; }
        public static float MasterVolume { get; private set; } = 1.0f;
        public static float MusicVolume { get; private set; } = 0.7f;
        public static float SfxVolume { get; private set; } = 1.0f;
        public static int QualityLevel { get; private set; } = 1; // 0=Low, 1=Med, 2=High
        public static int TargetFps { get; private set; } = 60;

        public static float TouchLookSensitivity { get; private set; } = 1.0f;
        public static float TouchTurnSpeed { get; private set; } = 1.0f;
        public static AimAssistLevel AimAssist { get; private set; } = AimAssistLevel.Light;
        public static MoveStickMode MoveStick { get; private set; } = MoveStickMode.Floating;
        public static float ControlsOpacity { get; private set; } = 0.60f;
        public static int TouchHintsShown { get; private set; }

        public static event Action OnSettingsChanged;

        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Load();
            ApplySystemSettings();
        }

        public static void Load()
        {
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyMouseSens, 1.0f), 0.2f, 3.0f);
            InvertY = PlayerPrefs.GetInt(KeyInvertY, 0) != 0;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, 1.0f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, 0.7f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 1.0f));
            QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, 2);
            TargetFps = PlayerPrefs.GetInt(KeyTargetFps, 60) <= 30 ? 30 : 60;

            TouchLookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyTouchLookSens, 1.0f), 0.3f, 2.0f);
            TouchTurnSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(KeyTouchTurnSpeed, 1.0f), 0.5f, 1.5f);
            AimAssist = (AimAssistLevel)Mathf.Clamp(PlayerPrefs.GetInt(KeyAimAssist, (int)AimAssistLevel.Light), 0, 2);
            MoveStick = (MoveStickMode)Mathf.Clamp(PlayerPrefs.GetInt(KeyMoveStickMode, (int)MoveStickMode.Floating), 0, 1);
            ControlsOpacity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyControlsOpacity, 0.60f), 0.20f, 1.00f);
            TouchHintsShown = Mathf.Max(0, PlayerPrefs.GetInt(KeyTouchHintsShown, 0));
            loaded = true;
        }

        public static void EnsureLoaded()
        {
            if (!loaded) Load();
        }

        public static void SetTouchLookSensitivity(float value)
        {
            TouchLookSensitivity = Mathf.Clamp(value, 0.3f, 2.0f);
            PlayerPrefs.SetFloat(KeyTouchLookSens, TouchLookSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetTouchTurnSpeed(float value)
        {
            TouchTurnSpeed = Mathf.Clamp(value, 0.5f, 1.5f);
            PlayerPrefs.SetFloat(KeyTouchTurnSpeed, TouchTurnSpeed);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetAimAssist(AimAssistLevel level)
        {
            AimAssist = (AimAssistLevel)Mathf.Clamp((int)level, 0, 2);
            PlayerPrefs.SetInt(KeyAimAssist, (int)AimAssist);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMoveStickMode(MoveStickMode mode)
        {
            MoveStick = (MoveStickMode)Mathf.Clamp((int)mode, 0, 1);
            PlayerPrefs.SetInt(KeyMoveStickMode, (int)MoveStick);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetControlsOpacity(float value)
        {
            ControlsOpacity = Mathf.Clamp(value, 0.20f, 1.00f);
            PlayerPrefs.SetFloat(KeyControlsOpacity, ControlsOpacity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetTouchHintsShown(int count)
        {
            TouchHintsShown = Mathf.Max(0, count);
            PlayerPrefs.SetInt(KeyTouchHintsShown, TouchHintsShown);
            PlayerPrefs.Save();
        }

        public static void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.2f, 3.0f);
            PlayerPrefs.SetFloat(KeyMouseSens, MouseSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetInvertY(bool value)
        {
            InvertY = value;
            PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMasterVol, MasterVolume);
            PlayerPrefs.Save();
            ApplySystemSettings();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMusicVol, MusicVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeySfxVol, SfxVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetQualityLevel(int level)
        {
            QualityLevel = Mathf.Clamp(level, 0, 2);
            PlayerPrefs.SetInt(KeyQuality, QualityLevel);
            PlayerPrefs.Save();
            ApplySystemSettings();
            OnSettingsChanged?.Invoke();
        }

        public static void SetTargetFps(int fps)
        {
            TargetFps = fps <= 30 ? 30 : 60;
            PlayerPrefs.SetInt(KeyTargetFps, TargetFps);
            PlayerPrefs.Save();
            ApplySystemSettings();
            OnSettingsChanged?.Invoke();
        }

        private static void ApplySystemSettings()
        {
            AudioListener.volume = MasterVolume;
            Application.targetFrameRate = TargetFps;

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            if (maxQuality >= 0)
            {
                int mapped = QualityLevel == 0 ? 0 : (QualityLevel == 1 ? maxQuality / 2 : maxQuality);
                QualitySettings.SetQualityLevel(Mathf.Clamp(mapped, 0, maxQuality), applyExpensiveChanges: false);
            }
        }
    }
}
