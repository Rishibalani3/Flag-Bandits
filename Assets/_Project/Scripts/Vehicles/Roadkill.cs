using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// A fast buggy runs over enemies. Every client checks only the players it owns, against the buggy as it is
    /// drawn there, so jumping over a buggy works exactly as it looks to the person who jumps.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(NetworkBuggy))]
    public class Roadkill : MonoBehaviour
    {
        private const string KillLabel = "Roadkill";
        private const float BodyRadius = 0.5f;
        private const float BodyHalfHeight = 1f;
        // The buggy's collider pushes a player away until they just don't touch any more. Count that as a hit too.
        private const float TouchMargin = 0.1f;

        private NetworkBuggy buggy;
        private readonly HashSet<NetworkPlayer> alreadyHit = new HashSet<NetworkPlayer>();

        private void Awake()
        {
            buggy = GetComponent<NetworkBuggy>();
        }

        private void LateUpdate()
        {
            if (buggy.Object == null || !buggy.Object.IsValid) return;

            bool isDangerous = !buggy.IsWrecked && Mathf.Abs(buggy.Speed) >= buggy.Settings.roadkillMinSpeed;
            if (!isDangerous)
            {
                alreadyHit.Clear();
                return;
            }

            Team crew = buggy.GetCrewTeam();
            if (crew == Team.None) return;

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (player == null || player.Object == null || !player.Object.IsValid || !player.HasStateAuthority) continue;
                if (player.IsDead || player.PlayerTeam == crew || !Touches(player.transform.position))
                {
                    alreadyHit.Remove(player);
                    continue;
                }
                if (NetworkBuggy.TryGetRide(player, out _, out _)) continue; // protected by their own buggy
                if (!alreadyHit.Add(player)) continue; // one hit per contact
                RunOver(player, crew);
            }
        }

        private void RunOver(NetworkPlayer player, Team crew)
        {
            if (!player.TryGetComponent(out NetworkHealth health)) return;
            health.ApplyDamage(buggy.Settings.roadkillDamage, buggy.transform.position, crew,
                buggy.DriverId.IsValid ? buggy.DriverId : buggy.GunnerId, KillLabel);
        }

        // Measured in the buggy's own space, so it also works on ramps.
        private bool Touches(Vector3 playerCenter)
        {
            VehicleSettings settings = buggy.Settings;
            Vector3 center = transform.InverseTransformPoint(playerCenter);
            float feet = center.y - BodyHalfHeight;
            float head = center.y + BodyHalfHeight;
            if (feet >= settings.roadkillHeight || head <= 0f) return false;

            float besideX = Mathf.Max(0f, Mathf.Abs(center.x) - settings.width * 0.5f);
            float beyondZ = Mathf.Max(0f, Mathf.Abs(center.z) - settings.length * 0.5f);
            float reach = BodyRadius + TouchMargin;
            return besideX * besideX + beyondZ * beyondZ < reach * reach;
        }
    }
}
