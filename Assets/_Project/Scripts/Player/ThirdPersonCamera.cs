using System.Collections.Generic;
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

        // Collision state: current length of each camera leg (up, sideways, back)
        private const int MaxHitBuffer = 256;
        private const float LegClearanceStep = 0.02f;
        private const float NearPlaneMargin = 0.01f;
        private RaycastHit[] collisionHits = new RaycastHit[32];
        private float currentLift;
        private float currentShoulder;
        private float currentDistance;
        private float currentClearance;
        private Vector3 unshakenPosition;
        private PlayerSettings fallbackSettings;

        // Target renderers hidden while the camera is too close to the body
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private bool isTargetHidden;

        private readonly TouchAimAssist aimAssist = new TouchAimAssist();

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

        /// <summary>While riding: ignore the vehicle's own collider and look from further away. Null = on foot.</summary>
        public void SetVehicle(Transform ridden, float extraDistance)
        {
            vehicle = ridden;
            extraCameraDistance = ridden != null ? extraDistance : 0f;
        }

        /// <summary>Direction the player looks in, in degrees. 0 = north (+Z).</summary>
        public float Yaw => yaw;

        /// <summary>Turns the view along with a vehicle.</summary>
        public void TurnBy(float degrees)
        {
            yaw += degrees;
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
                if (target != value) SetTargetHidden(false);
                target = value;
                if (target != null) yaw = target.eulerAngles.y; // start looking where the player faces
                SnapBehindTarget();
            }
        }

        public PlayerSettings Settings
        {
            get => settings;
            set
            {
                settings = value;
                ApplySettings();
            }
        }

        private PlayerSettings Config
        {
            get
            {
                if (settings != null) return settings;
                if (fallbackSettings == null) fallbackSettings = ScriptableObject.CreateInstance<PlayerSettings>();
                return fallbackSettings;
            }
        }

        public bool IsCursorLocked => isCursorLocked;

        private Transform vehicle;
        private float extraCameraDistance;

        private PlayerMovement targetMovement;
        private float normalFieldOfView;
        private float sprintView; // 0 = normal, 1 = fully zoomed out

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
            {
                cam = Camera.main;
            }
            if (cam != null) normalFieldOfView = cam.fieldOfView;
            if (!TryGetComponent(out SprintDust _)) gameObject.AddComponent<SprintDust>();

            ApplySettings();
            ResolveTarget();
            SnapBehindTarget();
        }

        private void OnDisable()
        {
            SetTargetHidden(false);
        }

        private void OnDestroy()
        {
            if (fallbackSettings != null) Destroy(fallbackSettings);
        }

        private void ApplySettings()
        {
            MobileControlsSettings.SetActive(settings != null ? settings.mobileControls : null);

            // cam is only set at runtime, so editor setup scripts never change the scene camera here.
            if (cam == null || settings == null) return;
            if (settings.cameraNearClip > 0f && settings.cameraNearClip < cam.nearClipPlane)
            {
                cam.nearClipPlane = settings.cameraNearClip;
            }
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
            UpdateOrbit(true);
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
            bool hasTouchLook = lookDelta.sqrMagnitude > 0.0001f;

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
            else if (!hasTouchLook && !MobileInputState.IsFirePressed)
            {
                return;
            }

            SettingsStore.EnsureLoaded();
            float sensitivity = (settings != null ? settings.mouseSensitivity : 2.0f) * SettingsStore.MouseSensitivity;
            bool invertY = (settings != null && settings.invertY) || SettingsStore.InvertY;
            float minPitch = settings != null ? settings.minPitch : -35f;
            float maxPitch = settings != null ? settings.maxPitch : 65f;

            float pitchSign = invertY ? 1f : -1f;
            float yawInput = lookDelta.x * sensitivity * 0.1f;
            float pitchInput = pitchSign * lookDelta.y * sensitivity * 0.1f;

            yaw += yawInput;
            pitch = Mathf.Clamp(pitch + pitchInput, minPitch, maxPitch);

            MobileControlsSettings mobile = MobileControlsSettings.Active;
            float degreesTurned = Mathf.Sqrt(yawInput * yawInput + pitchInput * pitchInput);
            aimAssist.TrackPlayerAim(degreesTurned, Time.deltaTime, mobile);
            if (MobileInputState.ShouldShowTouchControls && MobileInputState.IsFirePressed)
            {
                aimAssist.ApplyPull(unshakenPosition, ref yaw, ref pitch, minPitch, maxPitch, Time.deltaTime, mobile);
            }
        }

        private void LateUpdate()
        {
            UpdateSprintView();

            if (hasExternalViewOverride)
            {
                SetTargetHidden(false);
                float t = 1f - Mathf.Exp(-10f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, externalViewPos, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, externalViewRot, t);
                return;
            }

            if (target == null)
            {
                SetTargetHidden(false);
                ResolveTarget();
                if (target == null) return;
            }

            UpdateOrbit(false);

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
                float shakeLength = shakeOffset.magnitude;
                if (shakeLength > 0.0001f)
                {
                    Vector3 shakeDir = shakeOffset / shakeLength;
                    transform.position += shakeDir * SweepClearLength(transform.position, shakeDir, shakeLength, currentClearance);
                }
            }
        }

        // A wider view makes a sprint visible. Turning speed does not depend on it, so aiming feels the same.
        private void UpdateSprintView()
        {
            if (cam == null) return;
            if (target != null && (targetMovement == null || targetMovement.transform != target)) target.TryGetComponent(out targetMovement);

            bool isOnFoot = vehicle == null && !hasExternalViewOverride;
            bool isSprinting = isOnFoot && targetMovement != null && targetMovement.IsSprinting;
            PlayerSettings config = Config;
            float seconds = isSprinting ? config.sprintFovInSeconds : config.sprintFovOutSeconds;
            sprintView = Mathf.MoveTowards(sprintView, isSprinting ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, seconds));
            cam.fieldOfView = normalFieldOfView + config.sprintFovBoost * Mathf.SmoothStep(0f, 1f, sprintView);
        }

        /// <summary>
        /// Places the camera by sweeping a sphere from inside the player's head up to the pivot, sideways to
        /// the shoulder, then backwards. Each leg starts where the previous one ended, so no point of the
        /// path can be inside or behind a wall.
        /// </summary>
        private void UpdateOrbit(bool snap)
        {
            PlayerSettings config = Config;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            float ease = snap ? 1f : 1f - Mathf.Exp(-config.cameraReturnSpeed * Time.deltaTime);

            // Every leg uses a slightly smaller sphere than the one before, so it never starts touching a wall.
            currentClearance = GetCameraClearance(config);
            float lift = config.cameraPivotHeight + config.cameraShoulderOffset.y - config.cameraHeadHeight;

            Vector3 position = target.position + Vector3.up * config.cameraHeadHeight;
            position = MoveAlongLeg(position, Vector3.up, lift,
                currentClearance + LegClearanceStep * 3f, ease, ref currentLift);
            position = MoveAlongLeg(position, rotation * Vector3.right, config.cameraShoulderOffset.x,
                currentClearance + LegClearanceStep * 2f, ease, ref currentShoulder);
            position = MoveAlongLeg(position, rotation * Vector3.back, config.cameraDistance + extraCameraDistance,
                currentClearance + LegClearanceStep, ease, ref currentDistance);

            unshakenPosition = position;
            transform.SetPositionAndRotation(position, rotation);
            UpdateTargetVisibility(position, config);
        }

        /// <summary>Moves along one leg. Shortens instantly when blocked and eases back out when clear.</summary>
        private Vector3 MoveAlongLeg(Vector3 start, Vector3 direction, float length, float radius, float ease, ref float current)
        {
            if (length < 0f)
            {
                direction = -direction;
                length = -length;
            }

            float clear = SweepClearLength(start, direction, length, radius);
            current = clear <= current ? clear : Mathf.Lerp(current, clear, ease);
            return start + direction * current;
        }

        private float SweepClearLength(Vector3 start, Vector3 direction, float length, float radius)
        {
            if (length <= 0.0001f) return 0f;

            LayerMask mask = Config.cameraCollisionLayers;
            int count = Physics.SphereCastNonAlloc(
                start, radius, direction, collisionHits, length, mask, QueryTriggerInteraction.Ignore);

            // A full buffer may have dropped the nearest wall: grow it and repeat (rare).
            while (count == collisionHits.Length && collisionHits.Length < MaxHitBuffer)
            {
                collisionHits = new RaycastHit[collisionHits.Length * 2];
                count = Physics.SphereCastNonAlloc(
                    start, radius, direction, collisionHits, length, mask, QueryTriggerInteraction.Ignore);
            }

            float clear = length;
            Transform ownRoot = target != null ? target.root : null;
            for (int i = 0; i < count; i++)
            {
                Collider hitCollider = collisionHits[i].collider;
                if (hitCollider is CharacterController) continue;
                if (hitCollider.transform.root == ownRoot) continue;
                if (vehicle != null && hitCollider.transform.root == vehicle) continue;

                float hitDistance = collisionHits[i].distance;
                // Distance 0 means the sphere already overlaps this collider at the start.
                if (hitDistance <= 0f && IsMovingAway(hitCollider, start, direction)) continue;

                clear = Mathf.Min(clear, hitDistance);
            }
            return clear;
        }

        /// <summary>
        /// True when moving along direction cannot go deeper into an overlapped convex collider.
        /// Unknown shapes count as blocking.
        /// </summary>
        private static bool IsMovingAway(Collider other, Vector3 point, Vector3 direction)
        {
            bool isConvex = other is BoxCollider || other is SphereCollider || other is CapsuleCollider
                || (other is MeshCollider mesh && mesh.convex);
            if (!isConvex) return false;

            Vector3 away = point - other.ClosestPoint(point);
            return away.sqrMagnitude > 0.000001f && Vector3.Dot(away, direction) >= 0f;
        }

        /// <summary>Sphere radius that keeps all four near plane corners out of walls.</summary>
        private float GetCameraClearance(PlayerSettings config)
        {
            if (cam == null) return config.cameraCollisionRadius;

            float near = cam.nearClipPlane;
            float halfHeight = near * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect;
            float cornerDistance = Mathf.Sqrt(near * near + halfHeight * halfHeight + halfWidth * halfWidth);
            return Mathf.Max(config.cameraCollisionRadius, cornerDistance + NearPlaneMargin);
        }

        private void UpdateTargetVisibility(Vector3 cameraPosition, PlayerSettings config)
        {
            // Distance to the vertical center line of the body
            Vector3 offset = cameraPosition - target.position;
            float halfLine = Mathf.Abs(config.cameraHeadHeight);
            offset.y -= Mathf.Clamp(offset.y, -halfLine, halfLine);

            float limit = config.cameraHideBodyDistance + (isTargetHidden ? config.cameraHideBodyHysteresis : 0f);
            SetTargetHidden(offset.sqrMagnitude < limit * limit);
        }

        /// <summary>
        /// Uses forceRenderingOff (local, separate from Renderer.enabled) so death/respawn visuals stay in control.
        /// </summary>
        private void SetTargetHidden(bool hidden)
        {
            if (isTargetHidden == hidden) return;
            isTargetHidden = hidden;

            if (hidden) target.GetComponentsInChildren(true, hiddenRenderers);

            for (int i = 0; i < hiddenRenderers.Count; i++)
            {
                if (hiddenRenderers[i] != null) hiddenRenderers[i].forceRenderingOff = hidden;
            }

            if (!hidden) hiddenRenderers.Clear();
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
