using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Mortar View HUD overlay per docs/design/UI_DESIGN.md section 10:
    /// Shows EXIT button top-right, reload ring + status, and exposed warning icon if an enemy is aiming/close.
    /// </summary>
    public class MortarOverlayUI : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Controls")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private UIButtonWidget exitButton;
        [SerializeField] private Image reloadRingFill;
        [SerializeField] private TMP_Text reloadStatusText;
        [SerializeField] private GameObject exposedWarningRoot;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (exitButton != null)
            {
                exitButton.BindClick(() =>
                {
                    if (NetworkMortar.Instance != null) NetworkMortar.Instance.RequestLocalExit();
                    if (TryGetMyCannon(out _, out AACannonOperator cannonOperator)) cannonOperator.RequestExit();
                });
            }
        }

        private void Update()
        {
            var mortar = NetworkMortar.Instance;
            bool atCannon = TryGetMyCannon(out NetworkAACannon cannon, out _);
            bool active = atCannon || (mortar != null && mortar.IsLocalOperating);

            if (rootPanel != null && rootPanel.activeSelf != active)
            {
                rootPanel.SetActive(active);
            }
            if (!active) return;

            if (reloadRingFill != null)
            {
                float progress = atCannon ? cannon.ReloadProgress01 : mortar.ReloadProgress01;
                reloadRingFill.fillAmount = progress;
                if (theme != null)
                {
                    reloadRingFill.color = progress >= 0.99f ? theme.success : theme.accent;
                }
            }

            if (reloadStatusText != null)
            {
                float rem = atCannon ? cannon.ReloadRemainingSeconds : mortar.ReloadRemainingSeconds;
                reloadStatusText.text = rem <= 0.05f ? "READY" : $"{rem:0.0}s";
            }

            if (exposedWarningRoot != null)
            {
                bool exposed = CheckEnemyDangerNearMortar(NetworkPlayer.LocalHumanPlayer);
                if (exposedWarningRoot.activeSelf != exposed)
                {
                    exposedWarningRoot.SetActive(exposed);
                }
            }
        }

        /// <summary>The anti-air cannon of Sky Islands, while this player operates it. It uses the same overlay.</summary>
        private static bool TryGetMyCannon(out NetworkAACannon cannon, out AACannonOperator cannonOperator)
        {
            cannon = NetworkAACannon.Active;
            cannonOperator = null;
            return cannon != null && cannon.TryGetComponent(out cannonOperator) && cannonOperator.IsOperating;
        }

        private static bool CheckEnemyDangerNearMortar(NetworkPlayer local)
        {
            if (local == null || local.IsDead) return false;
            Vector3 myPos = local.transform.position;

            var all = Object.FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None);
            foreach (var p in all)
            {
                if (p == null || p == local || p.IsDead || p.PlayerTeam == local.PlayerTeam) continue;
                Vector3 toMe = myPos - p.transform.position;
                float sqrDist = toMe.sqrMagnitude;
                if (sqrDist > 30f * 30f) continue;

                // Warn if an enemy within 30m is facing toward the mortar operator.
                if (Vector3.Dot(p.transform.forward, toMe.normalized) > 0.65f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
