using System.Collections.Generic;
using UnityEngine;
using Fusion;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.Vehicles;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Hurts and launches whoever stands or drives over a hole when the worm breaches. Every client checks only what
    /// it owns. Bots take the damage but stay on the ground, because the NavMesh can't follow them up.
    /// </summary>
    [RequireComponent(typeof(MapWorm))]
    public class WormHazard : SimulationBehaviour
    {
        private const float HalfBodyHeight = 1f;

        private MapWorm worm;
        private NetworkRunner registeredRunner;
        private readonly HashSet<NetworkObject> alreadyHit = new HashSet<NetworkObject>(); // once per breach

        private void Awake()
        {
            worm = GetComponent<MapWorm>();
        }

        // The runner only exists once the match has started, so sign up for network ticks when it appears.
        private void Update()
        {
            if (registeredRunner != null) return;

            var match = NetworkMatchManager.Instance;
            NetworkRunner runner = match != null ? match.Runner : null;
            if (runner == null || !runner.IsRunning) return;

            registeredRunner = runner;
            runner.AddGlobal(this);
        }

        private void OnDestroy()
        {
            if (registeredRunner != null && registeredRunner.IsRunning) registeredRunner.RemoveGlobal(this);
        }

        public override void FixedUpdateNetwork()
        {
            if (!TryGetRunningBreach(out int breach))
            {
                alreadyHit.Clear();
                return;
            }

            foreach (MapWorm.Side side in worm.Sides)
            {
                Vector3 hole = MapWorm.GetHole(side, breach);
                HitPlayers(hole);
                HitBuggies(hole);
            }
        }

        private bool TryGetRunningBreach(out int breach)
        {
            breach = 0;
            return MapClock.IsRoundLive
                && MapClock.TryGetTickTime(out float time)
                && WormSchedule.TryGetBreach(worm.Settings, time, worm.Settings.activeSeconds, out breach, out float secondsUntil)
                && secondsUntil <= 0f;
        }

        private void HitPlayers(Vector3 hole)
        {
            WormSettings settings = worm.Settings;
            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (player == null || player.Object == null || !player.Object.IsValid) continue;
                if (!player.HasStateAuthority || player.IsDead) continue;
                if (NetworkBuggy.TryGetRide(player, out _, out _)) continue; // the buggy takes it

                Vector3 feet = player.transform.position + Vector3.down * HalfBodyHeight;
                if (!IsOverHole(feet, hole) || !alreadyHit.Add(player.Object)) continue;
                if (!player.TryGetComponent(out NetworkHealth health)) continue;

                health.ApplyHazardDamage(settings.playerDamage, hole, settings.killerName, settings.killLabel);
                if (!player.IsDead && player.TryGetComponent(out PlayerMovement movement)) movement.Launch(settings.playerLaunchSpeed);
            }
        }

        private void HitBuggies(Vector3 hole)
        {
            WormSettings settings = worm.Settings;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!buggy.HasStateAuthority || buggy.IsWrecked || !HasWheelOverHole(buggy, hole) || !alreadyHit.Add(buggy.Object)) continue;
                buggy.ApplyHazardDamage(settings.vehicleDamage, settings.killerName, settings.killLabel);
                if (!buggy.IsWrecked) buggy.Launch(settings.vehicleLaunchSpeed);
            }
        }

        private bool HasWheelOverHole(NetworkBuggy buggy, Vector3 hole)
        {
            Vector3 side = buggy.transform.right * (buggy.Settings.width * 0.5f);
            Vector3 front = buggy.transform.forward * (buggy.Settings.length * 0.5f);
            Vector3 center = buggy.transform.position;
            return IsOverHole(center, hole)
                || IsOverHole(center + front + side, hole) || IsOverHole(center + front - side, hole)
                || IsOverHole(center - front + side, hole) || IsOverHole(center - front - side, hole);
        }

        private bool IsOverHole(Vector3 feet, Vector3 hole)
        {
            if (feet.y > hole.y + worm.Settings.maxTriggerHeight) return false;
            Vector2 offset = new Vector2(feet.x - hole.x, feet.z - hole.z);
            return offset.sqrMagnitude <= worm.Settings.radius * worm.Settings.radius;
        }
    }
}
