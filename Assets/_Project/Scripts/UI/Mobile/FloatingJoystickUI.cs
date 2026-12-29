using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Virtual movement joystick (UI_DESIGN.md section 7.3):
    /// - Floating (default) or Fixed mode from SettingsStore.MoveStick
    /// - Arcade full walk speed past deadZone (no analog creep)
    /// - Auto-sprint at >= sprintStartThreshold with hysteresis down to sprintStopThreshold
    /// - Base follows thumb past max travel (clamped inside move zone)
    /// - Cardinal axis snap (+/-8 deg)
    /// - Smooth 0.12s return to home ghost on release
    /// - Disables uGUI drag threshold and guards against stuck pointers
    /// </summary>
    public class FloatingJoystickUI : MonoBehaviour,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Settings & References")]
        [SerializeField] private MobileControlsSettings settings;
        [SerializeField] private RectTransform touchZone;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private CanvasGroup joystickVisualGroup;
        [SerializeField] private Image handleImage;

        private int activePointerId = int.MinValue;
        private int activeTouchId = -1;
        private bool activeIsTouch;

        private Vector2 originAnchoredPos;
        private Vector2 homeAnchoredPos;
        private bool homeCaptured;
        private bool isSprinting;

        private float returnTimer;
        private bool returningHome;
        private Vector2 returnStartPos;
        private float returnStartAlpha;

        private Color handleDefaultColor = Color.white;
        private Color accentColor = new Color(1f, 0.79f, 0.24f, 1f);
        private RectTransform sprintChevron;
        private Image sprintChevronImage;
        private bool chevronBuilt;

        public RectTransform JoystickBase => joystickBase;

        private void Awake()
        {
            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            if (touchZone == null) touchZone = transform as RectTransform;
            if (handleImage == null && joystickHandle != null)
            {
                handleImage = joystickHandle.GetComponent<Image>();
            }
            if (handleImage != null) handleDefaultColor = handleImage.color;

            UITheme theme = UITheme.LoadFallback();
            if (theme != null) accentColor = theme.accent;

            BuildSprintChevron();
            CaptureHomePosition();
            ResetVisualInstant();
        }

        private void OnEnable()
        {
            MobileInputState.OnReleaseAllRequested += HandleForceRelease;
            SettingsStore.OnSettingsChanged += HandleSettingsChanged;
        }

        private void OnDisable()
        {
            MobileInputState.OnReleaseAllRequested -= HandleForceRelease;
            SettingsStore.OnSettingsChanged -= HandleSettingsChanged;
            ForceReleaseAndClear();
            ResetVisualInstant();
        }

        private void BuildSprintChevron()
        {
            if (chevronBuilt || joystickBase == null) return;
            chevronBuilt = true;

            Transform existing = joystickBase.Find("SprintChevron");
            if (existing != null)
            {
                sprintChevron = existing as RectTransform;
                sprintChevronImage = existing.GetComponent<Image>();
                return;
            }

            UITheme theme = UITheme.LoadFallback();
            var go = new GameObject("SprintChevron", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(joystickBase, false);
            sprintChevron = go.GetComponent<RectTransform>();
            sprintChevron.anchorMin = new Vector2(0.5f, 0.5f);
            sprintChevron.anchorMax = new Vector2(0.5f, 0.5f);
            sprintChevron.sizeDelta = new Vector2(44f, 44f);
            sprintChevron.anchoredPosition = Vector2.zero;

            sprintChevronImage = go.GetComponent<Image>();
            sprintChevronImage.sprite = theme != null && theme.arrowSprite != null
                ? theme.arrowSprite
                : (theme != null ? theme.triangleSprite : null);
            sprintChevronImage.color = accentColor;
            sprintChevronImage.raycastTarget = false;
            sprintChevronImage.enabled = false;
            go.SetActive(false);
        }

        private void CaptureHomePosition()
        {
            if (homeCaptured || joystickBase == null) return;
            homeCaptured = true;
            homeAnchoredPos = joystickBase.anchoredPosition;
        }

        public void SetHomePosition(Vector2 anchoredPos)
        {
            homeCaptured = true;
            homeAnchoredPos = anchoredPos;
            if (joystickBase != null && activePointerId == int.MinValue)
            {
                joystickBase.anchoredPosition = homeAnchoredPos;
            }
        }

        public void RefreshHomeVisual()
        {
            if (joystickBase != null && activePointerId == int.MinValue)
            {
                homeAnchoredPos = joystickBase.anchoredPosition;
            }
            UpdateIdleVisualAlpha();
        }

        private void HandleSettingsChanged()
        {
            if (activePointerId == int.MinValue && !returningHome)
            {
                UpdateIdleVisualAlpha();
            }
        }

        private void Update()
        {
            // Zero-GC stuck-input guard (UI_DESIGN.md 7.8)
            if (activePointerId != int.MinValue && !MobileInputState.IsPointerStillPressed(activeIsTouch, activeTouchId))
            {
                ReleasePointer(startFade: true);
            }

            if (returningHome && joystickBase != null)
            {
                float fadeDur = settings != null ? Mathf.Max(0.01f, settings.moveHomeFadeSeconds) : 0.12f;
                returnTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(returnTimer / fadeDur);
                float eased = 1f - (1f - t) * (1f - t);

                joystickBase.anchoredPosition = Vector2.LerpUnclamped(returnStartPos, homeAnchoredPos, eased);
                if (joystickVisualGroup != null)
                {
                    joystickVisualGroup.alpha = Mathf.Lerp(returnStartAlpha, GetGhostAlpha(), eased);
                }

                if (t >= 1f)
                {
                    returningHome = false;
                    joystickBase.anchoredPosition = homeAnchoredPos;
                    UpdateIdleVisualAlpha();
                }
            }
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // Eliminates uGUI's default 10 px dead start on stick touches (UI_DESIGN.md 7.3)
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (activePointerId != int.MinValue) return;

            activePointerId = eventData.pointerId;
            MobileInputState.CapturePointerInfo(eventData, out activeIsTouch, out activeTouchId);
            returningHome = false;
            isSprinting = false;

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            SettingsStore.EnsureLoaded();

            bool isFixed = SettingsStore.MoveStick == MoveStickMode.Fixed;
            if (isFixed)
            {
                originAnchoredPos = homeAnchoredPos;
                if (joystickBase != null)
                {
                    joystickBase.anchoredPosition = homeAnchoredPos;
                }
            }
            else if (touchZone != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                originAnchoredPos = ClampAnchoredOriginInsideZone(LocalToBaseAnchored(localPoint));
                if (joystickBase != null)
                {
                    joystickBase.anchoredPosition = originAnchoredPos;
                }
            }

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            if (joystickVisualGroup != null)
            {
                joystickVisualGroup.alpha = 1f;
            }

            UpdateSprintVisual(false, Vector2.up);

            if (isFixed)
            {
                ProcessDragPosition(eventData);
            }
            else
            {
                MobileInputState.SetMoveVector(Vector2.zero);
                MobileInputState.SetSprintHeld(false);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (MobileInputState.IsEditingLayout) return;
            if (eventData.pointerId != activePointerId || touchZone == null) return;
            ProcessDragPosition(eventData);
        }

        private void ProcessDragPosition(PointerEventData eventData)
        {
            if (touchZone == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    touchZone, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            if (settings == null) settings = MobileControlsSettings.LoadFallback();
            float baseScale = joystickBase != null ? Mathf.Max(0.5f, joystickBase.localScale.x) : 1f;
            float maxTravel = (settings != null ? settings.moveMaxTravel : 100f) * baseScale;
            float deadZone = settings != null ? settings.moveDeadZone : 0.12f;
            float sprintOn = settings != null ? settings.sprintStartThreshold : 0.80f;
            float sprintOff = settings != null ? settings.sprintStopThreshold : 0.70f;
            float snapDeg = settings != null ? settings.axisSnapDegrees : 8f;

            Vector2 pointerAnchored = LocalToBaseAnchored(localPoint);
            Vector2 offset = pointerAnchored - originAnchoredPos;
            float dist = offset.magnitude;

            // Base follows thumb if pulled past max travel (only in Floating mode)
            bool isFixed = SettingsStore.MoveStick == MoveStickMode.Fixed;
            if (!isFixed && dist > maxTravel && dist > 0.001f)
            {
                Vector2 dir = offset / dist;
                Vector2 desiredOrigin = pointerAnchored - dir * maxTravel;
                originAnchoredPos = ClampAnchoredOriginInsideZone(desiredOrigin);
                if (joystickBase != null)
                {
                    joystickBase.anchoredPosition = originAnchoredPos;
                }
                offset = pointerAnchored - originAnchoredPos;
                dist = offset.magnitude;
            }

            Vector2 clamped = dist > maxTravel ? (offset / dist) * maxTravel : offset;
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = clamped / baseScale;
            }

            float deflection = Mathf.Clamp01(dist / Mathf.Max(1f, maxTravel));
            if (deflection < deadZone)
            {
                isSprinting = false;
                MobileInputState.SetMoveVector(Vector2.zero);
                MobileInputState.SetSprintHeld(false);
                UpdateSprintVisual(false, Vector2.up);
                return;
            }

            // Arcade rule: full walk speed immediately past dead zone (no analog creep)
            Vector2 moveDir = offset / Mathf.Max(0.0001f, dist);
            moveDir = SnapToCardinalAxis(moveDir, snapDeg);

            if (isSprinting)
            {
                if (deflection < sprintOff) isSprinting = false;
            }
            else if (deflection >= sprintOn)
            {
                isSprinting = true;
            }

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            bool carryingFlag = local != null && local.IsCarryingFlag;
            bool sprintActive = isSprinting && !carryingFlag;

            MobileInputState.SetMoveVector(moveDir);
            MobileInputState.SetSprintHeld(sprintActive);
            UpdateSprintVisual(sprintActive, moveDir);
        }

        private Vector2 LocalToBaseAnchored(Vector2 localPoint)
        {
            if (touchZone == null || joystickBase == null) return localPoint;
            Rect r = touchZone.rect;
            Vector2 anchorPosInZone = new Vector2(
                r.xMin + r.width * joystickBase.anchorMin.x,
                r.yMin + r.height * joystickBase.anchorMin.y);
            return localPoint - anchorPosInZone;
        }

        private Vector2 ClampAnchoredOriginInsideZone(Vector2 anchoredPos)
        {
            if (touchZone == null || joystickBase == null) return anchoredPos;
            Rect r = touchZone.rect;
            float baseScale = Mathf.Max(0.5f, joystickBase.localScale.x);
            float halfBase = ((settings != null ? settings.moveBaseSize : 240f) * 0.5f) * baseScale;
            Vector2 anchorPosInZone = new Vector2(
                r.xMin + r.width * joystickBase.anchorMin.x,
                r.yMin + r.height * joystickBase.anchorMin.y);

            float minX = (r.xMin + halfBase) - anchorPosInZone.x;
            float maxX = (r.xMax - halfBase) - anchorPosInZone.x;
            float minY = (r.yMin + halfBase) - anchorPosInZone.y;
            float maxY = (r.yMax - halfBase) - anchorPosInZone.y;

            if (minX <= maxX) anchoredPos.x = Mathf.Clamp(anchoredPos.x, minX, maxX);
            if (minY <= maxY) anchoredPos.y = Mathf.Clamp(anchoredPos.y, minY, maxY);
            return anchoredPos;
        }

        private static Vector2 SnapToCardinalAxis(Vector2 dir, float snapDegrees)
        {
            if (snapDegrees <= 0f) return dir;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float absAngle = Mathf.Abs(angle);

            if (absAngle <= snapDegrees) return Vector2.right;
            if (absAngle >= 180f - snapDegrees) return Vector2.left;
            if (Mathf.Abs(angle - 90f) <= snapDegrees) return Vector2.up;
            if (Mathf.Abs(angle + 90f) <= snapDegrees) return Vector2.down;
            return dir;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ReleasePointer(startFade: true);
        }

        private void HandleForceRelease()
        {
            if (activePointerId != int.MinValue)
            {
                ReleasePointer(startFade: false);
            }
            else
            {
                isSprinting = false;
                UpdateSprintVisual(false, Vector2.up);
            }
        }

        private void ForceReleaseAndClear()
        {
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
            isSprinting = false;
            returningHome = false;
            MobileInputState.SetMoveVector(Vector2.zero);
            MobileInputState.SetSprintHeld(false);
        }

        private void ReleasePointer(bool startFade)
        {
            activePointerId = int.MinValue;
            activeTouchId = -1;
            activeIsTouch = false;
            isSprinting = false;

            MobileInputState.SetMoveVector(Vector2.zero);
            MobileInputState.SetSprintHeld(false);
            UpdateSprintVisual(false, Vector2.up);

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            if (startFade && joystickBase != null && homeCaptured)
            {
                returningHome = true;
                returnTimer = 0f;
                returnStartPos = joystickBase.anchoredPosition;
                returnStartAlpha = joystickVisualGroup != null ? joystickVisualGroup.alpha : 1f;
            }
            else
            {
                ResetVisualInstant();
            }
        }

        private void UpdateSprintVisual(bool sprinting, Vector2 moveDir)
        {
            if (handleImage != null)
            {
                handleImage.color = sprinting ? accentColor : handleDefaultColor;
            }

            if (sprintChevron != null && sprintChevronImage != null)
            {
                if (sprintChevron.gameObject.activeSelf != sprinting)
                {
                    sprintChevron.gameObject.SetActive(sprinting);
                }
                sprintChevronImage.enabled = sprinting;
                if (sprinting)
                {
                    float ringRadius = (settings != null ? settings.moveBaseSize : 240f) * 0.5f + 16f;
                    sprintChevron.anchoredPosition = moveDir * ringRadius;
                    float deg = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg - 90f;
                    sprintChevron.localEulerAngles = new Vector3(0f, 0f, deg);
                }
            }
        }

        private void ResetVisualInstant()
        {
            returningHome = false;
            if (joystickBase != null && homeCaptured)
            {
                joystickBase.anchoredPosition = homeAnchoredPos;
            }
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }
            UpdateSprintVisual(false, Vector2.up);
            UpdateIdleVisualAlpha();
        }

        private float GetGhostAlpha()
        {
            float baseOpacity = SettingsStore.ControlsOpacity;
            float ratio = settings != null ? settings.moveGhostAlphaRatio : 0.5f;
            return baseOpacity * ratio;
        }

        private void UpdateIdleVisualAlpha()
        {
            if (joystickVisualGroup != null && !MobileInputState.IsEditingLayout)
            {
                joystickVisualGroup.alpha = GetGhostAlpha();
            }
        }
    }
}
