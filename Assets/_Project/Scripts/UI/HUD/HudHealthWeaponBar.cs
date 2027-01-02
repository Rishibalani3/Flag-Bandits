using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Bottom-center hero health capsule (comic outline, heart throb < 30%, white damage trail bar,
    /// impact shake) + stylized Weapon Dock cards with silhouettes and active weapon pop.
    /// </summary>
    public class HudHealthWeaponBar : MonoBehaviour
    {
        [Header("Theme & Strings")]
        [SerializeField] private UITheme theme;
        [SerializeField] private UIStrings strings;

        [Header("Team & Health Capsule")]
        [SerializeField] private UITeamBadge teamBadge;
        [SerializeField] private RectTransform healthShakeContainer;
        [SerializeField] private RectTransform heartBadgeTransform;
        [SerializeField] private Image heartBadgeCircle;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image damageTrailFillImage;
        [SerializeField] private TMP_Text healthText;

        [Header("Weapon Loadout Dock")]
        [SerializeField] private UIWeaponSlotCard pistolCard;
        [FormerlySerializedAs("specialCard")]
        [SerializeField] private UIWeaponSlotCard rifleCard;
        [SerializeField] private UIWeaponSlotCard shotgunCard;
        [SerializeField] private UIWeaponSlotCard meleeCard;
        [SerializeField] private UIWeaponSlotCard grenadeCard;

        private const float LowAmmoShare = 0.25f;

        // Ammo text per weapon slot, rebuilt only when the number changes
        private readonly int[] shownAmmo = new int[WeaponLoadout.SlotCount];
        private readonly string[] ammoTexts = new string[WeaponLoadout.SlotCount];

        private Team lastTeam = (Team)(-1);
        private float lastObservedHealth = -1f;
        private float trailPct = 1f;
        private float trailHoldTimer;
        private float shakeTimer;
        private Vector2 healthRestPos;
        private bool hasRestPos;
        private WeaponLoadout boundLoadout;

        private void Awake()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (healthShakeContainer != null)
            {
                healthRestPos = healthShakeContainer.anchoredPosition;
                hasRestPos = true;
            }
        }

        private void OnEnable()
        {
            TeamView.OnChanged += HandleTeamViewChanged;
            HandleTeamViewChanged();
        }

        private void OnDisable()
        {
            TeamView.OnChanged -= HandleTeamViewChanged;
        }

        private void HandleTeamViewChanged()
        {
            // Forces the badge to pick up the new display colour on the next Refresh.
            lastTeam = (Team)(-1);
        }

        public void Refresh(NetworkPlayer localPlayer)
        {
            if (theme == null) theme = UITheme.LoadFallback();

            if (localPlayer == null)
            {
                if (healthText != null) healthText.text = "-- HP";
                SetBarFill(healthFillImage, 0f);
                SetBarFill(damageTrailFillImage, 0f);
                return;
            }

            if (localPlayer.PlayerTeam != lastTeam)
            {
                lastTeam = localPlayer.PlayerTeam;
                if (teamBadge != null) teamBadge.SetTeam(lastTeam, strings, showLabel: true);
            }

            // Touch screens already have a grenade button, and your own team is always blue.
            bool showExtras = !MobileInputState.ShouldShowTouchControls;
            if (grenadeCard != null && grenadeCard.gameObject.activeSelf != showExtras) grenadeCard.gameObject.SetActive(showExtras);
            if (teamBadge != null && teamBadge.gameObject.activeSelf != showExtras) teamBadge.gameObject.SetActive(showExtras);

            RefreshHealth(localPlayer);
            RefreshWeaponDock(localPlayer);
        }

        private void RefreshHealth(NetworkPlayer localPlayer)
        {
            var health = localPlayer.GetComponent<NetworkHealth>();
            float hp = health != null ? health.CurrentHealth : 100f;
            float maxHp = health != null ? Mathf.Max(1f, health.MaxHealth) : 100f;
            float pct = localPlayer.IsDead ? 0f : Mathf.Clamp01(hp / maxHp);

            if (lastObservedHealth < 0f)
            {
                lastObservedHealth = hp;
                trailPct = pct;
            }
            else if (hp < lastObservedHealth - 0.5f)
            {
                trailHoldTimer = 0.18f;
                shakeTimer = 0.25f;
            }
            else if (hp > lastObservedHealth + 0.5f)
            {
                trailPct = pct;
            }
            lastObservedHealth = hp;

            if (trailHoldTimer > 0f)
            {
                trailHoldTimer -= Time.unscaledDeltaTime;
            }
            else if (trailPct > pct)
            {
                trailPct = Mathf.MoveTowards(trailPct, pct, Time.unscaledDeltaTime * 0.65f);
            }
            else
            {
                trailPct = pct;
            }

            bool isLow = !localPlayer.IsDead && pct < 0.30f;

            if (healthFillImage != null)
            {
                SetBarFill(healthFillImage, pct);
                if (theme != null) healthFillImage.color = isLow ? theme.danger : theme.success;
            }

            if (damageTrailFillImage != null)
            {
                SetBarFill(damageTrailFillImage, Mathf.Max(pct, trailPct));
                if (theme != null) damageTrailFillImage.color = isLow ? theme.accent : theme.text;
            }

            if (heartBadgeCircle != null && theme != null)
            {
                if (localPlayer.IsDead)
                {
                    Color deadRed = theme.danger;
                    deadRed.a = 0.55f;
                    heartBadgeCircle.color = deadRed;
                }
                else
                {
                    heartBadgeCircle.color = isLow ? theme.danger : theme.success;
                }
            }

            if (heartBadgeTransform != null)
            {
                float heartScale = isLow
                    ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f))
                    : 1f;
                heartBadgeTransform.localScale = Vector3.one * heartScale;
            }

            if (healthShakeContainer != null && hasRestPos)
            {
                if (shakeTimer > 0f)
                {
                    shakeTimer = Mathf.Max(0f, shakeTimer - Time.unscaledDeltaTime);
                    float mag = (shakeTimer / 0.25f) * 7f;
                    healthShakeContainer.anchoredPosition = healthRestPos + new Vector2(
                        Mathf.Sin(Time.unscaledTime * 68f) * mag,
                        Mathf.Cos(Time.unscaledTime * 54f) * (mag * 0.4f));
                }
                else
                {
                    healthShakeContainer.anchoredPosition = healthRestPos;
                }
            }

            if (healthText != null)
            {
                healthText.text = localPlayer.IsDead
                    ? $"RESPAWN {localPlayer.RespawnRemainingSeconds:0.0}s"
                    : $"{Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(maxHp)}";
            }
        }

        private void RefreshWeaponDock(NetworkPlayer localPlayer)
        {
            var loadout = localPlayer.GetComponent<WeaponLoadout>();
            if (loadout != boundLoadout)
            {
                boundLoadout = loadout;
                if (pistolCard != null) pistolCard.BindClick(() => boundLoadout?.SelectSlot(WeaponLoadout.SlotPistol));
                if (rifleCard != null) rifleCard.BindClick(() => boundLoadout?.SelectSlot(WeaponLoadout.SlotRifle));
                if (shotgunCard != null) shotgunCard.BindClick(() => boundLoadout?.SelectSlot(WeaponLoadout.SlotShotgun));
                if (meleeCard != null) meleeCard.BindClick(() => boundLoadout?.SelectSlot(WeaponLoadout.SlotMelee));
            }

            if (loadout == null || theme == null) return;

            bool carrying = loadout.IsCarryingFlag;
            int activeSlot = loadout.ActiveSlot;

            if (pistolCard != null)
            {
                pistolCard.SetState(
                    "1",
                    theme.pistolSprite,
                    "INF",
                    isActive: activeSlot == WeaponLoadout.SlotPistol,
                    isAvailable: true,
                    isLockedByFlag: false);
            }

            RefreshGunCard(rifleCard, loadout, WeaponLoadout.SlotRifle, "2");
            RefreshGunCard(shotgunCard, loadout, WeaponLoadout.SlotShotgun, "3");

            if (meleeCard != null)
            {
                meleeCard.SetState(
                    "4",
                    theme.meleeSprite,
                    "MELEE",
                    isActive: activeSlot == WeaponLoadout.SlotMelee,
                    isAvailable: true,
                    isLockedByFlag: false);
            }

            if (grenadeCard != null)
            {
                bool hasNades = loadout.GrenadeCount > 0;
                grenadeCard.SetState(
                    "G",
                    theme.grenadeSprite,
                    $"{loadout.GrenadeCount}/{loadout.MaxGrenades}",
                    isActive: false,
                    isAvailable: hasNades,
                    isLockedByFlag: carrying);
            }
        }

        // Touch screens have no room for a gun you don't own, so its card is hidden there.
        private void RefreshGunCard(UIWeaponSlotCard card, WeaponLoadout loadout, int slot, string keyLabel)
        {
            if (card == null) return;

            bool isOwned = loadout.Owns(slot);
            bool isShown = isOwned || !MobileInputState.ShouldShowTouchControls;
            if (card.gameObject.activeSelf != isShown) card.gameObject.SetActive(isShown);
            if (!isShown) return;

            WeaponSettings gun = loadout.GetWeapon(slot);
            int shots = loadout.GetAmmo(slot);
            if (ammoTexts[slot] == null || shownAmmo[slot] != shots)
            {
                shownAmmo[slot] = shots;
                ammoTexts[slot] = isOwned ? $"{shots}/{gun.maxAmmo}" : "EMPTY";
            }
            card.SetState(
                keyLabel,
                theme.GetWeaponSprite(gun.weaponType),
                ammoTexts[slot],
                isActive: loadout.ActiveSlot == slot,
                isAvailable: isOwned,
                isLockedByFlag: loadout.IsLockedByFlag(slot),
                isLowAmmo: isOwned && shots <= gun.maxAmmo * LowAmmoShare);
            bool showSlow = isOwned && loadout.IsCarryingFlag && !loadout.IsLockedByFlag(slot);
            card.SetTag(showSlow && strings != null ? strings.carrierSlowTag : null);
        }

        private static void SetBarFill(Image img, float pct)
        {
            if (img == null) return;
            pct = Mathf.Clamp01(pct);
            if (img.type == Image.Type.Filled) img.fillAmount = pct;
            else img.rectTransform.anchorMax = new Vector2(pct, 1f);
        }
    }
}
