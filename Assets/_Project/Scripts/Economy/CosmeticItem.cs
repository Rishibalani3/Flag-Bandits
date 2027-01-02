using UnityEngine;

namespace FlagBandits.Economy
{
    // The numbers of all three enums are saved in the item assets, so never change them.
    public enum CosmeticSlot
    {
        Hat = 0,
        Wrap = 1,
        CaptureEffect = 2,
        Badge = 3
    }

    public enum CosmeticRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2
    }

    public enum CosmeticPriceType
    {
        Free = 0,
        Coins = 1,
        Money = 2
    }

    /// <summary>One item of the shop (SHOP_ECONOMY.md sections 4 and 11). Looks only, never an advantage.</summary>
    [CreateAssetMenu(fileName = "CosmeticItem", menuName = "Flag Bandits/Cosmetic Item")]
    public class CosmeticItem : ScriptableObject
    {
        [Header("Permanent. Never change or reuse these two")]
        public string id;

        [Tooltip("1 to 255, sent to other players. 0 means no item")]
        [Range(0, 255)] public int networkId;

        [Header("Shop")]
        public CosmeticSlot slot;
        public string displayName;
        [TextArea] public string description;
        [Tooltip("Badges also show this next to the player name")]
        public Sprite icon;
        public CosmeticRarity rarity;
        public CosmeticPriceType priceType;
        [Tooltip("Google Play product, for money items only")]
        public string playProductId;
        [Tooltip("Only for a pack: the items it contains")]
        public CosmeticItem[] packItems;

        [Header("Look")]
        [Tooltip("PLACEHOLDER ART: the look is a generated shape. Untick once real art is in (build step 6)")]
        public bool placeholderArt;
        [Tooltip("Hat mesh or capture effect particles")]
        public GameObject prefab;
        [Tooltip("Weapon wrap")]
        public Material material;
    }
}
