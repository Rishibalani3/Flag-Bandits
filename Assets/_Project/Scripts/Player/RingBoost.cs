using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Gameplay;

namespace FlagBandits.Player
{
    /// <summary>The push this player gets from boost rings. Only the player's owner runs it.</summary>
    public class RingBoost
    {
        private readonly Dictionary<BoostRing, float> readyTimes = new Dictionary<BoostRing, float>();
        private float clock; // counts movement steps, so it is the same at every frame rate
        private Vector3 velocity;
        private float secondsLeft;

        public bool IsActive => secondsLeft > 0f;

        public void Stop()
        {
            secondsLeft = 0f;
        }

        /// <summary>Counts one step and returns the push to add to it.</summary>
        public Vector3 Tick(float deltaTime)
        {
            clock += deltaTime;
            if (!IsActive) return Vector3.zero;

            float share = Mathf.Min(1f, secondsLeft / deltaTime); // the last step may be a short one
            secondsLeft -= deltaTime;
            return velocity * share;
        }

        /// <summary>True when the player just flew through a ring that is ready for them.</summary>
        public bool TryStart(Vector3 from, Vector3 to, bool isCarryingFlag)
        {
            IReadOnlyList<BoostRing> rings = BoostRing.Active;
            for (int i = 0; i < rings.Count; i++)
            {
                BoostRing ring = rings[i];
                if (!ring.IsCrossed(from, to, out Vector3 direction)) continue;
                if (readyTimes.TryGetValue(ring, out float readyTime) && clock < readyTime) continue;

                RingSettings settings = ring.Settings;
                readyTimes[ring] = clock + settings.reuseSeconds;
                secondsLeft = settings.boostSeconds;
                velocity = direction * (settings.boostSpeed * (isCarryingFlag ? settings.carrierBoostMultiplier : 1f));
                return true;
            }
            return false;
        }
    }
}
