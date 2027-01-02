using UnityEngine;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Vehicles;

namespace FlagBandits.Network
{
    /// <summary>
    /// Networked shooting. The local PlayerShooter handles input and local raycasting.
    /// This component broadcasts equipped weapon state, visual effects (tracers, muzzle flash,
    /// shotgun pellets, melee swing) to remote clients and sends damage RPCs to victims.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkShooter : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform firePoint;
        [SerializeField] private WeaponSettings shotgunSettings;
        [SerializeField] private WeaponSettings rifleSettings;
        [SerializeField] private WeaponSettings pistolSettings;

        // Networked tick state — synced to remotes for visual parity.
        [Networked] public WeaponType EquippedWeapon { get; set; }
        [Networked] public int ShotCount { get; set; }
        [Networked] public Vector3 LastHitPoint { get; set; }
        [Networked] public Vector3 LastFireOrigin { get; set; }
        [Networked] public WeaponType LastShotWeapon { get; set; }
        [Networked] public int LastShotSeed { get; set; }

        /// <summary>Up or down angle of the last shot, as Unity's X rotation.</summary>
        public float LastShotPitch => ShotCount > 0 ? -Mathf.Asin((LastHitPoint - LastFireOrigin).normalized.y) * Mathf.Rad2Deg : 0f;

        private int localShotCount;
        private Material tracerMaterial;
        private Material flashMaterial;
        private WeaponVisuals weaponVisuals;
        private NetworkPlayer networkPlayer;

        private void Awake()
        {
            weaponVisuals = GetComponent<WeaponVisuals>();
            networkPlayer = GetComponent<NetworkPlayer>();

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

            tracerMaterial = new Material(unlitShader);
            tracerMaterial.color = Color.white;

            flashMaterial = new Material(unlitShader);
            flashMaterial.color = new Color(1f, 0.9f, 0.5f, 1f);
        }

        public override void Spawned()
        {
            localShotCount = ShotCount;

            if (firePoint == null)
            {
                var fp = transform.Find("DefaultFirePoint");
                if (fp != null) firePoint = fp;
            }

            if (weaponVisuals == null)
            {
                weaponVisuals = GetComponent<WeaponVisuals>();
            }
            weaponVisuals?.SetEquippedWeapon(EquippedWeapon);
        }

        public override void Render()
        {
            // Bots have no PlayerShooter to draw their shots, so their owner draws them here too.
            if (!HasStateAuthority || networkPlayer.IsBot)
            {
                weaponVisuals?.SetEquippedWeapon(EquippedWeapon);

                if (ShotCount != localShotCount)
                {
                    PlayRemoteShotVisuals();
                    localShotCount = ShotCount;
                }
            }
        }

        public void SetEquippedWeapon(WeaponType type)
        {
            if (Object != null && Object.IsValid && HasStateAuthority)
            {
                EquippedWeapon = type;
            }
        }

        /// <summary>
        /// Called by the LOCAL PlayerShooter when the local player fires.
        /// Updates networked state so remotes can render visuals.
        /// </summary>
        public void OnLocalShot(Vector3 origin, Vector3 hitPoint, WeaponType weaponType = WeaponType.Pistol, int shotSeed = 0)
        {
            if (Object == null || !Object.IsValid || !HasStateAuthority) return;

            LastFireOrigin = origin;
            LastHitPoint = hitPoint;
            LastShotWeapon = weaponType;
            LastShotSeed = shotSeed;
            ShotCount++;
        }

        /// <summary>
        /// Send a damage RPC to the victim. The victim's client validates and applies.
        /// In Shared Mode, any client can call RPCs on any NetworkObject.
        /// Returns false if no damage was sent (no victim, or the victim is a teammate).
        /// </summary>
        public bool SendDamageToVictim(NetworkHealth victimHealth, float damage, Vector3 shooterPos, float maxRange)
        {
            if (victimHealth == null) return false;

            Team team = networkPlayer != null ? networkPlayer.PlayerTeam : Team.None;
            if (victimHealth.IsFriendlyFire(team)) return false;

            NetworkId attackerId = Object != null && Object.IsValid ? Object.Id : default;
            victimHealth.RPC_ReceiveAttributedDamage(damage, shooterPos, maxRange, team, attackerId, GetKillLabel(EquippedWeapon));
            return true;
        }

        private static string GetKillLabel(WeaponType weapon)
        {
            return weapon == WeaponType.VehicleMG ? "Mounted MG" : weapon.ToString();
        }

        // ---- Remote Visual Effects ----

        private void PlayRemoteShotVisuals()
        {
            weaponVisuals?.PlayFireKick(LastShotWeapon);

            if (LastShotWeapon == WeaponType.Melee)
            {
                Vector3 dir = (LastHitPoint - LastFireOrigin).normalized;
                if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
                SpawnRemoteMeleeSlash(LastFireOrigin, dir);
                return;
            }

            Vector3 baseDir = (LastHitPoint - LastFireOrigin).normalized;
            if (baseDir.sqrMagnitude < 0.001f) baseDir = transform.forward;

            if (LastShotWeapon == WeaponType.Shotgun)
            {
                int pellets = shotgunSettings != null ? Mathf.Max(1, shotgunSettings.pelletsPerShot) : 8;
                float spread = shotgunSettings != null ? shotgunSettings.spreadAngleDegrees : 7.5f;
                float range = shotgunSettings != null ? shotgunSettings.maxRange : 22f;
                Color col = shotgunSettings != null ? shotgunSettings.tracerColor : new Color(1f, 0.45f, 0.15f, 1f);
                float width = shotgunSettings != null && shotgunSettings.tracerWidth > 0f ? shotgunSettings.tracerWidth : 0.08f;

                var rng = new System.Random(LastShotSeed != 0 ? LastShotSeed : 1);
                for (int i = 0; i < pellets; i++)
                {
                    Vector3 pelletDir = PlayerShooter.ApplySpread(baseDir, spread, rng);
                    Vector3 pelletEnd = LastFireOrigin + pelletDir * range;
                    if (Physics.Raycast(LastFireOrigin, pelletDir, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
                    {
                        pelletEnd = hit.point;
                    }
                    SpawnRemoteTracer(LastFireOrigin, pelletEnd, col, width);
                }

                SpawnRemoteMuzzleFlash(LastFireOrigin, baseDir);
                return;
            }

            if (LastShotWeapon == WeaponType.VehicleMG)
            {
                PlayRemoteMountedGunShot();
                return;
            }

            Color tracerColor = LastShotWeapon == WeaponType.Rifle
                ? (rifleSettings != null ? rifleSettings.tracerColor : new Color(1f, 0.72f, 0.2f, 1f))
                : (pistolSettings != null ? pistolSettings.tracerColor : new Color(1f, 0.95f, 0.3f, 1f));
            float tracerWidth = LastShotWeapon == WeaponType.Rifle
                ? (rifleSettings != null && rifleSettings.tracerWidth > 0f ? rifleSettings.tracerWidth : 0.10f)
                : (pistolSettings != null && pistolSettings.tracerWidth > 0f ? pistolSettings.tracerWidth : 0.12f);

            SpawnRemoteTracer(LastFireOrigin, LastHitPoint, tracerColor, tracerWidth);
            SpawnRemoteMuzzleFlash(LastFireOrigin, baseDir);
        }

        // Starts at the gun as drawn here: the buggy moves fast, so the shooter's own position would be off by meters.
        private void PlayRemoteMountedGunShot()
        {
            if (!NetworkBuggy.TryGetRide(networkPlayer, out NetworkBuggy ride, out _) || ride.Gun == null) return;

            Vector3 muzzle = ride.Gun.MuzzlePosition;
            SpawnRemoteTracer(muzzle, LastHitPoint, ride.Gun.Settings.tracerColor, ride.Gun.Settings.tracerWidth);
            SpawnRemoteMuzzleFlash(muzzle, (LastHitPoint - muzzle).normalized);
            ride.Gun.PlayKick();
        }

        private void SpawnRemoteMeleeSlash(Vector3 origin, Vector3 direction)
        {
            GameObject slashObj = new GameObject("RemoteMeleeSlash");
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

        private void SpawnRemoteTracer(Vector3 start, Vector3 end, Color color, float startWidth)
        {
            GameObject lineObj = new GameObject("RemoteTracer");
            var tracer = lineObj.AddComponent<LineRenderer>();
            tracer.material = tracerMaterial;
            tracer.startWidth = startWidth;
            tracer.endWidth = startWidth * 0.42f;
            tracer.startColor = color;
            tracer.endColor = new Color(color.r, color.g * 0.65f, color.b * 0.3f, 0.75f);
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.receiveShadows = false;
            tracer.positionCount = 2;
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, end);

            Destroy(lineObj, 0.05f);
        }

        private void SpawnRemoteMuzzleFlash(Vector3 position, Vector3 direction)
        {
            GameObject flashObj = new GameObject("RemoteMuzzleFlash");
            flashObj.transform.position = position;
            flashObj.transform.rotation = Quaternion.LookRotation(direction);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "FlashVisual";
            quad.transform.SetParent(flashObj.transform, false);
            quad.transform.localScale = Vector3.one * 0.3f;
            quad.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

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
    }
}
