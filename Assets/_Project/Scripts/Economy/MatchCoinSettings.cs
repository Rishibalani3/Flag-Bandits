using System;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>What a finished match pays and when (SHOP_ECONOMY.md section 5.1).</summary>
    [Serializable]
    public class MatchCoinSettings
    {
        [Header("Coins")]
        public int finish = 25;
        public int win = 15;
        public int draw = 5;
        public int capture = 8;

        [Tooltip("Taking the enemy flag from its base")]
        public int flagTaken = 3;

        [Tooltip("Stopping an enemy who carries the flag")]
        public int carrierStop = 3;

        [Header("Limits")]
        [Tooltip("Most coins from captures, flags taken and carrier stops in one match")]
        public int maxFlagCoins = 15;

        [Tooltip("Most match coins in one day")]
        public int dailyCap = 400;

        [Header("When a match pays")]
        [Tooltip("Seconds the player must have been in the round. A 2-minute match counts as 119.97 s, so stay below that")]
        public float minSeconds = 110f;

        [Tooltip("The round is split into blocks this long to notice idle players")]
        public float activityBlockSeconds = 10f;

        [Tooltip("Share of those blocks that need some input (0.5 = half)")]
        [Range(0f, 1f)] public float minActiveShare = 0.5f;
    }
}
