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

        /// <summary>Off while the player turns the character by hand in the shop preview.</summary>
        public bool Sway { get; set; } = true;

        /// <summary>Degrees the player has turned the character.</summary>
        public float Turn { get; set; }

        private void Awake()
        {
            startLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float bob = Mathf.Sin(t * bobSpeed) * bobHeight;
            float sway = Sway ? Mathf.Sin(t * swaySpeed) * swayAngle : 0f;

            transform.localPosition = startLocalPos + new Vector3(0f, bob, 0f);
            transform.localRotation = Quaternion.Euler(0f, baseYaw + sway + Turn, Mathf.Sin(t * bobSpeed * 0.5f) * 3f);
        }
    }
}
