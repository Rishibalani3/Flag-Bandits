using UnityEngine;
using FlagBandits.Gameplay;

namespace FlagBandits.UI
{
    /// <summary>
    /// Lightweight top-center OnGUI scoreboard, timer, flag status strip, and match-end banner
    /// for Phase 3 gameplay verification before Phase 8 uGUI replacement.
    /// </summary>
    public class CtfDebugHud : MonoBehaviour
    {
        [SerializeField] private bool showHud = true;

        private void OnGUI()
        {
            if (HudEvents.IsGameHudActive || !showHud) return;

            var match = NetworkMatchManager.Instance;
            bool hasMatch = match != null && match.Object != null && match.Object.IsValid;
            var blueFlag = NetworkFlag.FindFlag(TeamView.ToDisplay(Team.TeamA));
            var redFlag = NetworkFlag.FindFlag(TeamView.ToDisplay(Team.TeamB));
            if (!hasMatch && blueFlag == null && redFlag == null) return;

            float width = Mathf.Clamp(Screen.width * 0.46f, 380f, 620f);
            float scoreHeight = hasMatch ? 36f : 0f;
            float flagHeight = 36f;
            float totalHeight = scoreHeight + flagHeight + (hasMatch ? 6f : 0f);
            float x = (Screen.width - width) * 0.5f;
            float y = 10f;

            GUI.color = new Color(0.08f, 0.1f, 0.18f, 0.88f);
            GUI.DrawTexture(new Rect(x, y, width, totalHeight), Texture2D.whiteTexture);

            if (hasMatch)
            {
                DrawScoreRow(new Rect(x + 4f, y + 4f, width - 8f, scoreHeight - 4f), match);
            }

            float flagY = y + scoreHeight + (hasMatch ? 4f : 4f);
            float halfWidth = width * 0.5f;
            DrawFlagBadge(new Rect(x + 4f, flagY, halfWidth - 6f, flagHeight - 8f), "BLUE FLAG", blueFlag, new Color(0.2f, 0.5f, 1f, 0.9f));
            DrawFlagBadge(new Rect(x + halfWidth + 2f, flagY, halfWidth - 6f, flagHeight - 8f), "RED FLAG", redFlag, new Color(0.95f, 0.25f, 0.25f, 0.9f));

            if (hasMatch && match.State == MatchState.Ended)
            {
                DrawMatchEndedBanner(match);
            }

            GUI.color = Color.white;
        }

        private static void DrawScoreRow(Rect rect, NetworkMatchManager match)
        {
            float sideWidth = rect.width * 0.28f;
            float centerWidth = rect.width - sideWidth * 2f;

            // Blue score
            GUI.color = new Color(0.15f, 0.35f, 0.8f, 0.9f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, sideWidth - 4f, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var scoreStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 16
            };
            GUI.Label(new Rect(rect.x, rect.y, sideWidth - 4f, rect.height), $"BLUE: {GetBlueScore(match)}", scoreStyle);

            // Match timer + target
            string timerText = match.State == MatchState.Playing
                ? FormatTime(match.GetRemainingMatchTime())
                : "MATCH OVER";
            var centerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            GUI.Label(new Rect(rect.x + sideWidth, rect.y, centerWidth, rect.height), $"{timerText}  (First to {match.ScoreToWin})", centerStyle);

            // Red score
            float redX = rect.x + sideWidth + centerWidth + 4f;
            GUI.color = new Color(0.8f, 0.18f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(redX, rect.y, sideWidth - 4f, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(redX, rect.y, sideWidth - 4f, rect.height), $"RED: {GetRedScore(match)}", scoreStyle);
        }

        private static void DrawFlagBadge(Rect rect, string title, NetworkFlag flag, Color accentColor)
        {
            GUI.color = new Color(accentColor.r * 0.35f, accentColor.g * 0.35f, accentColor.b * 0.35f, 0.9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };

            string statusText = FormatFlagStatus(flag);
            GUI.Label(rect, $"{title}: {statusText}", style);
        }

        private static void DrawMatchEndedBanner(NetworkMatchManager match)
        {
            float bannerW = Mathf.Clamp(Screen.width * 0.44f, 360f, 540f);
            float bannerH = 120f;
            float bannerX = (Screen.width - bannerW) * 0.5f;
            float bannerY = (Screen.height - bannerH) * 0.35f;

            Team shownWinner = TeamView.ToDisplay(match.WinningTeam);
            Color bg = shownWinner == Team.TeamA
                ? new Color(0.1f, 0.28f, 0.65f, 0.94f)
                : (shownWinner == Team.TeamB
                    ? new Color(0.65f, 0.12f, 0.12f, 0.94f)
                    : new Color(0.18f, 0.2f, 0.26f, 0.94f));

            GUI.color = bg;
            GUI.DrawTexture(new Rect(bannerX, bannerY, bannerW, bannerH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string headline = shownWinner == Team.TeamA
                ? "BLUE TEAM WINS!"
                : (shownWinner == Team.TeamB ? "RED TEAM WINS!" : "MATCH DRAW!");

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 24
            };
            var subStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };

            GUI.Label(new Rect(bannerX, bannerY + 14f, bannerW, 38f), headline, titleStyle);
            GUI.Label(new Rect(bannerX, bannerY + 52f, bannerW, 24f), $"Final Score: Blue {GetBlueScore(match)} - {GetRedScore(match)} Red", subStyle);
            GUI.Label(new Rect(bannerX, bannerY + 80f, bannerW, 24f), $"Next match in {match.GetRemainingRestartTime():F1}s...", subStyle);
        }

        private static int GetBlueScore(NetworkMatchManager match)
        {
            return TeamView.IsSwapped ? match.TeamBScore : match.TeamAScore;
        }

        private static int GetRedScore(NetworkMatchManager match)
        {
            return TeamView.IsSwapped ? match.TeamAScore : match.TeamBScore;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return $"{mins:00}:{secs:00}";
        }

        private static string FormatFlagStatus(NetworkFlag flag)
        {
            if (flag == null || flag.Object == null || !flag.Object.IsValid) return "---";

            switch (flag.State)
            {
                case FlagState.AtBase:
                    return "AT BASE";
                case FlagState.Carried:
                    return FlagBandits.Network.NetworkPlayer.TryGetPlayer(flag.CarrierId, out var carrier) && carrier.IsBot
                        ? "CARRIED (Bot)"
                        : "CARRIED";
                case FlagState.Dropped:
                    return $"DROPPED ({flag.GetRemainingReturnTime():F1}s)";
                default:
                    return flag.State.ToString();
            }
        }
    }
}
