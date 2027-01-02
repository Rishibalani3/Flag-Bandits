using UnityEngine;
using UnityEngine.InputSystem;

namespace FlagBandits.UI
{
    /// <summary>
    /// Static input bridge populated by MobileControlsUI (joystick, touch-look, action buttons)
    /// and consumed by PlayerMovement, ThirdPersonCamera, PlayerShooter, WeaponLoadout,
    /// NetworkDoor, and NetworkMortar. Keeps gameplay decoupled from UI prefabs.
    /// </summary>
    public static class MobileInputState
    {
        private static Vector2 moveVector;
        private static Vector2 pendingLookDelta;

        private static bool isFirePressed;
        private static bool fireJustPressed;
        private static bool jumpJustPressed;
        private static bool reloadJustPressed;
        private static bool contextJustPressed;

        private static bool isGrenadeHeld;
        private static bool isGrenadeAiming;
        private static bool grenadeJustReleased;

        public static bool ForceShowForTesting { get; set; }
        public static bool TouchInputDetected { get; private set; }
        public static bool IsEditingLayout { get; set; }

        public static bool ShouldShowTouchControls =>
            Application.isMobilePlatform || ForceShowForTesting || TouchInputDetected;

        public static Vector2 MoveVector => moveVector;
        /// <summary>The move stick says sprint: at its edge, or with the sprint button.</summary>
        public static bool SprintHeld { get; private set; }
        public static bool IsFirePressed => isFirePressed;
        public static bool IsGrenadeHeld => isGrenadeHeld;
        public static bool IsGrenadeAiming => isGrenadeAiming;
        /// <summary>A flag carrier holds the DROP button (the Grenade button).</summary>
        public static bool DropFlagHeld { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ForceShowForTesting = false;
            TouchInputDetected = false;
            IsEditingLayout = false;
            ResetAll();
        }

        public static void MarkTouchDetected()
        {
            TouchInputDetected = true;
        }

        public static void SetMoveVector(Vector2 value)
        {
            moveVector = Vector2.ClampMagnitude(value, 1f);
        }

        public static void SetSprintHeld(bool held)
        {
            SprintHeld = held;
        }

        public static void AddLookDelta(Vector2 delta)
        {
            pendingLookDelta += delta;
        }

        public static Vector2 ConsumeLookDelta()
        {
            Vector2 delta = pendingLookDelta;
            pendingLookDelta = Vector2.zero;
            return delta;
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

        /// <summary>The Jump button is down. Only the jetpack uses it.</summary>
        public static bool JumpHeld { get; private set; }
        public static void SetJumpHeld(bool held) => JumpHeld = held;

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

        /// <summary>Puts the grenade away without throwing it.</summary>
        public static void CancelGrenade()
        {
            isGrenadeHeld = false;
            isGrenadeAiming = false;
            grenadeJustReleased = false;
        }

        public static void SetDropFlagHeld(bool held)
        {
            DropFlagHeld = held;
        }

        public static bool ConsumeGrenadeReleased()
        {
            if (!grenadeJustReleased) return false;
            grenadeJustReleased = false;
            return true;
        }

        public static void ResetAll()
        {
            moveVector = Vector2.zero;
            SprintHeld = false;
            pendingLookDelta = Vector2.zero;
            isFirePressed = false;
            fireJustPressed = false;
            jumpJustPressed = false;
            JumpHeld = false;
            reloadJustPressed = false;
            contextJustPressed = false;
            isGrenadeHeld = false;
            isGrenadeAiming = false;
            grenadeJustReleased = false;
            DropFlagHeld = false;
        }

        public static bool HasActiveTouchDevice()
        {
            return Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
        }
    }
}
