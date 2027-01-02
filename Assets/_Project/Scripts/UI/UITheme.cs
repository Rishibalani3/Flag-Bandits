using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Combat;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Centralized visual theme for Flag Bandits (colors, TMP fonts, reference sizes, motion, shared sprites).
    /// All uGUI screens and prefabs must read from Assets/_Project/Settings/UITheme.asset instead of hardcoding values.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Flag Bandits/UI Theme")]
    public class UITheme : ScriptableObject
    {
        private static UITheme cachedFallback;

        [Header("Background & Panels")]
        public Color bg = new Color32(0x1B, 0x1F, 0x3B, 0xFF);
        public Color panel = new Color32(0x2A, 0x2F, 0x5A, 0xFF);
        public Color panelLight = new Color32(0x3A, 0x40, 0x75, 0xFF);
        public Color scrimColor = new Color(0f, 0f, 0f, 0.6f);

        [Header("Accent & Brand")]
        public Color accent = new Color32(0xFF, 0xC9, 0x3C, 0xFF);
        public Color darkTextOnAccent = new Color32(0x1B, 0x1F, 0x3B, 0xFF);

        [Header("Text")]
        public Color text = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public Color textDim = new Color32(0xB8, 0xC0, 0xE0, 0xFF);

        [Header("Feedback")]
        public Color success = new Color32(0x3D, 0xDC, 0x84, 0xFF);
        public Color danger = new Color32(0xFF, 0x4D, 0x5E, 0xFF);

        [Header("Teams (Colorblind Safe: Blue Diamond vs Red Triangle)")]
        public Color teamBlue = new Color32(0x2D, 0x8C, 0xFF, 0xFF);
        public Color teamOrange = new Color32(0xF2, 0x40, 0x40, 0xFF);

        [Header("Crosshair")]
        public Color crosshairColor = new Color32(0xFF, 0xFF, 0xFF, 0xDD);
        public Color hitMarkerColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public Color killMarkerColor = new Color32(0xFF, 0x4D, 0x5E, 0xFF);

        [Header("Fonts & Outlines")]
        public TMP_FontAsset headingFont;
        public TMP_FontAsset bodyFont;
        public TMP_FontAsset bodyExtraBoldFont;
        public Material headingOutlineMaterial;
        public Material bodyOutlineMaterial;
        public Material bodyExtraBoldOutlineMaterial;
        public float inGameOutlineWidth = 0.2f;
        public Color outlineColor = new Color32(0x0D, 0x10, 0x22, 0xFF);

        [Header("Canvas & Sizes (1920x1080 Reference)")]
        public Vector2 referenceResolution = new Vector2(1920f, 1080f);
        public float canvasMatchWidthOrHeight = 0.5f;
        public Vector2 minTouchTarget = new Vector2(120f, 120f);
        public Vector2 mainButtonSize = new Vector2(520f, 160f);
        public Vector2 standardButtonSize = new Vector2(360f, 120f);
        public float headingFontSize = 72f;
        public float bodyFontSize = 40f;
        public float minFontSize = 32f;
        public float cornerRadius = 28f;
        public float screenEdgePadding = 48f;

        [Header("Motion")]
        public float buttonPressScale = 0.92f;
        public float buttonPressDuration = 0.08f;
        public float panelPopStartScale = 0.8f;
        public float panelPopDuration = 0.2f;
        public float bannerSlideDuration = 0.22f;
        public float bannerHoldSeconds = 2f;
        public float toastHoldSeconds = 2f;
        public float coinCountDuration = 0.6f;

        [Header("Shared UI Sprites")]
        public Sprite roundedPanelSprite;
        public Sprite roundedOutlineSprite;
        public Sprite pillSprite;
        public Sprite pillOutlineSprite;
        public Sprite circleSprite;
        public Sprite ringSprite;
        public Sprite diamondSprite;
        public Sprite triangleSprite;
        public Sprite flagSprite;
        public Sprite arrowSprite;
        public Sprite checkSprite;
        public Sprite crossSprite;
        public Sprite gearSprite;
        public Sprite lockSprite;
        public Sprite copySprite;
        public Sprite crownSprite;
        public Sprite dropdownArrowSprite;
        public Sprite vignetteSprite;
        public Sprite damageArcSprite;
        public Sprite confettiSprite;
        public Sprite heartSprite;
        public Sprite pauseSprite;
        public Sprite glossStripSprite;

        [Header("Weapon Silhouettes (game-icons.net CC BY 3.0)")]
        public Sprite pistolSprite;
        public Sprite rifleSprite;
        public Sprite shotgunSprite;
        public Sprite meleeSprite;
        public Sprite grenadeSprite;

        // ---- shop track ----
        [Header("Shop")]
        public Color rarityRare = new Color32(0xB5, 0x7B, 0xFF, 0xFF);
        public Sprite coinSprite;
        public Sprite starSprite;
        public Sprite chestSprite;
        public Sprite giftSprite;
        public Sprite shopBagSprite;
        public Sprite playVideoSprite;

        /// <summary>
        /// Fallback lookup when a component is created dynamically without a serialized UITheme reference.
        /// </summary>
        public static UITheme LoadFallback()
        {
            if (cachedFallback == null)
            {
                var locator = UIThemeLocator.Load();
                cachedFallback = locator != null ? locator.theme : null;
            }
            return cachedFallback;
        }

        /// <summary>Takes the real team. Returns the colour this viewer sees: own team blue, enemy red.</summary>
        public Color GetTeamColor(Team team)
        {
            switch (TeamView.ToDisplay(team))
            {
                case Team.TeamA: return teamBlue;
                case Team.TeamB: return teamOrange;
                default: return textDim;
            }
        }

        /// <summary>Takes the real team. Returns the shape this viewer sees: own team diamond, enemy triangle.</summary>
        public Sprite GetTeamShapeSprite(Team team)
        {
            switch (TeamView.ToDisplay(team))
            {
                case Team.TeamA: return diamondSprite;
                case Team.TeamB: return triangleSprite;
                default: return circleSprite;
            }
        }

        public Sprite GetWeaponSprite(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Rifle: return rifleSprite;
                case WeaponType.Shotgun: return shotgunSprite;
                case WeaponType.Melee: return meleeSprite;
                default: return pistolSprite;
            }
        }

        public void ApplyCanvasScaler(CanvasScaler scaler)
        {
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            // Expand never gives a screen less room than the 1920x1080 design. Matching width and height
            // halfway cost tall phones 10% of the height, which made panels overlap.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        // Track "jetpack": fuel display (UI_DESIGN.md section 16)
        [Header("Jetpack Fuel")]
        public float fuelArcSize = 142f;
        public float fuelArcDegrees = 100f;
        public Sprite thinRingSprite;
        public Sprite flameSprite;

        // Track "weapons": running man on the touch sprint button
        [Header("Sprint Button")]
        public Sprite sprintSprite;
    }
}
