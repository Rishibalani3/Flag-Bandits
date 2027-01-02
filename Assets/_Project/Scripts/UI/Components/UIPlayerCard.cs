using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lobby / matchmaking / respawn card displaying player name, team shape strip, host crown, ready check, and bot badge.
    /// </summary>
    public class UIPlayerCard : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image background;
        [SerializeField] private Image teamShapeStrip;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject hostCrownObj;
        [SerializeField] private GameObject botTagObj;
        [SerializeField] private TMP_Text botTagText;
        [SerializeField] private Image readyIcon;
        [SerializeField] private Image badgeIcon;

        private const float BadgeGap = 12f;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void SetData(
            string playerName,
            Team team,
            bool isHost,
            bool isReady,
            bool isBot,
            bool isEmpty = false,
            UIStrings strings = null,
            int badge = 0)
        {
            if (theme == null) theme = UITheme.LoadFallback();

            if (teamShapeStrip != null && theme != null)
            {
                teamShapeStrip.color = isEmpty ? theme.panelLight : theme.GetTeamColor(team);
                teamShapeStrip.sprite = isEmpty ? theme.circleSprite : theme.GetTeamShapeSprite(team);
            }

            if (background != null && theme != null)
            {
                background.color = isEmpty ? theme.panel : theme.panelLight;
            }

            if (nameText != null)
            {
                if (isEmpty)
                {
                    nameText.text = strings != null ? strings.emptySlot : "(empty)";
                    if (theme != null) nameText.color = theme.textDim;
                }
                else
                {
                    nameText.text = string.IsNullOrEmpty(playerName) ? "Player" : playerName;
                    if (theme != null) nameText.color = theme.text;
                }
            }

            if (hostCrownObj != null) hostCrownObj.SetActive(!isEmpty && isHost);
            if (botTagObj != null) botTagObj.SetActive(!isEmpty && isBot);
            if (botTagText != null && strings != null) botTagText.text = strings.botBadge;

            if (readyIcon != null && theme != null)
            {
                readyIcon.gameObject.SetActive(!isEmpty && !isBot);
                readyIcon.sprite = isReady ? theme.checkSprite : theme.crossSprite;
                readyIcon.color = isReady ? theme.success : theme.textDim;
            }

            ShowBadge(isEmpty ? 0 : badge);
        }

        // Sits right behind the name, whatever its length.
        private void ShowBadge(int badge)
        {
            if (badgeIcon == null || nameText == null) return;
            Sprite sprite = EconomyService.GetBadgeIcon(badge);
            badgeIcon.gameObject.SetActive(sprite != null);
            if (sprite == null) return;

            badgeIcon.sprite = sprite;
            RectTransform nameRect = nameText.rectTransform;
            RectTransform badgeRect = badgeIcon.rectTransform;
            float nameWidth = Mathf.Min(nameText.GetPreferredValues(nameText.text).x, nameRect.rect.width);
            badgeRect.anchoredPosition = new Vector2(nameRect.offsetMin.x + nameWidth + BadgeGap + badgeRect.rect.width * 0.5f, 0f);
        }
    }
}
