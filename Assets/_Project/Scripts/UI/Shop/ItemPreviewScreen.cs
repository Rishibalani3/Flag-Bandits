using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Combat;
using FlagBandits.Economy;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// One item tried on before it is bought or worn (SHOP_ECONOMY.md 7.3). The left half stays clear, so the
    /// menu character shows through.
    /// </summary>
    public class ItemPreviewScreen : MonoBehaviour
    {
        private const float UnlockedSeconds = 1.6f;
        private const float WrapViewTurn = -65f; // the weapon side-on, in front of the body

        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;
        [SerializeField] private UIButtonWidget backButton;

        [Header("Left half")]
        [SerializeField] private DragToTurn dragArea;
        [SerializeField] private UIButtonWidget blueButton;
        [SerializeField] private UIButtonWidget redButton;
        [SerializeField] private GameObject weaponRow;
        [Tooltip("In the order of WeaponType")]
        [SerializeField] private UIButtonWidget[] weaponButtons;
        [SerializeField] private UIButtonWidget playEffectButton;
        [SerializeField] private UIPlayerCard badgeCard;
        [SerializeField] private TMP_Text unlockedText;

        [Header("Right half")]
        [SerializeField] private RarityMark rarityMark;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private UIButtonWidget mainButton;
        [SerializeField] private Image mainCoinIcon;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private TMP_Text looksOnlyText;

        private MenuBanditDisplay bandit;
        private Action onNeedCoins;
        private CosmeticSlot slot;
        private CosmeticItem item; // null: take off what is worn in the slot
        private bool red;
        private WeaponType weapon;

        public void Bind(Action onBack, Action needCoins)
        {
            onNeedCoins = needCoins;
            backButton.BindClick(onBack);
            blueButton.BindClick(() => SetTeam(false));
            redButton.BindClick(() => SetTeam(true));
            for (int i = 0; i < weaponButtons.Length; i++)
            {
                var type = (WeaponType)i;
                weaponButtons[i].BindClick(() => SetWeapon(type));
            }
            playEffectButton.BindClick(PlayEffect);
            dragArea.OnTurn += degrees => { if (bandit != null) bandit.Turn(degrees); };
        }

        public void Open(CosmeticSlot shownSlot, CosmeticItem shownItem, MenuBanditDisplay display)
        {
            slot = shownSlot;
            item = shownItem;
            bandit = display;
            red = false;
            weapon = WeaponType.Pistol;
            gameObject.SetActive(true);
            unlockedText.gameObject.SetActive(false);

            if (bandit != null)
            {
                bandit.ShowMyLook();
                bandit.SetSway(false);
                if (slot == CosmeticSlot.Wrap) bandit.Turn(WrapViewTurn);
                bandit.ShowFlagStand(slot == CosmeticSlot.CaptureEffect);
            }
            Refresh();
            PlayEffect();
        }

        public void Close()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
            if (bandit != null) bandit.ShowMyLook();
        }

        public void Refresh()
        {
            ShowDetails();
            ShowMainButton();
            ShowLook();
        }

        private void SetTeam(bool showRed)
        {
            red = showRed;
            ShowLook();
        }

        private void SetWeapon(WeaponType type)
        {
            weapon = type;
            ShowLook();
        }

        private void PlayEffect()
        {
            if (slot != CosmeticSlot.CaptureEffect || bandit == null || item == null) return;
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            bandit.PlayEffect(item.prefab, catalog.effectHeight, catalog.maxEffectSeconds);
        }

        private void ShowLook()
        {
            Highlight(blueButton, !red, theme.teamBlue);
            Highlight(redButton, red, theme.teamOrange);

            weaponRow.SetActive(slot == CosmeticSlot.Wrap);
            for (int i = 0; i < weaponButtons.Length; i++) Highlight(weaponButtons[i], (int)weapon == i, theme.accent);
            playEffectButton.gameObject.SetActive(slot == CosmeticSlot.CaptureEffect && item != null);

            badgeCard.gameObject.SetActive(slot == CosmeticSlot.Badge);
            if (slot == CosmeticSlot.Badge)
            {
                string playerName = Network.RoomManager.Instance != null ? Network.RoomManager.Instance.PlayerName : string.Empty;
                badgeCard.SetData(playerName, red ? Team.TeamB : Team.TeamA, isHost: false, isReady: true, isBot: false, isEmpty: false,
                    strings: strings, badge: item != null ? item.networkId : 0);
            }

            if (bandit == null) return;
            CosmeticLoadout look = EconomyService.MyLoadout;
            look.Set(slot, item != null ? item.networkId : 0);
            bandit.Show(look);
            bandit.ShowTeam(red);
            bandit.SetWeapon(weapon);
        }

        private void ShowDetails()
        {
            bool hasRarity = item != null && item.priceType == CosmeticPriceType.Coins;
            if (hasRarity) rarityMark.Show(item.rarity, theme);
            else rarityMark.Hide();
            rarityText.gameObject.SetActive(hasRarity);
            if (hasRarity)
            {
                rarityText.text = RarityName(item.rarity);
                rarityText.color = item.rarity == CosmeticRarity.Epic ? theme.accent
                    : item.rarity == CosmeticRarity.Rare ? theme.rarityRare : theme.textDim;
            }

            nameText.text = item != null ? item.displayName : strings.noneItem;
            descriptionText.text = item != null ? item.description : string.Empty;
            looksOnlyText.text = strings.looksOnly;
        }

        // What the button says and does follows from the item's state.
        private void ShowMainButton()
        {
            CosmeticItem worn = EconomyService.GetEquipped(slot);
            if (item == null)
            {
                if (worn == null) SetButton(strings.equippedLabel, null, dimmed: true);
                else SetButton(strings.equipButton, () => EconomyService.Unequip(slot));
            }
            else if (worn == item) SetButton(strings.removeButton, () => EconomyService.Unequip(slot));
            else if (EconomyService.Owns(item)) SetButton(strings.equipButton, () => EconomyService.Equip(item));
            else if (item.priceType == CosmeticPriceType.Money) SetButton(strings.moneyPriceUnknown, null, dimmed: true);
            else if (item.priceType == CosmeticPriceType.Free)
            {
                SetButton(strings.giftLabel, null, dimmed: true, note: strings.giftFromWelcome);
            }
            else
            {
                int price = EconomyService.GetPrice(item);
                int missing = price - EconomyService.Coins;
                if (missing <= 0) SetButton(CoinPill.Format(price), AskToBuy, coin: true);
                else SetButton(CoinPill.Format(price), () => onNeedCoins(), dimmed: true, coin: true, note: string.Format(strings.moreCoinsFormat, CoinPill.Format(missing)));
            }
        }

        private void SetButton(string label, Action onClick, bool dimmed = false, bool coin = false, string note = null)
        {
            mainButton.SetText(label);
            mainButton.BindClick(onClick);
            mainButton.SetInteractable(onClick != null);
            mainButton.SetColors(dimmed ? theme.panelLight : theme.accent, dimmed ? theme.textDim : theme.darkTextOnAccent);
            mainCoinIcon.gameObject.SetActive(coin);
            mainCoinIcon.color = dimmed ? theme.textDim : theme.darkTextOnAccent;
            noteText.text = note ?? string.Empty;
        }

        private void AskToBuy()
        {
            CosmeticItem wanted = item;
            AppDialogs.ShowPopup(
                wanted.displayName,
                string.Format(strings.buyQuestionFormat, wanted.displayName, CoinPill.Format(EconomyService.GetPrice(wanted))),
                strings.buyButton,
                () => EconomyService.Buy(wanted, ShowBought),
                strings.cancelButton);
        }

        private void ShowBought(PurchaseResult result)
        {
            if (!isActiveAndEnabled) return;
            Refresh();
            if (result == PurchaseResult.Bought) StartCoroutine(Celebrate());
        }

        // A short pop over the character. Nothing is worn by itself.
        private IEnumerator Celebrate()
        {
            unlockedText.text = strings.unlockedLabel;
            unlockedText.gameObject.SetActive(true);
            Transform label = unlockedText.transform;
            float elapsed = 0f;
            while (elapsed < UnlockedSeconds)
            {
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, theme.panelPopDuration));
                label.localScale = Vector3.one * Mathf.Lerp(theme.panelPopStartScale, 1f, t);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            unlockedText.gameObject.SetActive(false);
        }

        private string RarityName(CosmeticRarity rarity)
        {
            switch (rarity)
            {
                case CosmeticRarity.Rare: return strings.rarityRareName;
                case CosmeticRarity.Epic: return strings.rarityEpicName;
                default: return strings.rarityCommonName;
            }
        }

        private void Highlight(UIButtonWidget button, bool chosen, Color color)
        {
            button.SetColors(chosen ? color : theme.panelLight, chosen && color == theme.accent ? theme.darkTextOnAccent : theme.text);
        }
    }
}
