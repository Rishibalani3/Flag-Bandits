using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Player;

namespace FlagBandits.Combat
{
    /// <summary>
    /// Manages the local player's weapon slots (desktop keys 1 to 4):
    /// pistol and knife are always there and never run out, rifle and shotgun are pickups with their own ammo.
    /// A gun without ammo counts as not owned.
    /// </summary>
    public class WeaponLoadout : MonoBehaviour
    {
        public const int SlotPistol = 0;
        public const int SlotRifle = 1;
        public const int SlotShotgun = 2;
        public const int SlotMelee = 3;
        public const int SlotCount = 4;

        [Header("Default Weapon Assets")]
        [SerializeField] private WeaponSettings pistolSettings;
        [SerializeField] private WeaponSettings rifleSettings;
        [SerializeField] private WeaponSettings shotgunSettings;
        [SerializeField] private WeaponSettings meleeSettings;
        [SerializeField] private GrenadeSettings grenadeSettings;
        [SerializeField] private GameObject grenadePrefab;

        [Header("Flag Carrier Rules")]
        [SerializeField] private CTFSettings ctfSettings;

        [Header("Debug / Testing")]
        [SerializeField] private bool enableDebugWeaponHotkeys = true;
        [SerializeField] private bool showWeaponHud = true;

        private WeaponSettings mountedSettings;
        private readonly int[] ammo = new int[SlotCount]; // only used for rifle and shotgun
        private int grenadeCount;
        private float nextGrenadeTime;
        private int activeSlot = SlotPistol;
        private bool isCarryingFlag;
        private float flagLockWarningTimer;
        private string flagLockWarning;
        private float pickupToastTimer;
        private string pickupToastText;
        private LineRenderer grenadeArcLine;
        private Material grenadeArcMat;

        private PlayerShooter playerShooter;
        private PlayerMovement playerMovement;
        private NetworkPlayer networkPlayer;
        private NetworkShooter networkShooter;
        private WeaponVisuals weaponVisuals;

        public WeaponSettings CurrentWeapon
        {
            get
            {
                if (IsUsingMountedWeapon) return mountedSettings;
                WeaponSettings held = GetWeapon(activeSlot);
                return held != null ? held : pistolSettings;
            }
        }

        public WeaponType CurrentWeaponType => CurrentWeapon != null ? CurrentWeapon.weaponType : WeaponType.Pistol;
        public int GrenadeCount => grenadeCount;
        public int MaxGrenades => grenadeSettings != null ? grenadeSettings.maxGrenades : 4;
        /// <summary>The slot in hand, or -1 at a buggy's machine gun.</summary>
        public int ActiveSlot => IsUsingMountedWeapon ? -1 : activeSlot;
        /// <summary>At a buggy's machine gun. A flag carrier keeps using their own weapons there.</summary>
        public bool IsUsingMountedWeapon => mountedSettings != null && !isCarryingFlag;
        public bool IsCarryingFlag => isCarryingFlag;
        /// <summary>How fast the weapon in hand lets you walk and sprint. 1 = full speed.</summary>
        public float MoveSpeedFactor
        {
            get
            {
                WeaponSettings held = CurrentWeapon;
                if (held == null) return 1f;
                if (!IsBigGun(ActiveSlot)) return held.moveSpeedFactor;
                if (isCarryingFlag) return held.moveSpeedFactor * (ctfSettings != null ? ctfSettings.carrierBigGunSpeedFactor : 1f);
                return Owns(GetOtherBigGun(activeSlot)) ? held.moveSpeedFactor * held.twoGunsSpeedFactor : held.moveSpeedFactor;
            }
        }

        public WeaponSettings GetWeapon(int slot)
        {
            switch (slot)
            {
                case SlotRifle: return rifleSettings;
                case SlotShotgun: return shotgunSettings;
                case SlotMelee: return meleeSettings;
                default: return pistolSettings;
            }
        }

        /// <summary>Shots left in the rifle or shotgun.</summary>
        public int GetAmmo(int slot) => ammo[slot];

        public bool Owns(int slot) => IsBigGun(slot) ? ammo[slot] > 0 : GetWeapon(slot) != null;

        /// <summary>A rifle or shotgun that the flag rules forbid right now.</summary>
        public bool IsLockedByFlag(int slot)
        {
            return isCarryingFlag && IsBigGun(slot) && ctfSettings != null && !ctfSettings.carrierCanUseBigGuns;
        }

        private static bool IsBigGun(int slot) => slot == SlotRifle || slot == SlotShotgun;

        private static int GetOtherBigGun(int slot) => slot == SlotRifle ? SlotShotgun : SlotRifle;

        private static int GetSlot(PickupType gun) => gun == PickupType.Shotgun ? SlotShotgun : SlotRifle;

        private void Awake()
        {
            playerShooter = GetComponent<PlayerShooter>();
            playerMovement = GetComponent<PlayerMovement>();
            networkPlayer = GetComponent<NetworkPlayer>();
            networkShooter = GetComponent<NetworkShooter>();
            weaponVisuals = GetComponent<WeaponVisuals>();

            LoadFallbackSettings();
            grenadeCount = grenadeSettings != null ? grenadeSettings.startingGrenades : 0;
            SyncEquippedWeapon();
        }

        private void Update()
        {
            if (networkPlayer != null && networkPlayer.IsDead) return;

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
                if (Keyboard.current.f6Key.wasPressedThisFrame)
                {
                    GrantGun(SlotRifle);
                }
                else if (Keyboard.current.f7Key.wasPressedThisFrame)
                {
                    GrantGun(SlotShotgun);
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
            bool mustPutAway = IsLockedByFlag(activeSlot);
            if (mustPutAway) activeSlot = SlotPistol;
            if (mustPutAway || IsUsingMountedWeapon != wasUsingMountedWeapon) SyncEquippedWeapon();
        }

        /// <summary>Puts a vehicle's gun in place of the player's own ones. Null = back to those.</summary>
        public void SetMountedWeapon(WeaponSettings mounted)
        {
            if (mountedSettings == mounted) return;
            mountedSettings = mounted;
            SyncEquippedWeapon();
        }

        /// <summary>Adds a rifle or shotgun. droppedAmmo = what is left in a dropped gun, or 0 for a fresh one.</summary>
        private bool GrantGun(int slot, int droppedAmmo = 0)
        {
            WeaponSettings gun = GetWeapon(slot);
            if (!HasRoomFor(slot)) return false;

            // A carrier keeps what they hold, because a big gun would slow them down.
            bool isNew = !Owns(slot);
            ammo[slot] = Mathf.Min(gun.maxAmmo, ammo[slot] + (droppedAmmo > 0 ? droppedAmmo : gun.startingAmmo));
            if (isNew && !isCarryingFlag)
            {
                activeSlot = slot;
                SyncEquippedWeapon();
            }
            return true;
        }

        private bool HasRoomFor(int slot)
        {
            WeaponSettings gun = GetWeapon(slot);
            return gun != null && ammo[slot] < gun.maxAmmo;
        }

        public bool SelectSlot(int slot)
        {
            if (slot < 0 || slot >= SlotCount || IsUsingMountedWeapon) return false;

            if (!Owns(slot)) return false;
            if (IsLockedByFlag(slot))
            {
                WarnLockedByFlag();
                return false;
            }

            if (activeSlot != slot)
            {
                activeSlot = slot;
                SyncEquippedWeapon();
            }
            return true;
        }

        /// <summary>Goes to the next weapon the player has: pistol, rifle, shotgun, knife.</summary>
        public void CycleWeapon(int direction)
        {
            int step = direction >= 0 ? 1 : SlotCount - 1;
            for (int i = 1; i < SlotCount; i++)
            {
                int candidate = (activeSlot + i * step) % SlotCount;
                if (!IsLockedByFlag(candidate) && SelectSlot(candidate)) return;
            }
        }

        private void WarnLockedByFlag()
        {
            var locator = FlagBandits.UI.UIThemeLocator.Load();
            if (locator == null || locator.strings == null) return;
            flagLockWarningTimer = 1.25f;
            flagLockWarning = locator.strings.carrierNoBigGuns;
            FlagBandits.UI.HudEvents.ShowToast(flagLockWarning);
        }

        public bool HasAmmoForCurrentWeapon()
        {
            return !IsBigGun(ActiveSlot) || ammo[activeSlot] > 0;
        }

        /// <summary>An empty gun makes way for the other big gun, or for the pistol.</summary>
        public void ConsumeAmmoAfterShot()
        {
            if (!IsBigGun(ActiveSlot)) return;

            ammo[activeSlot] = Mathf.Max(0, ammo[activeSlot] - 1);
            if (ammo[activeSlot] > 0) return;

            int other = GetOtherBigGun(activeSlot);
            activeSlot = Owns(other) ? other : SlotPistol;
            SyncEquippedWeapon();
        }

        public void ResetLoadout()
        {
            System.Array.Clear(ammo, 0, ammo.Length);
            grenadeCount = grenadeSettings != null ? grenadeSettings.startingGrenades : 0;
            activeSlot = SlotPistol;
            flagLockWarningTimer = 0f;
            SyncEquippedWeapon();
        }

        public bool CanAddGrenades()
        {
            return grenadeCount < MaxGrenades;
        }

        /// <summary>Ammo in the rifle or shotgun this player would leave behind now. 0 = does not have it.</summary>
        public int GetDropAmmo(PickupType gun) => ammo[GetSlot(gun)];

        public bool CanAcceptPickup(PickupType type)
        {
            switch (type)
            {
                case PickupType.Rifle:
                case PickupType.Shotgun:
                    return HasRoomFor(GetSlot(type));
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
                case PickupType.Shotgun:
                    int slot = GetSlot(type);
                    if (!GrantGun(slot, droppedAmmo)) return false;
                    string gunName = type == PickupType.Rifle ? "ASSAULT RIFLE" : "COMBAT SHOTGUN";
                    ShowPickupToast($"+ {gunName} ({ammo[slot]}/{GetWeapon(slot).maxAmmo})");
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
            if (isCarryingFlag) return; // FlagDropInput uses the same button then
            if (FlagBandits.Vehicles.BuggyGadgets.TryUse(GetComponent<FlagBandits.Network.NetworkPlayer>())) return;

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
                    SelectSlot(SlotRifle);
                }
                else if (Keyboard.current.digit3Key.wasPressedThisFrame)
                {
                    SelectSlot(SlotShotgun);
                }
                else if (Keyboard.current.digit4Key.wasPressedThisFrame)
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
            if (networkPlayer != null && networkPlayer.IsDead) return;

            float slotW = 175f;
            float slotH = 32f;
            float gap = 5f;
            float x = Screen.width - slotW - 18f;
            float bottomY = Screen.height - 20f;

            float topY = bottomY - (slotH * (SlotCount + 1) + gap * SlotCount);
            for (int slot = 0; slot < SlotCount; slot++)
            {
                string shots = IsBigGun(slot) ? $"{ammo[slot]}/{GetWeapon(slot).maxAmmo}" : "INF";
                var row = new Rect(x, topY + slot * (slotH + gap), slotW, slotH);
                DrawSlotRow(row, $"[{slot + 1}] {GetWeapon(slot).weaponType}  {shots}", activeSlot == slot, Owns(slot) && !IsLockedByFlag(slot));
            }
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
                GUI.Label(new Rect(x - 100f, topY - 26f, slotW + 100f, 22f), flagLockWarning, warnStyle);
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
                GUI.Label(new Rect(x - 140f, topY - 48f, slotW + 140f, 24f), pickupToastText, toastStyle);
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
    }
}
