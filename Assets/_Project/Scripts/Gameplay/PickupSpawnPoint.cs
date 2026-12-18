using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Scene marker placed on each pickup pad (PK_*) so the Master Client
    /// spawns the matching networked pickup at match start.
    /// </summary>
    public class PickupSpawnPoint : MonoBehaviour
    {
        [SerializeField] private PickupType pickupType = PickupType.Rifle;

        public PickupType PickupType => pickupType;

        public void Configure(PickupType type)
        {
            pickupType = type;
        }
    }
}
