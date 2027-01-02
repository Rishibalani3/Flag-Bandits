using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Scene marker placed on the map's mortar mount, which also decides how the mortar behaves on this map.
    /// NetworkBootstrap spawns the Master-Client NetworkMortar at this location.
    /// </summary>
    public class MortarSpawnPoint : MonoBehaviour
    {
        [Tooltip("Vertical offset from marker origin to top of mount pedestal where mortar rests")]
        [SerializeField] private float mountTopOffset = 0.6f;

        [Tooltip("This map's mortar values. Empty = the ones of the mortar prefab (Ruined Town)")]
        [SerializeField] private MortarSettings settings;

        public float MountTopOffset => mountTopOffset;
        public MortarSettings Settings => settings;

        public Vector3 GetMortarBasePosition()
        {
            return transform.position + Vector3.up * mountTopOffset;
        }

        public void Configure(float topOffset, MortarSettings mapSettings = null)
        {
            mountTopOffset = topOffset;
            settings = mapSettings;
        }
    }
}
