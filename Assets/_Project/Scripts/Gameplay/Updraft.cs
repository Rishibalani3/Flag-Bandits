using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// A column of rising air. This object is the middle of its lower end. It has no collider: each player checks
    /// it for themselves, so nothing is sent.
    /// </summary>
    public class Updraft : MonoBehaviour
    {
        private static readonly List<Updraft> active = new List<Updraft>();

        [SerializeField] private UpdraftSettings settings;
        [SerializeField, Min(0f)] private float radius = 2.5f;
        [SerializeField, Min(0f)] private float height = 17f;

        public void Configure(UpdraftSettings updraftSettings, float columnRadius, float columnHeight)
        {
            settings = updraftSettings;
            radius = columnRadius;
            height = columnHeight;
        }

        private void OnEnable()
        {
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
        }

        /// <summary>True when a player with their feet here is carried up.</summary>
        public static bool TryFind(Vector3 feet, out UpdraftSettings found)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (!active[i].Contains(feet)) continue;
                found = active[i].settings;
                return true;
            }
            found = null;
            return false;
        }

        private bool Contains(Vector3 feet)
        {
            Vector3 offset = feet - transform.position;
            return offset.y >= 0f && offset.y <= height && offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position + Vector3.up * height * 0.5f, new Vector3(radius * 2f, height, radius * 2f));
        }
    }
}
