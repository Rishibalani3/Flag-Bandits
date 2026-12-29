using UnityEngine;
using UnityEngine.InputSystem;
using FlagBandits.Network;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target & Configuration")]
        [SerializeField] private Transform target;
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private MobileControlsSettings mobileSettings;

        [Header("Current Orbit")]
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 12f;

        private bool isCursorLocked;
        private Camera cam;
        private bool hasExternalViewOverride;
        private Vector3 externalViewPos;
        private Quaternion externalViewRot;

        // Micro screen shake & recoil state
        private static float shakeIntensity;
        private static float shakeDuration;
        private static float shakeRemaining;
        private static float pendingRecoilPitch;

        public static void AddShake(float intensity, float duration = 0.14f)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (intensity >= shakeIntensity || shakeRemaining <= 0f)
            {
                shakeIntensity = intensity;
                shakeDuration = duration;
                shakeRemaining = duration;
            }
        }

        public static void AddRecoil(float pitchKickDegrees)
        {
            pendingRecoilPitch = Mathf.Clamp(pendingRecoilPitch + pitchKickDegrees, 0f, 8f);
        }

        public void SetExternalViewOverride(Vector3 position, Quaternion rotation)
        {
            hasExternalViewOverride = true;
            externalViewPos = position;
            externalViewRot = rotation;
        }

        public void ClearExternalViewOverride()
        {
            hasExternalViewOverride = false;
        }

        public Transform Target
        {
            get => target;
            set
            {
                target = value;
                SnapBehindTarget();
            }
        }

        public PlayerSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public bool IsCursorLocked => isCursorLocked;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
            {
                cam = Camera.main;
            }

            ResolveTarget();
            SnapBehindTarget();
        }

        private void Start()
        {
            ResolveTarget();
            SnapBehindTarget();
            if (!MobileInputState.ShouldShowTouchControls)
            {
                SetCursorLock(true);
            }
            else
            {
                SetCursorLock(false);
            }
        }

        private void ResolveTarget()
        {
            if (target != null) return;

            // Only follow an enabled PlayerMovement (remote network players have it disabled).
            PlayerMovement player = null;
            foreach (var pm in Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
            {
                if (pm.enabled) { player = pm; break; }
            }
            if (player != null)
            {
                target = player.transform;
            }
            else
            {
                var cc = Object.FindAnyObjectByType<CharacterController>();
                if (cc != null) target = cc.transform;
            }
        }

        public void SnapBehindTarget()
        {
            if (target == null) return;

            float pivotHeight = settings != null ? settings.cameraPivotHeight : 1.6f;
            float maxDistance = settings != null ? settings.cameraDistance : 4.5f;
            Vector2 shoulderOffset = settings != null ? settings.cameraShoulderOffset : new Vector2(0.4f, 0.1f);

            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector3 offsetVector = cameraRotation * Vector3.right * shoulderOffset.x + Vector3.up * shoulderOffset.y;
            Vector3 adjustedPivot = pivot + offsetVector;
            Vector3 backwardDir = cameraRotation * -Vector3.forward;

            transform.position = adjustedPivot + backwardDir * maxDistance;
            transform.rotation = cameraRotation;
        }

        private void Update()
        {
            HandleCursorLock();
            if (!hasExternalViewOverride)
            {
                HandleMouseLook();
            }
        }

        private void HandleCursorLock()
        {
            if (MobileInputState.ShouldShowTouchControls)
            {
                if (isCursorLocked) SetCursorLock(false);
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLock(false);
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !isCursorLocked)
            {
                SetCursorLock(true);
            }
        }

        public void SetCursorLock(bool locked)
        {
            isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void HandleMouseLook()
        {
            if (MobileInputState.IsEditingLayout)
            {
                MobileInputState.ConsumeLookDelta();
                TouchAimAssist.ClearTracking();
                return;
            }

            Vector2 touchRefDelta = MobileInputState.ConsumeLookDelta(out _);
            Vector2 edgeTurn = MobileInputState.EdgeTurn;
            bool hasTouchLook = touchRefDelta.sqrMagnitude > 0.0001f;
            bool hasEdgeTurn = edgeTurn.sqrMagnitude > 0.0001f;
            bool isTouchAiming = MobileInputState.ShouldShowTouchControls
                && (hasTouchLook || hasEdgeTurn || MobileInputState.IsFirePressed || MobileInputState.IsGrenadeHeld);

            Vector2 mouseDelta = Vector2.zero;
            bool hasMouseOrPad = false;
            if (isCursorLocked)
            {
                if (Mouse.current != null)
                {
                    mouseDelta += Mouse.current.delta.ReadValue();
                }

                if (Gamepad.current != null)
                {
                    Vector2 stick = Gamepad.current.rightStick.ReadValue();
                    if (stick.sqrMagnitude > 0.01f)
                    {
                        mouseDelta += stick * 120f * Time.deltaTime;
                    }
                }
                hasMouseOrPad = mouseDelta.sqrMagnitude > 0.0001f;
            }

            SettingsStore.EnsureLoaded();
            bool invertY = (settings != null && settings.invertY) || SettingsStore.InvertY;
            float ySign = invertY ? 1f : -1f;
            float minPitch = settings != null ? settings.minPitch : -35f;
            float maxPitch = settings != null ? settings.maxPitch : 65f;

            // Evaluate touch aim assist (never runs on mouse or in mortar view, UI_DESIGN.md 7.6)
            float frictionMult = 1f;
            if (MobileInputState.ShouldShowTouchControls)
            {
                if (mobileSettings == null) mobileSettings = MobileControlsSettings.LoadFallback();
                float dt = Mathf.Max(0.0001f, Time.deltaTime);
                bool isMoving = MobileInputState.MoveVector.sqrMagnitude > 0.01f;
                bool assistActive = isTouchAiming || isMoving;
                AimAssistResult assist = TouchAimAssist.Evaluate(
                    transform,
                    mobileSettings,
                    assistActive,
                    MobileInputState.IsFirePressed,
                    isMoving,
                    dt);
                frictionMult = assist.FrictionMultiplier;
                yaw += assist.TrackingDeltaDeg.x + assist.PullDeltaDeg.x;
                pitch += assist.TrackingDeltaDeg.y + assist.PullDeltaDeg.y;
            }

            // Desktop mouse / gamepad look
            if (hasMouseOrPad)
            {
                float sensitivity = (settings != null ? settings.mouseSensitivity : 2.0f) * SettingsStore.MouseSensitivity;
                yaw += mouseDelta.x * sensitivity * 0.1f;
                pitch += ySign * mouseDelta.y * sensitivity * 0.1f;
            }

            // Touch drag aim (ref px -> degrees, UI_DESIGN.md 7.4 / 7.5)
            if (hasTouchLook || hasEdgeTurn)
            {
                if (mobileSettings == null) mobileSettings = MobileControlsSettings.LoadFallback();
                float lookDegPerPx = mobileSettings != null ? mobileSettings.lookDegPerPx : 0.20f;
                float pitchRatio = mobileSettings != null ? mobileSettings.pitchRatio : 0.75f;
                float userLookSens = SettingsStore.TouchLookSensitivity;

                float dYawDrag = touchRefDelta.x * lookDegPerPx * userLookSens * frictionMult;
                float dPitchDrag = ySign * touchRefDelta.y * lookDegPerPx * pitchRatio * userLookSens * frictionMult;

                // Hybrid fire-stick edge turn (already curved and scaled by userTurnSpeed in deg/s)
                float dYawEdge = edgeTurn.x * frictionMult * Time.deltaTime;
                float dPitchEdge = ySign * edgeTurn.y * Time.deltaTime;

                yaw += dYawDrag + dYawEdge;
                pitch += dPitchDrag + dPitchEdge;

                float manualSpeed = new Vector2(dYawDrag + dYawEdge, dPitchDrag + dPitchEdge).magnitude / Mathf.Max(0.0001f, Time.deltaTime);
                TouchAimAssist.NotifyManualAimSpeed(manualSpeed, mobileSettings);
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (hasExternalViewOverride)
            {
                float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, externalViewPos, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, externalViewRot, t);
                return;
            }

            if (target == null)
            {
                ResolveTarget();
                if (target == null) return;
            }

            float pivotHeight = settings != null ? settings.cameraPivotHeight : 1.6f;
            float maxDistance = settings != null ? settings.cameraDistance : 4.5f;
            Vector2 shoulderOffset = settings != null ? settings.cameraShoulderOffset : new Vector2(0.4f, 0.1f);
            LayerMask collisionMask = settings != null ? settings.cameraCollisionLayers : ~0;

            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector3 offsetVector = cameraRotation * Vector3.right * shoulderOffset.x + Vector3.up * shoulderOffset.y;
            Vector3 adjustedPivot = pivot + offsetVector;

            Vector3 backwardDir = cameraRotation * -Vector3.forward;
            float actualDistance = maxDistance;

            // Sphere cast from pivot backwards to check for geometry collision
            RaycastHit[] hits = Physics.SphereCastAll(adjustedPivot, 0.2f, backwardDir, maxDistance, collisionMask);
            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider.isTrigger) continue;
                if (hit.transform.root == target.root) continue;
                if (hit.distance < 0.05f) continue;

                float hitDist = Mathf.Clamp(hit.distance - 0.15f, 1.5f, maxDistance);
                if (hitDist < actualDistance)
                {
                    actualDistance = hitDist;
                }
            }

            transform.position = adjustedPivot + backwardDir * actualDistance;
            transform.rotation = cameraRotation;

            // Apply smooth decaying recoil kick + micro screen shake
            if (pendingRecoilPitch > 0.001f)
            {
                float recoilStep = pendingRecoilPitch * (1f - Mathf.Exp(-14f * Time.deltaTime));
                transform.rotation *= Quaternion.Euler(-recoilStep, 0f, 0f);
                pendingRecoilPitch = Mathf.Max(0f, pendingRecoilPitch - recoilStep * 1.4f);
            }

            if (shakeRemaining > 0f)
            {
                shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
                float falloff = shakeDuration > 0f ? (shakeRemaining / shakeDuration) : 0f;
                float amp = shakeIntensity * falloff * falloff;
                Vector3 shakeOffset = Random.insideUnitSphere * amp;
                transform.position += shakeOffset;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && isCursorLocked)
            {
                SetCursorLock(false);
            }
        }
    }
}
