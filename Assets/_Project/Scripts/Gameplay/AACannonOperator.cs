using UnityEngine;
using UnityEngine.InputSystem;
using FlagBandits.Network;
using FlagBandits.Player;
using FlagBandits.UI;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// The player's side of the anti-air cannon: the prompt, getting on and off, aiming with its own view, and firing.
    /// Everything it wants goes to the Master Client as a request.
    /// </summary>
    [RequireComponent(typeof(NetworkAACannon))]
    public class AACannonOperator : MonoBehaviour
    {
        private const int PromptPriority = 20;
        private const int OperatingPromptPriority = 30;
        private const float RequestInterval = 0.35f;
        private const float AimSyncInterval = 0.12f;
        private const float TouchLookShare = 0.45f;   // the same as in ThirdPersonCamera
        private const float DegreesPerLookPixel = 0.1f;
        private const float StartPitch = 10f;
        private const int MaxHits = 16;
        private static readonly RaycastHit[] hitBuffer = new RaycastHit[MaxHits];

        private NetworkAACannon cannon;
        private UIStrings strings;
        private PlayerMovement movement;
        private ThirdPersonCamera view;
        private bool isOperating;
        private float yaw;
        private float pitch;
        private float nextRequestTime;
        private float nextAimSyncTime;

        public bool IsOperating => isOperating;
        /// <summary>The operator's aim without the network delay.</summary>
        public Quaternion AimRotation => Quaternion.Euler(-pitch, yaw, 0f);

        private void Awake()
        {
            cannon = GetComponent<NetworkAACannon>();
            UIThemeLocator locator = UIThemeLocator.Load();
            strings = locator != null && locator.strings != null ? locator.strings : ScriptableObject.CreateInstance<UIStrings>();
        }

        private void OnDisable()
        {
            if (isOperating) Leave();
            HudEvents.ClearPrompt(GetInstanceID());
        }

        private void Update()
        {
            if (!cannon.IsValid) return;

            if (cannon.IsOperatedByMe && !isOperating) Enter();
            else if (!cannon.IsOperatedByMe && isOperating) Leave();

            if (isOperating) Operate();
            else OfferCannon();
        }

        public void RequestExit()
        {
            if (!isOperating) return;
            cannon.RPC_RequestExit();
            nextRequestTime = Time.time + RequestInterval;
        }

        private void Enter()
        {
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            view = FindAnyObjectByType<ThirdPersonCamera>();
            if (player == null || view == null) return;

            isOperating = true;
            movement = player.GetComponent<PlayerMovement>();
            movement.SetOperatingMortar(true); // stands still, hands busy, touch shows EXIT: the same rules as at the mortar
            yaw = view.Yaw;
            pitch = StartPitch;
        }

        private void Leave()
        {
            isOperating = false;
            if (movement != null) movement.SetOperatingMortar(false);
            if (view == null) return;
            view.ClearExternalViewOverride();
            view.TurnBy(Mathf.DeltaAngle(view.Yaw, yaw)); // keep looking the same way
        }

        private void Operate()
        {
            HudEvents.ReportPrompt(GetInstanceID(), strings.cannonOperating, OperatingPromptPriority, strings.cannonExitLabel);

            bool wantsExit = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                || MobileInputState.ConsumeContextPressed();
            if (wantsExit && Time.time >= nextRequestTime)
            {
                RequestExit();
                return;
            }

            Aim();
            bool wantsFire = MobileInputState.IsFirePressed
                || (Mouse.current != null && Mouse.current.leftButton.isPressed && view.IsCursorLocked);
            if (wantsFire && cannon.IsReady && Time.time >= nextRequestTime)
            {
                nextRequestTime = Time.time + RequestInterval;
                cannon.RPC_RequestFire(FindAimPoint());
            }
        }

        private void Aim()
        {
            AACannonSettings settings = cannon.Settings;
            SettingsStore.EnsureLoaded();
            PlayerSettings playerSettings = view.Settings;
            float baseSensitivity = playerSettings != null ? playerSettings.mouseSensitivity : 2f;
            bool invertY = SettingsStore.InvertY || (playerSettings != null && playerSettings.invertY);

            Vector2 look = MobileInputState.ConsumeLookDelta() * TouchLookShare;
            if (view.IsCursorLocked && Mouse.current != null) look += Mouse.current.delta.ReadValue();
            look *= baseSensitivity * SettingsStore.MouseSensitivity * DegreesPerLookPixel;
            if (invertY) look.y = -look.y;
            look += movement.ReadDriveInput() * (settings.stickAimSpeed * Time.deltaTime);

            yaw += look.x;
            pitch = Mathf.Clamp(pitch + look.y, settings.minPitch, settings.maxPitch);

            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            Vector3 position = cannon.PivotPosition + Vector3.up * settings.viewHeight + back * settings.viewDistance;
            view.SetExternalViewOverride(position, AimRotation);

            if (Time.time < nextAimSyncTime) return;
            nextAimSyncTime = Time.time + AimSyncInterval;
            cannon.RPC_UpdateAim(yaw, pitch);
        }

        /// <summary>What the crosshair points at right now: the camera follows the aim a little late.</summary>
        private Vector3 FindAimPoint()
        {
            Transform eye = view.transform;
            float length = cannon.Settings.maxRange + cannon.Settings.viewDistance;
            float nearest = length;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hitBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hitBuffer[i].distance < nearest && !hitBuffer[i].collider.transform.IsChildOf(movement.transform)) nearest = hitBuffer[i].distance;
            }
            return eye.position + eye.forward * nearest;
        }

        private void OfferCannon()
        {
            string text = null;
            string label = null;
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            NetworkMatchManager match = NetworkMatchManager.Instance;
            bool isPlaying = match == null || match.Object == null || !match.Object.IsValid || match.State == MatchState.Playing;
            if (isPlaying && player != null && player.Object != null && player.Object.IsValid && !player.IsDead
                && cannon.IsInReach(player.transform.position))
            {
                if (cannon.Operator != Fusion.PlayerRef.None) text = strings.cannonInUse;
                else if (player.IsCarryingFlag) text = strings.cannonCarrier;
                else
                {
                    text = strings.cannonUse;
                    label = strings.cannonUseLabel;
                }
            }
            HudEvents.ReportPrompt(GetInstanceID(), text, PromptPriority, label);
            if (label == null) return;

            bool wantsMount = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || MobileInputState.ConsumeContextPressed();
            if (!wantsMount || Time.time < nextRequestTime) return;
            nextRequestTime = Time.time + RequestInterval;
            cannon.RPC_RequestMount();
        }
    }
}
