using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Tunable settings for Ruined Town lockable doors (D1/D2).
    /// </summary>
    [CreateAssetMenu(fileName = "DoorSettings", menuName = "Flag Bandits/Door Settings")]
    public class DoorSettings : ScriptableObject
    {
        [Header("Timings (MAP_RUINED_TOWN spec)")]
        [Tooltip("Seconds a locked door stays sealed before automatically opening")]
        public float lockDurationSeconds = 5f;

        [Tooltip("Cooldown seconds after unlocking before the door can be locked again")]
        public float cooldownSeconds = 10f;

        [Header("Interaction")]
        [Tooltip("Half-extents around doorway center within which a player can press E to lock (matches 3x2.6x3.6 trigger)")]
        public Vector3 interactHalfExtents = new Vector3(1.5f, 1.8f, 1.8f);

        [Tooltip("Extra distance tolerance for Master Client RPC validation")]
        public float serverRangeTolerance = 0.75f;

        [Tooltip("Height of the doorway panel in meters (matches 2.6m spec)")]
        public float panelHeight = 2.6f;

        [Tooltip("Vertical scale factor when rolled open into the top of the doorway")]
        [Range(0.05f, 0.5f)]
        public float openShutterScaleY = 0.15f;

        [Tooltip("Speed at which the door shutter transitions between open and locked")]
        public float slideSpeed = 10f;

        [Header("Visual Colors")]
        public Color openColor = new Color(0.25f, 0.75f, 0.85f, 1f);
        public Color lockedColor = new Color(0.92f, 0.24f, 0.20f, 1f);
        public Color cooldownColor = new Color(0.45f, 0.48f, 0.52f, 1f);
    }
}
