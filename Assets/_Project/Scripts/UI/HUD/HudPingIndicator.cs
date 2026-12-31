using UnityEngine;
using TMPro;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Always-on ping readout for the local player, placed just left of the pause button.
    /// GameHudUI adds it at runtime and calls Build once the HUD references are known.
    /// </summary>
    public class HudPingIndicator : MonoBehaviour
    {
        [Header("Thresholds (ms)")]
        [SerializeField] private int goodBelowMs = 90;
        [SerializeField] private int okayBelowMs = 160;

        [Header("Layout & Refresh")]
        [SerializeField] private float refreshInterval = 1f;
        [SerializeField] private float gapFromPauseButton = 16f;
        [SerializeField] private Vector2 labelSize = new Vector2(170f, 48f);

        private UITheme theme;
        private TextMeshProUGUI label;
        private float nextRefreshTime;
        private int shownPing = -1;

        public void Build(RectTransform safeArea, RectTransform pauseButton, UITheme uiTheme)
        {
            if (label != null) return;
            theme = uiTheme != null ? uiTheme : UITheme.LoadFallback();

            Transform parent = pauseButton != null ? pauseButton.parent : (safeArea != null ? safeArea : transform);
            var go = new GameObject("PingIndicator", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = labelSize;
            if (pauseButton != null)
            {
                // Same anchors as the pause button, vertically centred on it. Drawn below popups.
                Vector2 size = pauseButton.rect.size;
                rt.anchorMin = pauseButton.anchorMin;
                rt.anchorMax = pauseButton.anchorMax;
                rt.anchoredPosition = pauseButton.anchoredPosition + new Vector2(
                    -size.x * pauseButton.pivot.x - gapFromPauseButton,
                    size.y * (0.5f - pauseButton.pivot.y));
                go.transform.SetSiblingIndex(pauseButton.GetSiblingIndex() + 1);
            }
            else
            {
                Vector2 button = theme != null ? theme.minTouchTarget : new Vector2(120f, 120f);
                rt.anchorMin = Vector2.one;
                rt.anchorMax = Vector2.one;
                rt.anchoredPosition = new Vector2(-button.x - gapFromPauseButton, -button.y * 0.5f);
            }

            label = go.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (theme != null)
            {
                if (theme.bodyExtraBoldFont != null) label.font = theme.bodyExtraBoldFont;
                if (theme.bodyExtraBoldOutlineMaterial != null) label.fontSharedMaterial = theme.bodyExtraBoldOutlineMaterial;
                label.fontSize = theme.minFontSize;
            }

            Refresh();
        }

        private void Update()
        {
            if (label == null || Time.unscaledTime < nextRefreshTime) return;
            Refresh();
        }

        private void Refresh()
        {
            nextRefreshTime = Time.unscaledTime + refreshInterval;

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            bool hasPlayer = local != null && local.Object != null && local.Object.IsValid;
            int ping = hasPlayer ? Mathf.Max(0, local.PingMs) : 0;
            if (ping == shownPing) return;
            shownPing = ping;

            if (ping == 0)
            {
                label.SetText("-- ms");
                if (theme != null) label.color = theme.textDim;
                return;
            }

            // The numeric SetText overload formats without allocating a string.
            label.SetText("{0} ms", ping);
            if (theme != null)
            {
                label.color = ping < goodBelowMs ? theme.success : (ping < okayBelowMs ? theme.accent : theme.danger);
            }
        }
    }
}
