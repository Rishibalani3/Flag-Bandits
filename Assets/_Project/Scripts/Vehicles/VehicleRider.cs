using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// The player's side of a buggy: getting in and out, following the seat, and dying with the wreck.
    /// Runs before the camera, so the camera follows the final position.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(NetworkPlayer))]
    public class VehicleRider : MonoBehaviour
    {
        private const float WreckDamage = 9999f;
        private const float RequestInterval = 0.4f;
        private const int PromptPriority = 3;
        private const float BodyRadius = 0.5f;
        private const float BodyHalfHeight = 1f;
        private const float ExitLift = 0.1f;

        private NetworkPlayer player;
        private NetworkHealth health;
        private NetworkTransform networkTransform;
        private PlayerMovement movement;
        private CharacterController controller;
        private WeaponLoadout loadout;
        private ThirdPersonCamera followCamera;

        private NetworkBuggy lastRide;   // owner only: where to get out
        private float lastRideYaw;
        private float faceFrontTimeLeft;
        private float nextRequestTime;

        /// <summary>The buggy this player sits in, or null.</summary>
        public Transform VehicleRoot { get; private set; }
        /// <summary>The machine gun this player sits at, or null. Only known on the player's own client.</summary>
        public MountedGun Gun { get; private set; }

        private void Awake()
        {
            player = GetComponent<NetworkPlayer>();
            health = GetComponent<NetworkHealth>();
            networkTransform = GetComponent<NetworkTransform>();
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            loadout = GetComponent<WeaponLoadout>();
        }

        private void OnDisable()
        {
            HudEvents.ClearPrompt(GetInstanceID());
        }

        /// <summary>Called every network tick by the player's owner. True while seated: walking must be skipped.</summary>
        public bool TickRide()
        {
            if (NetworkBuggy.TryGetRide(player, out NetworkBuggy ride, out bool isDriver))
            {
                if (ride.IsWrecked)
                {
                    lastRide = null;
                    health.ApplyDamage(WreckDamage, ride.transform.position, ride.WreckerTeam, ride.WreckerId, ride.WreckLabel.ToString(), ride.WreckerName.ToString());
                    return true;
                }
                lastRide = ride;
                FollowSeat(ride, isDriver);
                return true;
            }

            if (lastRide == null) return false;
            NetworkBuggy left = lastRide;
            lastRide = null;
            GetOut(left);
            return false;
        }

        /// <summary>The player is moved elsewhere (respawn, new round), so don't put them next to the buggy.</summary>
        public void ForgetRide()
        {
            lastRide = null;
        }

        private void FollowSeat(NetworkBuggy ride, bool isDriver)
        {
            transform.position = ride.GetSeatPosition(isDriver);
            if (isDriver) transform.rotation = ride.transform.rotation;
            else if (NetworkPlayer.LocalHumanPlayer == player) movement.FaceAimDirection(true); // others see the gun turn with it
        }

        private void GetOut(NetworkBuggy ride)
        {
            Transform buggy = ride.transform;
            VehicleSettings settings = ride.Settings;
            Vector3 center = buggy.position + Vector3.up * (BodyHalfHeight + ExitLift);
            Vector3 side = Vector3.ProjectOnPlane(buggy.right, Vector3.up).normalized * settings.exitOffset;

            Vector3 exit = center - side;
            if (!IsFree(center, exit, buggy)) exit = center + side;
            if (!IsFree(center, exit, buggy)) exit = center + Vector3.up * settings.height;

            Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            controller.enabled = false;
            transform.SetPositionAndRotation(exit, rotation);
            networkTransform.Teleport(exit, rotation);
            SetSolid(true);
            controller.enabled = true;
        }

        // Also needs a clear line from the buggy, so nobody gets out behind a thin wall.
        private bool IsFree(Vector3 from, Vector3 center, Transform buggy)
        {
            Vector3 half = Vector3.up * (BodyHalfHeight - BodyRadius);
            foreach (Collider other in Physics.OverlapCapsule(center - half, center + half, BodyRadius - 0.05f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (other.transform.root != transform.root) return false;
            }
            foreach (RaycastHit hit in Physics.RaycastAll(from, center - from, Vector3.Distance(from, center), ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.root != buggy && hit.transform.root != transform.root) return false;
            }
            return true;
        }

        private void Update()
        {
            if (player.Object == null || !player.Object.IsValid || player.IsBot || !player.HasStateAuthority) return;

            var match = NetworkMatchManager.Instance;
            if (player.IsDead || (match != null && match.State == MatchState.Ended))
            {
                HudEvents.ClearPrompt(GetInstanceID());
                return;
            }

            if (NetworkBuggy.TryGetRide(player, out NetworkBuggy ride, out _))
            {
                int percent = Mathf.CeilToInt(100f * ride.Health / ride.Settings.maxHealth);
                HudEvents.ReportPrompt(GetInstanceID(), $"[E] Get out\nBuggy {percent}%{GetGunStatus()}", PromptPriority, "Get out");
                if (IsInteractPressed()) ride.RPC_LeaveSeat(player.Object.Id);
                return;
            }

            if (!TryFindSeat(out NetworkBuggy nearest, out bool driverSeat))
            {
                HudEvents.ClearPrompt(GetInstanceID());
                return;
            }

            HudEvents.ReportPrompt(GetInstanceID(), driverSeat ? "[E] Drive buggy" : "[E] Get in as gunner", PromptPriority, driverSeat ? "Drive" : "Get in");
            if (IsInteractPressed()) nearest.RPC_RequestSeat(player.Object.Id);
        }

        // Placeholder until UI_DESIGN.md has a buggy display.
        private string GetGunStatus()
        {
            if (Gun == null || !loadout.IsUsingMountedWeapon) return "";
            return Gun.IsOverheated ? "  GUN HOT" : $"  Heat {Mathf.RoundToInt(Gun.Heat * 100f)}%";
        }

        private bool IsInteractPressed()
        {
            bool pressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || MobileInputState.ConsumeContextPressed();
            if (!pressed || Time.time < nextRequestTime) return false;
            nextRequestTime = Time.time + RequestInterval;
            return true;
        }

        private bool TryFindSeat(out NetworkBuggy nearest, out bool driverSeat)
        {
            nearest = null;
            driverSeat = false;
            float best = float.MaxValue;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!buggy.HasSeatFor(player, out bool isDriverSeat)) continue;
                float distance = buggy.GetDistance(transform.position);
                if (distance > buggy.Settings.enterRadius || distance >= best) continue;
                best = distance;
                nearest = buggy;
                driverSeat = isDriverSeat;
            }
            return nearest != null;
        }

        // On every client: sit on the drawn buggy, not on this player's own slightly different network position.
        private void LateUpdate()
        {
            bool isRiding = NetworkBuggy.TryGetRide(player, out NetworkBuggy ride, out bool isDriver) && !player.IsDead && !ride.IsWrecked;
            bool isDriving = isRiding && isDriver;

            SetSolid(!isRiding);
            if (movement != null) movement.IsDriving = isDriving;

            if (isRiding) FollowSeat(ride, isDriver);
            if (NetworkPlayer.LocalHumanPlayer == player)
            {
                UpdateCamera(isRiding ? ride : null, isDriving);
                Gun = isRiding && !isDriving ? ride.Gun : null;
                loadout.SetMountedWeapon(Gun != null ? Gun.Settings : null);
            }
            VehicleRoot = isRiding ? ride.transform : null;
        }

        // The crew can be shot, but nobody bumps into them: a jump over a buggy must not end at the driver's head.
        private void SetSolid(bool isSolid)
        {
            int ignoredLayers = isSolid ? 0 : ~0;
            if (controller.excludeLayers != ignoredLayers) controller.excludeLayers = ignoredLayers;
        }

        /// <summary>True for the buggy this player sits in and for its crew. Own shots pass through them.</summary>
        public bool IsOwnCrew(Transform root)
        {
            if (VehicleRoot == null) return false;
            return root == VehicleRoot || (root.TryGetComponent(out VehicleRider other) && other.VehicleRoot == VehicleRoot);
        }

        private void UpdateCamera(NetworkBuggy ride, bool isDriving)
        {
            if (followCamera == null) followCamera = FindAnyObjectByType<ThirdPersonCamera>();
            if (followCamera == null) return;

            Transform vehicle = ride != null ? ride.transform : null;
            followCamera.SetVehicle(vehicle, ride != null ? ride.Settings.extraCameraDistance : 0f);
            if (vehicle == null) return;

            float yaw = vehicle.eulerAngles.y;
            bool justGotIn = vehicle != VehicleRoot;
            if (justGotIn) faceFrontTimeLeft = ride.Settings.faceFrontSeconds;
            else if (isDriving) followCamera.TurnBy(Mathf.DeltaAngle(lastRideYaw, yaw));
            lastRideYaw = yaw;
            SwingToFront(yaw);
        }

        // Covers the rest of the angle in the time that is left, so it always ends exactly at the front.
        private void SwingToFront(float vehicleYaw)
        {
            if (faceFrontTimeLeft <= 0f) return;
            float share = Mathf.Clamp01(Time.deltaTime / faceFrontTimeLeft);
            faceFrontTimeLeft -= Time.deltaTime;
            followCamera.TurnBy(Mathf.DeltaAngle(followCamera.Yaw, vehicleYaw) * share);
        }
    }
}
