using System;
using UnityEngine.InputSystem;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Measures how long the local player was in the round and whether they were playing, then reports the
    /// finished match. Used by PlayerStats, on this device's own player only.
    /// </summary>
    public class MatchRewardReporter
    {
        private const float MinMouseMove = 2f; // pixels per frame, ignores a desk bump

        private int round = -1;
        private int firstTick;
        private string matchId;
        private float seconds;
        private int activeBlocks;
        private int lastActiveBlock;

        /// <summary>Call every network tick. Stops counting by itself when the round ends.</summary>
        public void Track(NetworkMatchManager match)
        {
            EconomySettings settings = EconomyLocator.Settings;
            if (settings == null || match.State != MatchState.Playing) return;

            if (round != match.MatchRound)
            {
                round = match.MatchRound;
                firstTick = match.Runner.Tick;
                matchId = Guid.NewGuid().ToString("N");
                activeBlocks = 0;
                lastActiveBlock = -1;
            }

            seconds = (match.Runner.Tick - firstTick) * match.Runner.DeltaTime;
            int block = (int)(seconds / Math.Max(1f, settings.match.activityBlockSeconds));
            if (block == lastActiveBlock || !HasInput()) return;
            lastActiveBlock = block;
            activeBlocks++;
        }

        public void Report(NetworkMatchManager match, PlayerStats stats, Team team)
        {
            EconomySettings settings = EconomyLocator.Settings;
            if (settings == null) return;

            // Someone who joined on the results screen was never in this round.
            bool played = round == match.MatchRound;
            float playedSeconds = played ? seconds : 0f;
            RoomManager room = RoomManager.Instance;
            EconomyService.ReportMatch(new MatchReport
            {
                MatchId = played ? matchId : Guid.NewGuid().ToString("N"),
                Seconds = playedSeconds,
                WasActive = played && MatchCoinRules.WasActive(playedSeconds, activeBlocks, settings.match),
                Result = match.WinningTeam == Team.None ? MatchResult.Draw
                    : match.WinningTeam == team ? MatchResult.Win : MatchResult.Loss,
                IsPrivateRoom = room != null && room.ActiveMode == RoomMode.PrivateRoom,
                Kills = stats.Kills,
                CarrierKills = stats.CarrierKills,
                FlagsTaken = stats.FlagsTaken,
                Captures = stats.Captures
            });
        }

        private static bool HasInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.isPressed) return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed
                || mouse.delta.ReadValue().sqrMagnitude > MinMouseMove * MinMouseMove)) return true;

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) return false;
            foreach (var touch in touchscreen.touches)
            {
                if (touch.press.isPressed) return true;
            }
            return false;
        }
    }
}
