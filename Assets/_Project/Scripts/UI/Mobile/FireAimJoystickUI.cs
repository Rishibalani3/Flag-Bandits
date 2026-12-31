using UnityEngine;
using UnityEngine.EventSystems;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Fire button that also aims. Holding fires; dragging turns the camera exactly like a swipe on the
    /// look zone: it follows the thumb and stops when the thumb stops. The button itself stays in place.
    /// </summary>
    public class FireAimJoystickUI : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Visuals")]
        [SerializeField] private float activeAlpha = 1.0f;

        private CanvasGroup canvasGroup;
        private MobileActionButton actionButton;
        private int activePointerId = int.MinValue;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            actionButton = GetComponent<MobileActionButton>();
        }

        private void OnEnable()
        {
            if (actionButton != null) actionButton.ExternalPointerControl = true;
            RefreshOpacity();
        }

        private void OnDisable()
        {
            ReleaseFire();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false; // small corrections must move the camera at once
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (actionButton != null && !actionButton.IsInteractable) return;
            if (activePointerId != int.MinValue) return;

            activePointerId = eventData.pointerId;
            MobileInputState.SetFirePressed(true);
            SetAlpha(activeAlpha);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId) return;

            // Same input as TouchLookAreaUI, so both drags feel alike at every sensitivity.
            SettingsStore.EnsureLoaded();
            float speed = MobileControlsSettings.Active.fireDragMultiplier * SettingsStore.FireDragSpeed;
            MobileInputState.AddLookDelta(eventData.delta * speed);
            MobileInputState.SetFirePressed(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ReleaseFire();
        }

        private void ReleaseFire()
        {
            activePointerId = int.MinValue;
            MobileInputState.SetFirePressed(false);
            RefreshOpacity();
        }

        /// <summary>Re-reads the player's controls opacity.</summary>
        public void RefreshOpacity()
        {
            SetAlpha(activePointerId != int.MinValue ? activeAlpha : MobileControlLayoutStore.Opacity);
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null) canvasGroup.alpha = alpha;
        }
    }
}
