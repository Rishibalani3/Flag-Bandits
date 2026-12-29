using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Persistent side-relative mobile layout store v2 (UI_DESIGN.md 7.10 / 7.11).
    /// Key: FB_MobileLayout_v2 (legacy FB_MobileControlLayout_v1 is deleted on load).
    /// x = distance from side edge (L=0 / R=1), y = distance from bottom edge, in ref px inside SafeArea.
    /// </summary>
    public static class MobileControlLayoutStore
    {
        private const string PrefsKey = "FB_MobileLayout_v2";
        private const string LegacyPrefsKey = "FB_MobileControlLayout_v1";

        public const float MinScale = 0.65f;
        public const float MaxScale = 1.60f;
        public const string CustomPresetId = "custom";
        public const string DefaultPresetId = "thumbs";

        [Serializable]
        public struct ControlEntry
        {
            public string id;
            public int side; // 0 = Left, 1 = Right
            public float x;
            public float y;
            public float scale;

            public ControlSide SideEnum => side == 0 ? ControlSide.Left : ControlSide.Right;
        }

        [Serializable]
        private class LayoutData
        {
            public string presetId = DefaultPresetId;
            public float opacity = 0.60f;
            public List<ControlEntry> entries = new List<ControlEntry>();
        }

        [Serializable]
        public class LayoutSnapshot
        {
            public string presetId;
            public float opacity;
            public Dictionary<string, ControlEntry> entries = new Dictionary<string, ControlEntry>();
        }

        private static readonly Dictionary<string, ControlEntry> Entries = new Dictionary<string, ControlEntry>();
        private static string activePresetId = DefaultPresetId;
        private static float activeOpacity = 0.60f;
        private static bool loaded;

        public static event Action OnLayoutChanged;

        public static string ActivePresetId
        {
            get { EnsureLoaded(); return activePresetId; }
        }

        public static float ActiveOpacity
        {
            get { EnsureLoaded(); return activeOpacity; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Entries.Clear();
            activePresetId = DefaultPresetId;
            activeOpacity = 0.60f;
            loaded = false;
            OnLayoutChanged = null;
        }

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            Entries.Clear();

            // Ignore and delete legacy v1 layout (UI_DESIGN.md 7.10)
            if (PlayerPrefs.HasKey(LegacyPrefsKey))
            {
                PlayerPrefs.DeleteKey(LegacyPrefsKey);
                PlayerPrefs.Save();
            }

            MobileControlsSettings settings = MobileControlsSettings.LoadFallback();
            activeOpacity = settings != null ? settings.defaultOpacity : 0.60f;
            activePresetId = DefaultPresetId;

            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    LayoutData data = JsonUtility.FromJson<LayoutData>(json);
                    if (data != null)
                    {
                        activePresetId = string.IsNullOrEmpty(data.presetId) ? DefaultPresetId : data.presetId;
                        float minOp = settings != null ? settings.minOpacity : 0.20f;
                        float maxOp = settings != null ? settings.maxOpacity : 1.00f;
                        activeOpacity = Mathf.Clamp(data.opacity <= 0f ? activeOpacity : data.opacity, minOp, maxOp);
                        if (data.entries != null)
                        {
                            for (int i = 0; i < data.entries.Count; i++)
                            {
                                ControlEntry e = data.entries[i];
                                if (string.IsNullOrEmpty(e.id)) continue;
                                if (e.id == "joystick") e.id = "move";
                                if (e.id == "reload") e.id = "swap";
                                e.side = e.side == 0 ? 0 : 1;
                                e.scale = Mathf.Clamp(e.scale <= 0f ? 1f : e.scale, MinScale, MaxScale);
                                e.x = Mathf.Max(0f, e.x);
                                e.y = Mathf.Max(0f, e.y);
                                Entries[e.id] = e;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[MobileControlLayoutStore] Failed to parse v2 layout: {ex.Message}");
                    Entries.Clear();
                }
            }

            // Fill any missing entries with active preset (or Thumbs) defaults
            FillMissingFromPreset(activePresetId == CustomPresetId ? DefaultPresetId : activePresetId, settings);
            SettingsStore.SetControlsOpacity(activeOpacity);
        }

        private static void FillMissingFromPreset(string presetId, MobileControlsSettings settings)
        {
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            MobileControlPreset preset = settings.GetPreset(presetId);
            if (preset.entries == null) return;

            for (int i = 0; i < preset.entries.Length; i++)
            {
                var pe = preset.entries[i];
                if (!Entries.ContainsKey(pe.id))
                {
                    Entries[pe.id] = new ControlEntry
                    {
                        id = pe.id,
                        side = (int)pe.side,
                        x = pe.x,
                        y = pe.y,
                        scale = Mathf.Clamp(pe.scale <= 0f ? 1f : pe.scale, MinScale, MaxScale)
                    };
                }
            }
        }

        public static bool TryGet(string id, out ControlEntry entry)
        {
            EnsureLoaded();
            if (Entries.TryGetValue(id, out entry))
            {
                return true;
            }
            entry = default;
            return false;
        }

        public static ControlSide GetMoveSide()
        {
            if (TryGet("move", out ControlEntry e)) return e.SideEnum;
            return ControlSide.Left;
        }

        public static void Set(string id, ControlSide side, float distFromSide, float distFromBottom, float scale, bool markCustom = true, bool notify = false)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return;
            Entries[id] = new ControlEntry
            {
                id = id,
                side = (int)side,
                x = Mathf.Max(0f, distFromSide),
                y = Mathf.Max(0f, distFromBottom),
                scale = Mathf.Clamp(scale, MinScale, MaxScale)
            };
            if (markCustom) activePresetId = CustomPresetId;
            if (notify) OnLayoutChanged?.Invoke();
        }

        public static void SetOpacity(float opacity, bool notify = false)
        {
            EnsureLoaded();
            activeOpacity = Mathf.Clamp(opacity, 0.20f, 1.00f);
            SettingsStore.SetControlsOpacity(activeOpacity);
            if (notify) OnLayoutChanged?.Invoke();
        }

        public static void ApplyPreset(string presetId, MobileControlsSettings settings = null, bool saveImmediately = false)
        {
            EnsureLoaded();
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            MobileControlPreset preset = settings.GetPreset(presetId);
            activePresetId = string.IsNullOrEmpty(preset.presetId) ? DefaultPresetId : preset.presetId;

            Entries.Clear();
            if (preset.entries != null)
            {
                for (int i = 0; i < preset.entries.Length; i++)
                {
                    var pe = preset.entries[i];
                    Entries[pe.id] = new ControlEntry
                    {
                        id = pe.id,
                        side = (int)pe.side,
                        x = pe.x,
                        y = pe.y,
                        scale = Mathf.Clamp(pe.scale <= 0f ? 1f : pe.scale, MinScale, MaxScale)
                    };
                }
            }

            if (saveImmediately) Save();
            else OnLayoutChanged?.Invoke();
        }

        public static void Save()
        {
            EnsureLoaded();
            var data = new LayoutData
            {
                presetId = activePresetId,
                opacity = activeOpacity,
                entries = new List<ControlEntry>(Entries.Values)
            };
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            SettingsStore.SetControlsOpacity(activeOpacity);
            OnLayoutChanged?.Invoke();
        }

        public static LayoutSnapshot Snapshot()
        {
            EnsureLoaded();
            var snap = new LayoutSnapshot
            {
                presetId = activePresetId,
                opacity = activeOpacity,
                entries = new Dictionary<string, ControlEntry>(Entries)
            };
            return snap;
        }

        public static void RestoreSnapshot(LayoutSnapshot snapshot, bool notify = true)
        {
            EnsureLoaded();
            if (snapshot == null) return;
            activePresetId = string.IsNullOrEmpty(snapshot.presetId) ? DefaultPresetId : snapshot.presetId;
            activeOpacity = Mathf.Clamp(snapshot.opacity, 0.20f, 1.00f);
            Entries.Clear();
            if (snapshot.entries != null)
            {
                foreach (var kv in snapshot.entries)
                {
                    Entries[kv.Key] = kv.Value;
                }
            }
            SettingsStore.SetControlsOpacity(activeOpacity);
            if (notify) OnLayoutChanged?.Invoke();
        }
    }
}
