using UnityEngine;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Tracks local player multi-kills and kill streaks, firing punchy callouts
    /// and escalating kill-ding pitch via HudEvents and UISoundEffects.
    /// </summary>
    public class KillStreakTracker : MonoBehaviour
    {
        private const float MultiKillWindowSeconds = 4.5f;

        private int currentStreak;
        private int multiKillCount;
        private float lastKillTime = -999f;

        private void OnEnable()
        {
            HudEvents.OnPlayerKilled += HandleKill;
        }

        private void OnDisable()
        {
            HudEvents.OnPlayerKilled -= HandleKill;
        }

        private void HandleKill(KillEventInfo info)
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.Object == null || !local.Object.IsValid) return;

            int localId = (int)local.Object.Id.Raw;

            // Reset streak when the local player dies
            if (info.VictimRawId == localId)
            {
                currentStreak = 0;
                multiKillCount = 0;
                return;
            }

            if (info.KillerRawId != localId || info.VictimRawId == localId) return;

            currentStreak++;
            float now = Time.unscaledTime;
            if (now - lastKillTime <= MultiKillWindowSeconds)
            {
                multiKillCount++;
            }
            else
            {
                multiKillCount = 1;
            }
            lastKillTime = now;

            float pitch = Mathf.Min(1.55f, 1.0f + (multiKillCount - 1) * 0.14f);
            UISoundEffects.PlayKillDing(pitch);

            string callout = GetMultiKillCallout(multiKillCount);
            if (string.IsNullOrEmpty(callout))
            {
                callout = GetStreakCallout(currentStreak);
            }

            if (!string.IsNullOrEmpty(callout))
            {
                HudEvents.ShowToast(callout);
            }
        }

        private static string GetMultiKillCallout(int count)
        {
            if (count == 2) return "DOUBLE KILL!";
            if (count == 3) return "TRIPLE KILL!";
            if (count >= 4) return "BANDIT RAMPAGE!";
            return null;
        }

        private static string GetStreakCallout(int streak)
        {
            if (streak == 3) return "3 KILL STREAK!";
            if (streak == 5) return "5 KILL STREAK!";
            if (streak == 7) return "UNSTOPPABLE!";
            return null;
        }
    }
}
