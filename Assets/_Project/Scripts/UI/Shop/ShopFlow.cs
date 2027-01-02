using UnityEngine;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// The shop's part of the main menu: coin pill, Shop and Quests buttons, the screens behind them and the
    /// welcome gift. While coins are switched off it changes nothing, so the menu looks as before.
    /// </summary>
    public class ShopFlow : MonoBehaviour
    {
        private const float DayCheckSeconds = 5f;

        // Bottom row with coins on: Shop, Quests, Pass, Profile.
        private const float QuestsX = 360f;
        private const float PassX = 600f;
        private const float ProfileX = 840f;

        [SerializeField] private UIStrings strings;
        [SerializeField] private GameObject mainMenuPanel;

        [Header("Main menu")]
        [SerializeField] private UIButtonWidget coinPillButton;
        [SerializeField] private UIButtonWidget shopButton;
        [SerializeField] private UIButtonWidget questsButton;
        [SerializeField] private UIButtonWidget passButton;
        [SerializeField] private UIButtonWidget profileButton;
        [SerializeField] private GameObject questsMark;

        [Header("Screens")]
        [SerializeField] private ShopScreen shop;
        [SerializeField] private ItemPreviewScreen preview;
        [SerializeField] private QuestsPanel quests;

        private MenuBanditDisplay bandit;
        private float nextDayCheck;

        public bool IsScreenOpen => shop.gameObject.activeSelf || preview.gameObject.activeSelf || quests.gameObject.activeSelf;

        private void Awake()
        {
            shop.Bind(CloseShop, OpenPreview);
            preview.Bind(ClosePreview, quests.Open);
            quests.Bind(quests.Close);
            coinPillButton.BindClick(OpenShop);
            questsButton.BindClick(quests.Open);
        }

        private void OnEnable()
        {
            EconomyService.OnChanged += HandleChanged;
        }

        private void OnDisable()
        {
            EconomyService.OnChanged -= HandleChanged;
        }

        private void Start()
        {
            bandit = FindAnyObjectByType<MenuBanditDisplay>();
            ApplyLayout();
            EconomyService.Refresh();
            ShowMark();
        }

        private void Update()
        {
            if (!EconomyService.IsEnabled) return;

            if (Time.unscaledTime >= nextDayCheck)
            {
                nextDayCheck = Time.unscaledTime + DayCheckSeconds;
                EconomyService.Refresh(); // a new day while the menu is open
                ShowMark();
            }
            OfferWelcomeGift();
        }

        /// <summary>False while coins are switched off; the button then says it is coming.</summary>
        public bool TryOpenShop()
        {
            if (!EconomyService.IsEnabled) return false;
            OpenShop();
            return true;
        }

        /// <summary>Android back: one step at a time. False when none of the shop's screens is open.</summary>
        public bool HandleBack()
        {
            if (quests.gameObject.activeSelf)
            {
                if (!quests.CloseChestPopup()) quests.Close();
            }
            else if (preview.gameObject.activeSelf) ClosePreview();
            else if (shop.gameObject.activeSelf) CloseShop();
            else return false;
            return true;
        }

        /// <summary>For when the menu moves on by itself, such as into a match.</summary>
        public void CloseScreens()
        {
            quests.Close();
            if (preview.gameObject.activeSelf) preview.Close();
            if (shop.gameObject.activeSelf) CloseShop();
        }

        private void OpenShop()
        {
            mainMenuPanel.SetActive(false);
            shop.Open();
        }

        private void CloseShop()
        {
            shop.Hide();
            mainMenuPanel.SetActive(true);
        }

        private void OpenPreview(CosmeticSlot slot, CosmeticItem item)
        {
            shop.Hide();
            preview.Open(slot, item, bandit);
        }

        private void ClosePreview()
        {
            preview.Close();
            shop.Show();
        }

        private void HandleChanged()
        {
            ShowMark();
            if (shop.gameObject.activeSelf) shop.Refresh();
            if (preview.gameObject.activeSelf) preview.Refresh();
            else if (bandit != null) bandit.ShowMyLook();
        }

        private void ApplyLayout()
        {
            bool on = EconomyService.IsEnabled;
            coinPillButton.gameObject.SetActive(on);
            questsButton.gameObject.SetActive(on);
            if (!on) return; // the prefab holds the menu without coins

            questsButton.SetText(strings.questsButton);
            shopButton.SetText(strings.shopButtonLabel);
            Transform lockIcon = shopButton.transform.Find("LockIcon");
            if (lockIcon != null) lockIcon.gameObject.SetActive(false);
            MoveTo(questsButton, QuestsX);
            MoveTo(passButton, PassX);
            MoveTo(profileButton, ProfileX);
        }

        private static void MoveTo(UIButtonWidget button, float x)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        private void ShowMark()
        {
            questsMark.SetActive(EconomyService.HasSomethingToClaim);
        }

        // Once, after the first paying match. Claimed before it is shown, so closing the game loses nothing.
        private void OfferWelcomeGift()
        {
            if (!mainMenuPanel.activeInHierarchy || IsScreenOpen || AppDialogs.IsPopupOpen) return;
            string claimId = EconomyService.WelcomeClaimId;
            if (claimId == null) return;

            EconomyService.Claim(ClaimKind.WelcomeGift, claimId, result =>
            {
                if (!result.ok) return;
                AppDialogs.ShowPopup(
                    strings.welcomeGiftTitle,
                    string.Format(strings.welcomeGiftFormat, result.coins),
                    strings.openShopButton,
                    OpenShop,
                    strings.laterButton);
            });
        }
    }
}
