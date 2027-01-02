using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>In the order of the tab buttons.</summary>
    public enum ShopTab
    {
        Special = 0,
        Hats = 1,
        Wraps = 2,
        Effects = 3,
        Badges = 4,
        Mine = 5
    }

    /// <summary>The shop grid with its tabs (SHOP_ECONOMY.md 7.2).</summary>
    public class ShopScreen : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;
        [SerializeField] private UIButtonWidget backButton;
        [SerializeField] private UIButtonWidget[] tabButtons;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private ShopCard cardPrefab;

        private readonly List<ShopCard> cards = new List<ShopCard>();
        private Action<CosmeticSlot, CosmeticItem> onPick;
        private ShopTab tab = ShopTab.Hats;

        public void Bind(Action onBack, Action<CosmeticSlot, CosmeticItem> pick)
        {
            onPick = pick;
            backButton.BindClick(onBack);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var chosen = (ShopTab)i;
                tabButtons[i].BindClick(() => Select(chosen));
            }
        }

        /// <summary>Opens on the first tab. Show() keeps the tab, for coming back from the preview.</summary>
        public void Open()
        {
            tab = EconomyLocator.Settings.ShowMoneyShop ? ShopTab.Special : ShopTab.Hats;
            Show();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            tabButtons[(int)ShopTab.Special].gameObject.SetActive(EconomyLocator.Settings.ShowMoneyShop);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                bool chosen = i == (int)tab;
                tabButtons[i].SetColors(chosen ? theme.accent : theme.panelLight, chosen ? theme.darkTextOnAccent : theme.text);
            }

            int used = 0;
            foreach ((CosmeticSlot slot, CosmeticItem item) in GetEntries())
            {
                if (used == cards.Count) cards.Add(Instantiate(cardPrefab, scroll.content));
                ShopCard card = cards[used++];
                card.gameObject.SetActive(true);
                card.Show(item, slot, theme, strings, () => onPick(slot, item));
            }
            for (int i = used; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
        }

        private void Select(ShopTab chosen)
        {
            tab = chosen;
            scroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        // Coin items by price, then money items, then gifts. A null item is the "none" card.
        private IEnumerable<(CosmeticSlot, CosmeticItem)> GetEntries()
        {
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            if (catalog == null) yield break;

            bool money = EconomyLocator.Settings.ShowMoneyShop;
            IEnumerable<CosmeticItem> items = catalog.items
                .Where(item => item != null && (money || item.priceType != CosmeticPriceType.Money || EconomyService.Owns(item)))
                .OrderBy(item => item.priceType == CosmeticPriceType.Coins ? 0 : item.priceType == CosmeticPriceType.Money ? 1 : 2)
                .ThenBy(item => catalog.GetPrice(item))
                .ThenBy(item => item.networkId);

            if (tab == ShopTab.Mine)
            {
                for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++)
                {
                    yield return (slot, null);
                    foreach (CosmeticItem item in items.Where(i => i.slot == slot && EconomyService.Owns(i))) yield return (slot, item);
                }
                yield break;
            }

            if (tab == ShopTab.Special) items = items.Where(item => item.priceType == CosmeticPriceType.Money);
            else items = items.Where(item => item.slot == SlotOf(tab));
            foreach (CosmeticItem item in items) yield return (item.slot, item);
        }

        private static CosmeticSlot SlotOf(ShopTab shopTab)
        {
            switch (shopTab)
            {
                case ShopTab.Wraps: return CosmeticSlot.Wrap;
                case ShopTab.Effects: return CosmeticSlot.CaptureEffect;
                case ShopTab.Badges: return CosmeticSlot.Badge;
                default: return CosmeticSlot.Hat;
            }
        }
    }
}
