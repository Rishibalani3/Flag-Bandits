using System;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>How touch players sprint: push the stick to its edge, or drag up to a button above it.</summary>
    public enum TouchSprintMode
    {
        StickEdge = 0,
        SprintButton = 1
    }

    /// <summary>
    /// Centralized persistent player settings (Controls, Audio, Graphics) backed by PlayerPrefs.
    /// Per docs/design/UI_DESIGN.md section 5.
    /// </summary>
    public static class SettingsStore
    {
        private const string KeyMouseSens = "FB_MouseSensitivity";
        private const string KeyFireDrag = "FB_FireDragSpeed";
        private const string KeySprintMode = "FB_SprintMode";
        private const string KeyInvertY = "FB_InvertY";
        private const string KeyMasterVol = "FB_MasterVolume";
        private const string KeyMusicVol = "FB_MusicVolume";
        private const string KeySfxVol = "FB_SfxVolume";
        private const string KeyQuality = "FB_QualityLevel";
        private const string KeyTargetFps = "FB_TargetFps";

        public static float MouseSensitivity { get; private set; } = 1.0f;
        /// <summary>Fire button drag speed compared to a normal look swipe (1 = same).</summary>
        public static float FireDragSpeed { get; private set; } = 1.0f;
        public const float MinFireDragSpeed = 0.3f;
        public const float MaxFireDragSpeed = 2.0f;

        public static TouchSprintMode SprintMode { get; private set; } = TouchSprintMode.StickEdge;
        public static bool InvertY { get; private set; }
        public static float MasterVolume { get; private set; } = 1.0f;
        public static float MusicVolume { get; private set; } = 0.7f;
        public static float SfxVolume { get; private set; } = 1.0f;
        public static int QualityLevel { get; private set; } = 1; // 0=Low, 1=Med, 2=High
        public static int TargetFps { get; private set; } = 60;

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
            FireDragSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(KeyFireDrag, 1.0f), MinFireDragSpeed, MaxFireDragSpeed);
            SprintMode = PlayerPrefs.GetInt(KeySprintMode, 0) == (int)TouchSprintMode.SprintButton
                ? TouchSprintMode.SprintButton
                : TouchSprintMode.StickEdge;
            InvertY = PlayerPrefs.GetInt(KeyInvertY, 0) != 0;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, 1.0f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, 0.7f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 1.0f));
            QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, 2);
            TargetFps = PlayerPrefs.GetInt(KeyTargetFps, 60) <= 30 ? 30 : 60;
            loaded = true;
        }

        public static void EnsureLoaded()
        {
            if (!loaded) Load();
        }

        public static void SetMouseSensitivity(float value)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.2f, 3.0f);
            PlayerPrefs.SetFloat(KeyMouseSens, MouseSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetFireDragSpeed(float value)
        {
            FireDragSpeed = Mathf.Clamp(value, MinFireDragSpeed, MaxFireDragSpeed);
            PlayerPrefs.SetFloat(KeyFireDrag, FireDragSpeed);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSprintMode(TouchSprintMode mode)
        {
            SprintMode = mode;
            PlayerPrefs.SetInt(KeySprintMode, (int)mode);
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
            // In a browser -1 means "at the browser's own pace", which is smoother than a timer set to 60.
            Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer && TargetFps >= 60 ? -1 : TargetFps;

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            if (maxQuality >= 0)
            {
                int mapped = QualityLevel == 0 ? 0 : (QualityLevel == 1 ? maxQuality / 2 : maxQuality);
                QualitySettings.SetQualityLevel(Mathf.Clamp(mapped, 0, maxQuality), applyExpensiveChanges: false);
            }
        }
    }
}
