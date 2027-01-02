using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// All items, their coin prices, and the fairness limits for artists (SHOP_ECONOMY.md section 4).
    /// An item that is not found means "show the standard look", so older builds keep working.
    /// </summary>
    [CreateAssetMenu(fileName = "CosmeticCatalog", menuName = "Flag Bandits/Cosmetic Catalog")]
    public class CosmeticCatalog : ScriptableObject
    {
        public CosmeticItem[] items = new CosmeticItem[0];

        [Header("Coin prices")]
        public int commonPrice = 250;
        public int rarePrice = 900;
        public int epicPrice = 2500;

        [Header("Own hat")]
        [Tooltip("Your own hat is hidden while the camera is closer than this (m), such as against a wall, so it does not fill the view")]
        public float hideOwnHatWithin = 2.5f;

        [Header("Capture effects")]
        [Tooltip("Metres above the flag stand")]
        public float effectHeight = 1.5f;

        [Header("Limits for artists. Flag Bandits > Check Cosmetics measures them")]
        public float maxHatHeight = 0.25f;
        [Tooltip("Metres a hat may stick out past the body")]
        public float maxHatOverhang = 0.1f;
        public int maxHatTriangles = 500;
        [Tooltip("Degrees between an item's main colour and both team colours")]
        public float minTeamHueDistance = 25f;
        public float maxEffectSeconds = 1.6f;
        public int maxEffectPieces = 40;

        /// <summary>Coins an item costs, or 0 when it is not sold for coins.</summary>
        public int GetPrice(CosmeticItem item)
        {
            if (item == null || item.priceType != CosmeticPriceType.Coins) return 0;
            switch (item.rarity)
            {
                case CosmeticRarity.Rare: return rarePrice;
                case CosmeticRarity.Epic: return epicPrice;
                default: return commonPrice;
            }
        }

        public CosmeticItem Find(CosmeticSlot slot, int networkId)
        {
            if (networkId == 0) return null;
            foreach (CosmeticItem item in items)
            {
                if (item != null && item.networkId == networkId && item.slot == slot) return item;
            }
            return null;
        }

        public CosmeticItem Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (CosmeticItem item in items)
            {
                if (item != null && item.id == id) return item;
            }
            return null;
        }

        /// <summary>
        /// Random common coin items, so nobody mistakes a bot for a buyer. Each slot can also stay empty.
        /// </summary>
        public CosmeticLoadout PickForBot()
        {
            var loadout = new CosmeticLoadout();
            var choices = new List<CosmeticItem>();
            for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++)
            {
                choices.Clear();
                foreach (CosmeticItem item in items)
                {
                    if (item != null && item.slot == slot && item.rarity == CosmeticRarity.Common
                        && item.priceType == CosmeticPriceType.Coins) choices.Add(item);
                }
                int pick = Random.Range(0, choices.Count + 1);
                if (pick < choices.Count) loadout.Set(slot, choices[pick].networkId);
            }
            return loadout;
        }
    }
}
