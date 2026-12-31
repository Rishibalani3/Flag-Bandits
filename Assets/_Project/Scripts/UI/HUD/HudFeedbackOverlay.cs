using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Screen-edge combat and CTF feedback:
    /// - Enemy-team border glow + top carrier callout + home base directional arrow while carrying flag
    /// - Low-health pulsing red vignette (< 30% HP)
    /// - Directional red damage arc pointing toward attacker
    /// </summary>
    public class HudFeedbackOverlay : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Screen Vignettes")]
        [SerializeField] private Image carrierGlowImage;
        [SerializeField] private Image lowHealthVignette;

        [Header("Damage Direction Arc")]
        [SerializeField] private RectTransform damageArcPivot;
        [SerializeField] private Image damageArcImage;
        [SerializeField] private float damageArcDuration = 0.85f;

        [Header("Carrier Banner & Home Arrow")]
        [SerializeField] private GameObject carrierBannerRoot;
        [SerializeField] private TMP_Text carrierBannerText;
        [SerializeField] private RectTransform homeBaseArrowPivot;
        [SerializeField] private Image homeBaseArrowImage;

        private NetworkHealth boundHealth;
        private Vector3 lastDamageSourcePos;
        private float damageArcTimer;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            SetAlpha(carrierGlowImage, 0f);
            SetAlpha(lowHealthVignette, 0f);
            SetAlpha(damageArcImage, 0f);
            if (carrierBannerRoot != null) carrierBannerRoot.SetActive(false);
            if (homeBaseArrowPivot != null) homeBaseArrowPivot.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            UnbindHealth();
        }

        public void Refresh(NetworkPlayer localPlayer, NetworkFlag blueFlag, NetworkFlag orangeFlag)
        {
            if (theme == null) theme = UITheme.LoadFallback();

            NetworkHealth health = localPlayer != null ? localPlayer.GetComponent<NetworkHealth>() : null;
            if (health != boundHealth)
            {
                UnbindHealth();
                boundHealth = health;
                if (boundHealth != null) boundHealth.OnLocalDamagedFrom += HandleLocalDamagedFrom;
            }

            UpdateLowHealthPulse(localPlayer, health);
            UpdateDamageArc();
            UpdateCarrierFeedback(localPlayer, blueFlag, orangeFlag);
        }

        private void HandleLocalDamagedFrom(Vector3 sourcePos, float amount)
        {
            if (amount <= 0.1f || sourcePos == default) return;
            lastDamageSourcePos = sourcePos;
            damageArcTimer = damageArcDuration;
        }

        private void UpdateLowHealthPulse(NetworkPlayer localPlayer, NetworkHealth health)
        {
            if (lowHealthVignette == null || theme == null) return;

            bool isLow = localPlayer != null && !localPlayer.IsDead && health != null
                && (health.CurrentHealth / Mathf.Max(1f, health.MaxHealth)) < 0.30f;

            float targetAlpha = isLow ? Mathf.Lerp(0.22f, 0.58f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f)) : 0f;
            Color c = theme.danger;
            c.a = Mathf.MoveTowards(lowHealthVignette.color.a, targetAlpha, Time.unscaledDeltaTime * 3.5f);
            lowHealthVignette.color = c;
        }

        private void UpdateDamageArc()
        {
            if (damageArcImage == null || damageArcPivot == null || theme == null) return;

            if (damageArcTimer <= 0f)
            {
                SetAlpha(damageArcImage, 0f);
                return;
            }

            damageArcTimer = Mathf.Max(0f, damageArcTimer - Time.unscaledDeltaTime);
            float alpha = Mathf.Clamp01(damageArcTimer / damageArcDuration) * 0.9f;
            Color c = theme.danger;
            c.a = alpha;
            damageArcImage.color = c;

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 toAttacker = lastDamageSourcePos - cam.transform.position;
                toAttacker.y = 0f;
                Vector3 camFwd = cam.transform.forward;
                camFwd.y = 0f;
                if (toAttacker.sqrMagnitude > 0.001f && camFwd.sqrMagnitude > 0.001f)
                {
                    float signedAngle = Vector3.SignedAngle(camFwd.normalized, toAttacker.normalized, Vector3.up);
                    damageArcPivot.localRotation = Quaternion.Euler(0f, 0f, -signedAngle);
                }
            }
        }

        private void UpdateCarrierFeedback(NetworkPlayer localPlayer, NetworkFlag blueFlag, NetworkFlag orangeFlag)
        {
            bool carrying = localPlayer != null && !localPlayer.IsDead && localPlayer.IsCarryingFlag;

            if (carrierBannerRoot != null)
            {
                carrierBannerRoot.SetActive(carrying);
                if (carrying && carrierBannerText != null && strings != null)
                {
                    carrierBannerText.text = strings.carrierBanner;
                }
            }

            if (carrierGlowImage != null && theme != null)
            {
                if (carrying)
                {
                    Team enemyTeam = localPlayer.PlayerTeam == Team.TeamA ? Team.TeamB : Team.TeamA;
                    Color glow = theme.GetTeamColor(enemyTeam);
                    glow.a = Mathf.Lerp(0.32f, 0.58f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
                    carrierGlowImage.color = glow;
                }
                else
                {
                    SetAlpha(carrierGlowImage, 0f);
                }
            }

            if (homeBaseArrowPivot != null)
            {
                homeBaseArrowPivot.gameObject.SetActive(carrying);
                if (carrying && Camera.main != null && localPlayer != null)
                {
                    // blueFlag is the flag on the blue display side, so compare display teams.
                    NetworkFlag ownFlag = TeamView.ToDisplay(localPlayer.PlayerTeam) == Team.TeamA ? blueFlag : orangeFlag;
                    if (ownFlag != null)
                    {
                        Vector3 toBase = ownFlag.BasePosition - Camera.main.transform.position;
                        toBase.y = 0f;
                        Vector3 camFwd = Camera.main.transform.forward;
                        camFwd.y = 0f;
                        if (toBase.sqrMagnitude > 0.01f && camFwd.sqrMagnitude > 0.01f)
                        {
                            float signedAngle = Vector3.SignedAngle(camFwd.normalized, toBase.normalized, Vector3.up);
                            homeBaseArrowPivot.localRotation = Quaternion.Euler(0f, 0f, -signedAngle);
                        }

                        if (homeBaseArrowImage != null && theme != null)
                        {
                            homeBaseArrowImage.color = theme.GetTeamColor(localPlayer.PlayerTeam);
                        }
                    }
                }
            }
        }

        private void UnbindHealth()
        {
            if (boundHealth != null)
            {
                boundHealth.OnLocalDamagedFrom -= HandleLocalDamagedFrom;
                boundHealth = null;
            }
        }

        private static void SetAlpha(Image img, float a)
        {
            if (img == null) return;
            Color c = img.color;
            c.a = a;
            img.color = c;
        }
    }
}
