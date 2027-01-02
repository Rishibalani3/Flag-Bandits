using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// An upright ring that pushes players who fly through it, in both directions. Its blue axis points through the
    /// hole. It has no collider: each player checks it for themselves, so nothing is sent.
    /// </summary>
    public class BoostRing : MonoBehaviour
    {
        private static readonly List<BoostRing> active = new List<BoostRing>();
        public static IReadOnlyList<BoostRing> Active => active;

        [SerializeField] private RingSettings settings;

        public RingSettings Settings => settings;

        public void Configure(RingSettings ringSettings)
        {
            settings = ringSettings;
        }

        private void OnEnable()
        {
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
        }

        /// <summary>True when the way from one point to the other goes through the hole. Direction = the way out.</summary>
        public bool IsCrossed(Vector3 from, Vector3 to, out Vector3 direction)
        {
            Vector3 axis = transform.forward;
            float before = Vector3.Dot(from - transform.position, axis);
            float after = Vector3.Dot(to - transform.position, axis);
            direction = after > before ? axis : -axis;
            if (before * after > 0f || before == after) return false;

            Vector3 crossing = Vector3.Lerp(from, to, before / (before - after));
            return (crossing - transform.position).sqrMagnitude <= settings.radius * settings.radius;
        }
    }
}
