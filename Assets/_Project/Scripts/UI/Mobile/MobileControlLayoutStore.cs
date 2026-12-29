using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Persistent per-control position & scale overrides for mobile touch controls.
    /// Saved as a single JSON entry in PlayerPrefs so players can customize their HUD layout.
    /// </summary>
    public static class MobileControlLayoutStore
    {
        private const string PrefsKey = "FB_MobileControlLayout_v1";
        public const float MinScale = 0.65f;
        public const float MaxScale = 1.60f;

        [Serializable]
        public struct ControlEntry
        {
            public string id;
            public float x;
            public float y;
            public float scale;
        }

        [Serializable]
        private class LayoutData
        {
            public List<ControlEntry> entries = new List<ControlEntry>();
        }

        private static readonly Dictionary<string, ControlEntry> Entries = new Dictionary<string, ControlEntry>();
        private static bool loaded;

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

            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                LayoutData data = JsonUtility.FromJson<LayoutData>(json);
                if (data != null && data.entries != null)
                {
                    for (int i = 0; i < data.entries.Count; i++)
                    {
                        ControlEntry e = data.entries[i];
                        if (!string.IsNullOrEmpty(e.id))
                        {
                            e.scale = Mathf.Clamp(e.scale <= 0f ? 1f : e.scale, MinScale, MaxScale);
                            Entries[e.id] = e;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MobileControlLayoutStore] Failed to parse saved layout: {ex.Message}");
            }
        }

        public static bool TryGet(string id, out Vector2 anchoredPos, out float scale)
        {
            EnsureLoaded();
            if (Entries.TryGetValue(id, out ControlEntry e))
            {
                anchoredPos = new Vector2(e.x, e.y);
                scale = Mathf.Clamp(e.scale, MinScale, MaxScale);
                return true;
            }
            anchoredPos = Vector2.zero;
            scale = 1f;
            return false;
        }

        public static void Set(string id, Vector2 anchoredPos, float scale, bool notify = false)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return;
            Entries[id] = new ControlEntry
            {
                id = id,
                x = anchoredPos.x,
                y = anchoredPos.y,
                scale = Mathf.Clamp(scale, MinScale, MaxScale)
            };
            if (notify) OnLayoutChanged?.Invoke();
        }

        public static void Save()
        {
            EnsureLoaded();
            var data = new LayoutData();
            foreach (var kv in Entries)
            {
                data.entries.Add(kv.Value);
            }
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            OnLayoutChanged?.Invoke();
        }

        public static void ResetAll()
        {
            EnsureLoaded();
            Entries.Clear();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            OnLayoutChanged?.Invoke();
        }

        public static Dictionary<string, ControlEntry> Snapshot()
        {
            EnsureLoaded();
            return new Dictionary<string, ControlEntry>(Entries);
        }

        public static void RestoreSnapshot(Dictionary<string, ControlEntry> snapshot)
        {
            EnsureLoaded();
            Entries.Clear();
            if (snapshot != null)
            {
                foreach (var kv in snapshot)
                {
                    Entries[kv.Key] = kv.Value;
                }
            }
            OnLayoutChanged?.Invoke();
        }
    }
}
