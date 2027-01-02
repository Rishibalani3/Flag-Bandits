using UnityEngine;
using UnityEngine.InputSystem;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.UI;
using FlagBandits.Vehicles;

namespace FlagBandits.Player
{
    /// <summary>
    /// Lets the local flag carrier put the flag down: hold G or the touch DROP button for a moment.
    /// This only asks. The Master Client decides, see NetworkFlag.RPC_RequestDrop.
    /// Works everywhere, also on a ladder, in the air and in a buggy.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer))]
    public class FlagDropInput : MonoBehaviour
    {
        private const int PromptPriority = 6; // for its few seconds above "Get out" and ladders, below pickups and doors
        private const float FirstPromptSeconds = 3f;
        private const float DamagePromptSeconds = 2f;

        private NetworkPlayer player;
        private NetworkHealth health;
        private UIStrings strings;

        private NetworkFlag carried;
        private float heldSeconds;
        private bool needsRelease; // the press must start while carrying, and every drop needs its own press
        private bool hasAsked;
        private float promptUntil;

        /// <summary>How far the hold is: 0 = not pressed, 1 = the flag drops.</summary>
        public float Progress { get; private set; }

        private void Awake()
        {
            player = GetComponent<NetworkPlayer>();
            health = GetComponent<NetworkHealth>();
            UIThemeLocator locator = UIThemeLocator.Load();
            strings = locator != null && locator.strings != null ? locator.strings : ScriptableObject.CreateInstance<UIStrings>();
        }

        private void OnEnable()
        {
            health.OnLocalDamagedFrom += HandleDamaged;
        }

        private void OnDisable()
        {
            health.OnLocalDamagedFrom -= HandleDamaged;
            StopCarrying();
        }

        private void HandleDamaged(Vector3 source, float amount)
        {
            if (carried != null) ShowPrompt(DamagePromptSeconds);
        }

        private void ShowPrompt(float seconds)
        {
            promptUntil = Mathf.Max(promptUntil, Time.time + seconds);
        }

        private void Update()
        {
            if (player != NetworkPlayer.LocalHumanPlayer) return;

            if (player.IsDead || !NetworkFlag.TryGetCarriedFlag(player, out NetworkFlag flag))
            {
                bool wasDropped = hasAsked && !player.IsDead && carried != null && carried.State == FlagState.Dropped;
                if (wasDropped) HudEvents.ShowToast(strings.flagDroppedToast);
                StopCarrying();
                return;
            }

            if (carried == null)
            {
                needsRelease = true;
                ShowPrompt(FirstPromptSeconds);
            }
            carried = flag;
            Hold(flag);

            bool showPrompt = Time.time < promptUntil && !MobileInputState.ShouldShowTouchControls;
            HudEvents.ReportPrompt(GetInstanceID(), showPrompt ? strings.dropFlagPrompt : null, PromptPriority);
        }

        private void Hold(NetworkFlag flag)
        {
            bool isPressed = MobileInputState.DropFlagHeld || (Keyboard.current != null && Keyboard.current.gKey.isPressed);
            if (!isPressed)
            {
                // In a buggy a short press still uses its mines or oil.
                if (heldSeconds > 0f && Progress < 1f) BuggyGadgets.TryUse(player);
                needsRelease = false;
                heldSeconds = 0f;
                Progress = 0f;
                return;
            }
            if (needsRelease) return;

            float holdSeconds = flag.Settings != null ? flag.Settings.flagDropHoldSeconds : 0.4f;
            heldSeconds += Time.deltaTime;
            Progress = Mathf.Clamp01(heldSeconds / Mathf.Max(0.01f, holdSeconds));
            if (Progress < 1f) return;

            needsRelease = true;
            hasAsked = true;
            flag.RPC_RequestDrop();
        }

        private void StopCarrying()
        {
            if (carried == null) return;
            carried = null;
            heldSeconds = 0f;
            Progress = 0f;
            hasAsked = false;
            promptUntil = 0f;
            HudEvents.ClearPrompt(GetInstanceID());
        }
    }
}
