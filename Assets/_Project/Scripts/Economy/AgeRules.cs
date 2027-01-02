using System;

namespace FlagBandits.Economy
{
    /// <summary>All that is ever saved about a player's age. The numbers are saved, so never change them.</summary>
    public enum AgeBand
    {
        Unknown = 0,
        Under13 = 1,
        Teen = 2,
        Adult = 3
    }

    /// <summary>Age calculations of the age question (SHOP_ECONOMY.md section 9). Pure rules, nothing is saved here.</summary>
    public static class AgeRules
    {
        /// <summary>
        /// Full years, counting a birthday only once its whole month has passed, because the day is not known.
        /// </summary>
        public static int GetAge(int birthMonth, int birthYear, DateTime today)
        {
            int age = today.Year - birthYear;
            return today.Month > birthMonth ? age : age - 1;
        }

        public static AgeBand GetBand(int age, int minimumAge, int adultAge)
        {
            if (age < minimumAge) return AgeBand.Under13;
            return age < adultAge ? AgeBand.Teen : AgeBand.Adult;
        }

        public static bool IsBlockOver(int blockedDay, int today, int retryDays)
        {
            return today - blockedDay >= retryDays;
        }
    }
}
