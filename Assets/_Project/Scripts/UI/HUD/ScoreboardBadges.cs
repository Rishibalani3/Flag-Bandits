using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// Shows badges to the left of the names on the scoreboard. Each team's rows are one text, so the icons
    /// are placed next to its lines. Added to the rows text the first time a badge is needed.
    /// </summary>
    public class ScoreboardBadges : MonoBehaviour
    {
        private const float IconSize = 32f;
        private const float DistanceFromText = 24f;
        private const int FirstPlayerLine = 1; // line 0 holds the column titles

        private readonly List<Image> icons = new List<Image>();

        /// <summary>One badge number per player, in row order.</summary>
        public static void Show(TMP_Text rows, List<int> badges)
        {
            if (rows == null) return;
            if (!rows.TryGetComponent(out ScoreboardBadges view))
            {
                if (!badges.Exists(b => b != 0)) return;
                view = rows.gameObject.AddComponent<ScoreboardBadges>();
            }
            view.Place(rows, badges);
        }

        private void Place(TMP_Text rows, List<int> badges)
        {
            rows.ForceMeshUpdate();
            for (int i = 0; i < Mathf.Max(badges.Count, icons.Count); i++)
            {
                int line = i + FirstPlayerLine;
                Sprite sprite = i < badges.Count && line < rows.textInfo.lineCount ? EconomyService.GetBadgeIcon(badges[i]) : null;
                if (i >= icons.Count) icons.Add(CreateIcon(rows));
                icons[i].gameObject.SetActive(sprite != null);
                if (sprite == null) continue;

                TMP_LineInfo info = rows.textInfo.lineInfo[line];
                icons[i].sprite = sprite;
                icons[i].rectTransform.localPosition = new Vector3(
                    rows.rectTransform.rect.xMin - DistanceFromText, (info.ascender + info.descender) * 0.5f, 0f);
            }
        }

        private static Image CreateIcon(TMP_Text rows)
        {
            var icon = new GameObject("Badge", typeof(RectTransform)).AddComponent<Image>();
            icon.rectTransform.SetParent(rows.rectTransform, false);
            icon.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            icon.raycastTarget = false;
            return icon;
        }
    }
}
