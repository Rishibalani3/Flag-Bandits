using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Network;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Master-Client authoritative weapon/grenade pickup spawned on map PK_* pads.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkPickup : NetworkBehaviour
    {
        private static readonly List<NetworkPickup> activePickups = new List<NetworkPickup>();
        public static IReadOnlyList<NetworkPickup> ActivePickups => activePickups;

        [Header("Configuration")]
        [SerializeField] private PickupSettings settings;
        [SerializeField] private WeaponSettings rifleSettings;
        [SerializeField] private WeaponSettings shotgunSettings;
        [SerializeField] private GrenadeSettings grenadeSettings;

        [Networked] public PickupType Kind { get; set; }
        [Networked] public NetworkBool IsAvailable { get; set; }
        [Networked] public TickTimer RespawnTimer { get; set; }
        [Networked] public Vector3 AnchorPosition { get; set; }
        /// <summary>Ammo left in a gun dropped by a dead player. 0 = a normal pickup on a map pad.</summary>
        [Networked] public int DroppedAmmo { get; set; }

        // A taken drop stays hidden for a moment, so the message to the winner still arrives.
        private const float TakenDropSeconds = 1f;
        private const int BlinksPerSecond = 6;

        public bool IsDropped => DroppedAmmo > 0;
        public PickupSettings Settings => settings;

        private Transform visualRoot;
        private Material indicatorMat;
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private PickupType builtKind = (PickupType)(-1);
        private int lastHandledMatchRound;
        private float nextRequestTime;
        private bool isLocalPromptActive;
        private string localPromptText;
        private string localTouchLabel;
        private GameObject padRing;

        private float RespawnSeconds => settings != null && settings.respawnSeconds > 0f ? settings.respawnSeconds : 20f;
        private float PickupRadius => settings != null && settings.pickupRadius > 0f ? settings.pickupRadius : 1.35f;
        private float MaxHeightDiff => settings != null && settings.maxInteractionHeightDiff > 0f ? settings.maxInteractionHeightDiff : 2.2f;
        private float ServerRangeTolerance => settings != null ? settings.serverRangeTolerance : 1.8f;
        private float HoverHeight => settings != null ? settings.hoverHeight : 1.0f;
        private float BobAmplitude => settings != null ? settings.bobAmplitude : 0.14f;
        private float BobSpeed => settings != null ? settings.bobSpeed : 2.6f;
        private float RotateSpeed => settings != null ? settings.rotateSpeed : 75f;

        public void InitializeFromMaster(PickupType type, Vector3 anchorPosition)
        {
            Kind = type;
            AnchorPosition = anchorPosition;
            IsAvailable = true;
            RespawnTimer = TickTimer.None;
        }

        /// <summary>Called by the Master Client while spawning a dead player's gun.</summary>
        public void InitializeDropped(NetworkRunner runner, PickupType type, Vector3 groundPosition, int ammo)
        {
            InitializeFromMaster(type, groundPosition);
            DroppedAmmo = ammo;
            RespawnTimer = TickTimer.CreateFromSeconds(runner, settings.droppedLifetimeSeconds);
        }

        /// <summary>Seconds left on the timer: until a pad refills, or until a dropped gun disappears.</summary>
        public float GetRemainingTime()
        {
            return RespawnTimer.RemainingTime(Runner) ?? 0f;
        }

        public void SetSettings(PickupSettings pickupSettings, WeaponSettings rifle, WeaponSettings shotgun, GrenadeSettings grenade)
        {
            if (pickupSettings != null) settings = pickupSettings;
            if (rifle != null) rifleSettings = rifle;
            if (shotgun != null) shotgunSettings = shotgun;
            if (grenade != null) grenadeSettings = grenade;
        }

        public override void Spawned()
        {
            if (!activePickups.Contains(this))
            {
                activePickups.Add(this);
            }

            if (settings == null) settings = Resources.Load<PickupSettings>("PickupSettings");
            if (rifleSettings == null) rifleSettings = Resources.Load<WeaponSettings>("WeaponSettings_Rifle");
            if (shotgunSettings == null) shotgunSettings = Resources.Load<WeaponSettings>("WeaponSettings_Shotgun");
            if (grenadeSettings == null) grenadeSettings = Resources.Load<GrenadeSettings>("GrenadeSettings");

            if (HasStateAuthority)
            {
                if (AnchorPosition == Vector3.zero)
                {
                    AnchorPosition = transform.position;
                }
                if (!IsAvailable && !RespawnTimer.IsRunning)
                {
                    IsAvailable = true;
                }
            }

            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.Object != null && NetworkMatchManager.Instance.Object.IsValid)
            {
                lastHandledMatchRound = NetworkMatchManager.Instance.MatchRound;
            }

            EnsureVisualsBuilt();
            UpdateVisualState();
            gameObject.name = $"Pickup_{Kind}";
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            activePickups.Remove(this);
            isLocalPromptActive = false;
        }

        private void OnDestroy()
        {
            CleanupRuntimeMaterials();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            var match = NetworkMatchManager.Instance;
            if (match != null && match.Object != null && match.Object.IsValid)
            {
                if (lastHandledMatchRound == 0)
                {
                    lastHandledMatchRound = match.MatchRound;
                }
                else if (match.MatchRound != lastHandledMatchRound)
                {
                    lastHandledMatchRound = match.MatchRound;
                    ResetForNewRound();
                    return;
                }

                if (match.State == MatchState.Ended)
                {
                    return;
                }
            }

            if (IsDropped)
            {
                if (RespawnTimer.Expired(Runner)) Runner.Despawn(Object);
                return;
            }

            if (!IsAvailable && RespawnTimer.Expired(Runner))
            {
                IsAvailable = true;
                RespawnTimer = TickTimer.None;
            }
        }

        public override void Render()
        {
            if (builtKind != Kind || visualRoot == null)
            {
                EnsureVisualsBuilt();
            }

            UpdateVisualState();
            CheckLocalPlayerProximity();
            FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), isLocalPromptActive ? localPromptText : null, 10, localTouchLabel); // only swapping needs a touch button
        }

        public float GetRemainingRespawnTime()
        {
            if (Object == null || !Object.IsValid || IsAvailable || Runner == null || !Runner.IsRunning)
            {
                return 0f;
            }
            return RespawnTimer.RemainingTime(Runner) ?? 0f;
        }

        private void ResetForNewRound()
        {
            if (!HasStateAuthority) return;
            if (IsDropped)
            {
                Runner.Despawn(Object);
                return;
            }
            IsAvailable = true;
            RespawnTimer = TickTimer.None;
        }

        private void CheckLocalPlayerProximity()
        {
            isLocalPromptActive = false;
            localPromptText = null;
            localTouchLabel = null;

            if (Runner == null || !Runner.IsRunning) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;
            if (!NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var localPlayer) || localPlayer == null || localPlayer.IsDead)
            {
                return;
            }

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 playerPos = localPlayer.transform.position;
            float horizDist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(anchor.x, anchor.z));
            float heightDiff = Mathf.Abs(playerPos.y - anchor.y);

            if (horizDist > PickupRadius || heightDiff > MaxHeightDiff)
            {
                return;
            }

            var loadout = localPlayer.GetComponent<WeaponLoadout>();
            if (loadout == null) return;

            if (IsAvailable)
            {
                if (IsDropped && loadout.HoldsOtherWeapon(Kind))
                {
                    isLocalPromptActive = true;
                    localPromptText = $"[E] SWAP FOR {GetDisplayLabel(Kind)} ({DroppedAmmo})";
                    localTouchLabel = "Swap gun";
                    if (!IsInteractPressed()) return;
                }

                if (loadout.CanAcceptPickup(Kind))
                {
                    if (Time.time >= nextRequestTime)
                    {
                        nextRequestTime = Time.time + 0.30f;
                        RPC_RequestPickup(Runner.LocalPlayer);
                    }
                }
                else
                {
                    isLocalPromptActive = true;
                    localPromptText = $"{GetDisplayLabel(Kind)} FULL";
                }
            }
            else if (!IsDropped)
            {
                float remaining = GetRemainingRespawnTime();
                isLocalPromptActive = true;
                localPromptText = $"{GetDisplayLabel(Kind)} — RESPAWNING IN {Mathf.CeilToInt(remaining)}s";
            }
        }

        private static bool IsInteractPressed()
        {
            return (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                || FlagBandits.UI.MobileInputState.ConsumeContextPressed();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestPickup(PlayerRef requester)
        {
            if (!NetworkPlayer.TryGetPlayer(requester, out var player)) return;
            if (TryTake(player, PickupRadius + ServerRangeTolerance, MaxHeightDiff + 1.0f)) RPC_GrantPickup(requester, Kind, DroppedAmmo);
        }

        /// <summary>
        /// Bots run on the Master Client, which also owns pickups, so they take them without an RPC.
        /// Returns true if the bot got it; the caller then adds it to the bot's loadout.
        /// </summary>
        public bool TryTakeForBot(NetworkPlayer bot)
        {
            return TryTake(bot, PickupRadius, MaxHeightDiff);
        }

        private bool TryTake(NetworkPlayer player, float maxDistance, float maxHeightDiff)
        {
            if (!HasStateAuthority || !IsAvailable) return false;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return false;
            if (player == null || player.IsDead) return false;

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 playerPos = player.transform.position;
            float horizDist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(anchor.x, anchor.z));
            float heightDiff = Mathf.Abs(playerPos.y - anchor.y);
            if (horizDist > maxDistance || heightDiff > maxHeightDiff) return false;

            IsAvailable = false;
            RespawnTimer = TickTimer.CreateFromSeconds(Runner, IsDropped ? TakenDropSeconds : RespawnSeconds);
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_GrantPickup(PlayerRef winner, PickupType grantedKind, int droppedAmmo)
        {
            if (Runner == null || Runner.LocalPlayer != winner) return;
            if (!NetworkPlayer.TryGetPlayer(winner, out var localPlayer) || localPlayer == null) return;

            var loadout = localPlayer.GetComponent<WeaponLoadout>();
            loadout?.GrantPickup(grantedKind, droppedAmmo);
        }

        private void UpdateVisualState()
        {
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            transform.position = anchor;

            if (visualRoot != null)
            {
                bool isShown = IsAvailable && !IsBlinkedOff();
                visualRoot.gameObject.SetActive(isShown);
                if (padRing != null) padRing.SetActive(isShown || !IsDropped);
                if (IsAvailable)
                {
                    float bob = Mathf.Sin(Time.time * BobSpeed) * BobAmplitude;
                    visualRoot.localPosition = new Vector3(0f, (IsDropped ? settings.droppedHoverHeight : HoverHeight) + bob, 0f);
                    visualRoot.Rotate(Vector3.up, RotateSpeed * Time.deltaTime, Space.World);
                }
            }

            if (indicatorMat != null)
            {
                Color col = IsAvailable ? GetAccentColor(Kind) : (settings != null ? settings.cooldownColor : new Color(0.32f, 0.34f, 0.38f));
                if (indicatorMat.HasProperty("_BaseColor")) indicatorMat.SetColor("_BaseColor", col);
                else indicatorMat.color = col;
            }
        }

        private bool IsBlinkedOff()
        {
            return IsDropped
                && GetRemainingTime() < settings.droppedBlinkSeconds
                && Mathf.FloorToInt(Time.time * BlinksPerSecond) % 2 == 0;
        }

        private void EnsureVisualsBuilt()
        {
            if (visualRoot != null)
            {
                Destroy(visualRoot.gameObject);
                visualRoot = null;
            }

            Transform existingRing = transform.Find("PadRing");
            if (existingRing != null)
            {
                Destroy(existingRing.gameObject);
            }

            builtKind = Kind;

            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            CleanupRuntimeMaterials();
            indicatorMat = new Material(shader);
            runtimeMaterials.Add(indicatorMat);
            Color accent = GetAccentColor(Kind);
            SetMatColor(indicatorMat, accent);

            // Thin pad ring slightly above the blockout yellow pad so player sees ready vs cooldown state.
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PadRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            ring.transform.localScale = new Vector3(1.05f, 0.02f, 1.05f);
            var ringRend = ring.GetComponent<Renderer>();
            ringRend.sharedMaterial = indicatorMat;
            padRing = ring;

            GameObject root = new GameObject("PickupVisual");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, HoverHeight, 0f);
            visualRoot = root.transform;

            if (Kind == PickupType.Rifle)
            {
                Material bodyMat = CreateTempMat(shader, new Color(0.16f, 0.24f, 0.34f));
                runtimeMaterials.Add(bodyMat);
                CreateVisualBox("Body", new Vector3(0.14f, 0.18f, 0.85f), Vector3.zero, bodyMat, visualRoot);
                CreateVisualBox("Barrel", new Vector3(0.07f, 0.07f, 0.35f), new Vector3(0f, 0.04f, 0.45f), indicatorMat, visualRoot);
                CreateVisualBox("Mag", new Vector3(0.08f, 0.22f, 0.12f), new Vector3(0f, -0.14f, 0.06f), bodyMat, visualRoot);
            }
            else if (Kind == PickupType.Shotgun)
            {
                Material woodMat = CreateTempMat(shader, new Color(0.45f, 0.28f, 0.15f));
                runtimeMaterials.Add(woodMat);
                CreateVisualBox("Body", new Vector3(0.18f, 0.18f, 0.72f), Vector3.zero, woodMat, visualRoot);
                CreateVisualBox("Pump", new Vector3(0.16f, 0.12f, 0.28f), new Vector3(0f, -0.06f, 0.18f), indicatorMat, visualRoot);
            }
            else
            {
                Material oliveMat = CreateTempMat(shader, new Color(0.22f, 0.44f, 0.18f));
                runtimeMaterials.Add(oliveMat);
                CreateVisualSphere("Grenade_A", 0.26f, new Vector3(-0.18f, 0f, 0f), oliveMat, visualRoot);
                CreateVisualSphere("Grenade_B", 0.26f, new Vector3(0.18f, 0f, 0f), oliveMat, visualRoot);
                CreateVisualBox("Band_A", new Vector3(0.28f, 0.06f, 0.28f), new Vector3(-0.18f, 0.06f, 0f), indicatorMat, visualRoot);
                CreateVisualBox("Band_B", new Vector3(0.28f, 0.06f, 0.28f), new Vector3(0.18f, 0.06f, 0f), indicatorMat, visualRoot);
            }
        }

        private void CleanupRuntimeMaterials()
        {
            for (int i = 0; i < runtimeMaterials.Count; i++)
            {
                if (runtimeMaterials[i] != null)
                {
                    Destroy(runtimeMaterials[i]);
                }
            }
            runtimeMaterials.Clear();
            indicatorMat = null;
        }

        private Color GetAccentColor(PickupType kind)
        {
            if (settings == null)
            {
                return kind switch
                {
                    PickupType.Rifle => new Color(0.20f, 0.72f, 1.00f),
                    PickupType.Shotgun => new Color(1.00f, 0.55f, 0.15f),
                    _ => new Color(0.45f, 0.85f, 0.30f)
                };
            }

            return kind switch
            {
                PickupType.Rifle => settings.rifleColor,
                PickupType.Shotgun => settings.shotgunColor,
                _ => settings.grenadesColor
            };
        }

        private static string GetDisplayLabel(PickupType kind)
        {
            return kind switch
            {
                PickupType.Rifle => "ASSAULT RIFLE",
                PickupType.Shotgun => "COMBAT SHOTGUN",
                _ => "GRENADES (x2)"
            };
        }

        private static Material CreateTempMat(Shader shader, Color color)
        {
            var mat = new Material(shader);
            SetMatColor(mat, color);
            return mat;
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
        }

        private static void CreateVisualBox(string name, Vector3 scale, Vector3 localPos, Material mat, Transform parent)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateVisualSphere(string name, float diameter, Vector3 localPos, Material mat, Transform parent)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = localPos;
            sphere.transform.localScale = Vector3.one * diameter;
            sphere.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void OnDisable()
        {
            FlagBandits.UI.HudEvents.ClearPrompt(GetInstanceID());
        }

        private void OnGUI()
        {
            if (FlagBandits.UI.HudEvents.IsGameHudActive) return;
            if (!isLocalPromptActive || string.IsNullOrEmpty(localPromptText)) return;

            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            float w = 310f;
            float h = 30f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height * 0.68f, w, h), localPromptText, style);
        }
    }
}
