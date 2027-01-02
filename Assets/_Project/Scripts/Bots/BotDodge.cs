using UnityEngine;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.Bots
{
    /// <summary>
    /// Notices an enemy buggy that is about to run a bot over and says which way to step aside. Bots react a moment
    /// late, so a good driver can still hit them.
    /// </summary>
    public class BotDodge
    {
        private const float BodyRadius = 0.5f;
        private const float MaxHeightDifference = 3f;

        private NetworkBuggy danger;
        private float reactTime;
        private Vector3 sideways;

        /// <summary>True while the bot should step aside. direction is flat and has length 1.</summary>
        public bool TryGetDirection(NetworkPlayer self, BotMotor motor, BotSettings settings, out Vector3 direction)
        {
            direction = Vector3.zero;
            NetworkBuggy threat = FindThreat(self, settings, out Vector3 away);
            if (threat == null)
            {
                danger = null;
                return false;
            }

            if (threat != danger)
            {
                danger = threat;
                reactTime = Time.time + settings.dodgeReactionSeconds * Random.Range(0.7f, 1.3f);
                sideways = motor.HasRoom(away) ? away : -away;
            }
            direction = sideways;
            return Time.time >= reactTime;
        }

        private static NetworkBuggy FindThreat(NetworkPlayer self, BotSettings settings, out Vector3 away)
        {
            away = Vector3.zero;
            NetworkBuggy threat = null;
            float soonest = settings.dodgeLookAheadSeconds;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                float speed = Mathf.Abs(buggy.Speed);
                if (buggy.IsWrecked || speed < buggy.Settings.roadkillMinSpeed) continue;
                Team crew = buggy.GetCrewTeam();
                if (crew == Team.None || crew == self.PlayerTeam) continue;

                Vector3 offset = self.transform.position - buggy.transform.position;
                if (Mathf.Abs(offset.y) > MaxHeightDifference) continue;
                Vector3 heading = Vector3.ProjectOnPlane(buggy.transform.forward, Vector3.up).normalized * Mathf.Sign(buggy.Speed);
                Vector3 right = Vector3.Cross(Vector3.up, heading);

                float ahead = Vector3.Dot(offset, heading);
                float beside = Vector3.Dot(offset, right);
                float halfLength = buggy.Settings.length * 0.5f;
                float secondsLeft = (ahead - halfLength) / speed;
                bool isInPath = Mathf.Abs(beside) < buggy.Settings.width * 0.5f + BodyRadius + settings.dodgeMargin;
                if (!isInPath || ahead < -halfLength || secondsLeft >= soonest) continue;

                soonest = secondsLeft;
                threat = buggy;
                away = beside >= 0f ? right : -right;
            }
            return threat;
        }
    }
}
