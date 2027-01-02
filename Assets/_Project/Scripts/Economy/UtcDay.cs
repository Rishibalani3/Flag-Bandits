using System;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Days since 1 January 1970 in UTC. A day starts at 00:00 UTC (05:30 in India), so changing the time
    /// zone changes nothing.
    /// </summary>
    public static class UtcDay
    {
        public static int Today => From(DateTime.UtcNow);

        public static int From(DateTime utc)
        {
            return (int)(utc - new DateTime(1970, 1, 1)).TotalDays;
        }
    }
}
