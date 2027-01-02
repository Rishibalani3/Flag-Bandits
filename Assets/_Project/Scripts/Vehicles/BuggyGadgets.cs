using UnityEngine;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// The one gadget a buggy carries. The driver drops mines and oil behind the buggy, the gunner fires rockets.
    /// Written by the buggy's owner.
    /// </summary>
    [RequireComponent(typeof(NetworkBuggy))]
    public class BuggyGadgets : NetworkBehaviour
    {
        private const float DropDistance = 1.2f;  // m behind the rear bumper
        private const float GroundSearch = 20f;   // m, so a mine dropped during a jump lands on the ground below
        private const float AimDistance = 200f;

        [SerializeField] private GadgetSettings settings;
        [SerializeField] private GameObject rocketLook;

        [Networked] public GadgetKind Kind { get; private set; }
        [Networked] public int Left { get; private set; }

        private NetworkBuggy buggy;
        private float nextUseTime;

        public GadgetSettings Settings => settings;

        public void Configure(GadgetSettings gadgetSettings, GameObject rocketModel)
        {
            settings = gadgetSettings;
            rocketLook = rocketModel;
        }

        private void Awake()
        {
            buggy = GetComponent<NetworkBuggy>();
        }

        /// <summary>A pad with the same gadget is left alone while the buggy still has all of it.</summary>
        public bool CanTake(GadgetKind kind) => Kind != kind || Left < settings.GetCount(kind);

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Give(GadgetKind kind)
        {
            if (buggy.IsWrecked) return;
            Kind = kind;
            Left = settings.GetCount(kind);
        }

        /// <summary>Call it on the owner.</summary>
        public void Clear()
        {
            Kind = GadgetKind.None;
            Left = 0;
        }

        private void UseOne()
        {
            Left--;
            if (Left <= 0) Clear();
        }

        /// <summary>
        /// The gadget button of this client's player. Returns true when it belongs to the gadget, so the same button
        /// doesn't throw a grenade as well.
        /// </summary>
        public static bool TryUse(NetworkPlayer player)
        {
            if (!TryGetUsable(player, out BuggyGadgets gadgets)) return false;
            if (Time.time >= gadgets.nextUseTime) gadgets.Use(player);
            return true;
        }

        /// <summary>True when this player's seat controls what the buggy carries. Flag carriers fire no rockets.</summary>
        public static bool TryGetUsable(NetworkPlayer player, out BuggyGadgets gadgets)
        {
            gadgets = null;
            if (!NetworkBuggy.TryGetRide(player, out NetworkBuggy ride, out bool isDriver) || ride.IsWrecked) return false;
            gadgets = ride.Gadgets;
            if (gadgets == null || gadgets.Left <= 0) return false;
            return gadgets.Kind == GadgetKind.Rockets ? !isDriver && !player.IsCarryingFlag : isDriver;
        }

        /// <summary>Placeholder text until UI_DESIGN.md has a gadget display. Empty when this seat has nothing to use.</summary>
        public static string GetPrompt(NetworkPlayer player)
        {
            return TryGetUsable(player, out BuggyGadgets gadgets) ? $"\n[G] {gadgets.Kind} x{gadgets.Left}" : string.Empty;
        }

        private void Use(NetworkPlayer player)
        {
            if (Kind == GadgetKind.Rockets)
            {
                nextUseTime = Time.time + settings.rocketCooldownSeconds;
                FireRocket(player);
                return;
            }

            MapGadgets map = MapGadgets.Instance;
            if (!HasStateAuthority || map == null) return;
            nextUseTime = Time.time + settings.rocketCooldownSeconds;
            Vector3 ground = FindGroundBehind();
            if (Kind == GadgetKind.Mines) map.RPC_PlaceMine(ground, player.PlayerTeam, player.Object.Id);
            else map.RPC_PlaceOil(ground, player.PlayerTeam);
            UseOne();
        }

        private Vector3 FindGroundBehind()
        {
            Vector3 behind = transform.position - transform.forward * (buggy.Settings.length * 0.5f + DropDistance);
            float best = float.MaxValue;
            Vector3 ground = behind;
            foreach (RaycastHit hit in Physics.RaycastAll(behind + Vector3.up, Vector3.down, GroundSearch, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider.GetComponentInParent<NetworkPlayer>() != null || hit.collider.GetComponentInParent<NetworkBuggy>() != null) continue;
                best = hit.distance;
                ground = hit.point;
            }
            return ground;
        }

        // ---- Rockets ----

        private void FireRocket(NetworkPlayer gunner)
        {
            Vector3 start = buggy.Gun.PivotPosition;
            Transform view = Camera.main.transform;
            Vector3 target = NetworkBuggy.RaycastPastRide(gunner, view.position, view.forward, out RaycastHit hit, AimDistance, ~0)
                ? hit.point
                : view.position + view.forward * AimDistance;
            RPC_RocketFired(gunner.Object.Id, start, (target - start).normalized);
        }

        // Runs at once on the gunner's client, so the rocket leaves without delay.
        [Rpc(RpcSources.All, RpcTargets.All)]
        private void RPC_RocketFired(NetworkId gunnerId, Vector3 start, Vector3 direction)
        {
            if (HasStateAuthority && Kind == GadgetKind.Rockets && Left > 0) UseOne();
            if (!NetworkPlayer.TryGetPlayer(gunnerId, out NetworkPlayer gunner)) return;
            var rocket = new GameObject("Rocket");
            rocket.transform.SetPositionAndRotation(start, Quaternion.LookRotation(direction));
            Instantiate(rocketLook, rocket.transform, false).SetActive(true);
            rocket.AddComponent<Rocket>().Launch(this, gunner);
        }

        /// <summary>The gunner's client saw where its rocket hit.</summary>
        public void ReportRocketHit(NetworkPlayer gunner, Vector3 point)
        {
            RPC_RocketHit(point);
            Blast.Apply(gunner, point, settings.rocketSplash, settings.rocketPlayerDamage, settings.rocketVehicleDamage,
                settings.rocketEdgeShare, settings.selfDamageMultiplier, "Rocket");
            GadgetHazard.LightOil(point);
        }

        [Rpc(RpcSources.All, RpcTargets.All)]
        private void RPC_RocketHit(Vector3 point)
        {
            MapGadgets.ShowExplosion(point, settings.rocketSplash);
        }
    }
}
