using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>One friendly title, message and button set for every RoomFailure.</summary>
    public static class ConnectionMessages
    {
        private const string RetryLabel = "RETRY";
        private const string CancelLabel = "CANCEL";
        private const string OkLabel = "OK";

        /// <summary>
        /// Shows the popup for a failure. Failures that a retry cannot fix, such as a wrong code, only offer OK,
        /// which runs onCancel.
        /// </summary>
        public static void Show(RoomFailure failure, Action onRetry, Action onCancel)
        {
            bool canRetry = Describe(failure, out string title, out string message);
            if (canRetry && onRetry != null)
            {
                AppDialogs.ShowPopup(title, message, RetryLabel, onRetry, CancelLabel, onCancel);
            }
            else
            {
                AppDialogs.ShowPopup(title, message, OkLabel, onCancel);
            }
        }

        /// <summary>Tells someone who came in late that the match did not just start.</summary>
        public static void ShowJoinedRunningMatch()
        {
            AppDialogs.ShowToast(Strings.joinedRunningMatch);
        }

        internal static UIStrings Strings
        {
            get
            {
                UIThemeLocator locator = UIThemeLocator.Load();
                return locator != null && locator.strings != null ? locator.strings : ScriptableObject.CreateInstance<UIStrings>();
            }
        }

        /// <summary>Short text for inline status labels, the same words as the popup title.</summary>
        public static string GetTitle(RoomFailure failure)
        {
            Describe(failure, out string title, out _);
            return title;
        }

        // Returns true when trying the same thing again can help.
        private static bool Describe(RoomFailure failure, out string title, out string message)
        {
            switch (failure)
            {
                case RoomFailure.NoInternet:
                    title = "No internet";
                    message = "Check your Wi-Fi or mobile data, then try again.";
                    return true;
                case RoomFailure.RoomNotFound:
                    title = "Room not found";
                    message = "Check the code with your friend. The room may also have closed.";
                    return false;
                case RoomFailure.RoomFull:
                    title = "Room is full";
                    message = "There is no free spot right now. Try again when someone leaves.";
                    return true;
                case RoomFailure.RoomClosed:
                    title = "Can't join this room";
                    message = "It is full, or the match has already started. Ask your friend to check.";
                    return false;
                case RoomFailure.TimedOut:
                    title = "Connection timed out";
                    message = "The server took too long to answer. Check your connection and try again.";
                    return true;
                case RoomFailure.ConnectionLost:
                    title = "Connection lost";
                    message = "You were disconnected from the game. Try again to reconnect.";
                    return true;
                case RoomFailure.InvalidCode:
                    title = "Check the room code";
                    message = "That code is not complete or not valid. Check the letters and try again.";
                    return false;
                default:
                    title = "Could not connect";
                    message = "Something went wrong. Please try again in a moment.";
                    return true;
            }
        }
    }

    /// <summary>
    /// Lives in every scene and reacts to room events that can happen in the lobby or during a match:
    /// lost connections and players joining or leaving.
    /// </summary>
    internal sealed class ConnectionEventListener : MonoBehaviour
    {
        private RoomManager boundManager;
        private RoomFailure pendingFailure;
        private bool hasPendingFailure;
        private bool waitForLobbyScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("ConnectionEventListener");
            DontDestroyOnLoad(go);
            go.AddComponent<ConnectionEventListener>();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Update()
        {
            RoomManager current = RoomManager.Instance;
            if (!ReferenceEquals(current, boundManager)) Bind(current);

            AppDialogs.SetSuspended(IsMatchLoading());

            if (!hasPendingFailure || (waitForLobbyScene && !IsInLobbyScene())) return;
            hasPendingFailure = false;
            Action retry = current != null && current.CanRetry ? RetryLastAction : (Action)null;
            ConnectionMessages.Show(pendingFailure, retry, null);
        }

        private void Bind(RoomManager manager)
        {
            Unbind();
            boundManager = manager;
            if (manager == null) return;
            manager.OnConnectionLost += HandleConnectionLost;
            manager.OnPlayerJoinedRoom += HandlePlayerJoined;
            manager.OnPlayerLeftRoom += HandlePlayerLeft;
        }

        private void Unbind()
        {
            // The manager may already be destroyed; removing handlers from it is still safe.
            if (ReferenceEquals(boundManager, null)) return;
            boundManager.OnConnectionLost -= HandleConnectionLost;
            boundManager.OnPlayerJoinedRoom -= HandlePlayerJoined;
            boundManager.OnPlayerLeftRoom -= HandlePlayerLeft;
            boundManager = null;
        }

        private void HandleConnectionLost(RoomFailure failure)
        {
            pendingFailure = failure;
            hasPendingFailure = true;
            waitForLobbyScene = !IsInLobbyScene() && Application.CanStreamedLevelBeLoaded(LobbySceneName);
            if (waitForLobbyScene) boundManager.LeaveRoom(true);
        }

        // MenuController notices the new connection attempt and opens the matching screen.
        private static void RetryLastAction()
        {
            if (RoomManager.Instance != null) RoomManager.Instance.RetryLastAction();
        }

        private static void HandlePlayerJoined(string playerName, Team team)
        {
            UIStrings strings = ConnectionMessages.Strings;
            string format = strings.joinedRoomFormat;
            if (!IsInLobbyScene() && team != Team.None && TeamView.LocalTeam != Team.None)
            {
                format = team == TeamView.LocalTeam ? strings.joinedOwnTeamFormat : strings.joinedEnemyTeamFormat;
            }
            AppDialogs.ShowToast(string.Format(format, playerName));
        }

        private static void HandlePlayerLeft(string playerName)
        {
            AppDialogs.ShowToast($"{playerName} left");
        }

        private static bool IsMatchLoading()
        {
            NetworkRoomState room = NetworkRoomState.Instance;
            return room != null && room.Object != null && room.Object.IsValid && room.MatchStarted && IsInLobbyScene();
        }

        private static bool IsInLobbyScene()
        {
            return SceneManager.GetActiveScene().name == LobbySceneName;
        }

        private static string LobbySceneName
        {
            get
            {
                RoomManager manager = RoomManager.Instance;
                return manager != null && manager.Settings != null ? manager.Settings.lobbySceneName : "Lobby";
            }
        }
    }
}
