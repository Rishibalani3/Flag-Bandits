using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Team badge combining color + shape (Blue Diamond / Orange Triangle) so info is never color-only.
    /// </summary>
    public class UITeamBadge : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private Image background;
        [SerializeField] private Image shapeIcon;
        [SerializeField] private TMP_Text teamLabel;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void SetTeam(Team team, UIStrings strings = null, bool showLabel = true)
        {
            if (theme == null) theme = UITheme.LoadFallback();
            Color teamColor = theme != null ? theme.GetTeamColor(team) : Color.white;

            if (background != null) background.color = teamColor;
            if (shapeIcon != null && theme != null)
            {
                shapeIcon.sprite = theme.GetTeamShapeSprite(team);
                shapeIcon.color = theme.text;
            }

            if (teamLabel != null)
            {
                Team shown = TeamView.ToDisplay(team);
                teamLabel.gameObject.SetActive(showLabel && team != Team.None);
                teamLabel.text = strings != null
                    ? strings.GetTeamName(team)
                    : (shown == Team.TeamA ? "BLUE" : shown == Team.TeamB ? "RED" : string.Empty);
                if (theme != null) teamLabel.color = theme.text;
            }
        }
    }
}
