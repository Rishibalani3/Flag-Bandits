using UnityEngine;

namespace FlagBandits.Combat
{
    /// <summary>
    /// Keeps a gun at its real fire rate at any frame rate. A shot can only leave on a frame, so it is always a bit
    /// late. That lateness is taken off the next wait. Two shots are never closer than half the normal wait.
    /// </summary>
    public struct ShotTimer
    {
        private const float MaxCreditShare = 0.5f;

        private float readyTime;

        /// <summary>True when a shot may leave now. Call it only while the trigger is held.</summary>
        public bool TryShoot(float now, float frameSeconds, float shotsPerSecond)
        {
            if (now < readyTime) return false;

            float wait = 1f / Mathf.Max(0.01f, shotsPerSecond);
            float late = now - readyTime;
            // Later than one frame means the trigger was not held: a pause gives no credit.
            float credit = late <= frameSeconds ? Mathf.Min(late, wait * MaxCreditShare) : 0f;
            readyTime = now + wait - credit;
            return true;
        }
    }
}
