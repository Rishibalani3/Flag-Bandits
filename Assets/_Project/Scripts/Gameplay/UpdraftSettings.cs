using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>Numbers shared by every updraft (docs/design/MAP_SKY_ISLANDS.md, section 7.1).</summary>
    [CreateAssetMenu(fileName = "UpdraftSettings", menuName = "Flag Bandits/Updraft Settings")]
    public class UpdraftSettings : ScriptableObject
    {
        [Tooltip("Speed of a player inside (m/s). They keep it when they come out at the top")]
        [Min(0f)] public float riseSpeed = 14f;

        [Tooltip("The jetpack is full while inside")]
        public bool refuels = true;
    }
}
