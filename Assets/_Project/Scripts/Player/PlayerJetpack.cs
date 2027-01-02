using UnityEngine;

namespace FlagBandits.Player
{
    /// <summary>
    /// The fuel tank. PlayerMovement adds it at runtime on maps with a jetpack and decides when it may burn.
    /// Only the player's owner changes the fuel.
    /// </summary>
    public class PlayerJetpack : MonoBehaviour
    {
        private JetpackSettings settings;
        private bool isCarryingFlag;
        private float groundedSeconds;

        /// <summary>The jetpack of the player on this device, or null on maps without one.</summary>
        public static PlayerJetpack Local { get; private set; }

        /// <summary>Seconds of thrust left.</summary>
        public float Fuel { get; private set; }
        public float MaxFuel => settings.fuelSeconds * (isCarryingFlag ? settings.carrierFuelMultiplier : 1f);
        public bool IsThrusting { get; private set; }
        public bool WaitsForJumpTop => settings.waitForJumpTop;
        /// <summary>The jetpack has burned since the player last stood on the ground.</summary>
        public bool IsFlying { get; private set; }
        public TouchFlyMode TouchFlyMode { get; set; }

        public void Setup(JetpackSettings jetpackSettings)
        {
            settings = jetpackSettings;
            TouchFlyMode = settings.touchFlyMode;
            Local = this;
            Refill();
        }

        private void OnDestroy()
        {
            if (Local == this) Local = null;
        }

        public void SetCarryingFlag(bool carrying)
        {
            isCarryingFlag = carrying;
            Fuel = Mathf.Min(Fuel, MaxFuel);
        }

        public void AddFuel(float seconds)
        {
            Fuel = Mathf.Min(Fuel + seconds, MaxFuel);
        }

        public void DrainFuel(float seconds)
        {
            Fuel = Mathf.Max(0f, Fuel - seconds);
        }

        public void Refill()
        {
            Fuel = MaxFuel;
            EndFlight();
        }

        public void StopThrust()
        {
            IsThrusting = false;
        }

        /// <summary>The player stands on the ground or a ladder again.</summary>
        public void EndFlight()
        {
            IsFlying = false;
            StopThrust();
        }

        public float LimitSpeed(float speed)
        {
            return IsFlying ? Mathf.Min(speed, settings.maxFlySpeed) : speed;
        }

        /// <summary>Burns or refuels for one step. Takes the vertical speed after gravity and returns the new one.</summary>
        public float Tick(float verticalSpeed, bool wantsThrust, bool isGrounded, float deltaTime)
        {
            groundedSeconds = isGrounded ? groundedSeconds + deltaTime : 0f;
            if (isGrounded)
            {
                float refuelTime = Mathf.Clamp(groundedSeconds - settings.refuelDelay, 0f, deltaTime);
                AddFuel(refuelTime * settings.refuelPerSecond);
            }

            IsThrusting = wantsThrust && !isGrounded && Fuel > 0f;
            if (!IsThrusting) return verticalSpeed;
            IsFlying = true;

            // The last bit of fuel only pushes for as long as it lasts, so the frame rate doesn't change the reach.
            float burnTime = Mathf.Min(deltaTime, Fuel);
            DrainFuel(burnTime);

            // Never slows down a rise that is already faster, such as the jump itself.
            return Mathf.Max(verticalSpeed, Mathf.Min(verticalSpeed + settings.thrust * burnTime, settings.maxRiseSpeed));
        }
    }
}
