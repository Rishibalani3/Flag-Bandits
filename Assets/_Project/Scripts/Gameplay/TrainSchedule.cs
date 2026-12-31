using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Pure timetable math: where the train is at a given map time. Even passes run north (+Z), odd ones south.
    /// halfTrack is the distance from the map center to each portal.
    /// </summary>
    public static class TrainSchedule
    {
        /// <summary>The train that entered most recently. Returns false when no train is on the map.</summary>
        public static bool TryGetTrain(TrainSettings s, float halfTrack, float time, out float noseZ, out int direction)
        {
            int pass = GetLatestPass(s, time);
            direction = GetDirection(pass);
            noseZ = 0f;
            if (pass < 0) return false;

            float travelled = (time - GetEntryTime(s, pass)) * s.speed;
            noseZ = direction * (travelled - halfTrack);
            return travelled <= halfTrack * 2f + s.length;
        }

        /// <summary>
        /// True from "lead" seconds before the train reaches z until "delay" seconds after its tail has left.
        /// </summary>
        public static bool IsBlocked(TrainSettings s, float halfTrack, float z, float time, float lead, float delay)
        {
            int latest = GetLatestPass(s, time);
            return IsBlockedByPass(s, halfTrack, z, time, lead, delay, latest)
                || IsBlockedByPass(s, halfTrack, z, time, lead, delay, latest + 1);
        }

        /// <summary>True from the first bell until the train has left the map.</summary>
        public static bool IsWarning(TrainSettings s, float halfTrack, float time)
        {
            if (TryGetTrain(s, halfTrack, time, out _, out _)) return true;
            int next = Mathf.Max(0, GetLatestPass(s, time) + 1);
            return time >= GetEntryTime(s, next) - s.warningSeconds;
        }

        private static bool IsBlockedByPass(TrainSettings s, float halfTrack, float z, float time, float lead, float delay, int pass)
        {
            if (pass < 0) return false;
            float noseArrives = GetEntryTime(s, pass) + (halfTrack + GetDirection(pass) * z) / s.speed;
            float tailLeaves = noseArrives + s.length / s.speed;
            return time >= noseArrives - lead && time <= tailLeaves + delay;
        }

        // -1 before the first train.
        private static int GetLatestPass(TrainSettings s, float time)
        {
            return time < s.firstPass ? -1 : Mathf.FloorToInt((time - s.firstPass) / s.period);
        }

        private static float GetEntryTime(TrainSettings s, int pass) => s.firstPass + pass * s.period;

        private static int GetDirection(int pass) => pass % 2 == 0 ? 1 : -1;
    }
}
