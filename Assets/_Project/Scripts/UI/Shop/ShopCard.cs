using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// One item in the shop grid: picture, name, rarity and price or state. Tapping it opens the preview;
    /// nothing is bought from the grid.
    /// </summary>
    public class ShopCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image picture;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image stateIcon;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private RarityMark rarity;

        /// <param name="item">Null for the "none" card, which takes off what is worn in the slot.</param>
        public void Show(CosmeticItem item, CosmeticSlot slot, UITheme theme, UIStrings strings, Action onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());

            nameText.text = item != null ? item.displayName : strings.noneItem;
            picture.sprite = item != null ? item.icon : theme.crossSprite;
            picture.color = item != null ? Color.white : theme.textDim;

            // Money and gift items have no rarity.
            if (item != null && item.priceType == CosmeticPriceType.Coins) rarity.Show(item.rarity, theme);
            else rarity.Hide();

            CosmeticItem worn = EconomyService.GetEquipped(slot);
            if (item == null ? worn == null : worn == item)
            {
                SetState(strings.equippedLabel, theme.success, theme.checkSprite, theme.success);
            }
            else if (item == null) SetState(string.Empty, theme.textDim, null, Color.white);
            else if (EconomyService.Owns(item)) SetState(strings.ownedLabel, theme.textDim, null, Color.white);
            else if (item.priceType == CosmeticPriceType.Money) SetState(strings.moneyPriceUnknown, theme.textDim, null, Color.white);
            else if (item.priceType == CosmeticPriceType.Free) SetState(strings.giftLabel, theme.accent, theme.giftSprite, theme.accent);
            else
            {
                // Too expensive is dimmed, not locked.
                int price = EconomyService.GetPrice(item);
                bool enough = EconomyService.Coins >= price;
                SetState(CoinPill.Format(price), enough ? theme.text : theme.textDim, theme.coinSprite, enough ? theme.accent : theme.textDim);
            }
        }

        private void SetState(string text, Color textColor, Sprite icon, Color iconColor)
        {
            stateText.text = text;
            stateText.color = textColor;
            stateIcon.gameObject.SetActive(icon != null);
            stateIcon.sprite = icon;
            stateIcon.color = iconColor;
        }
    }
}
