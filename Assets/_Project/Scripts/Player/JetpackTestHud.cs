using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    /// <summary>Debug keys, switches and text for the jetpack test scene. Never put this in a real map.</summary>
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
        private const float SpeedSmoothing = 0.5f;   // how fast the shown speed follows a change
        private static readonly Vector2 ButtonSize = new Vector2(190f, 120f);
        private static readonly Vector2 PanelSize = new Vector2(960f, 330f);
        private const float ButtonGap = 10f;
        private const float PanelPadding = 20f;

        [SerializeField] private PlayerMovement player;
        [SerializeField] private Lane[] lanes;
        [SerializeField] private int[] frameRates = { 60, 30, -1 };
        [Tooltip("Text and switches are built inside this")]
        [SerializeField] private RectTransform uiRoot;
        [SerializeField] private UITheme theme;

        private PlayerJetpack jetpack;
        private TMP_Text info;
        private int laneIndex;
        private int frameRateIndex;
        private bool isCarrier;

        private bool isFlying;
        private Vector3 lastPosition;
        private Vector3 takeOff;
        private float flightSeconds;
        private float highest;
        private float distanceAtTakeOffHeight;
        private float shownSpeed;
        private string lastFlight = "none yet";

        private void Start()
        {
            QualitySettings.vSyncCount = 0; // otherwise targetFrameRate is ignored
            Application.targetFrameRate = frameRates[frameRateIndex];
            BuildUi();
            GoToLane(0);
        }

        private void OnDestroy()
        {
            Application.targetFrameRate = -1;
        }

        private void BuildUi()
        {
            Vector2 topLeft = new Vector2(0f, 1f);
            RectTransform panel = MobileUiFactory.CreateRect("Info", uiRoot, topLeft, topLeft, topLeft, new Vector2(0f, -ButtonSize.y - ButtonGap), PanelSize);
            MobileUiFactory.AddImage(panel, theme.roundedPanelSprite, MobileUiFactory.WithAlpha(theme.panel, 0.6f), sliced: true, raycastTarget: false);
            info = MobileUiFactory.AddText(MobileUiFactory.CreateStretched("Text", panel, PanelPadding), theme, theme.minFontSize, theme.text, TextAlignmentOptions.TopLeft, "");

            var switches = new List<(string label, Action action)>
            {
                ("FPS", NextFrameRate),
                ("FLY MODE", NextFlyMode),
                ("FLAG", ToggleFlag),
                ("RESTART", RestartLane),
                ("LANE +", NextLane),
                ("LANE -", PreviousLane)
            };
            for (int i = 0; i < switches.Count; i++)
            {
                Vector2 position = new Vector2(-i * (ButtonSize.x + ButtonGap), 0f);
                RectTransform rect = MobileUiFactory.CreateRect(switches[i].label, uiRoot, Vector2.one, Vector2.one, Vector2.one, position, ButtonSize);
                MobileUiFactory.AddPillButton(rect, theme, switches[i].label, theme.panelLight, theme.text, switches[i].action);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.fKey.wasPressedThisFrame) ToggleFlag();
            if (keyboard.pageDownKey.wasPressedThisFrame) NextLane();
            if (keyboard.pageUpKey.wasPressedThisFrame) PreviousLane();
            if (keyboard.rKey.wasPressedThisFrame) RestartLane();
            if (keyboard.tKey.wasPressedThisFrame) NextFrameRate();
            if (keyboard.mKey.wasPressedThisFrame) NextFlyMode();
        }

        private void NextLane() => GoToLane(laneIndex + 1);
        private void PreviousLane() => GoToLane(laneIndex - 1);
        private void RestartLane() => GoToLane(laneIndex);

        private void ToggleFlag()
        {
            isCarrier = !isCarrier;
            player.SetCarryingFlag(isCarrier);
        }

        private void NextFrameRate()
        {
            frameRateIndex = (frameRateIndex + 1) % frameRates.Length;
            Application.targetFrameRate = frameRates[frameRateIndex];
        }

        private void NextFlyMode()
        {
            if (jetpack == null) return;
            int modes = Enum.GetValues(typeof(TouchFlyMode)).Length;
            jetpack.TouchFlyMode = (TouchFlyMode)(((int)jetpack.TouchFlyMode + 1) % modes);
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
            MeasureSpeed();
            lastPosition = player.transform.position;
            UpdateText();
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

        private void MeasureSpeed()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 moved = player.transform.position - lastPosition;
            float speed = new Vector2(moved.x, moved.z).magnitude / Time.deltaTime;
            shownSpeed = Mathf.Lerp(shownSpeed, speed, SpeedSmoothing);
        }

        private void UpdateText()
        {
            Lane lane = lanes[laneIndex];
            float height = isFlying ? player.transform.position.y - takeOff.y : 0f;
            string fuel = jetpack != null
                ? $"{jetpack.Fuel:0.00} / {jetpack.MaxFuel:0.0} s{(jetpack.IsThrusting ? "  BURNING" : "")}"
                : "no jetpack";
            string frameRate = frameRates[frameRateIndex] > 0 ? frameRates[frameRateIndex].ToString() : "no limit";

            info.text = $"Lane {laneIndex + 1}: {lane.name}\n"
                + $"Expected {(isCarrier ? "WITH FLAG" : "no flag")}: {(isCarrier ? lane.carrierResult : lane.normalResult)}\n"
                + $"Fuel {fuel}   Speed {shownSpeed:0.0} m/s\n"
                + $"Height {height:0.0} m   Highest {highest:0.0} m\n"
                + $"{lastFlight}\n"
                + $"Touch flying: {(jetpack != null ? jetpack.TouchFlyMode.ToString() : "-")}   FPS {1f / Time.smoothDeltaTime:0} (limit {frameRate})\n"
                + (MobileInputState.ShouldShowTouchControls ? "" : "Keys: F flag, PgDn/PgUp lane, R restart, M fly mode, T FPS");
        }
    }
}
