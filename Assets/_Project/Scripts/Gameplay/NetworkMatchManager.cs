using System;
using UnityEngine;
using Fusion;

namespace FlagBandits.Gameplay
{
    public enum MatchState
    {
        Playing = 0,
        Ended = 1
    }

    /// <summary>
    /// Master-Client authoritative Capture The Flag match controller.
    /// Tracks team captures, match countdown, win detection, and round restarts.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkMatchManager : NetworkBehaviour
    {
        public static NetworkMatchManager Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private CTFSettings settings;

        // ---- Networked State (Master Client authoritative) ----
        [Networked] public MatchState State { get; set; }
        [Networked] public int TeamAScore { get; set; }
        [Networked] public int TeamBScore { get; set; }
        [Networked] public Team WinningTeam { get; set; }
        [Networked] public int MatchRound { get; set; }
        [Networked] public TickTimer MatchTimer { get; set; }
        [Networked] public TickTimer RestartTimer { get; set; }
        /// <summary>Tick at which the current round started. MapClock counts from it.</summary>
        [Networked] public int RoundStartTick { get; set; }
        /// <summary>Capture effect of the player who scored last (item network number, 0 = standard confetti).</summary>
        [Networked] public int LastCaptureEffect { get; private set; }

        public event Action<int, int> OnScoreChanged;
        public event Action<Team> OnMatchEnded;
        public event Action<int> OnMatchRestarted;

        public CTFSettings Settings => settings;
        public int ScoreToWin
        {
            get
            {
                if (FlagBandits.Network.RoomLaunchContext.HasActiveSession &&
                    FlagBandits.Network.RoomLaunchContext.ActiveConfig.ScoreToWin > 0)
                {
                    return FlagBandits.Network.RoomLaunchContext.ActiveConfig.ScoreToWin;
                }
                return settings != null ? Mathf.Max(1, settings.scoreToWin) : 3;
            }
        }
        private float MatchDurationSeconds
        {
            get
            {
                if (FlagBandits.Network.RoomLaunchContext.HasActiveSession &&
                    FlagBandits.Network.RoomLaunchContext.ActiveConfig.MatchDurationSeconds > 0)
                {
                    return FlagBandits.Network.RoomLaunchContext.ActiveConfig.MatchDurationSeconds;
                }
                return settings != null && settings.matchDurationSeconds > 0f ? settings.matchDurationSeconds : 360f;
            }
        }
        private float MatchRestartDelay => settings != null && settings.matchRestartDelay > 0f ? settings.matchRestartDelay : 5f;

        private int cachedScoreA;
        private int cachedScoreB;
        private MatchState cachedState;
        private int cachedRound;

        public override void Spawned()
        {
            Instance = this;

            if (settings == null)
            {
                settings = Resources.Load<CTFSettings>("CTFSettings");
            }

            if (HasStateAuthority && !MatchTimer.IsRunning && State == MatchState.Playing && MatchRound == 0)
            {
                TeamAScore = 0;
                TeamBScore = 0;
                WinningTeam = Team.None;
                State = MatchState.Playing;
                MatchRound = 1;
                RoundStartTick = Runner.Tick;
                MatchTimer = TickTimer.CreateFromSeconds(Runner, MatchDurationSeconds);
                RestartTimer = TickTimer.None;
            }

            cachedScoreA = TeamAScore;
            cachedScoreB = TeamBScore;
            cachedState = State;
            cachedRound = MatchRound;
            gameObject.name = "NetworkMatchManager";
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (State == MatchState.Playing)
            {
                if (MatchTimer.Expired(Runner))
                {
                    Team winner = TeamAScore > TeamBScore
                        ? Team.TeamA
                        : (TeamBScore > TeamAScore ? Team.TeamB : Team.None);

                    Debug.Log($"[NetworkMatchManager] Match timer expired! Final score Blue {TeamAScore} - Red {TeamBScore}. Winner: {winner}");
                    EndMatch(winner);
                }
            }
            else if (State == MatchState.Ended)
            {
                if (RestartTimer.Expired(Runner))
                {
                    RestartMatch();
                }
            }
        }

        public override void Render()
        {
            if (TeamAScore != cachedScoreA || TeamBScore != cachedScoreB)
            {
                cachedScoreA = TeamAScore;
                cachedScoreB = TeamBScore;
                OnScoreChanged?.Invoke(TeamAScore, TeamBScore);
            }

            if (State != cachedState)
            {
                cachedState = State;
                if (State == MatchState.Ended)
                {
                    OnMatchEnded?.Invoke(WinningTeam);
                }
            }

            if (MatchRound != cachedRound)
            {
                cachedRound = MatchRound;
                OnMatchRestarted?.Invoke(MatchRound);
            }
        }

        /// <summary>
        /// Called by Master Client when a carrier delivers the enemy flag to their own pedestal.
        /// </summary>
        public void RegisterCapture(Team scoringTeam, FlagBandits.Network.NetworkPlayer scorer)
        {
            if (!HasStateAuthority) return;
            if (State != MatchState.Playing) return;
            if (scoringTeam != Team.TeamA && scoringTeam != Team.TeamB) return;

            LastCaptureEffect = scorer != null ? scorer.Cosmetics.Effect : 0;
            if (scoringTeam == Team.TeamA) TeamAScore++;
            else TeamBScore++;

            Debug.Log($"[NetworkMatchManager] CAPTURE by {scoringTeam} ({(scorer != null ? scorer.name : "unknown")})! Score: Blue {TeamAScore} - Red {TeamBScore}");

            PlayerStats.Report(scorer, StatEvent.FlagCaptured);

            if (TeamAScore >= ScoreToWin || TeamBScore >= ScoreToWin)
            {
                EndMatch(scoringTeam);
            }
        }

        public float GetRemainingMatchTime()
        {
            if (Object == null || !Object.IsValid || State != MatchState.Playing || Runner == null || !Runner.IsRunning)
            {
                return 0f;
            }
            return MatchTimer.RemainingTime(Runner) ?? 0f;
        }

        public float GetRemainingRestartTime()
        {
            if (Object == null || !Object.IsValid || State != MatchState.Ended || Runner == null || !Runner.IsRunning)
            {
                return 0f;
            }
            return RestartTimer.RemainingTime(Runner) ?? 0f;
        }

        private void EndMatch(Team winner)
        {
            State = MatchState.Ended;
            WinningTeam = winner;
            MatchTimer = TickTimer.None;
            RestartTimer = TickTimer.CreateFromSeconds(Runner, MatchRestartDelay);
            ReturnAllFlagsToBase();
        }

        private void RestartMatch()
        {
            TeamAScore = 0;
            TeamBScore = 0;
            WinningTeam = Team.None;
            State = MatchState.Playing;
            MatchRound++;
            RoundStartTick = Runner.Tick;
            MatchTimer = TickTimer.CreateFromSeconds(Runner, MatchDurationSeconds);
            RestartTimer = TickTimer.None;
            ReturnAllFlagsToBase();

            Debug.Log($"[NetworkMatchManager] Round {MatchRound} started!");
        }

        private static void ReturnAllFlagsToBase()
        {
            var flags = NetworkFlag.ActiveFlags;
            for (int i = flags.Count - 1; i >= 0; i--)
            {
                var flag = flags[i];
                if (flag != null && flag.Object != null && flag.Object.IsValid && flag.HasStateAuthority)
                {
                    flag.ReturnToBase();
                }
            }
        }
    }
}
