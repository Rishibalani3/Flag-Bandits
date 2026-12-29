using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Fusion;
using FlagBandits.Network;

namespace FlagBandits.Gameplay
{
    public enum DoorState
    {
        Open = 0,
        Locked = 1,
        Cooldown = 2
    }

    /// <summary>
    /// Master-Client authoritative lockable door synced across all clients.
    /// Either team can lock an open door from either side for 5s, followed by a 10s cooldown.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkDoor : NetworkBehaviour
    {
        private static readonly List<NetworkDoor> activeDoors = new List<NetworkDoor>();
        public static IReadOnlyList<NetworkDoor> ActiveDoors => activeDoors;

        [Header("Configuration")]
        [SerializeField] private DoorSettings settings;

        [Networked] public DoorState State { get; set; }
        [Networked] public TickTimer StateTimer { get; set; }
        [Networked] public Vector3 AnchorPosition { get; set; }
        [SerializeField] private string fallbackDoorId;

        private DoorSpawnPoint linkedMarker;
        private BoxCollider linkedCollider;
        private NavMeshObstacle linkedObstacle;
        private Transform linkedVisual;
        private Renderer linkedRenderer;
        private Material runtimePanelMat;

        private DoorState appliedState = (DoorState)(-1);
        private float currentCloseFraction;
        private int lastHandledMatchRound;
        private float nextRequestTime;
        private bool isLocalPromptActive;
        private string localPromptText;

        private float LockDuration => settings != null && settings.lockDurationSeconds > 0f ? settings.lockDurationSeconds : 5f;
        private float CooldownDuration => settings != null && settings.cooldownSeconds > 0f ? settings.cooldownSeconds : 10f;
        private Vector3 InteractHalfExtents => settings != null ? settings.interactHalfExtents : new Vector3(1.5f, 1.8f, 1.8f);
        private float ServerRangeTolerance => settings != null ? settings.serverRangeTolerance : 0.75f;
        private float PanelHeight => settings != null && settings.panelHeight > 0f ? settings.panelHeight : 2.6f;
        private float OpenShutterScaleY => settings != null ? Mathf.Clamp(settings.openShutterScaleY, 0.05f, 0.5f) : 0.15f;
        private float SlideSpeed => settings != null && settings.slideSpeed > 0f ? settings.slideSpeed : 10f;

        public string DoorId => linkedMarker != null && !string.IsNullOrEmpty(linkedMarker.DoorId) ? linkedMarker.DoorId : fallbackDoorId;

        public void InitializeFromMaster(string doorId, Vector3 anchorPosition)
        {
            fallbackDoorId = doorId;
            AnchorPosition = anchorPosition;
            State = DoorState.Open;
            StateTimer = TickTimer.None;
        }

        public void SetSettings(DoorSettings doorSettings)
        {
            if (doorSettings != null)
            {
                settings = doorSettings;
            }
        }

        public override void Spawned()
        {
            if (!activeDoors.Contains(this))
            {
                activeDoors.Add(this);
            }

            if (settings == null)
            {
                settings = Resources.Load<DoorSettings>("DoorSettings");
            }

            if (HasStateAuthority && AnchorPosition == Vector3.zero)
            {
                AnchorPosition = transform.position;
            }

            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.Object != null && NetworkMatchManager.Instance.Object.IsValid)
            {
                lastHandledMatchRound = NetworkMatchManager.Instance.MatchRound;
            }

            ResolveLinkedDoor();
            currentCloseFraction = State == DoorState.Locked ? 1f : 0f;
            ApplyDoorPhysicsAndVisual(immediate: true);

            string id = DoorId;
            if (!string.IsNullOrEmpty(id))
            {
                gameObject.name = $"NetworkDoor_{id}";
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            activeDoors.Remove(this);
            isLocalPromptActive = false;

            // Leave scene doorway cleanly open when network door despawns.
            if (linkedCollider != null) linkedCollider.enabled = false;
            if (linkedObstacle != null) linkedObstacle.enabled = false;
            ApplyShutterVisual(0f);
        }

        private void OnDestroy()
        {
            if (runtimePanelMat != null)
            {
                Destroy(runtimePanelMat);
                runtimePanelMat = null;
            }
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
                }

                if (match.State == MatchState.Ended)
                {
                    return;
                }
            }

            if (State == DoorState.Locked && StateTimer.Expired(Runner))
            {
                State = DoorState.Cooldown;
                StateTimer = TickTimer.CreateFromSeconds(Runner, CooldownDuration);
            }
            else if (State == DoorState.Cooldown && StateTimer.Expired(Runner))
            {
                State = DoorState.Open;
                StateTimer = TickTimer.None;
            }
        }

        public override void Render()
        {
            if (linkedMarker == null && linkedCollider == null)
            {
                ResolveLinkedDoor();
            }

            ApplyDoorPhysicsAndVisual(immediate: false);
            HandleLocalInteractionAndPrompt();
            string doorMobileLabel = null;
            if (isLocalPromptActive)
            {
                doorMobileLabel = localPromptText != null && localPromptText.ToUpperInvariant().Contains("UNLOCK")
                    ? "UNLOCK DOOR"
                    : "LOCK DOOR";
            }
            FlagBandits.UI.HudEvents.ReportPrompt(GetInstanceID(), isLocalPromptActive ? localPromptText : null, 15, doorMobileLabel);
        }

        public float GetRemainingStateTime()
        {
            if (Object == null || !Object.IsValid || State == DoorState.Open || Runner == null || !Runner.IsRunning)
            {
                return 0f;
            }
            return StateTimer.RemainingTime(Runner) ?? 0f;
        }

        private void ResetForNewRound()
        {
            if (!HasStateAuthority) return;
            State = DoorState.Open;
            StateTimer = TickTimer.None;
        }

        private void ResolveLinkedDoor()
        {
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            transform.position = anchor;

            var markers = FindObjectsByType<DoorSpawnPoint>(FindObjectsSortMode.None);
            float bestDistSq = 1.0f;
            DoorSpawnPoint best = null;

            for (int i = 0; i < markers.Length; i++)
            {
                var m = markers[i];
                if (m == null) continue;
                float dSq = Vector3.SqrMagnitude(m.transform.position - anchor);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = m;
                }
            }

            if (best != null)
            {
                linkedMarker = best;
                fallbackDoorId = best.DoorId;
                linkedCollider = best.BlockingCollider != null ? best.BlockingCollider : best.GetComponent<BoxCollider>();
                linkedObstacle = best.NavObstacle != null ? best.NavObstacle : best.GetComponent<NavMeshObstacle>();
                linkedVisual = best.PanelVisual != null ? best.PanelVisual : best.transform.Find($"{best.name}_PanelVisual");
                linkedRenderer = best.PanelRenderer != null
                    ? best.PanelRenderer
                    : (linkedVisual != null ? linkedVisual.GetComponent<Renderer>() : best.GetComponent<Renderer>());
            }
            else
            {
                // Fallback self-contained blocker/visual if spawned in a test scene without DoorSpawnPoint.
                linkedCollider = GetComponent<BoxCollider>() ?? gameObject.AddComponent<BoxCollider>();
                linkedCollider.size = new Vector3(0.15f, 2.6f, 2.4f);

                linkedObstacle = GetComponent<NavMeshObstacle>() ?? gameObject.AddComponent<NavMeshObstacle>();
                linkedObstacle.shape = NavMeshObstacleShape.Box;
                linkedObstacle.size = new Vector3(0.15f, 2.6f, 2.4f);
                linkedObstacle.carving = true;
                linkedObstacle.carveOnlyStationary = true;

                Transform root = transform.Find("FallbackPanelRoot");
                if (root == null)
                {
                    GameObject rootGo = new GameObject("FallbackPanelRoot");
                    rootGo.transform.SetParent(transform, false);
                    root = rootGo.transform;

                    GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "FallbackPanelMesh";
                    Destroy(cube.GetComponent<Collider>());
                    cube.transform.SetParent(root, false);
                    cube.transform.localScale = new Vector3(0.15f, 2.6f, 2.4f);
                }
                linkedVisual = root;
                linkedRenderer = root.GetComponentInChildren<Renderer>();
            }

            if (linkedRenderer != null && runtimePanelMat == null)
            {
                runtimePanelMat = new Material(linkedRenderer.sharedMaterial);
                linkedRenderer.sharedMaterial = runtimePanelMat;
            }
        }

        private void ApplyDoorPhysicsAndVisual(bool immediate)
        {
            DoorState currentState = State;
            bool isLocked = currentState == DoorState.Locked;

            if (appliedState != currentState)
            {
                bool justLocked = isLocked && appliedState != (DoorState)(-1);
                appliedState = currentState;

                if (linkedCollider != null)
                {
                    linkedCollider.enabled = isLocked;
                }

                if (linkedObstacle != null)
                {
                    linkedObstacle.enabled = isLocked;
                }

                if (justLocked)
                {
                    PushLocalPlayerOutOfDoorway();
                }

                if (runtimePanelMat != null)
                {
                    Color col = currentState switch
                    {
                        DoorState.Locked => settings != null ? settings.lockedColor : new Color(0.92f, 0.24f, 0.20f),
                        DoorState.Cooldown => settings != null ? settings.cooldownColor : new Color(0.45f, 0.48f, 0.52f),
                        _ => settings != null ? settings.openColor : new Color(0.25f, 0.75f, 0.85f)
                    };
                    if (runtimePanelMat.HasProperty("_BaseColor")) runtimePanelMat.SetColor("_BaseColor", col);
                    else runtimePanelMat.color = col;
                }
            }

            if (linkedVisual != null)
            {
                float targetFraction = isLocked ? 1f : 0f;
                currentCloseFraction = immediate
                    ? targetFraction
                    : Mathf.MoveTowards(currentCloseFraction, targetFraction, SlideSpeed * Time.deltaTime);
                ApplyShutterVisual(currentCloseFraction);
            }
        }

        private void ApplyShutterVisual(float closeFraction)
        {
            if (linkedVisual == null) return;

            float scaleY = Mathf.Lerp(OpenShutterScaleY, 1f, Mathf.Clamp01(closeFraction));
            float offsetY = (1f - scaleY) * PanelHeight * 0.5f;
            linkedVisual.localPosition = new Vector3(0f, offsetY, 0f);
            linkedVisual.localScale = new Vector3(1f, scaleY, 1f);
        }

        private void PushLocalPlayerOutOfDoorway()
        {
            if (Runner == null || !Runner.IsRunning) return;
            if (!NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var localPlayer) || localPlayer == null || localPlayer.IsDead)
            {
                return;
            }

            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 playerPos = localPlayer.transform.position;
            float dx = playerPos.x - anchor.x;
            float dy = Mathf.Abs(playerPos.y - anchor.y);
            float dz = Mathf.Abs(playerPos.z - anchor.z);

            // Doors sit perpendicular to X (panel thickness 0.15m, player CC radius 0.5m).
            if (Mathf.Abs(dx) < 0.68f && dz < 1.35f && dy < 1.7f)
            {
                float sign = dx >= 0f ? 1f : -1f;
                float deltaX = (sign * 0.72f) - dx;
                var cc = localPlayer.GetComponent<CharacterController>();
                if (cc != null && cc.enabled)
                {
                    cc.Move(new Vector3(deltaX, 0f, 0f));
                }
                else
                {
                    localPlayer.transform.position += new Vector3(deltaX, 0f, 0f);
                }
            }
        }

        private void HandleLocalInteractionAndPrompt()
        {
            isLocalPromptActive = false;
            localPromptText = null;

            if (Runner == null || !Runner.IsRunning) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;
            if (!NetworkPlayer.TryGetPlayer(Runner.LocalPlayer, out var localPlayer) || localPlayer == null || localPlayer.IsDead)
            {
                return;
            }

            Vector3 playerPos = localPlayer.transform.position;
            if (!IsPlayerInInteractBox(playerPos, extraTolerance: 0f))
            {
                return;
            }

            if (!IsClosestDoorTo(playerPos))
            {
                return;
            }

            isLocalPromptActive = true;
            switch (State)
            {
                case DoorState.Open:
                    localPromptText = "[E] LOCK DOOR (5s)";
                    bool interactPressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                        || FlagBandits.UI.MobileInputState.ConsumeContextPressed();
                    if (interactPressed && Time.time >= nextRequestTime)
                    {
                        nextRequestTime = Time.time + 0.35f;
                        RPC_RequestLock(Runner.LocalPlayer);
                    }
                    break;

                case DoorState.Locked:
                    localPromptText = $"DOOR LOCKED ({Mathf.CeilToInt(GetRemainingStateTime())}s)";
                    break;

                case DoorState.Cooldown:
                    localPromptText = $"DOOR COOLDOWN ({Mathf.CeilToInt(GetRemainingStateTime())}s)";
                    break;
            }
        }

        private bool IsPlayerInInteractBox(Vector3 playerPos, float extraTolerance)
        {
            Vector3 anchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            Vector3 extents = InteractHalfExtents;
            return Mathf.Abs(playerPos.x - anchor.x) <= extents.x + extraTolerance
                && Mathf.Abs(playerPos.y - anchor.y) <= extents.y + extraTolerance
                && Mathf.Abs(playerPos.z - anchor.z) <= extents.z + extraTolerance;
        }

        private bool IsClosestDoorTo(Vector3 playerPos)
        {
            Vector3 myAnchor = AnchorPosition != Vector3.zero ? AnchorPosition : transform.position;
            float myDistSq = Vector3.SqrMagnitude(playerPos - myAnchor);

            for (int i = 0; i < activeDoors.Count; i++)
            {
                var other = activeDoors[i];
                if (other == null || other == this || other.Object == null || !other.Object.IsValid) continue;
                Vector3 otherAnchor = other.AnchorPosition != Vector3.zero ? other.AnchorPosition : other.transform.position;
                if (Vector3.SqrMagnitude(playerPos - otherAnchor) < myDistSq)
                {
                    return false;
                }
            }
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLock(PlayerRef requester)
        {
            if (!HasStateAuthority) return;
            if (State != DoorState.Open) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.State == MatchState.Ended) return;
            if (!NetworkPlayer.TryGetPlayer(requester, out var player) || player == null || player.IsDead) return;
            if (!IsPlayerInInteractBox(player.transform.position, ServerRangeTolerance)) return;

            State = DoorState.Locked;
            StateTimer = TickTimer.CreateFromSeconds(Runner, LockDuration);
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

            float w = 270f;
            float h = 30f;
            // Draw above NetworkPickup prompt (0.68f) so door + pickup prompts never overlap.
            GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height * 0.61f, w, h), localPromptText, style);
        }
    }
}
