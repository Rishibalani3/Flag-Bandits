using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Top-HUD flag state indicator: team shape badge + flag icon + state label/carrier + return countdown ring.
    /// </summary>
    public class UIFlagStatusIcon : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image shapeBadge;
        [SerializeField] private Image flagIcon;
        [SerializeField] private Image returnCountdownRing;
        [SerializeField] private TMP_Text statusText;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void SetStatus(Team team, FlagState state, string carrierName, float returnProgress01, UIStrings strings = null)
        {
            if (theme == null) theme = UITheme.LoadFallback();
            Color teamColor = theme != null ? theme.GetTeamColor(team) : Color.white;

            if (shapeBadge != null && theme != null)
            {
                shapeBadge.sprite = theme.GetTeamShapeSprite(team);
                shapeBadge.color = teamColor;
            }

            if (flagIcon != null)
            {
                flagIcon.color = state == FlagState.AtBase ? teamColor : (theme != null ? theme.textDim : Color.gray);
            }

            if (returnCountdownRing != null)
            {
                bool showRing = state == FlagState.Dropped;
                returnCountdownRing.gameObject.SetActive(showRing);
                returnCountdownRing.fillAmount = Mathf.Clamp01(returnProgress01);
                returnCountdownRing.color = teamColor;
            }

            if (statusText != null)
            {
                if (state == FlagState.Carried && !string.IsNullOrEmpty(carrierName))
                {
                    statusText.text = carrierName;
                }
                else
                {
                    statusText.text = strings != null
                        ? strings.GetFlagStateLabel(state)
                        : state.ToString();
                }

                if (theme != null)
                {
                    statusText.color = state == FlagState.Carried ? theme.accent : theme.text;
                }
            }
        }
    }
}
