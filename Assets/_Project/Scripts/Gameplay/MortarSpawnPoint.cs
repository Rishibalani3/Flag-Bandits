using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Scene marker placed on the Clock Tower mortar mount (C_MortarMount).
    /// NetworkBootstrap spawns the Master-Client NetworkMortar at this location.
    /// </summary>
    public class MortarSpawnPoint : MonoBehaviour
    {
        [Tooltip("Vertical offset from marker origin to top of mount pedestal where mortar rests")]
        [SerializeField] private float mountTopOffset = 0.6f;

        public float MountTopOffset => mountTopOffset;

        public Vector3 GetMortarBasePosition()
        {
            return transform.position + Vector3.up * mountTopOffset;
        }

        public void Configure(float topOffset)
        {
            mountTopOffset = topOffset;
        }
    }
}
