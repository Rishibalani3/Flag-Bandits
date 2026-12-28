using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Simple playful idle animation for the 3D character shown on the left half of the Main Menu.
    /// </summary>
    public class MenuCharacterIdle : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private float swayAngle = 14f;
        [SerializeField] private float swaySpeed = 1.15f;
        [SerializeField] private float baseYaw = 155f;

        private Vector3 startLocalPos;

        private void Awake()
        {
            startLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float bob = Mathf.Sin(t * bobSpeed) * bobHeight;
            float sway = Mathf.Sin(t * swaySpeed) * swayAngle;

            transform.localPosition = startLocalPos + new Vector3(0f, bob, 0f);
            transform.localRotation = Quaternion.Euler(0f, baseYaw + sway, Mathf.Sin(t * bobSpeed * 0.5f) * 3f);
        }
    }
}
