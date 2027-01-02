using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using FlagBandits.Player;
using FlagBandits.Network;
using FlagBandits.UI;
using FlagBandits.Vehicles;

namespace FlagBandits.Combat
{
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerShooter : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private WeaponSettings weaponSettings;

        [Header("References")]
        [SerializeField] private Transform firePoint;
        [SerializeField] private LineRenderer tracerPrefab;

        private PlayerInput playerInput;
        private PlayerMovement playerMovement;
        private VehicleRider vehicleRider;
        private NetworkShooter networkShooter;
        private WeaponLoadout weaponLoadout;
        private WeaponVisuals weaponVisuals;
        private InputAction attackAction;
        private Camera mainCamera;
        private float nextFireTime;
        private Material tracerMaterial;
        private Material flashMaterial;

        private readonly Dictionary<IDamageable, float> pendingDamageByTarget = new Dictionary<IDamageable, float>();
        private readonly Dictionary<IDamageable, NetworkHealth> netHealthByTarget = new Dictionary<IDamageable, NetworkHealth>();
        private readonly Dictionary<IDamageable, RaycastHit> sampleHitByTarget = new Dictionary<IDamageable, RaycastHit>();
        private readonly List<IDamageable> hitTargetsOrder = new List<IDamageable>();

        public WeaponSettings CurrentWeapon => weaponSettings;

        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            playerMovement = GetComponent<PlayerMovement>();
            vehicleRider = GetComponent<VehicleRider>();
            networkShooter = GetComponent<NetworkShooter>();
            weaponLoadout = GetComponent<WeaponLoadout>();
            weaponVisuals = GetComponent<WeaponVisuals>();
            mainCamera = Camera.main;

            SetupInputActions();

            if (firePoint == null)
            {
                GameObject defaultFirePoint = new GameObject("DefaultFirePoint");
                defaultFirePoint.transform.SetParent(transform);
                defaultFirePoint.transform.localPosition = new Vector3(0.35f, 1.3f, 0.6f);
                firePoint = defaultFirePoint.transform;
            }

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            tracerMaterial = new Material(unlitShader);
            tracerMaterial.color = Color.white;

            flashMaterial = new Material(unlitShader);
            flashMaterial.color = new Color(1f, 0.9f, 0.5f, 1f);
        }

        private void OnEnable()
        {
            SetupInputActions();
        }

        private void OnDisable()
        {
            attackAction?.Disable();
        }

        private void SetupInputActions()
        {
            if (playerInput == null) playerInput = GetComponent<PlayerInput>();
            if (playerInput != null && playerInput.actions != null)
            {
                var playerMap = playerInput.actions.FindActionMap("Player");
                if (playerMap != null && !playerMap.enabled)
                {
                    playerMap.Enable();
                }

                attackAction = playerInput.actions["Attack"];
                attackAction?.Enable();
            }
        }

        private void Update()
        {
            if (weaponLoadout != null && weaponLoadout.CurrentWeapon != null)
            {
                weaponSettings = weaponLoadout.CurrentWeapon;
            }

            if (weaponSettings == null)
            {
                return;
            }

            if (MobileInputState.IsEditingLayout)
            {
                return;
            }

            if (playerMovement != null && playerMovement.AreHandsBusy)
            {
                return;
            }

            if (weaponLoadout != null && !weaponLoadout.HasAmmoForCurrentWeapon())
            {
                return;
            }

            MountedGun mountedGun = GetMountedGun();
            if (mountedGun != null && mountedGun.IsOverheated)
            {
                return;
            }

            bool wantsToFire = false;
            if (attackAction != null && attackAction.enabled)
            {
                wantsToFire = weaponSettings.isAutomatic
                    ? attackAction.IsPressed()
                    : attackAction.WasPressedThisFrame();
            }

            // Direct mouse fallback in case PlayerInput device pairing is unassigned
            if (!wantsToFire && Mouse.current != null && !MobileInputState.ShouldShowTouchControls)
            {
                wantsToFire = weaponSettings.isAutomatic
                    ? Mouse.current.leftButton.isPressed
                    : Mouse.current.leftButton.wasPressedThisFrame;
            }

            // Mobile Fire button (hold-to-fire across weapons for thumb comfort)
            if (!wantsToFire)
            {
                bool touchFire = MobileInputState.ConsumeFireJustPressed() || MobileInputState.IsFirePressed;
                if (touchFire) wantsToFire = true;
            }

            if (wantsToFire && Time.time >= nextFireTime)
            {
                Shoot();
            }
        }

        /// <summary>The buggy's machine gun while this player fires with it, otherwise null.</summary>
        private MountedGun GetMountedGun()
        {
            return weaponSettings.weaponType == WeaponType.VehicleMG && vehicleRider != null ? vehicleRider.Gun : null;
        }

        private void Shoot()
        {
            nextFireTime = Time.time + (1f / Mathf.Max(0.01f, weaponSettings.fireRate));

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            // 1. Immediately turn player body to face camera aim direction
            if (playerMovement != null)
            {
                playerMovement.FaceAimDirection(true);
            }
            else if (mainCamera != null)
            {
                Vector3 flatCamForward = mainCamera.transform.forward;
                flatCamForward.y = 0f;
                if (flatCamForward.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(flatCamForward, Vector3.up);
                }
            }

            if (weaponSettings.weaponType == WeaponType.Melee)
            {
                PerformMeleeAttack();
                return;
            }

            MountedGun mountedGun = GetMountedGun();
            Vector3 startPos = mountedGun != null ? mountedGun.PivotPosition : firePoint.position;
            Vector3 muzzlePos = mountedGun != null ? mountedGun.MuzzlePosition : startPos;
            Vector3 aimTarget = ResolveAimTarget(startPos);
            Vector3 baseDirection = (aimTarget - startPos).normalized;
            if (baseDirection.sqrMagnitude < 0.0001f)
            {
                baseDirection = transform.forward;
            }

            int pellets = Mathf.Max(1, weaponSettings.pelletsPerShot);
            int shotSeed = UnityEngine.Random.Range(1, int.MaxValue);
            var rng = new System.Random(shotSeed);

            pendingDamageByTarget.Clear();
            netHealthByTarget.Clear();
            sampleHitByTarget.Clear();
            hitTargetsOrder.Clear();

            float duration = weaponSettings.tracerDuration > 0f ? weaponSettings.tracerDuration : 0.05f;
            Color tracerCol = weaponSettings.tracerColor;
            float tracerWidth = weaponSettings.tracerWidth > 0f ? weaponSettings.tracerWidth : 0.12f;

            for (int i = 0; i < pellets; i++)
            {
                Vector3 pelletDir = ApplySpread(baseDirection, weaponSettings.spreadAngleDegrees, rng);
                Vector3 pelletEnd = startPos + pelletDir * weaponSettings.maxRange;

                Ray gunRay = new Ray(startPos, pelletDir);
                if (TryGetFirstHitNotSelf(gunRay, weaponSettings.maxRange, out RaycastHit gunHit))
                {
                    pelletEnd = gunHit.point;

                    IDamageable damageable = gunHit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                    {
                        if (!pendingDamageByTarget.ContainsKey(damageable))
                        {
                            pendingDamageByTarget[damageable] = 0f;
                            netHealthByTarget[damageable] = gunHit.collider.GetComponentInParent<NetworkHealth>();
                            sampleHitByTarget[damageable] = gunHit;
                            hitTargetsOrder.Add(damageable);
                        }
                        pendingDamageByTarget[damageable] += weaponSettings.EvaluateDamage(gunHit.distance);
                    }

                    Rigidbody rb = gunHit.collider.attachedRigidbody;
                    if (rb != null && !rb.isKinematic)
                    {
                        float forcePerPellet = weaponSettings.impactForce / pellets;
                        rb.AddForceAtPosition(pelletDir * forcePerPellet, gunHit.point, ForceMode.Impulse);
                    }
                }

                StartCoroutine(SpawnTracerRoutine(muzzlePos, pelletEnd, duration, tracerCol, tracerWidth));
            }

            bool hitAnyDamageable = false;
            bool hitAnyCrit = false;
            for (int i = 0; i < hitTargetsOrder.Count; i++)
            {
                IDamageable target = hitTargetsOrder[i];
                float totalDamage = pendingDamageByTarget[target];
                NetworkHealth victimNetHealth = netHealthByTarget[target];
                RaycastHit sampleHit = sampleHitByTarget[target];
                bool dealt = false;

                if (victimNetHealth != null && networkShooter != null)
                {
                    dealt = networkShooter.SendDamageToVictim(
                        victimNetHealth,
                        totalDamage,
                        transform.position,
                        weaponSettings.maxRange
                    );
                    totalDamage *= NetworkBuggy.GetShotDamageShare(victimNetHealth.GetComponent<NetworkPlayer>());
                }
                else if (target is NetworkBuggy buggy)
                {
                    totalDamage = buggy.TakeShot(totalDamage, mountedGun != null);
                    dealt = totalDamage > 0f;
                }
                else
                {
                    target.TakeDamage(totalDamage, sampleHit.point, sampleHit.normal);
                    dealt = true;
                }

                if (dealt)
                {
                    hitAnyDamageable = true;
                    bool isCrit = totalDamage >= 45f;
                    if (isCrit) hitAnyCrit = true;
                    HudEvents.NotifyDamageDealt(sampleHit.point, totalDamage, isCrit);
                    SpawnImpactSpark(sampleHit.point, sampleHit.normal);
                }
            }

            if (hitAnyDamageable)
            {
                CrosshairUI.TriggerHitMarker();
                UISoundEffects.PlayHitMarker(hitAnyCrit);
            }

            SpawnMuzzleFlash(muzzlePos, baseDirection);
            SpawnShellCasing(muzzlePos);
            UISoundEffects.PlayWeaponShot(weaponSettings.weaponType);
            ApplyShotCameraFeedback(weaponSettings.weaponType);
            weaponVisuals?.PlayFireKick(weaponSettings.weaponType);
            FlagBandits.UI.CrosshairUI.TriggerFireBloom(weaponSettings.weaponType == WeaponType.Shotgun ? 11f : 6f);

            if (networkShooter != null)
            {
                networkShooter.OnLocalShot(startPos, aimTarget, weaponSettings.weaponType, shotSeed);
            }

            if (mountedGun != null)
            {
                mountedGun.AddShotHeat();
                mountedGun.PlayKick();
            }
            weaponLoadout?.ConsumeAmmoAfterShot();
        }

        private void PerformMeleeAttack()
        {
            Vector3 swingOrigin = transform.position + Vector3.up * 0.35f;
            Vector3 aimDir = mainCamera != null
                ? mainCamera.transform.forward
                : transform.forward;
            aimDir.Normalize();

            float range = Mathf.Max(0.5f, weaponSettings.maxRange);
            float sweepRadius = Mathf.Max(0.2f, weaponSettings.meleeSweepRadius);

            RaycastHit bestHit = default;
            IDamageable bestTarget = null;
            float bestDist = float.MaxValue;

            // Check point-blank overlap first so enemies touching our capsule are still hit cleanly.
            Vector3 frontCenter = swingOrigin + aimDir * Mathf.Min(1.0f, range * 0.5f);
            Collider[] nearby = Physics.OverlapSphere(frontCenter, sweepRadius + 0.3f, weaponSettings.hitLayers, QueryTriggerInteraction.Ignore);
            Transform rootTransform = transform.root;

            for (int i = 0; i < nearby.Length; i++)
            {
                if (nearby[i] == null || nearby[i].transform.root == rootTransform) continue;
                IDamageable dmg = nearby[i].GetComponentInParent<IDamageable>();
                if (dmg == null) continue;

                Vector3 closest = nearby[i].ClosestPoint(swingOrigin);
                float dist = Vector3.Distance(swingOrigin, closest);
                if (dist <= range && dist < bestDist && HasClearMeleeSight(swingOrigin, closest, rootTransform, nearby[i]))
                {
                    bestDist = dist;
                    bestTarget = dmg;
                    bestHit = new RaycastHit { point = closest, normal = -aimDir };
                }
            }

            // Also spherecast forward along aim direction up to maxRange.
            RaycastHit[] hits = Physics.SphereCastAll(swingOrigin, sweepRadius, aimDir, range, weaponSettings.hitLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].transform.root == rootTransform) continue;
                IDamageable dmg = hits[i].collider.GetComponentInParent<IDamageable>();
                if (dmg == null) continue;

                if (hits[i].distance < bestDist && HasClearMeleeSight(swingOrigin, hits[i].point, rootTransform, hits[i].collider))
                {
                    bestDist = hits[i].distance;
                    bestTarget = dmg;
                    bestHit = hits[i];
                }
            }

            Vector3 slashEnd = swingOrigin + aimDir * range;
            if (bestTarget != null)
            {
                slashEnd = bestHit.point;
                NetworkHealth victimNetHealth = bestHit.collider != null
                    ? bestHit.collider.GetComponentInParent<NetworkHealth>()
                    : (bestTarget as Component)?.GetComponentInParent<NetworkHealth>();

                bool dealtDamage = true;
                if (victimNetHealth != null && networkShooter != null)
                {
                    dealtDamage = networkShooter.SendDamageToVictim(
                        victimNetHealth,
                        weaponSettings.damage,
                        transform.position,
                        range + sweepRadius + 0.5f
                    );
                }
                else
                {
                    bestTarget.TakeDamage(weaponSettings.damage, bestHit.point, bestHit.normal);
                }

                if (dealtDamage)
                {
                    CrosshairUI.TriggerHitMarker();
                    UISoundEffects.PlayHitMarker(true);
                    HudEvents.NotifyDamageDealt(bestHit.point, weaponSettings.damage * NetworkBuggy.GetStabDamageShare(bestTarget as Component), true);
                    SpawnImpactSpark(bestHit.point, bestHit.normal);
                }
            }

            UISoundEffects.PlayWeaponShot(WeaponType.Melee);
            ApplyShotCameraFeedback(WeaponType.Melee);
            weaponVisuals?.PlayFireKick(WeaponType.Melee);
            FlagBandits.UI.CrosshairUI.TriggerFireBloom(8f);
            SpawnMeleeSlashEffect(swingOrigin, aimDir);

            if (networkShooter != null)
            {
                networkShooter.OnLocalShot(swingOrigin, slashEnd, WeaponType.Melee, 0);
            }
        }

        private bool HasClearMeleeSight(Vector3 origin, Vector3 targetPoint, Transform selfRoot, Collider targetCollider)
        {
            Vector3 toTarget = targetPoint - origin;
            float dist = toTarget.magnitude;
            if (dist < 0.05f) return true;

            RaycastHit[] blockers = Physics.RaycastAll(origin, toTarget / dist, dist, weaponSettings.hitLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < blockers.Length; i++)
            {
                if (blockers[i].collider == null) continue;
                if (blockers[i].transform.root == selfRoot) continue;
                if (blockers[i].collider == targetCollider || blockers[i].transform.root == targetCollider.transform.root) continue;
                return false;
            }
            return true;
        }

        private Vector3 ResolveAimTarget(Vector3 startPos)
        {
            if (mainCamera != null)
            {
                Ray camRay = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (TryGetFirstHitNotSelf(camRay, weaponSettings.maxRange, out RaycastHit camHit))
                {
                    return camHit.point;
                }
                return camRay.GetPoint(weaponSettings.maxRange);
            }
            return startPos + transform.forward * weaponSettings.maxRange;
        }

        public static Vector3 ApplySpread(Vector3 direction, float spreadAngleDegrees, System.Random rng)
        {
            if (spreadAngleDegrees <= 0.001f || rng == null)
            {
                return direction;
            }

            float angleRad = spreadAngleDegrees * Mathf.Deg2Rad;
            // Uniform angle within cone
            float u = (float)rng.NextDouble();
            float v = (float)rng.NextDouble();
            float theta = u * Mathf.PI * 2f;
            float phi = Mathf.Sqrt(v) * angleRad;

            Vector3 localOffset = new Vector3(
                Mathf.Sin(phi) * Mathf.Cos(theta),
                Mathf.Sin(phi) * Mathf.Sin(theta),
                Mathf.Cos(phi)
            );

            Quaternion rot = Quaternion.FromToRotation(Vector3.forward, direction.normalized);
            return (rot * localOffset).normalized;
        }

        private void SpawnMeleeSlashEffect(Vector3 origin, Vector3 direction)
        {
            GameObject slashObj = new GameObject("MeleeSlash");
            slashObj.transform.position = origin + direction * 0.9f;
            slashObj.transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, -35f);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            quad.name = "SlashArc";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(slashObj.transform, false);
            quad.transform.localScale = new Vector3(1.1f, 0.08f, 0.45f);

            var rend = quad.GetComponent<MeshRenderer>();
            if (rend != null && flashMaterial != null)
            {
                rend.material = flashMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Destroy(slashObj, 0.1f);
        }

        private void ApplyShotCameraFeedback(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Shotgun:
                    ThirdPersonCamera.AddShake(0.24f, 0.16f);
                    ThirdPersonCamera.AddRecoil(1.9f);
                    break;
                case WeaponType.Rifle:
                    ThirdPersonCamera.AddShake(0.07f, 0.08f);
                    ThirdPersonCamera.AddRecoil(0.55f);
                    break;
                case WeaponType.VehicleMG:
                    ThirdPersonCamera.AddShake(0.05f, 0.06f);
                    ThirdPersonCamera.AddRecoil(0.25f);
                    break;
                case WeaponType.Melee:
                    ThirdPersonCamera.AddShake(0.11f, 0.10f);
                    ThirdPersonCamera.AddRecoil(0.45f);
                    break;
                default:
                    ThirdPersonCamera.AddShake(0.05f, 0.07f);
                    ThirdPersonCamera.AddRecoil(0.35f);
                    break;
            }
        }

        private void SpawnShellCasing(Vector3 muzzlePos)
        {
            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shell.name = "ShellCasing";
            Destroy(shell.GetComponent<Collider>());
            shell.transform.position = muzzlePos - transform.forward * 0.2f + transform.right * 0.12f;
            shell.transform.localScale = new Vector3(0.03f, 0.03f, 0.08f);
            shell.transform.rotation = UnityEngine.Random.rotation;

            var rend = shell.GetComponent<MeshRenderer>();
            if (rend != null && flashMaterial != null)
            {
                rend.material = flashMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            StartCoroutine(AnimateShellCasing(shell.transform, transform.right * UnityEngine.Random.Range(1.4f, 2.4f) + Vector3.up * UnityEngine.Random.Range(1.5f, 2.3f) - transform.forward * UnityEngine.Random.Range(0.1f, 0.6f)));
        }

        private IEnumerator AnimateShellCasing(Transform shell, Vector3 velocity)
        {
            float elapsed = 0f;
            const float lifetime = 0.42f;
            Vector3 spin = new Vector3(UnityEngine.Random.Range(420f, 720f), UnityEngine.Random.Range(240f, 540f), 0f);
            while (elapsed < lifetime && shell != null)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                velocity.y -= 9.8f * dt;
                shell.position += velocity * dt;
                shell.Rotate(spin * dt);
                yield return null;
            }
            if (shell != null) Destroy(shell.gameObject);
        }

        private void SpawnImpactSpark(Vector3 point, Vector3 normal)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spark.name = "ImpactSpark";
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = point + normal * 0.05f;
            spark.transform.rotation = UnityEngine.Random.rotation;
            spark.transform.localScale = Vector3.one * 0.14f;

            var rend = spark.GetComponent<MeshRenderer>();
            if (rend != null && flashMaterial != null)
            {
                rend.material = flashMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Destroy(spark, 0.11f);
        }

        private void SpawnMuzzleFlash(Vector3 position, Vector3 direction)
        {
            GameObject flashObj = new GameObject("MuzzleFlash");
            flashObj.transform.position = position;
            flashObj.transform.rotation = Quaternion.LookRotation(direction);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "FlashVisual";
            quad.transform.SetParent(flashObj.transform, false);
            quad.transform.localScale = Vector3.one * 0.3f;
            quad.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            Destroy(quad.GetComponent<Collider>());
            var quadRenderer = quad.GetComponent<MeshRenderer>();
            if (quadRenderer != null && flashMaterial != null)
            {
                quadRenderer.material = flashMaterial;
                quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Light flashLight = flashObj.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.85f, 0.4f);
            flashLight.range = 3.5f;
            flashLight.intensity = 3.0f;
            flashLight.shadows = LightShadows.None;

            Destroy(flashObj, 0.04f);
        }

        private IEnumerator SpawnTracerRoutine(Vector3 start, Vector3 end, float duration, Color color, float startWidth)
        {
            LineRenderer tracer;
            if (tracerPrefab != null)
            {
                tracer = Instantiate(tracerPrefab, start, Quaternion.identity);
            }
            else
            {
                GameObject lineObj = new GameObject("BulletTracer");
                tracer = lineObj.AddComponent<LineRenderer>();
                tracer.material = tracerMaterial;
                tracer.startWidth = startWidth;
                tracer.endWidth = startWidth * 0.42f;
                tracer.startColor = color;
                tracer.endColor = new Color(color.r, color.g * 0.65f, color.b * 0.3f, 0.75f);
                tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tracer.receiveShadows = false;
            }

            tracer.positionCount = 2;
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, end);

            yield return new WaitForSeconds(duration);

            if (tracer != null)
            {
                Destroy(tracer.gameObject);
            }
        }

        private bool TryGetFirstHitNotSelf(Ray ray, float maxDistance, out RaycastHit closestHit)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, weaponSettings.hitLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            Transform rootTransform = transform.root;
            Transform vehicleRoot = vehicleRider != null ? vehicleRider.VehicleRoot : null;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitRoot = hits[i].transform.root;
                if (hitRoot != rootTransform && (vehicleRoot == null || !vehicleRider.IsOwnCrew(hitRoot)))
                {
                    closestHit = hits[i];
                    return true;
                }
            }

            closestHit = default;
            return false;
        }

        public void SetWeaponSettings(WeaponSettings newSettings)
        {
            weaponSettings = newSettings;
        }
    }
}
