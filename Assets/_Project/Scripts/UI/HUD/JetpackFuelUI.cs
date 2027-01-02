using UnityEngine;
using UnityEngine.UI;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Shows the local player's fuel: an arc beside the crosshair, a ring on the Jump button and a flame on the move
    /// stick (docs/design/UI_DESIGN.md, section 16). Added at runtime on maps with a jetpack.
    /// </summary>
    public class JetpackFuelUI : MonoBehaviour
    {
        private const float FillAlpha = 0.85f;
        private const float BackgroundAlpha = 0.55f;
        private const float BlinkSeconds = 0.2f;
        private const float BlinkAlpha = 0.35f;
        private const float FadeInSeconds = 0.08f;
        private const float FadeOutSeconds = 0.2f;
        private const float HideDelay = 0.4f;
        private const float ShakePixels = 4f;
        private const float ShakeSeconds = 0.15f;
        private const float ShakeSwings = 3f;
        private const float MinShareStep = 0.005f;
        private const float FullCircle = 360f;
        private const string SprintArrowName = "SprintArrow"; // made by FloatingJoystickUI

        /// <summary>A background and a filling that are parts of the same circle.</summary>
        private class Gauge
        {
            public RectTransform Root;
            public Image Background;
            public Image Fill;
            public float Degrees;       // length of a full normal tank
            public float FillShare = -1f;
            public float BackgroundShare = -1f;
        }

        private UITheme theme;
        private PlayerMovement movement;
        private Gauge arc;
        private CanvasGroup arcGroup;
        private Gauge ring;
        private Image stickArrow;
        private Sprite stickArrowSprite;
        private float hideTime;
        private float shakeEndTime;
        private float lastFuel;

        private void Start()
        {
            theme = MobileUiFactory.ResolveTheme();
        }

        private void OnDestroy()
        {
            if (arc != null && arc.Root != null) Destroy(arc.Root.gameObject);
            if (ring != null && ring.Root != null) Destroy(ring.Root.gameObject);
        }

        private void LateUpdate()
        {
            PlayerJetpack jetpack = PlayerJetpack.Local;
            if (jetpack == null) return; // JetpackFlames removes this object
            if (movement == null) movement = jetpack.GetComponent<PlayerMovement>();

            if (jetpack.Fuel <= 0f && lastFuel > 0f)
            {
                UISoundEffects.PlayFuelEmpty();
                shakeEndTime = Time.unscaledTime + ShakeSeconds;
            }
            lastFuel = jetpack.Fuel;

            Color color = GetFillColor(jetpack);
            UpdateArc(jetpack, color);
            UpdateRing(jetpack, color);
            UpdateStickArrow(jetpack);
        }

        private Color GetFillColor(PlayerJetpack jetpack)
        {
            if (jetpack.IsLow)
            {
                bool isBright = Mathf.Repeat(Time.unscaledTime, BlinkSeconds * 2f) < BlinkSeconds;
                return MobileUiFactory.WithAlpha(theme.danger, isBright ? 1f : BlinkAlpha);
            }
            return jetpack.IsThrusting ? theme.accent : MobileUiFactory.WithAlpha(theme.text, FillAlpha);
        }

        private void UpdateArc(PlayerJetpack jetpack, Color color)
        {
            if (arc == null || arc.Root == null)
            {
                RectTransform crosshair = CrosshairUI.Root;
                if (crosshair == null) return;
                arc = CreateGauge("FuelArc", crosshair, theme.fuelArcSize, theme.fuelArcDegrees, Image.Origin360.Right, clockwise: false);
                arc.Root.localRotation = Quaternion.Euler(0f, 0f, -theme.fuelArcDegrees * 0.5f); // the lower end never moves
                arcGroup = arc.Root.gameObject.AddComponent<CanvasGroup>();
                arcGroup.alpha = 0f;
            }

            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            bool isDead = player != null && player.Object != null && player.Object.IsValid && player.IsDead;
            if (isDead || movement.IsOperatingMortar)
            {
                arcGroup.alpha = 0f;
                hideTime = 0f;
                return;
            }

            if (!movement.IsGrounded || jetpack.Fuel < jetpack.MaxFuel) hideTime = Time.unscaledTime + HideDelay;
            bool show = Time.unscaledTime < hideTime;
            float fadeSeconds = show ? FadeInSeconds : FadeOutSeconds;
            arcGroup.alpha = Mathf.MoveTowards(arcGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            if (arcGroup.alpha > 0f) Draw(arc, jetpack, color);
        }

        private void UpdateRing(PlayerJetpack jetpack, Color color)
        {
            JumpDragUI jumpButton = JumpDragUI.Current;
            if (jumpButton == null) return;
            if (ring == null || ring.Root == null)
            {
                float size = MobileControlsSettings.Active.jumpFuelRingSize;
                ring = CreateGauge("FuelRing", jumpButton.transform, size, FullCircle, Image.Origin360.Top, clockwise: true);
            }

            bool canJumpFly = jetpack.TouchFlyMode != TouchFlyMode.Stick;
            if (ring.Root.gameObject.activeSelf != canJumpFly) ring.Root.gameObject.SetActive(canJumpFly);
            if (canJumpFly) Draw(ring, jetpack, color);
        }

        private void UpdateStickArrow(PlayerJetpack jetpack)
        {
            if (stickArrow == null && !TryFindStickArrow()) return;

            bool isFlame = jetpack.IsThrusting && jetpack.IsHeldByStick;
            bool isOutOfFuel = jetpack.IsHeldByStick && jetpack.Fuel <= 0f && !movement.IsGrounded;
            Sprite sprite = isFlame ? theme.flameSprite : stickArrowSprite;
            Color color = isOutOfFuel ? theme.textDim : theme.accent;
            if (stickArrow.sprite != sprite) stickArrow.sprite = sprite;
            if (stickArrow.color != color) stickArrow.color = color;
        }

        private bool TryFindStickArrow()
        {
            if (JumpDragUI.Current == null) return false; // no touch controls on screen
            var stick = FindAnyObjectByType<FloatingJoystickUI>();
            Transform arrow = stick != null && stick.JoystickBase != null ? stick.JoystickBase.Find(SprintArrowName) : null;
            if (arrow == null) return false;
            stickArrow = arrow.GetComponent<Image>();
            stickArrowSprite = stickArrow.sprite;
            return true;
        }

        private void Draw(Gauge gauge, PlayerJetpack jetpack, Color color)
        {
            SetShare(gauge.Fill, ref gauge.FillShare, jetpack.Fuel / jetpack.FuelSeconds, gauge.Degrees);
            SetShare(gauge.Background, ref gauge.BackgroundShare, jetpack.MaxFuel / jetpack.FuelSeconds, gauge.Degrees);
            if (gauge.Fill.color != color) gauge.Fill.color = color;

            float shakeLeft = (shakeEndTime - Time.unscaledTime) / ShakeSeconds;
            float offset = shakeLeft > 0f ? Mathf.Sin(shakeLeft * ShakeSwings * 2f * Mathf.PI) * ShakePixels : 0f;
            gauge.Background.rectTransform.anchoredPosition = new Vector2(offset, 0f);
        }

        // Every write makes the canvas rebuild, so small changes wait.
        private static void SetShare(Image image, ref float shown, float share, float degrees)
        {
            bool isEnd = share <= 0f || share >= 1f;
            if (Mathf.Abs(share - shown) < MinShareStep && !(isEnd && share != shown)) return;
            shown = share;
            image.fillAmount = share * degrees / FullCircle;
        }

        private Gauge CreateGauge(string objectName, Transform parent, float size, float degrees, Image.Origin360 origin, bool clockwise)
        {
            Vector2 middle = new Vector2(0.5f, 0.5f);
            RectTransform root = MobileUiFactory.CreateRect(objectName, parent, middle, middle, middle, Vector2.zero, Vector2.one * size);
            return new Gauge
            {
                Root = root,
                Degrees = degrees,
                Background = CreatePart("Background", root, size, MobileUiFactory.WithAlpha(theme.outlineColor, BackgroundAlpha), origin, clockwise),
                Fill = CreatePart("Fill", root, size, theme.text, origin, clockwise)
            };
        }

        private Image CreatePart(string objectName, RectTransform parent, float size, Color color, Image.Origin360 origin, bool clockwise)
        {
            Vector2 middle = new Vector2(0.5f, 0.5f);
            RectTransform rect = MobileUiFactory.CreateRect(objectName, parent, middle, middle, middle, Vector2.zero, Vector2.one * size);
            Image image = MobileUiFactory.AddImage(rect, theme.thinRingSprite, color, sliced: false, raycastTarget: false);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)origin;
            image.fillClockwise = clockwise;
            return image;
        }
    }
}
