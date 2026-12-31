using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// A strip of road that speeds up buggies driving over it, in the direction they already drive.
    /// It has no collider: the buggy's owner asks for the pad under the buggy.
    /// </summary>
    public class BoostPad : MonoBehaviour
    {
        private const float MaxHeightAbove = 1f;

        private static readonly List<BoostPad> activePads = new List<BoostPad>();

        [Tooltip("Size on the ground: x and z in meters")]
        [SerializeField] private Vector2 size = new Vector2(4f, 7f);

        public void Configure(Vector2 padSize)
        {
            size = padSize;
        }

        private void OnEnable() => activePads.Add(this);
        private void OnDisable() => activePads.Remove(this);

        public static bool IsOnAny(Vector3 position)
        {
            for (int i = 0; i < activePads.Count; i++)
            {
                if (activePads[i].Contains(position)) return true;
            }
            return false;
        }

        private bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.y * 0.5f && Mathf.Abs(local.y) <= MaxHeightAbove;
        }
    }
}
