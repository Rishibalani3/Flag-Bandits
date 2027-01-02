using UnityEngine;
using UnityEngine.UI;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>Rarity is always a shape and a colour (SHOP_ECONOMY.md 5.2): circle, two diamonds, star.</summary>
    public class RarityMark : MonoBehaviour
    {
        [SerializeField] private Image first;
        [SerializeField] private Image second;

        public void Show(CosmeticRarity rarity, UITheme theme)
        {
            gameObject.SetActive(true);
            switch (rarity)
            {
                case CosmeticRarity.Rare: Set(theme.diamondSprite, theme.rarityRare, true); break;
                case CosmeticRarity.Epic: Set(theme.starSprite, theme.accent, false); break;
                default: Set(theme.circleSprite, theme.textDim, false); break;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Set(Sprite shape, Color color, bool two)
        {
            first.sprite = shape;
            first.color = color;
            second.sprite = shape;
            second.color = color;
            second.gameObject.SetActive(two);
        }
    }
}
