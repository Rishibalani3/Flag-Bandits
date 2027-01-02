using System;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Knows whether this player may play. Saves only the age band and, for a blocked player, the day of the
    /// answer. The birth month and year are never saved, logged or sent. Server sign-in and ads must check
    /// IsAllowed before they start.
    /// </summary>
    public static class AgeGate
    {
        private const string BandKey = "FB_AgeBand";
        private const string BlockedDayKey = "FB_AgeBlockedDay";

        public static AgeBand Band
        {
            get
            {
                int saved = PlayerPrefs.GetInt(BandKey, (int)AgeBand.Unknown);
                return Enum.IsDefined(typeof(AgeBand), saved) ? (AgeBand)saved : AgeBand.Unknown;
            }
        }

        public static bool IsAllowed => Band == AgeBand.Teen || Band == AgeBand.Adult;

        /// <summary>True until the retry days have passed. After that the question is asked again.</summary>
        public static bool IsBlocked
        {
            get
            {
                if (Band != AgeBand.Under13) return false;

                int today = UtcDay.Today;
                int blockedDay = PlayerPrefs.GetInt(BlockedDayKey, int.MaxValue);
                if (blockedDay > today)
                {
                    // No day saved, or the clock was ahead back then. Count from today, so the block still ends.
                    SaveBlockedDay(today);
                    blockedDay = today;
                }
                return !AgeRules.IsBlockOver(blockedDay, today, AgeGateSettings.Current.retryDays);
            }
        }

        /// <summary>Saves the band for this answer. Returns true when the player may play.</summary>
        public static bool Submit(int birthMonth, int birthYear)
        {
            AgeGateSettings settings = AgeGateSettings.Current;
            int age = AgeRules.GetAge(birthMonth, birthYear, DateTime.Now);
            AgeBand band = AgeRules.GetBand(age, settings.minimumAge, settings.adultAge);

            PlayerPrefs.SetInt(BandKey, (int)band);
            if (band == AgeBand.Under13) SaveBlockedDay(UtcDay.Today);
            else PlayerPrefs.DeleteKey(BlockedDayKey);
            PlayerPrefs.Save();
            return IsAllowed;
        }

        private static void SaveBlockedDay(int day)
        {
            PlayerPrefs.SetInt(BlockedDayKey, day);
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        /// <summary>Testing only: forgets the answer, as on a new phone.</summary>
        public static void ResetForTesting()
        {
            PlayerPrefs.DeleteKey(BandKey);
            PlayerPrefs.DeleteKey(BlockedDayKey);
            PlayerPrefs.Save();
        }

        /// <summary>Testing only: makes a block look this many days older.</summary>
        public static void AgeBlockForTesting(int days)
        {
            if (Band != AgeBand.Under13) return;
            SaveBlockedDay(PlayerPrefs.GetInt(BlockedDayKey, UtcDay.Today) - days);
        }
#endif
    }
}
