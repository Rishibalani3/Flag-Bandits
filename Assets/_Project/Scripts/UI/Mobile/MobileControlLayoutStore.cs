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

        [Serializable]
        private class LayoutData
        {
            public List<MobileControlPlacement> entries = new List<MobileControlPlacement>();
        }

        private static readonly Dictionary<string, MobileControlPlacement> Entries = new Dictionary<string, MobileControlPlacement>();
        private static bool loaded;

        /// <summary>Raised after a layout is saved.</summary>
        public static event Action OnLayoutChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Entries.Clear();
            loaded = false;
            OnLayoutChanged = null;
        }

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            Entries.Clear();

            // v1 stored raw anchored positions, which drift between aspect ratios.
            if (PlayerPrefs.HasKey(LegacyPrefsKey)) PlayerPrefs.DeleteKey(LegacyPrefsKey);

            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                LayoutData data = JsonUtility.FromJson<LayoutData>(json);
                if (data == null || data.entries == null) return;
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

        public static void Save()
        {
            EnsureLoaded();
            var data = new LayoutData();
            data.entries.AddRange(Entries.Values);
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            OnLayoutChanged?.Invoke();
        }

        private static bool IsFinite(MobileControlPlacement p)
        {
            return float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.scale);
        }
    }
}
