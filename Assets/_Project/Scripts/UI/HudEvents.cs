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

    /// <summary>
    /// Lightweight static event bridge connecting gameplay scripts to the active uGUI GameHUD
    /// without coupling Gameplay/Combat classes directly to scene HUD prefabs.
    /// </summary>
    public static class HudEvents
    {
        private struct PromptEntry
        {
            public string Text;
            public int Priority;
        }

        private static readonly Dictionary<int, PromptEntry> activePrompts = new Dictionary<int, PromptEntry>();

        public static bool IsGameHudActive { get; private set; }

        public static event Action<string> OnToastRequested;
        public static event Action<KillEventInfo> OnPlayerKilled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            IsGameHudActive = false;
            activePrompts.Clear();
            OnToastRequested = null;
            OnPlayerKilled = null;
        }

        public static void SetGameHudActive(bool active)
        {
            IsGameHudActive = active;
            if (!active) activePrompts.Clear();
        }

        public static void ReportPrompt(int sourceId, string text, int priority)
        {
            if (string.IsNullOrEmpty(text))
            {
                activePrompts.Remove(sourceId);
                return;
            }
            activePrompts[sourceId] = new PromptEntry { Text = text, Priority = priority };
        }

        public static void ClearPrompt(int sourceId)
        {
            activePrompts.Remove(sourceId);
        }

        public static string GetTopPrompt()
        {
            string bestText = null;
            int bestPriority = int.MinValue;

            foreach (var kvp in activePrompts)
            {
                if (kvp.Value.Priority > bestPriority)
                {
                    bestPriority = kvp.Value.Priority;
                    bestText = kvp.Value.Text;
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
    }
}
