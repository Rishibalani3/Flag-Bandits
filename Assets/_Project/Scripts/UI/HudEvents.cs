using System;
using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    public struct KillEventInfo
    {
        public int KillerRawId;
        public Team KillerTeam;
        public string KillerName;
        public string WeaponName;
        public int VictimRawId;
        public Team VictimTeam;
        public string VictimName;
    }

    public struct DamagePopupInfo
    {
        public Vector3 WorldPosition;
        public float Amount;
        public bool IsCrit;
    }

    /// <summary>
    /// Lightweight static event bridge connecting gameplay scripts to the active uGUI GameHUD
    /// without coupling Gameplay/Combat classes directly to scene HUD prefabs.
    /// </summary>
    public static class HudEvents
    {
        private struct PromptEntry
        {
            public string Text;
            public string MobileLabel;
            public int Priority;
        }

        private static readonly Dictionary<int, PromptEntry> activePrompts = new Dictionary<int, PromptEntry>();

        public static bool IsGameHudActive { get; private set; }

        public static event Action<string> OnToastRequested;
        public static event Action<KillEventInfo> OnPlayerKilled;
        public static event Action<DamagePopupInfo> OnDamageDealt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            IsGameHudActive = false;
            activePrompts.Clear();
            OnToastRequested = null;
            OnPlayerKilled = null;
            OnDamageDealt = null;
        }

        public static void SetGameHudActive(bool active)
        {
            IsGameHudActive = active;
            if (!active) activePrompts.Clear();
        }

        /// <param name="mobileLabel">Text of the touch action button. Leave null when pressing it would do nothing.</param>
        public static void ReportPrompt(int sourceId, string text, int priority, string mobileLabel = null)
        {
            if (string.IsNullOrEmpty(text))
            {
                activePrompts.Remove(sourceId);
                return;
            }
            activePrompts[sourceId] = new PromptEntry { Text = text, MobileLabel = mobileLabel, Priority = priority };
        }

        public static void ClearPrompt(int sourceId)
        {
            activePrompts.Remove(sourceId);
        }

        public static string GetTopPrompt()
        {
            return GetTopPrompt(out _);
        }

        public static string GetTopPrompt(out string mobileLabel)
        {
            string bestText = null;
            mobileLabel = null;
            int bestPriority = int.MinValue;

            foreach (var kvp in activePrompts)
            {
                if (kvp.Value.Priority > bestPriority)
                {
                    bestPriority = kvp.Value.Priority;
                    bestText = kvp.Value.Text;
                    mobileLabel = kvp.Value.MobileLabel;
                }
            }
            return bestText;
        }

        public static void ShowToast(string message)
        {
            if (!string.IsNullOrEmpty(message)) OnToastRequested?.Invoke(message);
        }

        public static void NotifyKill(KillEventInfo info)
        {
            OnPlayerKilled?.Invoke(info);
        }

        public static void NotifyDamageDealt(Vector3 worldPos, float amount, bool isCrit = false)
        {
            if (amount <= 0.1f) return;
            OnDamageDealt?.Invoke(new DamagePopupInfo
            {
                WorldPosition = worldPos,
                Amount = amount,
                IsCrit = isCrit
            });
        }
    }
}
