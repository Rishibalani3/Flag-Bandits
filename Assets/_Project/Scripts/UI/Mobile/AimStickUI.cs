using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FlagBandits.Combat;

namespace FlagBandits.UI
{
    public enum AimStickKind
    {
        Fire = 0,
        Grenade = 1
    }

    /// <summary>
    /// Hybrid drag-aim + edge-turn stick (UI_DESIGN.md section 7.4).
    /// Replaces v1 FireAimJoystickUI (pure rate stick).
    /// - Touch down = start firing immediately (unless blocked by ladder / mortar / freeze)
    /// - Drag aim = 1:1 camera rotation in reference px (no smoothing/lag)
    /// - Edge turn = smooth quadratic spin when thumb pulls past edgeStart; origin drags along past edgeFull
    /// - Zero GC per frame; disables uGUI drag threshold; guards against stuck pointers
    /// </summary>
    public class AimStickUI : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private AimStickKind kind = AimStickKind.Fire;
        [SerializeField] private MobileControlsSettings settings;

        private RectTransform selfRect;
        private Canvas rootCanvas;
        private CanvasGroup canvasGroup;
        private MobileActionButton actionButton;
        private UITheme theme;

        // Visual overlay elements (centered on touch origin, zero GC updates)
        private RectTransform overlayRoot;
        private CanvasGroup overlayGroup;
        private RectTransform innerRingRect;
        private Image innerRingImage;
        private RectTransform outerRingRect;
        private Image outerRingImage;
        private RectTransform connectLineRect;
        private RectTransform knobRect;
        private RectTransform turnChevronRect;
        private Image turnChevronImage;

        // Button weapon silhouette & special ammo readout
        private Image weaponIconImage;
        private TMP_Text ammoLabelText;
        private WeaponType lastWeaponType = (WeaponType)(-1);
        private int lastShownAmmo = int.MinValue;
        private bool lastAmmoLow;
        private bool lastMortarMode;
        private bool overlayBuilt;

        // Grenade cancel chip (7.7)
        private RectTransform cancelChipRect;
        private Image cancelChipImage;
        private bool grenadeCancelHovered;
        private float grenadePressElapsed;
        private Vector2 grenadeDownRefPos;
        private bool grenadeArcShown;
        private bool isDisabledForState;

        // Pointer tracking
        private int activePointerId = int.MinValue;
        private int activeTouchId = -1;
        private bool activeIsTouch;
        private Vector2 touchOriginRefPx;
        private Vector2 currentThumbRefPx;
        private bool isFireBlocked;
        private bool isMortarMode;

        // Shot pulse (zero GC timer in Update)
        private float shotPulseTimer = -1f;
        private Vector3 baseScale = Vector3.one;

        // Cached colors
        private Color accentColor = new Color(1f, 0.79f, 0.24f, 1f);
        private Color dangerColor = new Color(1f, 0.30f, 0.37f, 1f);
        private Color textColor = Color.white;

        public AimStickKind Kind
        {
            get => kind;
            set => kind = value;
        }

        public bool IsHeld => activePointerId != int.MinValue;

        private void Awake()
        {
            selfRect = transform as RectTransform;
            rootCanvas = GetComponentInParent<Canvas>();
            canvasGroup = GetComponent<CanvasGroup>();
            actionButton = GetComponent<MobileActionButton>();
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            theme = UITheme.LoadFallback();
            if (theme != null)
            {
                accentColor = theme.accent;
                dangerColor = theme.danger;
                textColor = theme.text;
            }

            if (actionButton != null)
            {
                actionButton.ExternalPointerControl = true;
            }

            BuildOverlay();
            CacheWeaponAndAmmoElements();
            ResetVisual();
        }

        private void OnEnable()
        {
            if (actionButton != null)
            {
                actionButton.ExternalPointerControl = true;
            }
            baseScale = transform.localScale;
            MobileInputState.OnReleaseAllRequested += HandleForceRelease;
            MobileInputState.OnLocalWeaponFired += HandleLocalWeaponFired;
            SettingsStore.OnSettingsChanged += HandleSettingsChanged;
            ResetVisual();
        }

        private void OnDisable()
        {
            MobileInputState.OnReleaseAllRequested -= HandleForceRelease;
            MobileInputState.OnLocalWeaponFired -= HandleLocalWeaponFired;
            SettingsStore.OnSettingsChanged -= HandleSettingsChanged;
            ReleaseStick();
            if (selfRect != null) selfRect.localScale = baseScale;
            ResetVisual();
        }

        public void SetBaseScale(Vector3 scale)
        {
            baseScale = scale;
            if (shotPulseTimer < 0f && selfRect != null)
            {
                selfRect.localScale = baseScale;
            }
        }

        public void SetState(bool fireBlocked, bool mortarMode, WeaponLoadout loadout)
        {
            isFireBlocked = fireBlocked;
            isMortarMode = mortarMode;

            if (kind == AimStickKind.Fire)
            {
                if (activePointerId != int.MinValue && fireBlocked)
                {
                    // Ladder / match freeze: keep aiming, stop firing on the same frame
                    MobileInputState.SetFirePressed(false);
                }

                if (activePointerId == int.MinValue)
                {
                    ApplyRestAlpha();
                }

                UpdateWeaponAndAmmoVisual(loadout, mortarMode);
            }
        }

        public void SetGrenadeState(bool canThrow, int grenadeCount)
        {
            isDisabledForState = !canThrow;
            if (actionButton != null)
            {
                actionButton.SetInteractable(canThrow);
                actionButton.SetLocked(!canThrow);
                actionButton.SetLabel(grenadeCount > 0 ? $"{grenadeCount}" : "0");
            }
            if (activePointerId == int.MinValue)
            {
                ApplyRestAlpha();
            }
            else if (!canThrow)
            {
                MobileInputState.CancelGrenade();
                ReleaseStick(cancelled: true);
                ResetVisual();
            }
        }

        private void HandleSettingsChanged()
        {
            if (activePointerId == int.MinValue)
            {
                ApplyRestAlpha();
            }
        }

        private void HandleLocalWeaponFired()
        {
            if (kind != AimStickKind.Fire || isMortarMode) return;
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            if (shotPulseTimer < 0f && selfRect != null && !MobileInputState.IsEditingLayout)
            {
                baseScale = selfRect.localScale;
            }
            shotPulseTimer = 0f;
        }

        private void Update()
        {
            // Grenade hold-to-aim timer (7.7)
            if (kind == AimStickKind.Grenade && activePointerId != int.MinValue && !grenadeArcShown)
            {
                grenadePressElapsed += Time.unscaledDeltaTime;
                float tapTime = settings != null ? settings.grenadeQuickTapSeconds : 0.18f;
                if (grenadePressElapsed >= tapTime)
                {
                    grenadeArcShown = true;
                    MobileInputState.SetGrenadeState(true, true);
                    ShowCancelChip(true);
                }
            }

            // Stuck-input guard (UI_DESIGN.md 7.8)
            if (activePointerId != int.MinValue && !MobileInputState.IsPointerStillPressed(activeIsTouch, activeTouchId))
            {
                ReleaseStick(cancelled: kind == AimStickKind.Grenade && grenadeCancelHovered);
                ResetVisual();
            }

            // Zero-GC shot pulse: 1.0 -> 1.06 -> 1.0 over 0.08s
            if (shotPulseTimer >= 0f && selfRect != null && !MobileInputState.IsEditingLayout)
            {
                float dur = settings != null ? Mathf.Max(0.02f, settings.shotPulseSeconds) : 0.08f;
                float peak = settings != null ? settings.shotPulseScale : 1.06f;
                shotPulseTimer += Time.unscaledDeltaTime;
                if (shotPulseTimer >= dur)
                {
                    shotPulseTimer = -1f;
                    selfRect.localScale = baseScale;
                }
                else
                {
                    float half = dur * 0.5f;
                    float factor = shotPulseTimer <= half
                        ? Mathf.Lerp(1f, peak, shotPulseTimer / half)
                        : Mathf.Lerp(peak, 1f, (shotPulseTimer - half) / half);
                    selfRect.localScale = baseScale * factor;
                }
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (activePointerId != int.MinValue) return;
            if (actionButton != null && !actionButton.IsInteractable) return;

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            baseScale = transform.localScale;

            activePointerId = eventData.pointerId;
            MobileInputState.CapturePointerInfo(eventData, out activeIsTouch, out activeTouchId);

            Vector2 localPt = ScreenToRefLocal(eventData.position, eventData.pressEventCamera);
            touchOriginRefPx = localPt;
            currentThumbRefPx = localPt;

            if (kind == AimStickKind.Grenade)
            {
                grenadePressElapsed = 0f;
                grenadeDownRefPos = localPt;
                grenadeArcShown = false;
                grenadeCancelHovered = false;
                MobileInputState.SetGrenadeState(true, false);
                MobileInputState.SetEdgeTurn(Vector2.zero);
                if (canvasGroup != null) canvasGroup.alpha = 1.0f;
                return;
            }

            if (!isFireBlocked)
            {
                MobileInputState.SetFirePressed(true);
            }
            MobileInputState.SetEdgeTurn(Vector2.zero);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = isFireBlocked ? GetDisabledAlpha() : 1.0f;
            }

            if (overlayRoot != null && !isMortarMode)
            {
                overlayRoot.anchoredPosition = UnscaleForOverlay(touchOriginRefPx);
                if (overlayGroup != null) overlayGroup.alpha = 1f;
                UpdateOverlayGeometry(Vector2.zero, 0f, Vector2.right, 0f);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId) return;

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();

            float scaleFactor = MobileInputState.GetCanvasScaleFactor(rootCanvas);
            Vector2 refDelta = eventData.delta / scaleFactor;

            if (isMortarMode && kind == AimStickKind.Fire)
            {
                // Mortar: drag moves reticle with existing 0.6x gain; no edge turn (7.8)
                MobileInputState.AddLookDelta(refDelta, 1.0f, fromFireOrGrenadeStick: false);
                MobileInputState.SetEdgeTurn(Vector2.zero);
                return;
            }

            if (kind == AimStickKind.Grenade)
            {
                currentThumbRefPx = ScreenToRefLocal(eventData.position, eventData.pressEventCamera);
                float moved = (currentThumbRefPx - grenadeDownRefPos).magnitude;
                float tapPx = settings != null ? settings.grenadeQuickTapMaxPx : 20f;
                if (!grenadeArcShown && moved >= tapPx)
                {
                    grenadeArcShown = true;
                    MobileInputState.SetGrenadeState(true, true);
                    ShowCancelChip(true);
                }

                if (grenadeArcShown && cancelChipRect != null)
                {
                    bool overCancel = RectTransformUtility.RectangleContainsScreenPoint(
                        cancelChipRect, eventData.position, eventData.pressEventCamera);
                    grenadeCancelHovered = overCancel;
                    if (cancelChipImage != null)
                    {
                        cancelChipImage.color = overCancel
                            ? dangerColor
                            : new Color(dangerColor.r, dangerColor.g, dangerColor.b, 0.82f);
                    }
                    cancelChipRect.localScale = overCancel ? Vector3.one * 1.15f : Vector3.one;
                }
            }

            // A. Linear 1:1 drag aim (precision), multiplied by fireDragMul (7.4)
            MobileInputState.AddLookDelta(refDelta * settings.fireDragMul, 1.0f, fromFireOrGrenadeStick: true);

            // B. Edge turn (big turns) relative to touch origin, in true reference px
            currentThumbRefPx = ScreenToRefLocal(eventData.position, eventData.pressEventCamera);
            Vector2 d = currentThumbRefPx - touchOriginRefPx;
            float r = d.magnitude;
            float edgeStart = Mathf.Max(10f, settings.edgeStart);
            float edgeFull = Mathf.Max(edgeStart + 10f, settings.edgeFull);

            // Drag origin along so r never exceeds edgeFull (immediate slowdown on pullback)
            if (r > edgeFull && r > 0.001f)
            {
                Vector2 dir = d / r;
                touchOriginRefPx = currentThumbRefPx - dir * edgeFull;
                d = currentThumbRefPx - touchOriginRefPx;
                r = edgeFull;
            }

            float t = 0f;
            Vector2 edgeDir = r > 0.001f ? d / r : Vector2.right;
            if (r > edgeStart)
            {
                t = Mathf.Clamp01((r - edgeStart) / (edgeFull - edgeStart));
                float tSq = t * t;
                SettingsStore.EnsureLoaded();
                float userTurn = SettingsStore.TouchTurnSpeed;

                float yawRate = edgeDir.x * settings.edgeYawMax * tSq * userTurn;
                float pitchThresh = settings.edgePitchVerticalThreshold;
                float absDirY = Mathf.Abs(edgeDir.y);
                float pitchFactor = absDirY > pitchThresh
                    ? (absDirY - pitchThresh) / Mathf.Max(0.01f, 1f - pitchThresh)
                    : 0f;
                float pitchRate = Mathf.Sign(edgeDir.y) * pitchFactor * settings.edgePitchMax * tSq * userTurn;

                MobileInputState.SetEdgeTurn(new Vector2(yawRate, pitchRate));
            }
            else
            {
                MobileInputState.SetEdgeTurn(Vector2.zero);
            }

            if (overlayRoot != null)
            {
                overlayRoot.anchoredPosition = UnscaleForOverlay(touchOriginRefPx);
                UpdateOverlayGeometry(d, r, edgeDir, t);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            bool cancel = kind == AimStickKind.Grenade && grenadeCancelHovered;
            ReleaseStick(cancelled: cancel);
            ResetVisual();
        }

        private void HandleForceRelease()
        {
            if (activePointerId != int.MinValue)
            {
                ReleaseStick(cancelled: kind == AimStickKind.Grenade);
                ResetVisual();
            }
        }

        private void ReleaseStick(bool cancelled = false)
        {
            bool wasGrenade = kind == AimStickKind.Grenade && activePointerId != int.MinValue;
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
            grenadeArcShown = false;
            grenadeCancelHovered = false;
            ShowCancelChip(false);

            if (wasGrenade)
            {
                if (cancelled) MobileInputState.CancelGrenade();
                else MobileInputState.SetGrenadeState(false, false);
            }
            else if (kind == AimStickKind.Fire)
            {
                // Same-frame release for both firing and edge turn (7.4)
                MobileInputState.SetFirePressed(false);
            }
            MobileInputState.SetEdgeTurn(Vector2.zero);
        }

        private Vector2 ScreenToRefLocal(Vector2 screenPos, Camera eventCamera)
        {
            if (selfRect == null) return Vector2.zero;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(selfRect, screenPos, eventCamera, out Vector2 localPt))
            {
                float s = Mathf.Max(0.5f, Mathf.Abs(selfRect.localScale.x));
                return localPt * s;
            }
            return Vector2.zero;
        }

        private Vector2 UnscaleForOverlay(Vector2 refPxPos)
        {
            if (selfRect == null) return refPxPos;
            float s = Mathf.Max(0.5f, Mathf.Abs(selfRect.localScale.x));
            return refPxPos / s;
        }

        private void ResetVisual()
        {
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
            if (connectLineRect != null) connectLineRect.sizeDelta = new Vector2(0f, 4f);
            if (turnChevronImage != null) turnChevronImage.enabled = false;
            ShowCancelChip(false);
            ApplyRestAlpha();
        }

        private void ApplyRestAlpha()
        {
            if (canvasGroup == null || MobileInputState.IsEditingLayout) return;
            bool dimmed = (kind == AimStickKind.Fire && isFireBlocked)
                || (kind == AimStickKind.Grenade && isDisabledForState);
            canvasGroup.alpha = dimmed ? GetDisabledAlpha() : SettingsStore.ControlsOpacity;
        }

        private void ShowCancelChip(bool visible)
        {
            if (cancelChipRect != null && cancelChipRect.gameObject.activeSelf != visible)
            {
                cancelChipRect.gameObject.SetActive(visible);
                if (!visible) cancelChipRect.localScale = Vector3.one;
            }
        }

        private float GetDisabledAlpha()
        {
            float ratio = settings != null ? settings.disabledAlphaRatio : 0.25f;
            return SettingsStore.ControlsOpacity * ratio;
        }

        private void UpdateOverlayGeometry(Vector2 dragRefPx, float dragDistRefPx, Vector2 dragDir, float edgeT)
        {
            float selfScale = selfRect != null ? Mathf.Max(0.5f, Mathf.Abs(selfRect.localScale.x)) : 1f;
            float invScale = 1f / selfScale;
            Vector2 knobPos = dragRefPx * invScale;

            if (knobRect != null)
            {
                knobRect.anchoredPosition = knobPos;
            }

            if (connectLineRect != null)
            {
                float len = dragDistRefPx * invScale;
                connectLineRect.sizeDelta = new Vector2(len, 4f);
                connectLineRect.anchoredPosition = knobPos * 0.5f;
                float angle = Mathf.Atan2(dragDir.y, dragDir.x) * Mathf.Rad2Deg;
                connectLineRect.localEulerAngles = new Vector3(0f, 0f, angle);
            }

            if (outerRingImage != null)
            {
                float restA = settings != null ? settings.edgeOuterRingRestAlpha : 0.40f;
                float fullA = settings != null ? settings.edgeOuterRingFullAlpha : 1.00f;
                float a = edgeT > 0.001f ? Mathf.Lerp(restA, fullA, edgeT) : restA;
                Color c = accentColor;
                c.a = a;
                outerRingImage.color = c;
            }

            if (turnChevronRect != null && turnChevronImage != null)
            {
                bool showChevron = edgeT > 0.001f;
                turnChevronImage.enabled = showChevron;
                if (showChevron)
                {
                    float edgeFull = settings != null ? settings.edgeFull : 170f;
                    turnChevronRect.anchoredPosition = dragDir * ((edgeFull + 18f) * invScale);
                    float angle = Mathf.Atan2(dragDir.y, dragDir.x) * Mathf.Rad2Deg - 90f;
                    turnChevronRect.localEulerAngles = new Vector3(0f, 0f, angle);
                    Color c = accentColor;
                    c.a = Mathf.Lerp(0.5f, 1f, edgeT);
                    turnChevronImage.color = c;
                }
            }
        }

        private void CacheWeaponAndAmmoElements()
        {
            if (selfRect == null) return;
            if (kind == AimStickKind.Grenade)
            {
                BuildCancelChip();
                return;
            }

            Transform iconTf = transform.Find("Icon");
            if (iconTf != null) weaponIconImage = iconTf.GetComponent<Image>();

            Transform ammoTf = transform.Find("AmmoLabel");
            if (ammoTf != null)
            {
                ammoLabelText = ammoTf.GetComponent<TMP_Text>();
                return;
            }

            // Create compact special-weapon ammo readout under the icon (7.4)
            var labelGo = new GameObject("AmmoLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(transform, false);
            var rt = labelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -54f);
            rt.sizeDelta = new Vector2(120f, 44f);

            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.bodyExtraBoldFont != null) tmp.font = theme.bodyExtraBoldFont;
            if (theme != null && theme.bodyExtraBoldOutlineMaterial != null) tmp.fontSharedMaterial = theme.bodyExtraBoldOutlineMaterial;
            tmp.fontSize = 32f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.raycastTarget = false;
            tmp.text = string.Empty;
            ammoLabelText = tmp;
        }

        private void UpdateWeaponAndAmmoVisual(WeaponLoadout loadout, bool mortarMode)
        {
            if (loadout == null) return;

            WeaponType wt = loadout.CurrentWeaponType;
            if (wt != lastWeaponType || mortarMode != lastMortarMode)
            {
                lastWeaponType = wt;
                lastMortarMode = mortarMode;
                if (weaponIconImage != null && theme != null && !mortarMode)
                {
                    Sprite s = theme.GetWeaponSprite(wt);
                    if (s != null)
                    {
                        weaponIconImage.sprite = s;
                        weaponIconImage.enabled = true;
                    }
                }
            }

            if (ammoLabelText == null) return;

            bool hasFiniteAmmo = !mortarMode && loadout.ActiveSlot == WeaponLoadout.SlotSpecial && loadout.SpecialMaxAmmo > 0;
            int ammo = hasFiniteAmmo ? loadout.SpecialAmmo : -1;
            bool low = hasFiniteAmmo && ammo <= Mathf.CeilToInt(loadout.SpecialMaxAmmo * 0.25f);

            if (ammo != lastShownAmmo || low != lastAmmoLow)
            {
                lastShownAmmo = ammo;
                lastAmmoLow = low;
                if (!hasFiniteAmmo)
                {
                    ammoLabelText.text = string.Empty;
                }
                else
                {
                    ammoLabelText.SetText("{0}", ammo);
                    ammoLabelText.color = low ? dangerColor : textColor;
                }
            }
        }

        private void BuildCancelChip()
        {
            if (cancelChipRect != null || selfRect == null) return;

            Transform existing = transform.Find("GrenadeCancelChip");
            if (existing != null)
            {
                cancelChipRect = existing as RectTransform;
                cancelChipImage = existing.GetComponent<Image>();
                return;
            }

            float offsetY = settings != null ? settings.grenadeCancelOffsetY : 170f;
            float size = settings != null ? settings.grenadeCancelChipSize : 120f;
            Sprite circleSprite = theme != null ? theme.circleSprite : null;
            Sprite crossSprite = theme != null ? theme.crossSprite : null;

            var go = new GameObject("GrenadeCancelChip", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            cancelChipRect = go.GetComponent<RectTransform>();
            cancelChipRect.anchorMin = new Vector2(0.5f, 0.5f);
            cancelChipRect.anchorMax = new Vector2(0.5f, 0.5f);
            cancelChipRect.pivot = new Vector2(0.5f, 0.5f);
            cancelChipRect.anchoredPosition = new Vector2(0f, offsetY);
            cancelChipRect.sizeDelta = new Vector2(size, size);

            cancelChipImage = go.GetComponent<Image>();
            cancelChipImage.sprite = circleSprite;
            cancelChipImage.color = new Color(dangerColor.r, dangerColor.g, dangerColor.b, 0.85f);
            cancelChipImage.raycastTarget = false;

            var iconGo = new GameObject("X", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cancelChipRect, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(size * 0.45f, size * 0.45f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = crossSprite;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;
            go.SetActive(false);
        }

        private void BuildOverlay()
        {
            if (overlayBuilt || selfRect == null) return;
            overlayBuilt = true;

            // Remove old v1 FireAimRing if it exists
            Transform oldRing = transform.Find("FireAimRing");
            if (oldRing != null) Destroy(oldRing.gameObject);

            Transform existing = transform.Find("AimStickOverlay");
            if (existing != null)
            {
                overlayRoot = existing as RectTransform;
                overlayGroup = existing.GetComponent<CanvasGroup>();
                return;
            }

            Sprite ringSprite = theme != null ? theme.ringSprite : null;
            Sprite circleSprite = theme != null ? theme.circleSprite : null;
            Sprite arrowSprite = theme != null && theme.arrowSprite != null ? theme.arrowSprite : (theme != null ? theme.triangleSprite : null);
            float edgeStart = settings != null ? settings.edgeStart : 90f;
            float edgeFull = settings != null ? settings.edgeFull : 170f;
            float knobSize = settings != null ? settings.fireKnobSize : 72f;
            float innerAlpha = settings != null ? settings.edgeInnerRingAlpha : 0.35f;
            float outerAlpha = settings != null ? settings.edgeOuterRingRestAlpha : 0.40f;

            var rootGo = new GameObject("AimStickOverlay", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(transform, false);
            overlayRoot = rootGo.GetComponent<RectTransform>();
            overlayRoot.anchorMin = new Vector2(0.5f, 0.5f);
            overlayRoot.anchorMax = new Vector2(0.5f, 0.5f);
            overlayRoot.anchoredPosition = Vector2.zero;
            overlayRoot.sizeDelta = Vector2.zero;

            overlayGroup = rootGo.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;
            overlayGroup.blocksRaycasts = false;
            overlayGroup.interactable = false;

            // Inner ring (radius edgeStart, white 35%)
            var innerGo = new GameObject("InnerRing", typeof(RectTransform), typeof(Image));
            innerGo.transform.SetParent(overlayRoot, false);
            innerRingRect = innerGo.GetComponent<RectTransform>();
            innerRingRect.sizeDelta = new Vector2(edgeStart * 2f, edgeStart * 2f);
            innerRingImage = innerGo.GetComponent<Image>();
            innerRingImage.sprite = ringSprite != null ? ringSprite : circleSprite;
            innerRingImage.color = new Color(1f, 1f, 1f, innerAlpha);
            innerRingImage.raycastTarget = false;

            // Outer ring (radius edgeFull, accent 70% -> 40%..100% with edgeT)
            var outerGo = new GameObject("OuterRing", typeof(RectTransform), typeof(Image));
            outerGo.transform.SetParent(overlayRoot, false);
            outerRingRect = outerGo.GetComponent<RectTransform>();
            outerRingRect.sizeDelta = new Vector2(edgeFull * 2f, edgeFull * 2f);
            outerRingImage = outerGo.GetComponent<Image>();
            outerRingImage.sprite = ringSprite != null ? ringSprite : circleSprite;
            outerRingImage.color = new Color(accentColor.r, accentColor.g, accentColor.b, outerAlpha);
            outerRingImage.raycastTarget = false;

            // Thin connecting line from touch origin to knob
            var lineGo = new GameObject("Line", typeof(RectTransform), typeof(Image));
            lineGo.transform.SetParent(overlayRoot, false);
            connectLineRect = lineGo.GetComponent<RectTransform>();
            connectLineRect.sizeDelta = new Vector2(0f, 4f);
            var lineImg = lineGo.GetComponent<Image>();
            lineImg.color = new Color(1f, 1f, 1f, 0.55f);
            lineImg.raycastTarget = false;

            // 72 px knob under thumb
            var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(overlayRoot, false);
            knobRect = knobGo.GetComponent<RectTransform>();
            knobRect.sizeDelta = new Vector2(knobSize, knobSize);
            var knobImg = knobGo.GetComponent<Image>();
            knobImg.sprite = circleSprite;
            knobImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.92f);
            knobImg.raycastTarget = false;

            // Direction chevron on outer ring while edge turning
            var chevGo = new GameObject("TurnChevron", typeof(RectTransform), typeof(Image));
            chevGo.transform.SetParent(overlayRoot, false);
            turnChevronRect = chevGo.GetComponent<RectTransform>();
            turnChevronRect.sizeDelta = new Vector2(40f, 40f);
            turnChevronImage = chevGo.GetComponent<Image>();
            turnChevronImage.sprite = arrowSprite;
            turnChevronImage.color = accentColor;
            turnChevronImage.raycastTarget = false;
            turnChevronImage.enabled = false;
        }
    }
}
