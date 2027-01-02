using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// One stone of the Cracker Bridge. The root holds the collider and never moves, the child is what shakes and falls.
    /// CrackerBridge tells it how long ago it was touched.
    /// </summary>
    public class CrumbleStone : MonoBehaviour
    {
        // How far beside the top a foot still rests on the stone, as a share of the body radius.
        private const float EdgeReach = 0.8f;
        private const float FallAcceleration = 20f;

        [SerializeField] private BoxCollider solid;
        [SerializeField] private Renderer visual;

        private Vector3 restPosition;

        public bool IsWhole => solid.enabled;

        public void Configure(BoxCollider stoneCollider, Renderer stoneVisual)
        {
            solid = stoneCollider;
            visual = stoneVisual;
        }

        private void Awake()
        {
            restPosition = visual.transform.localPosition;
        }

        /// <summary>True if feet at this spot stand on the stone.</summary>
        public bool Supports(Vector3 feet, float bodyRadius, float touchHeight)
        {
            if (!IsWhole) return false;
            Vector3 offset = feet - transform.TransformPoint(solid.center);
            Vector3 half = solid.size * 0.5f;
            return Mathf.Abs(offset.y - half.y) <= touchHeight
                && Mathf.Abs(offset.x) <= half.x + bodyRadius * EdgeReach
                && Mathf.Abs(offset.z) <= half.z + bodyRadius * EdgeReach;
        }

        /// <summary>Draws the stone "secondsSinceTouch" after the first touch. Negative = never touched.</summary>
        public void Show(float secondsSinceTouch, CrumbleSettings settings)
        {
            bool touched = secondsSinceTouch >= 0f;
            float fallTime = secondsSinceTouch - settings.fallDelay;
            bool gone = touched && fallTime >= 0f && fallTime < settings.returnSeconds;

            solid.enabled = !gone;
            visual.enabled = !gone || fallTime < settings.dropSeconds;

            Vector3 offset = Vector3.zero;
            if (gone)
            {
                offset = Vector3.down * (0.5f * FallAcceleration * fallTime * fallTime);
            }
            else if (touched && fallTime < 0f)
            {
                float phase = Time.time * settings.shakeSpeed * 2f * Mathf.PI;
                offset = new Vector3(Mathf.Sin(phase), 0f, Mathf.Sin(phase * 1.7f)) * settings.shakeDistance;
            }
            visual.transform.localPosition = restPosition + offset;
        }
    }
}
