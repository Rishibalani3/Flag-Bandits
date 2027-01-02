using UnityEngine;
using Fusion;
using FlagBandits.Economy;
using FlagBandits.Network;

namespace FlagBandits.Gameplay
{
    public enum StatEvent
    {
        Kill = 0,
        CarrierKill = 1,
        Death = 2,
        FlagTaken = 3,
        FlagCaptured = 4
    }

    /// <summary>
    /// One player's or bot's numbers for the current round. Owned by that player's State Authority and
    /// synced to everyone, so late joiners and every scoreboard show the same values.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer))]
    public class PlayerStats : NetworkBehaviour
    {
        // The winning capture can arrive just after the match ends, so the saved totals wait a moment.
        private const float RecordDelaySeconds = 1.5f;

        [SerializeField] private CTFSettings settings;

        [Networked] public int Kills { get; private set; }
        [Networked] public int CarrierKills { get; private set; }
        [Networked] public int Deaths { get; private set; }
        [Networked] public int FlagsTaken { get; private set; }
        [Networked] public int Captures { get; private set; }
        [Networked] private int Round { get; set; }

        private NetworkPlayer player;
        private float matchEndedAt = -1f;
        private bool recorded;
        private readonly MatchRewardReporter rewards = new MatchRewardReporter();

        public int Score
        {
            get
            {
                if (settings == null) return 0;
                return Kills * settings.pointsPerKill
                    + CarrierKills * settings.pointsCarrierKillBonus
                    + FlagsTaken * settings.pointsPerFlagTaken
                    + Captures * settings.pointsPerCapture;
            }
        }

        /// <summary>This device's player was there while the current round was played, not only on its results screen.</summary>
        public bool WasInRound(NetworkMatchManager match) => rewards.WasInRound(match);

        public override void Spawned()
        {
            player = GetComponent<NetworkPlayer>();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;
            var match = NetworkMatchManager.Instance;
            if (match == null || match.Object == null || !match.Object.IsValid) return;

            if (Round != match.MatchRound)
            {
                Round = match.MatchRound;
                Kills = CarrierKills = Deaths = FlagsTaken = Captures = 0;
            }

            RecordWhenMatchEnds(match);
        }

        // Adds this round to the totals saved on this device, once, for the human playing here.
        private void RecordWhenMatchEnds(NetworkMatchManager match)
        {
            if (player.IsBot) return;
            rewards.Track(match);
            if (match.State != MatchState.Ended)
            {
                matchEndedAt = -1f;
                recorded = false;
                return;
            }

            if (matchEndedAt < 0f) matchEndedAt = Time.unscaledTime;
            if (recorded || Time.unscaledTime - matchEndedAt < RecordDelaySeconds) return;
            recorded = true;
            if (rewards.CountsInProfile(match)) MatchHistory.RecordMatch(this, match.WinningTeam == player.PlayerTeam);
            rewards.Report(match, this, player.PlayerTeam);
        }

        /// <summary>Credits a player from any client. The owner applies it.</summary>
        public static void Report(NetworkPlayer target, StatEvent statEvent)
        {
            if (target == null || target.Object == null || !target.Object.IsValid) return;
            if (target.TryGetComponent(out PlayerStats stats)) stats.RPC_Report(statEvent);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Report(StatEvent statEvent)
        {
            switch (statEvent)
            {
                case StatEvent.Kill: Kills++; break;
                case StatEvent.CarrierKill: Kills++; CarrierKills++; break;
                case StatEvent.Death: Deaths++; break;
                case StatEvent.FlagTaken: FlagsTaken++; break;
                case StatEvent.FlagCaptured: Captures++; break;
            }
        }
    }
}
