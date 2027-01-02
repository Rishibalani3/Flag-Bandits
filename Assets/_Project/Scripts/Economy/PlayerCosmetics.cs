using UnityEngine;
using FlagBandits.Combat;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Puts a hat and a weapon wrap on a player, bot or menu character. Looks only: no colliders, and the
    /// body keeps its team colour. Numbers it does not know show the standard look.
    /// </summary>
    public class PlayerCosmetics : MonoBehaviour
    {
        [Tooltip("Sits on top of the head. Hats are built around this point")]
        [SerializeField] private Transform hatMount;

        private WeaponVisuals weaponVisuals;
        private GameObject hat;
        private CosmeticItem shownHat;

        private void Awake()
        {
            weaponVisuals = GetComponent<WeaponVisuals>();
        }

        public void Apply(CosmeticLoadout loadout)
        {
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            if (catalog == null) return;

            ShowHat(catalog.Find(CosmeticSlot.Hat, loadout.Hat));
            CosmeticItem wrap = catalog.Find(CosmeticSlot.Wrap, loadout.Wrap);
            if (weaponVisuals != null) weaponVisuals.SetWrap(wrap != null ? wrap.material : null);
        }

        /// <summary>Hides the hat together with the body while the player is dead.</summary>
        public void SetVisible(bool visible)
        {
            if (hatMount != null) hatMount.gameObject.SetActive(visible);
        }

        private void ShowHat(CosmeticItem item)
        {
            if (item == shownHat) return;
            shownHat = item;
            if (hat != null) Destroy(hat);
            hat = item != null && item.prefab != null && hatMount != null
                ? Instantiate(item.prefab, hatMount, false)
                : null;
        }
    }
}
