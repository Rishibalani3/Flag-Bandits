using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Screen-edge indicator pointing toward an off-screen flag with team color, shape, and distance.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIOffscreenArrow : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private RectTransform arrowPivot;
        [SerializeField] private Image arrowImage;
        [SerializeField] private Image teamShapeIcon;
        [SerializeField] private TMP_Text distanceText;

        private RectTransform selfRect;

        private void Awake()
        {
            selfRect = GetComponent<RectTransform>();
            if (theme == null) theme = UITheme.LoadFallback();
        }

        public void UpdateIndicator(Vector3 worldPos, Camera cam, RectTransform containerRect, Team team)
        {
            if (selfRect == null) selfRect = GetComponent<RectTransform>();
            if (theme == null) theme = UITheme.LoadFallback();
            if (cam == null || containerRect == null)
            {
                gameObject.SetActive(false);
                return;
            }

            Vector3 viewport = cam.WorldToViewportPoint(worldPos);
            bool behind = viewport.z < 0f;
            if (behind)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            bool onScreen = !behind && viewport.x >= 0.05f && viewport.x <= 0.95f && viewport.y >= 0.05f && viewport.y <= 0.95f;
            if (onScreen)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            Color teamColor = theme != null ? theme.GetTeamColor(team) : Color.white;
            if (arrowImage != null) arrowImage.color = teamColor;
            if (teamShapeIcon != null && theme != null)
            {
                teamShapeIcon.sprite = theme.GetTeamShapeSprite(team);
                teamShapeIcon.color = teamColor;
            }

            Vector2 centered = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (centered.sqrMagnitude < 0.0001f) centered = Vector2.right;

            float pad = theme != null ? theme.screenEdgePadding + 40f : 88f;
            float halfW = Mathf.Max(100f, containerRect.rect.width * 0.5f - pad);
            float halfH = Mathf.Max(100f, containerRect.rect.height * 0.5f - pad);

            float scaleX = Mathf.Abs(centered.x) > 0.0001f ? halfW / Mathf.Abs(centered.x) : float.MaxValue;
            float scaleY = Mathf.Abs(centered.y) > 0.0001f ? halfH / Mathf.Abs(centered.y) : float.MaxValue;
            Vector2 edgePos = centered * Mathf.Min(scaleX, scaleY);

            selfRect.anchoredPosition = edgePos;

            if (arrowPivot != null)
            {
                float angle = Mathf.Atan2(centered.y, centered.x) * Mathf.Rad2Deg - 90f;
                arrowPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (distanceText != null)
            {
                float meters = Vector3.Distance(cam.transform.position, worldPos);
                distanceText.text = $"{Mathf.RoundToInt(meters)}m";
                if (theme != null) distanceText.color = theme.text;
            }
        }
    }
}
