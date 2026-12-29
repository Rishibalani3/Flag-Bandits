using UnityEngine;
using UnityEngine.EventSystems;

namespace FlagBandits.UI
{
    /// <summary>
    /// Look-only drag zone behind right-side action buttons (UI_DESIGN.md 7.5).
    /// Converts touch deltas to reference pixels and applies mild flick acceleration.
    /// Never fires; a tap does nothing.
    /// </summary>
    public class TouchLookAreaUI : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private MobileControlsSettings settings;
        [SerializeField] private float sensitivityMultiplier = 1.0f;

        private Canvas rootCanvas;
        private int activePointerId = int.MinValue;
        private int activeTouchId = -1;
        private bool activeIsTouch;

        private void Awake()
        {
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            rootCanvas = GetComponentInParent<Canvas>();
        }

        private void OnEnable()
        {
            MobileInputState.OnReleaseAllRequested += HandleForceRelease;
        }

        private void OnDisable()
        {
            MobileInputState.OnReleaseAllRequested -= HandleForceRelease;
            ClearPointer();
        }

        private void Update()
        {
            if (activePointerId != int.MinValue && !MobileInputState.IsPointerStillPressed(activeIsTouch, activeTouchId))
            {
                ClearPointer();
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (activePointerId != int.MinValue) return;

            activePointerId = eventData.pointerId;
            MobileInputState.CapturePointerInfo(eventData, out activeIsTouch, out activeTouchId);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId) return;

            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            if (settings == null) settings = MobileControlsSettings.LoadFallback();

            float scaleFactor = MobileInputState.GetCanvasScaleFactor(rootCanvas);
            Vector2 refDelta = eventData.delta / scaleFactor;

            float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
            float dragSpeed = refDelta.magnitude / dt;
            float accelT = Mathf.InverseLerp(settings.lookAccelMinSpeed, settings.lookAccelMaxSpeed, dragSpeed);
            float accelGain = Mathf.Lerp(1.0f, settings.lookAccelMaxGain, accelT);

            MobileInputState.AddLookDelta(refDelta * sensitivityMultiplier, accelGain, fromFireOrGrenadeStick: false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ClearPointer();
        }

        private void HandleForceRelease()
        {
            ClearPointer();
        }

        private void ClearPointer()
        {
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
        }
    }
}
