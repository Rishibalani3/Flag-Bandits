using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>Explosion damage around a point. Call it only on the client of whoever caused it.</summary>
    public static class Blast
    {
        private const float ProbeLift = 0.25f;
        private const float RangeTolerance = 2f; // the victim has moved a bit when the message arrives

        /// <summary>
        /// Full damage at the center, edgeShare of it at the rim. Walls stop it, teammates are safe and a buggy takes
        /// it for its crew.
        /// </summary>
        public static void Apply(NetworkPlayer attacker, Vector3 center, float radius, float playerDamage, float vehicleDamage, float edgeShare, float selfShare, string label)
        {
            var seen = new HashSet<Component>();
            foreach (Collider collider in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var buggy = collider.GetComponentInParent<NetworkBuggy>();
                var victim = collider.GetComponentInParent<NetworkPlayer>();
                Component target = buggy != null ? buggy : victim;
                if (target == null || !seen.Add(target) || NetworkBuggy.IsShieldedFromBlast(victim) || !HasClearLine(center, collider)) continue;

                float distance = Vector3.Distance(center, collider.ClosestPoint(center));
                float share = Mathf.Lerp(1f, edgeShare, distance / radius);
                if (buggy != null)
                {
                    buggy.TakeBlast(vehicleDamage * share, attacker.PlayerTeam, attacker, label);
                    continue;
                }

                bool isSelf = victim == attacker;
                if (!isSelf && victim.PlayerTeam == attacker.PlayerTeam) continue;
                if (!victim.TryGetComponent(out NetworkHealth health)) continue;
                float damage = playerDamage * share * (isSelf ? selfShare : 1f);
                health.RPC_ReceiveAttributedDamage(damage, center, radius + RangeTolerance, isSelf ? Team.None : attacker.PlayerTeam, attacker.Object.Id, label);
            }
        }

        private static bool HasClearLine(Vector3 center, Collider target)
        {
            Vector3 start = center + Vector3.up * ProbeLift;
            Vector3 toTarget = target.bounds.center - start;
            foreach (RaycastHit hit in Physics.RaycastAll(start, toTarget, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.root == target.transform.root) continue;
                if (hit.collider.GetComponentInParent<NetworkPlayer>() != null) continue;
                return false;
            }
            return true;
        }
    }
}
