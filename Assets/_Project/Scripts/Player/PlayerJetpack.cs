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

        /// <summary>Seconds of thrust left.</summary>
        public float Fuel { get; private set; }
        public float MaxFuel => settings.fuelSeconds * (isCarryingFlag ? settings.carrierFuelMultiplier : 1f);
        public bool IsThrusting { get; private set; }
        public bool WaitsForJumpTop => settings.waitForJumpTop;

        public void Setup(JetpackSettings jetpackSettings)
        {
            settings = jetpackSettings;
            Refill();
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
            StopThrust();
        }

        public void StopThrust()
        {
            IsThrusting = false;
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

            // The last bit of fuel only pushes for as long as it lasts, so the frame rate doesn't change the reach.
            float burnTime = Mathf.Min(deltaTime, Fuel);
            DrainFuel(burnTime);

            // Never slows down a rise that is already faster, such as the jump itself.
            return Mathf.Max(verticalSpeed, Mathf.Min(verticalSpeed + settings.thrust * burnTime, settings.maxRiseSpeed));
        }
    }
}
