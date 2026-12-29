using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace FlagBandits.UI
{
    /// <summary>
    /// Static input bridge populated by MobileControlsUI (joystick, touch-look, aim stick, action buttons)
    /// and consumed by PlayerMovement, ThirdPersonCamera, PlayerShooter, WeaponLoadout,
    /// NetworkDoor, and NetworkMortar. Keeps gameplay decoupled from UI prefabs.
    ///
    /// Units (UI_DESIGN.md 7.4 / 7.14):
    /// - LookDelta: reference px (screen delta divided by canvas.scaleFactor)
    /// - LookAccelFactor: max acceleration multiplier applied by Look Zone this frame (1.0 for fire/grenade drag)
    /// - EdgeTurn: signed angular rate in deg/sec (X = yaw, Y = pitch up; Invert Y applied by camera)
    /// </summary>
    public static class MobileInputState
    {
        private static Vector2 moveVector;
        private static bool sprintHeld;

        private static Vector2 pendingLookDelta;
        private static float pendingLookDragGain = 1.0f;
        private static bool pendingLookFromFireStick;
        private static Vector2 edgeTurn;

        private static bool isFirePressed;
        private static bool fireJustPressed;
        private static bool jumpJustPressed;
        private static bool reloadJustPressed;
        private static bool swapJustPressed;
        private static bool contextJustPressed;

        private static bool isGrenadeHeld;
        private static bool isGrenadeAiming;
        private static bool grenadeJustReleased;
        private static bool grenadeJustCancelled;

        public static bool ForceShowForTesting { get; set; }
        public static bool TouchInputDetected { get; private set; }
        public static bool IsEditingLayout { get; set; }

        public static bool ShouldShowTouchControls =>
            Application.isMobilePlatform || ForceShowForTesting || TouchInputDetected;

        public static Vector2 MoveVector => moveVector;
        public static bool SprintHeld => sprintHeld;
        public static Vector2 EdgeTurn => edgeTurn;
        public static bool IsFirePressed => isFirePressed;
        public static bool IsGrenadeHeld => isGrenadeHeld;
        public static bool IsGrenadeAiming => isGrenadeAiming;

        public static event Action OnLocalWeaponFired;
        public static event Action OnReleaseAllRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ForceShowForTesting = false;
            TouchInputDetected = false;
            IsEditingLayout = false;
            OnLocalWeaponFired = null;
            OnReleaseAllRequested = null;
            ReleaseAll();
        }

        public static void MarkTouchDetected()
        {
            TouchInputDetected = true;
        }

        public static void NotifyLocalWeaponFired()
        {
            OnLocalWeaponFired?.Invoke();
        }

        public static void SetMoveVector(Vector2 value)
        {
            moveVector = Vector2.ClampMagnitude(value, 1f);
        }

        public static void SetSprintHeld(bool held)
        {
            sprintHeld = held;
        }

        public static void SetEdgeTurn(Vector2 degPerSec)
        {
            edgeTurn = degPerSec;
        }

        /// <summary>
        /// Adds a touch look delta already converted to reference pixels.
        /// dragGain multiplies only the look-zone flick acceleration (1.0 for linear fire/grenade drag).
        /// </summary>
        public static void AddLookDelta(Vector2 refPxDelta, float dragGain = 1.0f, bool fromFireOrGrenadeStick = false)
        {
            pendingLookDelta += refPxDelta * dragGain;
            pendingLookDragGain = dragGain;
            if (fromFireOrGrenadeStick) pendingLookFromFireStick = true;
        }

        public static Vector2 ConsumeLookDelta()
        {
            Vector2 delta = pendingLookDelta;
            pendingLookDelta = Vector2.zero;
            pendingLookDragGain = 1.0f;
            pendingLookFromFireStick = false;
            return delta;
        }

        public static Vector2 ConsumeLookDelta(out bool fromFireOrGrenadeStick)
        {
            fromFireOrGrenadeStick = pendingLookFromFireStick;
            return ConsumeLookDelta();
        }

        public static void SetFirePressed(bool pressed)
        {
            if (pressed && !isFirePressed)
            {
                fireJustPressed = true;
            }
            isFirePressed = pressed;
        }

        public static bool ConsumeFireJustPressed()
        {
            if (!fireJustPressed) return false;
            fireJustPressed = false;
            return true;
        }

        public static void TriggerJumpPressed()
        {
            jumpJustPressed = true;
        }

        public static bool ConsumeJumpPressed()
        {
            if (!jumpJustPressed) return false;
            jumpJustPressed = false;
            return true;
        }

        public static void TriggerReloadPressed()
        {
            reloadJustPressed = true;
        }

        public static bool ConsumeReloadPressed()
        {
            if (!reloadJustPressed) return false;
            reloadJustPressed = false;
            return true;
        }

        public static void TriggerSwapPressed()
        {
            swapJustPressed = true;
        }

        public static bool ConsumeSwapPressed()
        {
            if (!swapJustPressed) return false;
            swapJustPressed = false;
            return true;
        }

        public static void TriggerContextPressed()
        {
            contextJustPressed = true;
        }

        public static bool ConsumeContextPressed()
        {
            if (!contextJustPressed) return false;
            contextJustPressed = false;
            return true;
        }

        public static bool PeekContextPressed()
        {
            return contextJustPressed;
        }

        public static void SetGrenadeState(bool held, bool aiming)
        {
            if (!held && isGrenadeHeld)
            {
                grenadeJustReleased = true;
            }
            isGrenadeHeld = held;
            isGrenadeAiming = held && aiming;
        }

        public static void CancelGrenade()
        {
            if (isGrenadeHeld)
            {
                grenadeJustCancelled = true;
            }
            isGrenadeHeld = false;
            isGrenadeAiming = false;
            grenadeJustReleased = false;
        }

        public static bool ConsumeGrenadeReleased()
        {
            if (!grenadeJustReleased) return false;
            grenadeJustReleased = false;
            return true;
        }

        public static bool ConsumeGrenadeCancelled()
        {
            if (!grenadeJustCancelled) return false;
            grenadeJustCancelled = false;
            return true;
        }

        /// <summary>
        /// Clears all held inputs and notifies active touch controls to drop their tracked pointers.
        /// Call on app pause, focus loss, pause popup open, or layout editing.
        /// </summary>
        public static void ReleaseAll()
        {
            moveVector = Vector2.zero;
            sprintHeld = false;
            pendingLookDelta = Vector2.zero;
            pendingLookDragGain = 1.0f;
            pendingLookFromFireStick = false;
            edgeTurn = Vector2.zero;
            isFirePressed = false;
            fireJustPressed = false;
            jumpJustPressed = false;
            reloadJustPressed = false;
            swapJustPressed = false;
            contextJustPressed = false;
            isGrenadeHeld = false;
            isGrenadeAiming = false;
            grenadeJustReleased = false;
            grenadeJustCancelled = false;
            OnReleaseAllRequested?.Invoke();
        }

        public static void ResetAll() => ReleaseAll();

        public static bool HasActiveTouchDevice()
        {
            return Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
        }

        public static void CapturePointerInfo(PointerEventData eventData, out bool isTouch, out int touchId)
        {
            if (eventData is ExtendedPointerEventData ext && ext.pointerType == UIPointerType.Touch)
            {
                isTouch = true;
                touchId = ext.touchId;
                return;
            }
            isTouch = false;
            touchId = -1;
        }

        /// <summary>
        /// Zero-GC stuck-input guard: checks whether a previously captured pointer is still held down.
        /// </summary>
        public static bool IsPointerStillPressed(bool isTouch, int touchId)
        {
            if (isTouch)
            {
                var ts = Touchscreen.current;
                if (ts == null) return false;
                var touches = ts.touches;
                int count = touches.Count;
                for (int i = 0; i < count; i++)
                {
                    var t = touches[i];
                    if (t.touchId.ReadValue() == touchId)
                    {
                        return t.press.isPressed;
                    }
                }
                return false;
            }

            if (Mouse.current != null)
            {
                return Mouse.current.leftButton.isPressed;
            }
            return false;
        }

        public static float GetCanvasScaleFactor(Canvas canvas)
        {
            if (canvas == null) return 1f;
            return Mathf.Max(0.01f, canvas.scaleFactor);
        }
    }
}
