using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Trigger volume metadata for a climbable ladder.
    /// Placed on the ladder's trigger GameObject (layer "Ladder", tag "Ladder").
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class LadderZone : MonoBehaviour
    {
        [Tooltip("Horizontal unit vector pointing from the trigger into the ladder wall.")]
        [SerializeField] private Vector3 climbDirection = Vector3.forward;

        [Tooltip("World Y elevation of the roof/platform at the top of this ladder.")]
        [SerializeField] private float topY = 4.5f;

        [Tooltip("Horizontal distance past the ladder trigger center to auto-step onto the roof.")]
        [SerializeField] private float topStepForwardDistance = 1.3f;

        public Vector3 ClimbDirection
        {
            get
            {
                Vector3 dir = climbDirection;
                dir.y = 0f;
                return dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            }
        }

        public float TopY => topY;
        public float TopStepForwardDistance => topStepForwardDistance;

        public void Configure(Vector3 direction, float topElevation, float stepDistance = 1.3f)
        {
            direction.y = 0f;
            climbDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            topY = topElevation;
            topStepForwardDistance = stepDistance;
        }
    }
}
