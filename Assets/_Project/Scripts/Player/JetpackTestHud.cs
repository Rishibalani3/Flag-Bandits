using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlagBandits.Player
{
    /// <summary>Debug keys and text for the jetpack test scene. Never put this in a real map.</summary>
    public class JetpackTestHud : MonoBehaviour
    {
        [Serializable]
        public struct Lane
        {
            public string name;
            public Vector3 spawn;
            public string carrierResult;
            public string normalResult;
        }

        private const float MinFlightSeconds = 0.2f; // shorter ones are just the player settling on the ground
        private const float ResetJump = 3f;          // no flight rises this much in one frame, the fall reset does
        private const float PanelWidth = 470f;
        private const float PanelHeight = 250f;
        private const int FontSize = 16;

        [SerializeField] private PlayerMovement player;
        [SerializeField] private Lane[] lanes;
        [SerializeField] private int[] frameRates = { 60, 30, -1 };

        private PlayerJetpack jetpack;
        private GUIStyle style;
        private int laneIndex;
        private int frameRateIndex;
        private bool isCarrier;

        private bool isFlying;
        private Vector3 lastPosition;
        private Vector3 takeOff;
        private float flightSeconds;
        private float highest;
        private float distanceAtTakeOffHeight;
        private string lastFlight = "none yet";

        private void Start()
        {
            QualitySettings.vSyncCount = 0; // otherwise targetFrameRate is ignored
            Application.targetFrameRate = frameRates[frameRateIndex];
            GoToLane(0);
        }

        private void OnDestroy()
        {
            Application.targetFrameRate = -1;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.fKey.wasPressedThisFrame)
            {
                isCarrier = !isCarrier;
                player.SetCarryingFlag(isCarrier);
            }
            if (keyboard.pageDownKey.wasPressedThisFrame) GoToLane(laneIndex + 1);
            if (keyboard.pageUpKey.wasPressedThisFrame) GoToLane(laneIndex - 1);
            if (keyboard.rKey.wasPressedThisFrame) GoToLane(laneIndex);
            if (keyboard.tKey.wasPressedThisFrame)
            {
                frameRateIndex = (frameRateIndex + 1) % frameRates.Length;
                Application.targetFrameRate = frameRates[frameRateIndex];
            }
        }

        /// <summary>Moves the player to a lane. Falling puts them back at the same lane's start.</summary>
        private void GoToLane(int index)
        {
            laneIndex = (index + lanes.Length) % lanes.Length;
            player.SetSpawnPoint(lanes[laneIndex].spawn, Quaternion.LookRotation(Vector3.right));
            player.ResetToSpawn();
            isFlying = false;
            lastPosition = player.transform.position;
        }

        private void LateUpdate()
        {
            if (jetpack == null) player.TryGetComponent(out jetpack);
            MeasureFlight();
            lastPosition = player.transform.position;
        }

        private void MeasureFlight()
        {
            Vector3 position = player.transform.position;
            if (isFlying && position.y - lastPosition.y > ResetJump)
            {
                lastFlight = $"FELL. Highest {highest:0.0} m, {distanceAtTakeOffHeight:0.0} m far at take-off height";
                isFlying = false;
                return;
            }

            if (!isFlying)
            {
                if (player.IsGrounded) return;
                isFlying = true;
                takeOff = lastPosition;
                flightSeconds = 0f;
                highest = 0f;
                distanceAtTakeOffHeight = 0f;
            }

            Vector3 flown = position - takeOff;
            float distance = new Vector2(flown.x, flown.z).magnitude;
            flightSeconds += Time.deltaTime;
            highest = Mathf.Max(highest, flown.y);
            if (flown.y >= 0f) distanceAtTakeOffHeight = distance;

            if (!player.IsGrounded) return;
            isFlying = false;
            if (flightSeconds >= MinFlightSeconds)
            {
                lastFlight = $"LANDED {distance:0.0} m far, {flown.y:+0.0;-0.0} m. Highest {highest:0.0} m, {flightSeconds:0.0} s";
            }
        }

        private void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = FontSize, richText = true };

            Lane lane = lanes[laneIndex];
            float height = isFlying ? player.transform.position.y - takeOff.y : 0f;
            string fuel = jetpack != null
                ? $"{jetpack.Fuel:0.00} / {jetpack.MaxFuel:0.0} s{(jetpack.IsThrusting ? "  <b>BURNING</b>" : "")}"
                : "no jetpack";
            string frameRate = frameRates[frameRateIndex] > 0 ? frameRates[frameRateIndex].ToString() : "no limit";

            GUILayout.BeginArea(new Rect(10f, 10f, PanelWidth, PanelHeight), GUI.skin.box);
            GUILayout.Label($"<b>Lane {laneIndex + 1}: {lane.name}</b>", style);
            GUILayout.Label($"Expected {(isCarrier ? "WITH FLAG" : "no flag")}: {(isCarrier ? lane.carrierResult : lane.normalResult)}", style);
            GUILayout.Label($"Fuel: {fuel}", style);
            GUILayout.Label($"Height: {height:0.0} m   Highest: {highest:0.0} m", style);
            GUILayout.Label($"Last flight: {lastFlight}", style);
            GUILayout.Label($"FPS limit: {frameRate}   Now: {1f / Time.smoothDeltaTime:0}", style);
            GUILayout.Label("F flag   PageDown / PageUp lane   R restart lane   T FPS limit", style);
            GUILayout.EndArea();
        }
    }
}
