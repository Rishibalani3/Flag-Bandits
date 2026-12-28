using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Death & Respawn overlay per docs/design/UI_DESIGN.md section 11:
    /// Shows "Killed by Name (Weapon)" for 1.5s, then respawn countdown with Base / living teammate buttons.
    /// </summary>
    public class RespawnOverlayUI : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Killed-By Banner")]
        [SerializeField] private GameObject killedByCard;
        [SerializeField] private TMP_Text killedByText;
        [SerializeField] private float killedByHoldSeconds = 1.5f;

        [Header("Respawn Choice Panel")]
        [SerializeField] private GameObject respawnChoiceRoot;
        [SerializeField] private TMP_Text respawnTimerText;
        [SerializeField] private UIButtonWidget baseSpawnButton;
        [SerializeField] private UIButtonWidget teammateSlot1Button;
        [SerializeField] private UIButtonWidget teammateSlot2Button;

        private float killedByUntil;
        private bool wasDead;
        private int selectedChoiceIndex; // 0 = Base, 1 = Teammate 1, 2 = Teammate 2
        private NetworkPlayer[] cachedTeammates = new NetworkPlayer[2];

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (killedByCard != null) killedByCard.SetActive(false);
            if (respawnChoiceRoot != null) respawnChoiceRoot.SetActive(false);
        }

        private void OnEnable()
        {
            HudEvents.OnPlayerKilled += HandlePlayerKilled;
            if (baseSpawnButton != null) baseSpawnButton.BindClick(() => SelectSpawnChoice(0));
            if (teammateSlot1Button != null) teammateSlot1Button.BindClick(() => SelectSpawnChoice(1));
            if (teammateSlot2Button != null) teammateSlot2Button.BindClick(() => SelectSpawnChoice(2));
        }

        private void OnDisable()
        {
            HudEvents.OnPlayerKilled -= HandlePlayerKilled;
        }

        private void HandlePlayerKilled(KillEventInfo info)
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            if (local == null || local.Object == null || !local.Object.IsValid) return;
            if ((int)local.Object.Id.Raw != info.VictimRawId) return;

            string killer = string.IsNullOrEmpty(info.KillerName) ? "Enemy" : info.KillerName;
            string weapon = string.IsNullOrEmpty(info.WeaponName) ? "Weapon" : info.WeaponName;
            string fmt = strings != null ? strings.killedByFormat : "Killed by {0} ({1})";
            if (killedByText != null) killedByText.text = string.Format(fmt, killer, weapon);
            killedByUntil = Time.unscaledTime + killedByHoldSeconds;
            selectedChoiceIndex = 0;
        }

        private void Update()
        {
            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            bool isDead = local != null && local.IsDead;

            if (!isDead)
            {
                if (wasDead)
                {
                    wasDead = false;
                    if (killedByCard != null) killedByCard.SetActive(false);
                    if (respawnChoiceRoot != null) respawnChoiceRoot.SetActive(false);
                }
                return;
            }

            wasDead = true;
            bool showKilledBy = Time.unscaledTime < killedByUntil;
            if (killedByCard != null && killedByCard.activeSelf != showKilledBy)
            {
                killedByCard.SetActive(showKilledBy);
            }

            if (respawnChoiceRoot != null && !respawnChoiceRoot.activeSelf)
            {
                respawnChoiceRoot.SetActive(true);
            }

            if (respawnTimerText != null)
            {
                respawnTimerText.text = $"RESPAWNING IN {Mathf.Max(0f, local.RespawnRemainingSeconds):0.0}s";
            }

            RefreshTeammateButtons(local);
        }

        private void RefreshTeammateButtons(NetworkPlayer local)
        {
            cachedTeammates[0] = null;
            cachedTeammates[1] = null;
            int found = 0;

            var all = Object.FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None);
            foreach (var p in all)
            {
                if (p == null || p == local || p.IsDead || p.PlayerTeam != local.PlayerTeam) continue;
                cachedTeammates[found++] = p;
                if (found >= 2) break;
            }

            if (baseSpawnButton != null)
            {
                string baseLbl = strings != null ? strings.baseRespawnLabel : "Base";
                baseSpawnButton.SetText($"🏠 {baseLbl}");
                if (theme != null)
                {
                    baseSpawnButton.SetColors(
                        selectedChoiceIndex == 0 ? theme.accent : theme.panelLight,
                        selectedChoiceIndex == 0 ? theme.darkTextOnAccent : theme.text);
                }
            }

            UpdateTeammateButton(teammateSlot1Button, cachedTeammates[0], 1);
            UpdateTeammateButton(teammateSlot2Button, cachedTeammates[1], 2);
        }

        private void UpdateTeammateButton(UIButtonWidget btn, NetworkPlayer mate, int slotIndex)
        {
            if (btn == null) return;
            bool active = mate != null;
            btn.gameObject.SetActive(active);
            if (!active) return;

            string zone = Mathf.Abs(mate.transform.position.x) < 16f ? "near mid" : "on flank";
            btn.SetText($"{mate.DisplayName} — {zone}");
            if (theme != null)
            {
                bool sel = selectedChoiceIndex == slotIndex;
                btn.SetColors(sel ? theme.accent : theme.panelLight, sel ? theme.darkTextOnAccent : theme.text);
            }
        }

        private void SelectSpawnChoice(int index)
        {
            selectedChoiceIndex = index;
        }
    }
}
