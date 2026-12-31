using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Single entry in the top-left HUD kill feed showing killer team shape, weapon, and victim team shape.
    /// </summary>
    public class UIKillFeedItem : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image killerShape;
        [SerializeField] private TMP_Text killerText;
        [SerializeField] private TMP_Text weaponText;
        [SerializeField] private Image victimShape;
        [SerializeField] private TMP_Text victimText;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void SetData(string killerName, Team killerTeam, string weaponName, string victimName, Team victimTeam)
        {
            if (theme == null) theme = UITheme.LoadFallback();

            ApplyTeamSide(killerShape, killerText, killerName, killerTeam);
            ApplyTeamSide(victimShape, victimText, victimName, victimTeam);

            if (weaponText != null)
            {
                weaponText.text = $"[{weaponName}]";
                if (weaponText != null) weaponText.textWrappingMode = TextWrappingModes.NoWrap;
                if (theme != null) weaponText.color = theme.textDim;
            }
        }

        private void ApplyTeamSide(Image shape, TMP_Text label, string playerName, Team team)
        {
            Color col = theme != null ? theme.GetTeamColor(team) : Color.white;
            if (shape != null && theme != null)
            {
                shape.sprite = theme.GetTeamShapeSprite(team);
                shape.color = col;
                shape.gameObject.SetActive(team != Team.None);
            }
            if (label != null)
            {
                label.text = playerName ?? string.Empty;
                label.color = col;
            }
        }
    }
}
