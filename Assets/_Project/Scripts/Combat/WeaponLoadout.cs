using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.Combat
{
    /// <summary>
    /// Manages the local player's weapon slots:
    /// Slot 0 (1): Basic Pistol (always owned, infinite ammo, forced while carrying flag)
    /// Slot 1 (2): Special pickup gun (Rifle or Shotgun, limited ammo)
    /// Slot 2 (3): Melee (always owned, infinite uses)
    /// </summary>
    public class WeaponLoadout : MonoBehaviour
    {
        public const int SlotPistol = 0;
        public const int SlotSpecial = 1;
        public const int SlotMelee = 2;

        [Header("Default Weapon Assets")]
        [SerializeField] private WeaponSettings pistolSettings;
        [SerializeField] private WeaponSettings rifleSettings;
        [SerializeField] private WeaponSettings shotgunSettings;
        [SerializeField] private WeaponSettings meleeSettings;
        [SerializeField] private GrenadeSettings grenadeSettings;
        [SerializeField] private GameObject grenadePrefab;

        [Header("Debug / Testing")]
        [SerializeField] private bool enableDebugWeaponHotkeys = true;
        [SerializeField] private bool showWeaponHud = true;

        private WeaponSettings mountedSettings;
        private WeaponSettings specialSettings;
        private int specialAmmo;
        private int grenadeCount;
        private float nextGrenadeTime;
        private int activeSlot = SlotPistol;
        private bool isCarryingFlag;
        private float flagLockWarningTimer;
        private float pickupToastTimer;
        private string pickupToastText;
        private LineRenderer grenadeArcLine;
        private Material grenadeArcMat;

        private PlayerShooter playerShooter;
        private PlayerMovement playerMovement;
        private NetworkPlayer networkPlayer;
        private NetworkShooter networkShooter;
        private NetworkHealth networkHealth;
        private WeaponVisuals weaponVisuals;

        public WeaponSettings CurrentWeapon
        {
            get
            {
                if (IsUsingMountedWeapon) return mountedSettings;
                switch (activeSlot)
                {
                    case SlotSpecial:
                        return specialSettings != null ? specialSettings : pistolSettings;
                    case SlotMelee:
                        return meleeSettings != null ? meleeSettings : pistolSettings;
                    default:
                        return pistolSettings;
                }
            }
        }

        public WeaponType CurrentWeaponType => CurrentWeapon != null ? CurrentWeapon.weaponType : WeaponType.Pistol;
        public WeaponSettings SpecialWeapon => specialSettings;
        public int SpecialAmmo => specialAmmo;
        public int SpecialMaxAmmo => specialSettings != null ? specialSettings.maxAmmo : 0;
        public int GrenadeCount => grenadeCount;
        public int MaxGrenades => grenadeSettings != null ? grenadeSettings.maxGrenades : 4;
        /// <summary>The slot in hand, or -1 at a buggy's machine gun.</summary>
        public int ActiveSlot => IsUsingMountedWeapon ? -1 : activeSlot;
        /// <summary>At a buggy's machine gun. A flag carrier keeps the pistol there.</summary>
        public bool IsUsingMountedWeapon => mountedSettings != null && !isCarryingFlag;
        public bool IsCarryingFlag => isCarryingFlag;
        /// <summary>How fast the weapon in hand lets you walk and sprint. 1 = full speed.</summary>
        public float MoveSpeedFactor => CurrentWeapon != null ? CurrentWeapon.moveSpeedFactor : 1f;

        private void Awake()
        {
            playerShooter = GetComponent<PlayerShooter>();
            playerMovement = GetComponent<PlayerMovement>();
            networkPlayer = GetComponent<NetworkPlayer>();
            networkShooter = GetComponent<NetworkShooter>();
            networkHealth = GetComponent<NetworkHealth>();
            weaponVisuals = GetComponent<WeaponVisuals>();

            LoadFallbackSettings();
            grenadeCount = grenadeSettings != null ? grenadeSettings.startingGrenades : 0;
            SyncEquippedWeapon();
        }

        private void Update()
        {
            if (networkHealth != null && networkHealth.IsDead) return;

            HandleSwitchingInput();
            HandleGrenadeInput();
            HandleMobileSwapInput();
            UpdateGrenadeArcPreview();

            if (flagLockWarningTimer > 0f)
            {
                flagLockWarningTimer = Mathf.Max(0f, flagLockWarningTimer - Time.deltaTime);
            }

            if (pickupToastTimer > 0f)
            {
                pickupToastTimer = Mathf.Max(0f, pickupToastTimer - Time.deltaTime);
            }

#if UNITY_EDITOR
            if (enableDebugWeaponHotkeys && Keyboard.current != null)
            {
                if (Keyboard.current.f6Key.wasPressedThisFrame && rifleSettings != null)
                {
                    GrantWeapon(rifleSettings);
                }
                else if (Keyboard.current.f7Key.wasPressedThisFrame && shotgunSettings != null)
                {
                    GrantWeapon(shotgunSettings);
                }
                else if (Keyboard.current.f8Key.wasPressedThisFrame)
                {
                    int grant = grenadeSettings != null ? grenadeSettings.pickupGrantCount : 2;
                    AddGrenades(grant);
                }
            }
#endif
        }

        public void SetCarryingFlag(bool carrying)
        {
            bool wasUsingMountedWeapon = IsUsingMountedWeapon;
            isCarryingFlag = carrying;
            if (isCarryingFlag && activeSlot != SlotPistol)
            {
                activeSlot = SlotPistol;
                SyncEquippedWeapon();
            }
            else if (IsUsingMountedWeapon != wasUsingMountedWeapon)
            {
                SyncEquippedWeapon();
            }
        }

        /// <summary>Puts a vehicle's gun in place of the player's own ones. Null = back to those.</summary>
        public void SetMountedWeapon(WeaponSettings mounted)
        {
            if (mountedSettings == mounted) return;
            mountedSettings = mounted;
            SyncEquippedWeapon();
        }

        public bool CanEquipWeapon(WeaponSettings candidate)
        {
            if (candidate == null) return false;
            if (candidate.weaponType == WeaponType.Pistol || candidate.weaponType == WeaponType.Melee)
            {
                return false;
            }

            // Don't consume a pickup if player already holds this exact weapon at max ammo.
            if (specialSettings == candidate && specialAmmo >= candidate.maxAmmo && candidate.maxAmmo > 0)
            {
                return false;
            }

            return true;
        }

        /// <summary>Adds a gun. ammo = what is left in a dropped gun, or 0 for a fresh one.</summary>
        public bool GrantWeapon(WeaponSettings newWeapon, int ammo = 0)
        {
            if (!CanEquipWeapon(newWeapon)) return false;

            int grantAmount = ammo > 0 ? ammo : newWeapon.startingAmmo > 0 ? newWeapon.startingAmmo : newWeapon.maxAmmo;
            if (specialSettings == newWeapon)
            {
                int cap = newWeapon.maxAmmo > 0 ? newWeapon.maxAmmo : int.MaxValue;
                specialAmmo = Mathf.Min(cap, specialAmmo + grantAmount);
            }
            else
            {
                specialSettings = newWeapon;
                int cap = newWeapon.maxAmmo > 0 ? newWeapon.maxAmmo : int.MaxValue;
                specialAmmo = Mathf.Min(cap, grantAmount);
            }

            if (!isCarryingFlag)
            {
                activeSlot = SlotSpecial;
                SyncEquippedWeapon();
            }

            return true;
        }

        public bool SelectSlot(int slotIndex)
        {
            if (slotIndex < SlotPistol || slotIndex > SlotMelee || IsUsingMountedWeapon) return false;

            if (isCarryingFlag && slotIndex != SlotPistol)
            {
                flagLockWarningTimer = 1.25f;
                FlagBandits.UI.HudEvents.ShowToast("CARRYING FLAG: PISTOL ONLY");
                if (activeSlot != SlotPistol)
                {
                    activeSlot = SlotPistol;
                    SyncEquippedWeapon();
                }
                return false;
            }

            if (slotIndex == SlotSpecial && (specialSettings == null || specialAmmo <= 0))
            {
                return false;
            }

            if (slotIndex == SlotMelee && meleeSettings == null)
            {
                return false;
            }

            if (activeSlot != slotIndex)
            {
                activeSlot = slotIndex;
                SyncEquippedWeapon();
            }
            return true;
        }

        public void CycleWeapon(int direction)
        {
            if (isCarryingFlag)
            {
                flagLockWarningTimer = 1.25f;
                FlagBandits.UI.HudEvents.ShowToast("CARRYING FLAG: PISTOL ONLY");
                return;
            }

            int step = direction >= 0 ? 1 : -1;
            int candidate = activeSlot;
            for (int i = 0; i < 3; i++)
            {
                candidate = (candidate + step + 3) % 3;
                if (SelectSlot(candidate)) return;
            }
        }

        public bool HasAmmoForCurrentWeapon()
        {
            WeaponSettings weapon = CurrentWeapon;
            if (weapon == null) return false;
            if (weapon.infiniteAmmo || ActiveSlot != SlotSpecial) return true;
            return specialAmmo > 0;
        }

        public void ConsumeAmmoAfterShot()
        {
            WeaponSettings weapon = CurrentWeapon;
            if (weapon == null || weapon.infiniteAmmo || ActiveSlot != SlotSpecial)
            {
                return;
            }

            specialAmmo = Mathf.Max(0, specialAmmo - 1);
            if (specialAmmo <= 0)
            {
                specialSettings = null;
                activeSlot = SlotPistol;
                SyncEquippedWeapon();
            }
        }

        public void ResetLoadout()
        {
            specialSettings = null;
            specialAmmo = 0;
            grenadeCount = grenadeSettings != null ? grenadeSettings.startingGrenades : 0;
            activeSlot = SlotPistol;
            flagLockWarningTimer = 0f;
            SyncEquippedWeapon();
        }

        public bool CanAddGrenades()
        {
            return grenadeCount < MaxGrenades;
        }

        /// <summary>True when picking this gun up would replace a different one that still has ammo.</summary>
        public bool HoldsOtherWeapon(PickupType type)
        {
            return TryGetDroppable(out PickupType held, out _) && held != type;
        }

        /// <summary>The rifle or shotgun this player would leave behind now, and its ammo.</summary>
        public bool TryGetDroppable(out PickupType type, out int ammo)
        {
            type = specialSettings == shotgunSettings ? PickupType.Shotgun : PickupType.Rifle;
            ammo = specialAmmo;
            return specialSettings != null && specialAmmo > 0;
        }

        public bool CanAcceptPickup(PickupType type)
        {
            switch (type)
            {
                case PickupType.Rifle:
                    return CanEquipWeapon(rifleSettings);
                case PickupType.Shotgun:
                    return CanEquipWeapon(shotgunSettings);
                case PickupType.Grenades:
                    return CanAddGrenades();
                default:
                    return false;
            }
        }

        public bool GrantPickup(PickupType type, int droppedAmmo = 0)
        {
            switch (type)
            {
                case PickupType.Rifle:
                    if (!GrantWeapon(rifleSettings, droppedAmmo)) return false;
                    ShowPickupToast($"+ ASSAULT RIFLE ({specialAmmo}/{specialSettings.maxAmmo})");
                    return true;

                case PickupType.Shotgun:
                    if (!GrantWeapon(shotgunSettings, droppedAmmo)) return false;
                    ShowPickupToast($"+ COMBAT SHOTGUN ({specialAmmo}/{specialSettings.maxAmmo})");
                    return true;

                case PickupType.Grenades:
                    int grant = grenadeSettings != null ? grenadeSettings.pickupGrantCount : 2;
                    if (!AddGrenades(grant)) return false;
                    ShowPickupToast($"+{grant} GRENADES ({grenadeCount}/{MaxGrenades})");
                    return true;

                default:
                    return false;
            }
        }

        private void ShowPickupToast(string message)
        {
            pickupToastText = message;
            pickupToastTimer = 1.6f;
            FlagBandits.UI.HudEvents.ShowToast(message);
        }

        public bool AddGrenades(int amount)
        {
            if (amount <= 0 || grenadeCount >= MaxGrenades) return false;
            grenadeCount = Mathf.Min(MaxGrenades, grenadeCount + amount);
            return true;
        }

        // Weapons have no magazines, so the touch reload button switches weapon instead.
        private void HandleMobileSwapInput()
        {
            if (FlagBandits.UI.MobileInputState.ConsumeReloadPressed())
            {
                CycleWeapon(1);
            }
        }

        private void HandleGrenadeInput()
        {
            bool keyPressed = Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
            bool mobileReleased = FlagBandits.UI.MobileInputState.ConsumeGrenadeReleased();
            if (!keyPressed && !mobileReleased) return;

            if (isCarryingFlag)
            {
                flagLockWarningTimer = 1.25f;
                FlagBandits.UI.HudEvents.ShowToast("CARRYING FLAG: PISTOL ONLY");
                return;
            }

            if (playerMovement != null && playerMovement.AreHandsBusy) return;
            if (grenadeCount <= 0 || Time.time < nextGrenadeTime) return;
            if (grenadePrefab == null)
            {
                Debug.LogWarning("[WeaponLoadout] Grenade prefab is not assigned.");
                return;
            }

            ThrowGrenade();
        }

        private void UpdateGrenadeArcPreview()
        {
            bool showArc = FlagBandits.UI.MobileInputState.IsGrenadeAiming
                && !isCarryingFlag
                && grenadeCount > 0
                && (playerMovement == null || !playerMovement.AreHandsBusy);

            if (!showArc)
            {
                if (grenadeArcLine != null && grenadeArcLine.enabled) grenadeArcLine.enabled = false;
                return;
            }

            if (grenadeArcLine == null)
            {
                GameObject arcGo = new GameObject("GrenadeArcPreview");
                arcGo.transform.SetParent(transform, false);
                grenadeArcLine = arcGo.AddComponent<LineRenderer>();
                grenadeArcLine.useWorldSpace = true;
                grenadeArcLine.startWidth = 0.08f;
                grenadeArcLine.endWidth = 0.04f;
                grenadeArcLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                grenadeArcLine.receiveShadows = false;

                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                grenadeArcMat = new Material(shader);
                grenadeArcMat.color = new Color(1f, 0.79f, 0.24f, 0.85f);
                grenadeArcLine.material = grenadeArcMat;
            }

            Camera cam = Camera.main;
            Vector3 aimDir = cam != null ? cam.transform.forward : transform.forward;
            aimDir.Normalize();

            float speed = grenadeSettings != null ? grenadeSettings.throwSpeed : 18f;
            float upBoost = grenadeSettings != null ? grenadeSettings.upwardThrowBoost : 4.5f;
            Vector3 startPos = transform.position + Vector3.up * 0.65f + aimDir * 0.75f;
            Vector3 velocity = aimDir * speed + Vector3.up * upBoost;
            Vector3 gravity = Physics.gravity;

            const int segments = 18;
            const float step = 0.08f;
            grenadeArcLine.positionCount = segments;
            grenadeArcLine.enabled = true;

            Vector3 prev = startPos;
            grenadeArcLine.SetPosition(0, prev);
            int used = segments;
            for (int i = 1; i < segments; i++)
            {
                float t = i * step;
                Vector3 next = startPos + velocity * t + 0.5f * gravity * (t * t);
                if (Physics.Linecast(prev, next, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    grenadeArcLine.SetPosition(i, hit.point);
                    used = i + 1;
                    break;
                }
                grenadeArcLine.SetPosition(i, next);
                prev = next;
            }
            grenadeArcLine.positionCount = used;
        }

        private void OnDestroy()
        {
            if (grenadeArcMat != null) Destroy(grenadeArcMat);
        }

        private void ThrowGrenade()
        {
            if (playerMovement != null)
            {
                playerMovement.FaceAimDirection(true);
            }

            Camera cam = Camera.main;
            Vector3 aimDir = cam != null ? cam.transform.forward : transform.forward;
            aimDir.Normalize();

            float speed = grenadeSettings != null ? grenadeSettings.throwSpeed : 18f;
            float upBoost = grenadeSettings != null ? grenadeSettings.upwardThrowBoost : 4.5f;
            float cooldown = grenadeSettings != null ? grenadeSettings.throwCooldown : 0.8f;

            Vector3 throwOrigin = transform.position + Vector3.up * 0.65f + aimDir * 0.75f;
            Vector3 velocity = aimDir * speed + Vector3.up * upBoost;

            if (networkPlayer != null && networkPlayer.Object != null && networkPlayer.Object.IsValid && networkPlayer.Runner != null && networkPlayer.Runner.IsRunning)
            {
                NetworkObject netPrefab = grenadePrefab.GetComponent<NetworkObject>();
                if (netPrefab != null)
                {
                    Team team = networkPlayer.PlayerTeam;
                    PlayerRef owner = networkPlayer.Runner.LocalPlayer;
                    networkPlayer.Runner.Spawn(netPrefab, throwOrigin, Quaternion.identity, owner, (r, obj) =>
                    {
                        var ng = obj.GetComponent<NetworkGrenade>();
                        if (ng != null)
                        {
                            ng.InitializeThrow(velocity, team, owner, grenadeSettings, transform.root);
                        }
                    });
                }
            }
            else
            {
                GameObject go = Instantiate(grenadePrefab, throwOrigin, Quaternion.identity);
                var ng = go.GetComponent<NetworkGrenade>();
                if (ng != null)
                {
                    ng.InitializeThrow(velocity, Team.None, PlayerRef.None, grenadeSettings, transform.root);
                }
            }

            grenadeCount = Mathf.Max(0, grenadeCount - 1);
            nextGrenadeTime = Time.time + cooldown;
        }

        private void HandleSwitchingInput()
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame)
                {
                    SelectSlot(SlotPistol);
                }
                else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                {
                    SelectSlot(SlotSpecial);
                }
                else if (Keyboard.current.digit3Key.wasPressedThisFrame)
                {
                    SelectSlot(SlotMelee);
                }
                else if (Keyboard.current.qKey.wasPressedThisFrame)
                {
                    CycleWeapon(1);
                }
            }

            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (scrollY > 0.1f)
                {
                    CycleWeapon(-1);
                }
                else if (scrollY < -0.1f)
                {
                    CycleWeapon(1);
                }
            }
        }

        private void SyncEquippedWeapon()
        {
            WeaponSettings current = CurrentWeapon;
            if (playerShooter != null && current != null)
            {
                playerShooter.SetWeaponSettings(current);
            }

            WeaponType type = CurrentWeaponType;
            if (weaponVisuals != null)
            {
                weaponVisuals.SetEquippedWeapon(type);
            }

            if (networkShooter != null)
            {
                networkShooter.SetEquippedWeapon(type);
            }
        }

        private void LoadFallbackSettings()
        {
            if (pistolSettings == null) pistolSettings = Resources.Load<WeaponSettings>("WeaponSettings_Pistol");
            if (rifleSettings == null) rifleSettings = Resources.Load<WeaponSettings>("WeaponSettings_Rifle");
            if (shotgunSettings == null) shotgunSettings = Resources.Load<WeaponSettings>("WeaponSettings_Shotgun");
            if (meleeSettings == null) meleeSettings = Resources.Load<WeaponSettings>("WeaponSettings_Melee");
            if (grenadeSettings == null) grenadeSettings = Resources.Load<GrenadeSettings>("GrenadeSettings");
        }

        public void SetWeaponReferences(WeaponSettings pistol, WeaponSettings rifle, WeaponSettings shotgun, WeaponSettings melee, GrenadeSettings grenade = null, GameObject grenadeObj = null)
        {
            pistolSettings = pistol;
            rifleSettings = rifle;
            shotgunSettings = shotgun;
            meleeSettings = melee;
            if (grenade != null) grenadeSettings = grenade;
            if (grenadeObj != null) grenadePrefab = grenadeObj;
            SyncEquippedWeapon();
        }

        private void OnGUI()
        {
            if (FlagBandits.UI.HudEvents.IsGameHudActive || !showWeaponHud) return;
            if (networkShooter != null && networkShooter.Object != null && networkShooter.Object.IsValid && !networkShooter.HasStateAuthority) return;
            if (networkHealth != null && networkHealth.IsDead) return;

            float slotW = 175f;
            float slotH = 32f;
            float gap = 5f;
            float x = Screen.width - slotW - 18f;
            float bottomY = Screen.height - 20f;

            string specialLabel = specialSettings != null
                ? $"[2] {ShortName(specialSettings)}  {specialAmmo}/{specialSettings.maxAmmo}"
                : "[2] ---";

            DrawSlotRow(new Rect(x, bottomY - (slotH * 4 + gap * 3), slotW, slotH), "[1] Pistol  INF", activeSlot == SlotPistol, true);
            DrawSlotRow(new Rect(x, bottomY - (slotH * 3 + gap * 2), slotW, slotH), specialLabel, activeSlot == SlotSpecial, specialSettings != null && specialAmmo > 0 && !isCarryingFlag);
            DrawSlotRow(new Rect(x, bottomY - (slotH * 2 + gap), slotW, slotH), "[3] Melee  INF", activeSlot == SlotMelee, !isCarryingFlag);
            DrawSlotRow(new Rect(x, bottomY - slotH, slotW, slotH), $"[G] Grenades  {grenadeCount}/{MaxGrenades}", false, grenadeCount > 0 && !isCarryingFlag);

            if (flagLockWarningTimer > 0f)
            {
                GUI.color = new Color(0.95f, 0.72f, 0.1f, 0.95f);
                var warnStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    fontSize = 13
                };
                GUI.Label(new Rect(x - 100f, bottomY - (slotH * 4 + gap * 3) - 26f, slotW + 100f, 22f), "CARRYING FLAG: PISTOL ONLY", warnStyle);
            }

            if (pickupToastTimer > 0f && !string.IsNullOrEmpty(pickupToastText))
            {
                GUI.color = new Color(0.35f, 0.95f, 0.45f, Mathf.Clamp01(pickupToastTimer));
                var toastStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    fontSize = 14
                };
                GUI.Label(new Rect(x - 140f, bottomY - (slotH * 4 + gap * 3) - 48f, slotW + 140f, 24f), pickupToastText, toastStyle);
            }

            GUI.color = Color.white;
        }

        private static void DrawSlotRow(Rect rect, string text, bool isActive, bool isAvailable)
        {
            GUI.color = isActive
                ? new Color(0.95f, 0.75f, 0.15f, 0.92f)
                : (isAvailable ? new Color(0.10f, 0.12f, 0.18f, 0.82f) : new Color(0.10f, 0.12f, 0.18f, 0.45f));
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            GUI.color = isActive ? Color.black : (isAvailable ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.7f));
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal,
                fontSize = 13,
                padding = new RectOffset(10, 8, 0, 0)
            };
            GUI.Label(rect, text, style);
        }

        private static string ShortName(WeaponSettings w)
        {
            if (w == null) return "---";
            switch (w.weaponType)
            {
                case WeaponType.Rifle: return "Rifle";
                case WeaponType.Shotgun: return "Shotgun";
                case WeaponType.Melee: return "Melee";
                default: return w.weaponName;
            }
        }
    }
}
