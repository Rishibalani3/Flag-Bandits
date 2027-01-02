using System;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Days since 1 January 1970 in UTC. A day starts at 00:00 UTC (05:30 in India), so changing the time
    /// zone changes nothing. In the editor a test clock can move the day on.
    /// </summary>
    public static class UtcDay
    {
        /// <summary>Editor only: days added to today, until the editor closes.</summary>
        public const string TestClockKey = "FB_TestClockDays";

        public static int Today
        {
            get
            {
                int day = From(DateTime.UtcNow);
#if UNITY_EDITOR
                day += UnityEditor.SessionState.GetInt(TestClockKey, 0);
#endif
                return day;
            }
        }

        public static int From(DateTime utc)
        {
            return (int)(utc - new DateTime(1970, 1, 1)).TotalDays;
        }

        /// <summary>Weeks start on Monday. Day 0 was a Thursday.</summary>
        public static int WeekOf(int day)
        {
            return (day + 3) / 7;
        }
    }
}
