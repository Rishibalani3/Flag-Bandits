using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FlagBandits.UI
{
    /// <summary>An invisible area that reports sideways drags, to turn the preview character.</summary>
    public class DragToTurn : MonoBehaviour, IDragHandler
    {
        private const float DegreesPerPixel = 0.4f;

        public event Action<float> OnTurn;

        public void OnDrag(PointerEventData eventData)
        {
            OnTurn?.Invoke(-eventData.delta.x * DegreesPerPixel);
        }
    }
}
