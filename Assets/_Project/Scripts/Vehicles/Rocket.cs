using UnityEngine;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// A flying rocket. Every client draws its own, but only the gunner's client decides what it hits, like with
    /// the other guns.
    /// </summary>
    public class Rocket : MonoBehaviour
    {
        private BuggyGadgets source;
        private NetworkPlayer gunner;
        private float endTime;

        public void Launch(BuggyGadgets firedFrom, NetworkPlayer firedBy)
        {
            source = firedFrom;
            gunner = firedBy;
            endTime = Time.time + firedFrom.Settings.rocketLifeSeconds;
        }

        private void Update()
        {
            if (source == null || gunner == null || Time.time >= endTime)
            {
                Destroy(gameObject);
                return;
            }

            float step = source.Settings.rocketSpeed * Time.deltaTime;
            if (!NetworkBuggy.RaycastPastRide(gunner, transform.position, transform.forward, out RaycastHit hit, step, ~0))
            {
                transform.position += transform.forward * step;
                return;
            }

            if (gunner.HasStateAuthority) source.ReportRocketHit(gunner, hit.point);
            Destroy(gameObject);
        }
    }
}
