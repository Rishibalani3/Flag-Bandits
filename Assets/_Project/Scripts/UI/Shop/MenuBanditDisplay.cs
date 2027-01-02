using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Economy;

namespace FlagBandits.UI
{
    /// <summary>
    /// The character beside the menu: wears the player's items and shows the shop's previews. While coins
    /// are switched off it looks as before.
    /// </summary>
    public class MenuBanditDisplay : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // Turned a little on the menu, so the weapon and its wrap are seen from the side.
        private const float ArmedTurn = -45f;

        [SerializeField] private UITheme theme;
        [SerializeField] private PlayerCosmetics cosmetics;
        [SerializeField] private WeaponVisuals weapons;
        [SerializeField] private MenuCharacterIdle idle;
        [SerializeField] private Renderer body;
        [SerializeField] private Renderer flagCloth;

        [Tooltip("Shown instead of the character while a capture effect is previewed")]
        [SerializeField] private GameObject flagStand;

        private GameObject effect;
        private float effectEndsAt;

        private void Start()
        {
            ShowMyLook();
        }

        /// <summary>Back to how the menu shows the player, in the scene's own colours.</summary>
        public void ShowMyLook()
        {
            ShowFlagStand(false);
            body.SetPropertyBlock(null);
            flagCloth.SetPropertyBlock(null);
            SetWeapon(WeaponType.Pistol);
            SetSway(true);
            if (EconomyService.IsEnabled) idle.Turn = ArmedTurn;
            Show(EconomyService.MyLoadout);
        }

        public void Show(CosmeticLoadout loadout)
        {
            weapons.SetVisible(EconomyService.IsEnabled);
            cosmetics.Apply(loadout);
        }

        /// <summary>The body in the colour the other side sees.</summary>
        public void ShowTeam(bool red)
        {
            Paint(body, red ? theme.teamOrange : theme.teamBlue);
            Paint(flagCloth, red ? theme.teamBlue : theme.teamOrange);
        }

        public void SetWeapon(WeaponType type)
        {
            weapons.SetEquippedWeapon(type);
        }

        /// <summary>Stops the idle sway, so the player can turn the character by hand.</summary>
        public void SetSway(bool sway)
        {
            idle.Sway = sway;
            idle.Turn = 0f;
        }

        public void Turn(float degrees)
        {
            idle.Turn += degrees;
        }

        public void ShowFlagStand(bool show)
        {
            if (effect != null) Destroy(effect);
            flagStand.SetActive(show);
            gameObject.SetActive(!show);
        }

        public void PlayEffect(GameObject prefab, float height, float seconds)
        {
            if (effect != null) Destroy(effect);
            if (prefab == null) return;

            effect = Instantiate(prefab, flagStand.transform.position + Vector3.up * height, prefab.transform.rotation, flagStand.transform);
            // Smaller than in a match, so it stays on screen this close to the camera.
            effect.transform.localScale = Vector3.one * 0.5f;
            foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.useUnscaledTime = true;
            }
            effect.GetComponent<ParticleSystem>().Play();
            Destroy(effect, seconds + 0.5f);
        }

        private void Paint(Renderer target, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            target.SetPropertyBlock(block);
        }
    }
}
