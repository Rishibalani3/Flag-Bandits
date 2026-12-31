using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Persistent per-control placement overrides for the mobile touch controls, saved as one JSON
    /// entry in PlayerPrefs. Controls without an entry use MobileControlCatalog defaults.
    /// </summary>
    public static class MobileControlLayoutStore
    {
        private const string PrefsKey = "FB_MobileLayout_v2";
        private const string LegacyPrefsKey = "FB_MobileControlLayout_v1";
        public const float MinScale = 0.65f;
        public const float MaxScale = 1.60f;
        public const float MinOpacity = 0.2f;
        public const float MaxOpacity = 1f;
        public const float DefaultOpacity = 0.6f;

        [Serializable]
        private class LayoutData
        {
            public float opacity; // 0 in saves made before the setting existed
            public List<MobileControlPlacement> entries = new List<MobileControlPlacement>();
        }

        private static readonly Dictionary<string, MobileControlPlacement> Entries = new Dictionary<string, MobileControlPlacement>();
        private static bool loaded;
        private static float opacity = DefaultOpacity;

        /// <summary>How visible every control is while it is not touched.</summary>
        public static float Opacity
        {
            get
            {
                EnsureLoaded();
                return opacity;
            }
        }

        /// <summary>Raised after a layout is saved.</summary>
        public static event Action OnLayoutChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Entries.Clear();
            opacity = DefaultOpacity;
            loaded = false;
            OnLayoutChanged = null;
        }

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            Entries.Clear();
            opacity = DefaultOpacity;

            // v1 stored raw anchored positions, which drift between aspect ratios.
            if (PlayerPrefs.HasKey(LegacyPrefsKey)) PlayerPrefs.DeleteKey(LegacyPrefsKey);

            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                LayoutData data = JsonUtility.FromJson<LayoutData>(json);
                if (data == null) return;
                opacity = CleanOpacity(data.opacity);
                if (data.entries == null) return;
                for (int i = 0; i < data.entries.Count; i++)
                {
                    MobileControlPlacement entry = data.entries[i];
                    if (MobileControlCatalog.Find(entry.id) == null || !IsFinite(entry)) continue;
                    entry.side = entry.side == MobileControlPlacement.Left ? MobileControlPlacement.Left : MobileControlPlacement.Right;
                    entry.scale = Mathf.Clamp(entry.scale <= 0f ? 1f : entry.scale, MinScale, MaxScale);
                    Entries[entry.id] = entry;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MobileControlLayoutStore] Failed to parse saved layout: {ex.Message}");
            }
        }

        public static MobileControlPlacement GetOrDefault(MobileControlSpec spec)
        {
            EnsureLoaded();
            return Entries.TryGetValue(spec.Id, out MobileControlPlacement entry) ? entry : spec.Default;
        }

        /// <summary>Sets one control in memory. Call Save() to persist. Default placements are not stored.</summary>
        public static void Set(MobileControlSpec spec, MobileControlPlacement placement)
        {
            EnsureLoaded();
            placement.id = spec.Id;
            placement.scale = Mathf.Clamp(placement.scale, MinScale, MaxScale);
            if (placement.Approximately(spec.Default)) Entries.Remove(spec.Id);
            else Entries[spec.Id] = placement;
        }

        /// <summary>Sets the opacity of all controls in memory. Call Save() to persist.</summary>
        public static void SetOpacity(float value)
        {
            EnsureLoaded();
            opacity = CleanOpacity(value);
        }

        public static void Save()
        {
            EnsureLoaded();
            var data = new LayoutData { opacity = opacity };
            data.entries.AddRange(Entries.Values);
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            OnLayoutChanged?.Invoke();
        }

        private static float CleanOpacity(float value)
        {
            if (!float.IsFinite(value) || value <= 0f) return DefaultOpacity;
            return Mathf.Clamp(value, MinOpacity, MaxOpacity);
        }

        private static bool IsFinite(MobileControlPlacement p)
        {
            return float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.scale);
        }
    }
}
