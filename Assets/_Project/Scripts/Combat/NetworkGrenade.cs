using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.UI;

namespace FlagBandits.Combat
{
    /// <summary>
    /// Throwable frag grenade. Works both networked (Fusion 2 Shared Mode, thrower owns
    /// physics & fuse, broadcasts explosion visuals + damage RPCs) and offline.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class NetworkGrenade : NetworkBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private GrenadeSettings settings;

        [Networked] public Team ThrowerTeam { get; set; }
        [Networked] public PlayerRef ThrowerPlayer { get; set; }
        [Networked] public NetworkBool Exploded { get; set; }
        [Networked] public Vector3 ExplosionPos { get; set; }
        [Networked] public TickTimer FuseTimer { get; set; }

        private Rigidbody rb;
        private SphereCollider sphereCollider;
        private Renderer[] renderers;

        private bool hasAuthorityLocal;
        private bool localInitialized;
        private bool visualsTriggered;
        private float offlineFuseRemaining;
        private float despawnDelayTimer = -1f;
        private Vector3 pendingVelocity;
        private bool hasPendingVelocity;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            sphereCollider = GetComponent<SphereCollider>();
            renderers = GetComponentsInChildren<Renderer>();
        }

        /// <summary>
        /// Configures initial throw velocity and ownership (works both before/during Spawned and offline).
        /// </summary>
        public void InitializeThrow(Vector3 velocity, Team throwerTeam, PlayerRef throwerPlayer, GrenadeSettings grenadeSettings, Transform throwerRoot)
        {
            if (grenadeSettings != null)
            {
                settings = grenadeSettings;
            }

            pendingVelocity = velocity;
            hasPendingVelocity = true;

            if (Object != null && Object.IsValid)
            {
                if (HasStateAuthority)
                {
                    ThrowerTeam = throwerTeam;
                    ThrowerPlayer = throwerPlayer;
                }
            }
            else
            {
                ThrowerTeam = throwerTeam;
                ThrowerPlayer = throwerPlayer;
                hasAuthorityLocal = true;
                offlineFuseRemaining = settings != null ? settings.fuseSeconds : 2.2f;
                ApplyInitialPhysics();
            }

            if (throwerRoot != null && sphereCollider != null)
            {
                StartCoroutine(TemporarilyIgnoreThrowerRoutine(throwerRoot));
            }
        }

        public override void Spawned()
        {
            if (settings == null)
            {
                settings = Resources.Load<GrenadeSettings>("GrenadeSettings");
            }

            hasAuthorityLocal = HasStateAuthority;

            if (HasStateAuthority)
            {
                float fuse = settings != null ? settings.fuseSeconds : 2.2f;
                FuseTimer = TickTimer.CreateFromSeconds(Runner, fuse);
                Exploded = false;
                ApplyInitialPhysics();
            }
            else if (rb != null)
            {
                // Remote proxies follow NetworkTransform cleanly without fighting local physics.
                rb.isKinematic = true;
            }

            localInitialized = true;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (!Exploded)
            {
                if (FuseTimer.Expired(Runner))
                {
                    Detonate();
                }
            }
            else if (despawnDelayTimer > 0f)
            {
                despawnDelayTimer -= Runner.DeltaTime;
                if (despawnDelayTimer <= 0f)
                {
                    Runner.Despawn(Object);
                }
            }
        }

        private void Update()
        {
            // Offline mode fallback (no active Fusion NetworkObject)
            if ((Object == null || !Object.IsValid) && !localInitialized)
            {
                if (!hasAuthorityLocal) return;

                if (!Exploded)
                {
                    offlineFuseRemaining -= Time.deltaTime;
                    if (offlineFuseRemaining <= 0f)
                    {
                        Detonate();
                    }
                }
            }
        }

        public override void Render()
        {
            if (Exploded && !visualsTriggered)
            {
                TriggerExplosionVisuals(ExplosionPos);
            }
        }

        private void ApplyInitialPhysics()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null) return;

            rb.isKinematic = false;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (hasPendingVelocity)
            {
                rb.linearVelocity = pendingVelocity;
                rb.angularVelocity = Random.insideUnitSphere * 8f;
                hasPendingVelocity = false;
            }
        }

        private IEnumerator TemporarilyIgnoreThrowerRoutine(Transform throwerRoot)
        {
            Collider[] throwerCols = throwerRoot.GetComponentsInChildren<Collider>();
            for (int i = 0; i < throwerCols.Length; i++)
            {
                if (throwerCols[i] != null && sphereCollider != null)
                {
                    Physics.IgnoreCollision(sphereCollider, throwerCols[i], true);
                }
            }

            yield return new WaitForSeconds(0.25f);

            if (sphereCollider != null)
            {
                for (int i = 0; i < throwerCols.Length; i++)
                {
                    if (throwerCols[i] != null)
                    {
                        Physics.IgnoreCollision(sphereCollider, throwerCols[i], false);
                    }
                }
            }
        }

        private void Detonate()
        {
            Vector3 pos = transform.position;
            Exploded = true;
            ExplosionPos = pos;

            HideGrenadeBody();
            ApplySplashDamage(pos);
            FlagBandits.Vehicles.GadgetHazard.LightOil(pos);
            TriggerExplosionVisuals(pos);

            if (Object != null && Object.IsValid && Runner != null && Runner.IsRunning)
            {
                despawnDelayTimer = 0.25f;
            }
            else
            {
                Destroy(gameObject, 0.4f);
            }
        }

        private void HideGrenadeBody()
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            if (sphereCollider != null)
            {
                sphereCollider.enabled = false;
            }

            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].enabled = false;
                }
            }
        }

        private void ApplySplashDamage(Vector3 center)
        {
            float radius = settings != null ? settings.explosionRadius : 4.5f;
            float maxDmg = settings != null ? settings.maxDamage : 100f;
            float minDmg = settings != null ? settings.minDamage : 20f;
            float selfMult = settings != null ? settings.selfDamageMultiplier : 0.5f;
            float impulse = settings != null ? settings.explosionImpulse : 450f;
            LayerMask mask = settings != null ? settings.damageLayers : ~0;

            Collider[] hits = Physics.OverlapSphere(center, radius, mask, QueryTriggerInteraction.Ignore);
            var processed = new HashSet<IDamageable>();
            bool hitAnyEnemy = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null) continue;

                if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic)
                {
                    col.attachedRigidbody.AddExplosionForce(impulse, center, radius, 0.6f, ForceMode.Impulse);
                }

                IDamageable dmgTarget = col.GetComponentInParent<IDamageable>();
                if (dmgTarget == null || !processed.Add(dmgTarget)) continue;

                Vector3 closestPoint = col.ClosestPoint(center);
                float dist = Vector3.Distance(center, closestPoint);
                if (dist > radius) continue;

                if (!HasLineOfSight(center, col, mask)) continue;

                float t = Mathf.Clamp01(dist / Mathf.Max(0.01f, radius));
                float damage = Mathf.Lerp(maxDmg, minDmg, t);

                NetworkPlayer victimNetPlayer = col.GetComponentInParent<NetworkPlayer>();
                NetworkHealth victimNetHealth = col.GetComponentInParent<NetworkHealth>();

                if (victimNetPlayer != null && victimNetPlayer.Object != null && victimNetPlayer.Object.IsValid)
                {
                    if (FlagBandits.Vehicles.NetworkBuggy.IsShieldedFromBlast(victimNetPlayer)) continue;
                    bool isSelf = !victimNetPlayer.IsBot && victimNetPlayer.Object.StateAuthority == ThrowerPlayer;
                    bool isTeammate = !isSelf && ThrowerTeam != Team.None && victimNetPlayer.PlayerTeam == ThrowerTeam;

                    if (isTeammate) continue;

                    if (isSelf)
                    {
                        damage *= selfMult;
                    }
                    else
                    {
                        hitAnyEnemy = true;
                    }

                    if (damage <= 0.1f) continue;

                    if (victimNetHealth != null)
                    {
                        NetworkId attackerId = ThrowerPlayer != PlayerRef.None && NetworkPlayer.TryGetPlayer(ThrowerPlayer, out var thrower) && thrower.Object != null
                            ? thrower.Object.Id
                            : default;
                        victimNetHealth.RPC_ReceiveAttributedDamage(damage, center, radius + 1.5f, isSelf ? Team.None : ThrowerTeam, attackerId, "Grenade");
                    }
                }
                else
                {
                    // Offline TargetDummy or non-networked IDamageable
                    hitAnyEnemy = true;
                    Vector3 normal = (closestPoint - center).sqrMagnitude > 0.0001f
                        ? (closestPoint - center).normalized
                        : Vector3.up;
                    dmgTarget.TakeDamage(damage, closestPoint, normal);
                }
            }

            if (hitAnyEnemy)
            {
                CrosshairUI.TriggerHitMarker();
            }
        }

        private bool HasLineOfSight(Vector3 explosionCenter, Collider targetCol, LayerMask mask)
        {
            Vector3 probeOrigin = explosionCenter + Vector3.up * 0.2f;
            Vector3 targetPoint = targetCol.bounds.center;
            Vector3 toTarget = targetPoint - probeOrigin;
            float dist = toTarget.magnitude;
            if (dist < 0.05f) return true;

            Transform targetRoot = targetCol.transform.root;
            RaycastHit[] blockers = Physics.RaycastAll(probeOrigin, toTarget / dist, dist, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < blockers.Length; i++)
            {
                Collider b = blockers[i].collider;
                if (b == null || b == sphereCollider) continue;
                if (b.transform.root == targetRoot) continue;
                if (b.GetComponentInParent<NetworkGrenade>() != null) continue;
                if (FlagBandits.Vehicles.NetworkBuggy.IsCrew(b)) continue;
                return false;
            }
            return true;
        }

        private void TriggerExplosionVisuals(Vector3 pos)
        {
            if (visualsTriggered) return;
            visualsTriggered = true;

            HideGrenadeBody();

            float radius = settings != null ? settings.explosionRadius : 4.5f;
            GameObject vfxObj = new GameObject("GrenadeExplosionVFX");
            vfxObj.transform.position = pos;
            var vfx = vfxObj.AddComponent<GrenadeExplosionVisual>();
            vfx.Initialize(radius);
        }

        public void SetSettings(GrenadeSettings newSettings)
        {
            settings = newSettings;
        }
    }

    /// <summary>
    /// Lightweight expanding blast sphere + light flash for grenade detonation.
    /// </summary>
    public class GrenadeExplosionVisual : MonoBehaviour
    {
        private float maxRadius = 4.5f;
        private float duration = 0.35f;
        private float elapsed;
        private GameObject sphereObj;
        private Material blastMat;
        private Light blastLight;

        public void Initialize(float radius)
        {
            maxRadius = Mathf.Max(1f, radius);

            sphereObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphereObj.GetComponent<Collider>());
            sphereObj.transform.SetParent(transform, false);
            sphereObj.transform.localScale = Vector3.one * 0.5f;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            blastMat = new Material(shader);
            blastMat.color = new Color(1f, 0.55f, 0.1f, 0.85f);

            var rend = sphereObj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = blastMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            blastLight = gameObject.AddComponent<Light>();
            blastLight.type = LightType.Point;
            blastLight.color = new Color(1f, 0.65f, 0.2f);
            blastLight.range = maxRadius * 2f;
            blastLight.intensity = 6f;
            blastLight.shadows = LightShadows.None;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (sphereObj != null)
            {
                float scale = Mathf.Lerp(0.6f, maxRadius * 2f, Mathf.Sin(t * Mathf.PI * 0.5f));
                sphereObj.transform.localScale = Vector3.one * scale;
            }

            if (blastMat != null)
            {
                Color c = Color.Lerp(new Color(1f, 0.7f, 0.2f, 0.9f), new Color(1f, 0.25f, 0.05f, 0f), t);
                blastMat.color = c;
            }

            if (blastLight != null)
            {
                blastLight.intensity = Mathf.Lerp(6f, 0f, t);
            }

            if (elapsed >= duration)
            {
                if (blastMat != null) Destroy(blastMat);
                Destroy(gameObject);
            }
        }
    }
}
