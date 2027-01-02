using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Stylized comic arcade weapon slot card (silhouette icon, key badge, ammo/charge readout,
    /// active scale-up + gold highlight pop, and padlock overlay when disabled by carrying the flag).
    /// </summary>
    public class UIWeaponSlotCard : MonoBehaviour
    {
        [Header("Theme")]
        [SerializeField] private UITheme theme;

        [Header("Card Visuals")]
        [SerializeField] private RectTransform animatedRoot;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Image cardOutline;
        [SerializeField] private Image keyBadgeBackground;
        [SerializeField] private TMP_Text keyBadgeText;
        [SerializeField] private Image weaponIcon;
        [SerializeField] private Image lockOverlayIcon;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private Button selectButton;

        private static readonly Vector2 TagSize = new Vector2(104f, 40f);

        private RectTransform tagRoot;
        private TMP_Text tagText;
        private bool isActiveState;
        private Vector3 targetScale = Vector3.one;
        private float targetLiftY;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (animatedRoot == null) animatedRoot = transform as RectTransform;
        }

        private void Update()
        {
            if (animatedRoot == null) return;
            float dt = Time.unscaledDeltaTime * 14f;
            animatedRoot.localScale = Vector3.Lerp(animatedRoot.localScale, targetScale, dt);
            Vector2 pos = animatedRoot.anchoredPosition;
            pos.y = Mathf.Lerp(pos.y, targetLiftY, dt);
            animatedRoot.anchoredPosition = pos;
        }

        public void BindClick(Action onClick)
        {
            if (selectButton == null) return;
            selectButton.onClick.RemoveAllListeners();
            if (onClick != null) selectButton.onClick.AddListener(() => onClick());
        }

        public void SetState(
            string keyLabel,
            Sprite iconSprite,
            string ammoLabel,
            bool isActive,
            bool isAvailable,
            bool isLockedByFlag,
            bool isLowAmmo = false)
        {
            if (theme == null) theme = UITheme.LoadFallback();

            isActiveState = isActive;
            targetScale = isActive ? Vector3.one * 1.12f : Vector3.one * 0.96f;
            targetLiftY = isActive ? 10f : 0f;

            if (keyBadgeText != null) keyBadgeText.text = keyLabel ?? string.Empty;

            if (weaponIcon != null)
            {
                weaponIcon.sprite = iconSprite;
                weaponIcon.enabled = iconSprite != null;
            }

            if (ammoText != null)
            {
                ammoText.text = ammoLabel ?? string.Empty;
            }

            if (lockOverlayIcon != null)
            {
                lockOverlayIcon.gameObject.SetActive(isLockedByFlag);
            }

            if (selectButton != null)
            {
                selectButton.interactable = isAvailable && !isLockedByFlag;
            }

            ApplyPalette(isActive, isAvailable, isLockedByFlag, isLowAmmo);
        }

        /// <summary>Small label on the top edge of the card, for example "SLOW". Null hides it.</summary>
        public void SetTag(string label)
        {
            bool isShown = !string.IsNullOrEmpty(label);
            if (isShown && tagRoot == null) BuildTag();
            if (tagRoot == null) return;
            if (tagRoot.gameObject.activeSelf != isShown) tagRoot.gameObject.SetActive(isShown);
            if (isShown) tagText.text = label;
        }

        private void BuildTag()
        {
            UITheme uiTheme = MobileUiFactory.ResolveTheme(theme);
            Vector2 topRight = Vector2.one;
            tagRoot = MobileUiFactory.CreateRect("Tag", animatedRoot, topRight, topRight, new Vector2(1f, 0.75f), Vector2.zero, TagSize);
            MobileUiFactory.AddImage(tagRoot, uiTheme.pillSprite, uiTheme.bg, sliced: true, raycastTarget: false);
            tagText = MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Text", tagRoot), uiTheme, uiTheme.minFontSize,
                uiTheme.accent, TextAlignmentOptions.Center, string.Empty);
        }

        private void ApplyPalette(bool isActive, bool isAvailable, bool isLockedByFlag, bool isLowAmmo)
        {
            if (theme == null) return;

            Color bgCol;
            Color outlineCol;
            Color fgCol;

            if (isActive)
            {
                bgCol = theme.accent;
                outlineCol = theme.text;
                fgCol = theme.darkTextOnAccent;
            }
            else if (isAvailable && !isLockedByFlag)
            {
                bgCol = theme.panel;
                outlineCol = theme.panelLight;
                fgCol = theme.text;
            }
            else
            {
                bgCol = new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.72f);
                outlineCol = new Color(theme.panelLight.r, theme.panelLight.g, theme.panelLight.b, 0.45f);
                fgCol = new Color(theme.textDim.r, theme.textDim.g, theme.textDim.b, 0.45f);
            }

            if (cardBackground != null) cardBackground.color = bgCol;
            if (cardOutline != null) cardOutline.color = outlineCol;
            if (weaponIcon != null) weaponIcon.color = fgCol;

            bool showKeyHints = !MobileInputState.ShouldShowTouchControls;
            if (keyBadgeBackground != null)
            {
                keyBadgeBackground.gameObject.SetActive(showKeyHints);
                keyBadgeBackground.color = isActive ? theme.darkTextOnAccent : new Color(theme.bg.r, theme.bg.g, theme.bg.b, 0.9f);
            }
            if (keyBadgeText != null)
            {
                keyBadgeText.gameObject.SetActive(showKeyHints);
                keyBadgeText.color = isActive ? theme.accent : theme.text;
            }

            if (ammoText != null)
            {
                ammoText.color = isLowAmmo && !isLockedByFlag
                    ? theme.danger
                    : (isActive ? theme.darkTextOnAccent : fgCol);
            }

            if (lockOverlayIcon != null)
            {
                lockOverlayIcon.color = theme.accent;
            }
        }
    }
}
