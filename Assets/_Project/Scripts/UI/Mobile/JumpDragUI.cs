using UnityEngine;
using UnityEngine.EventSystems;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Added to the Jump button. Reports how long Jump is held, and on maps with a jetpack a drag from the button
    /// turns the camera exactly like the Fire button drag. The press itself stays with MobileActionButton.
    /// </summary>
    [RequireComponent(typeof(MobileActionButton))]
    public class JumpDragUI : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler
    {
        /// <summary>The Jump button on screen, or null while the touch controls are hidden.</summary>
        public static JumpDragUI Current { get; private set; }

        private MobileActionButton button;
        private int activePointerId = int.MinValue;

        private void Awake()
        {
            button = GetComponent<MobileActionButton>();
        }

        private void OnEnable()
        {
            Current = this;
            button.OnPressedDown += HandlePressed;
            button.OnReleased += HandleReleased;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            button.OnPressedDown -= HandlePressed;
            button.OnReleased -= HandleReleased;
            HandleReleased();
        }

        private static void HandlePressed()
        {
            MobileInputState.SetJumpHeld(true);
        }

        private void HandleReleased()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetJumpHeld(false);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false; // small corrections must move the camera at once
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId == int.MinValue) activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!button.IsPressed || eventData.pointerId != activePointerId || MobileInputState.IsEditingLayout) return;

            PlayerJetpack jetpack = PlayerJetpack.Local;
            if (jetpack == null || jetpack.TouchFlyMode == TouchFlyMode.Stick) return;

            SettingsStore.EnsureLoaded();
            float speed = MobileControlsSettings.Active.fireDragMultiplier * SettingsStore.FireDragSpeed;
            MobileInputState.AddLookDelta(eventData.delta * speed);
        }
    }
}
