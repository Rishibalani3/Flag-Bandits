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
                return;
            }

            Vector2 lookDelta = MobileInputState.ConsumeLookDelta() * 0.45f;
            Vector2 aimStick = MobileInputState.AimStickVector;
            bool hasTouchLook = lookDelta.sqrMagnitude > 0.0001f;
            bool hasAimStick = aimStick.sqrMagnitude > 0.0001f;

            if (isCursorLocked)
            {
                if (Mouse.current != null)
                {
                    lookDelta += Mouse.current.delta.ReadValue();
                }

                if (Gamepad.current != null)
                {
                    Vector2 stick = Gamepad.current.rightStick.ReadValue();
                    if (stick.sqrMagnitude > 0.01f)
                    {
                        lookDelta += stick * 120f * Time.deltaTime;
                    }
                }
            }
            else if (!hasTouchLook && !hasAimStick && !MobileInputState.IsFirePressed)
            {
                return;
            }

            SettingsStore.EnsureLoaded();
            float sensitivity = (settings != null ? settings.mouseSensitivity : 2.0f) * SettingsStore.MouseSensitivity;
            bool invertY = (settings != null && settings.invertY) || SettingsStore.InvertY;
            float minPitch = settings != null ? settings.minPitch : -35f;
            float maxPitch = settings != null ? settings.maxPitch : 65f;

            yaw += lookDelta.x * sensitivity * 0.1f;
            pitch += (invertY ? 1f : -1f) * lookDelta.y * sensitivity * 0.1f;

            // Mini Militia-style aim+fire joystick continuous turn rate
            if (hasAimStick)
            {
                float aimYawSpeed = 135f * sensitivity * 0.65f;
                float aimPitchSpeed = 80f * sensitivity * 0.65f;
                yaw += aimStick.x * aimYawSpeed * Time.deltaTime;
                pitch += (invertY ? 1f : -1f) * aimStick.y * aimPitchSpeed * Time.deltaTime;
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (MobileInputState.ShouldShowTouchControls && MobileInputState.IsFirePressed)
            {
                ApplyLightTouchAimAssist(minPitch, maxPitch);
            }
        }

        private void ApplyLightTouchAimAssist(float minPitch, float maxPitch)
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.IsDead) return;

            Transform camTf = transform;
            Vector3 camPos = camTf.position;
            Vector3 camFwd = camTf.forward;
            float maxAngle = 7.5f;
            float maxDist = 45f;
            Transform bestTarget = null;
            float bestAngle = maxAngle;

            var allPlayers = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var p = allPlayers[i];
                if (p == null || p == local || p.IsDead) continue;
                if (local.PlayerTeam != Gameplay.Team.None && p.PlayerTeam == local.PlayerTeam) continue;

                Vector3 aimPoint = p.transform.position + Vector3.up * 0.35f;
                Vector3 toTarget = aimPoint - camPos;
                float dist = toTarget.magnitude;
                if (dist < 1f || dist > maxDist) continue;

                float angle = Vector3.Angle(camFwd, toTarget / dist);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    bestTarget = p.transform;
                }
            }

            if (bestTarget == null) return;

            Vector3 dir = (bestTarget.position + Vector3.up * 0.35f - camPos).normalized;
            Quaternion desired = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 euler = desired.eulerAngles;
            float desiredYaw = euler.y;
            float desiredPitch = euler.x > 180f ? euler.x - 360f : euler.x;
            desiredPitch = Mathf.Clamp(desiredPitch, minPitch, maxPitch);

            float pull = 1f - Mathf.Exp(-3.5f * Time.deltaTime);
            yaw = Mathf.LerpAngle(yaw, desiredYaw, pull);
            pitch = Mathf.Lerp(pitch, desiredPitch, pull);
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
