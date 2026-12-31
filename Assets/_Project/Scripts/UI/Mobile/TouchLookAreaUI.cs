using UnityEngine;
using UnityEngine.EventSystems;

namespace FlagBandits.UI
{
    /// <summary>
    /// Full right-half drag zone for aiming/looking on touch devices.
    /// Placed behind action buttons so button presses are intercepted first.
    /// </summary>
    public class TouchLookAreaUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private float sensitivityMultiplier = 1.0f;

        private int activePointerId = int.MinValue;

        private void OnDisable()
        {
            activePointerId = int.MinValue;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId) return;
            MobileInputState.AddLookDelta(eventData.delta * sensitivityMultiplier);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            activePointerId = int.MinValue;
        }
    }
}
