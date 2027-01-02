using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// One sky whale of Sky Islands (MAP_SKY_ISLANDS.md section 7.3). Its place is worked out from the map clock, so
    /// it is the same on every client and nothing is sent. PlayerMovement asks it how far its back carries a rider.
    /// </summary>
    public class SkyWhale : MonoBehaviour
    {
        private const float StandingTolerance = 0.3f; // feet above or below the back that still count as standing on it

        private static readonly List<SkyWhale> whales = new List<SkyWhale>();

        [SerializeField] private WhaleSettings settings;
        [Tooltip("How far ahead on the oval this whale starts, in laps")]
        [SerializeField] private float lapOffset;
        [SerializeField] private AudioSource call;

        private int calledPass = -1;

        public void Configure(WhaleSettings whaleSettings, float startLapOffset, AudioSource callSource)
        {
            settings = whaleSettings;
            lapOffset = startLapOffset;
            call = callSource;
        }

        private void Awake()
        {
            call.clip = WhaleSounds.Call;
        }

        private void OnEnable() => whales.Add(this);
        private void OnDisable() => whales.Remove(this);

        // After the network ticks of this frame, which place the whales for the riders
        private void LateUpdate()
        {
            // Before the round starts the whales wait at their start places.
            if (!MapClock.TryGetRenderTime(out float time))
            {
                PlaceAt(0f);
                calledPass = -1;
                return;
            }

            PlaceAt(time);
            CallBeforeBases(time);
        }

        /// <summary>Center of the back and the way the whale faces, "time" seconds into the round.</summary>
        public void GetPose(float time, out Vector3 position, out Quaternion rotation)
        {
            float angle = 2f * Mathf.PI * (time / settings.lapSeconds + lapOffset);
            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            position = new Vector3(settings.radiusX * cos, settings.topY - settings.backThickness * 0.5f, settings.radiusZ * sin);
            rotation = Quaternion.LookRotation(new Vector3(-settings.radiusX * sin, 0f, settings.radiusZ * cos), Vector3.up);
        }

        public void PlaceAt(float time)
        {
            GetPose(time, out Vector3 position, out Quaternion rotation);
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// Puts every whale where it is at "toTime". Returns true if these feet stood on one at "fromTime",
        /// with the way it carried them since then.
        /// </summary>
        public static bool TryCarry(Vector3 feet, float fromTime, float toTime, out Vector3 delta)
        {
            delta = Vector3.zero;
            if (whales.Count == 0) return false;

            bool isRiding = false;
            foreach (SkyWhale whale in whales)
            {
                if (!isRiding && whale.IsOnBack(feet, fromTime))
                {
                    delta = whale.GetRiderDelta(feet, fromTime, toTime);
                    isRiding = true;
                }
                whale.PlaceAt(toTime);
            }
            Physics.SyncTransforms();
            return isRiding;
        }

        private bool IsOnBack(Vector3 feet, float time)
        {
            GetPose(time, out Vector3 position, out Quaternion rotation);
            Vector3 onBack = Quaternion.Inverse(rotation) * (feet - position);
            return Mathf.Abs(onBack.x) <= settings.backSize.x * 0.5f
                && Mathf.Abs(onBack.z) <= settings.backSize.y * 0.5f
                && Mathf.Abs(onBack.y - settings.backThickness * 0.5f) <= StandingTolerance;
        }

        /// <summary>How far a point riding on the back moves between two times, including the turn of the whale.</summary>
        public Vector3 GetRiderDelta(Vector3 riderPosition, float fromTime, float toTime)
        {
            GetPose(fromTime, out Vector3 fromPosition, out Quaternion fromRotation);
            GetPose(toTime, out Vector3 toPosition, out Quaternion toRotation);
            Vector3 onBack = Quaternion.Inverse(fromRotation) * (riderPosition - fromPosition);
            return toPosition + toRotation * onBack - riderPosition;
        }

        // The flags are level with the two ends of the oval, which a whale passes every half lap.
        private void CallBeforeBases(float time)
        {
            float halfLap = settings.lapSeconds * 0.5f;
            float halfLaps = time / halfLap + lapOffset * 2f;
            int nextPass = Mathf.CeilToInt(halfLaps);
            if (nextPass == calledPass || (nextPass - halfLaps) * halfLap > settings.callLeadSeconds) return;

            calledPass = nextPass;
            call.volume = settings.callVolume * TrainSounds.EffectsVolume;
            call.Play();
        }
    }
}
