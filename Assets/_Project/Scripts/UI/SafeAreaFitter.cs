using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Adjusts a full-screen RectTransform to stay inside Screen.safeArea (notches/cutouts),
    /// with optional screen-edge padding sourced from UITheme.asset.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private bool applyThemeEdgePadding;

        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (theme == null) theme = UITheme.LoadFallback();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastScreenSize.x ||
                Screen.height != lastScreenSize.y)
            {
                Apply();
            }
        }

        public void Configure(UITheme uiTheme, bool useEdgePadding)
        {
            theme = uiTheme;
            applyThemeEdgePadding = useEdgePadding;
            Apply();
        }

        public void Apply()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;

            float pad = applyThemeEdgePadding && theme != null ? theme.screenEdgePadding : 0f;
            rectTransform.offsetMin = new Vector2(pad, pad);
            rectTransform.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
