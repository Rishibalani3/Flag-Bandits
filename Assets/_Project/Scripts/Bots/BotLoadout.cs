using UnityEngine;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;

namespace FlagBandits.Bots
{
    /// <summary>
    /// A bot's guns: the pistol plus one picked-up rifle or shotgun. Networked, so a new
    /// Master Client takes over the bot with the same gun and ammo.
    /// </summary>
    public class BotLoadout : NetworkBehaviour
    {
        [SerializeField] private WeaponSettings pistol;
        [SerializeField] private WeaponSettings rifle;
        [SerializeField] private WeaponSettings shotgun;

        // Pistol means "no special gun".
        [Networked] private WeaponType SpecialType { get; set; }
        [Networked] public int SpecialAmmo { get; private set; }

        public WeaponSettings Pistol => pistol;

        public WeaponSettings Special
        {
            get
            {
                if (SpecialAmmo <= 0) return null;
                switch (SpecialType)
                {
                    case WeaponType.Rifle: return rifle;
                    case WeaponType.Shotgun: return shotgun;
                    default: return null;
                }
            }
        }

        /// <summary>True when the bot has no special gun, or its special gun is nearly empty.</summary>
        public bool NeedsWeapon(BotSettings settings)
        {
            WeaponSettings special = Special;
            return special == null || SpecialAmmo <= special.startingAmmo * settings.lowAmmoFraction;
        }

        /// <summary>Picks the gun for a target at this distance. A bot with the flag keeps the pistol, to run as fast as it can.</summary>
        public WeaponSettings ChooseWeapon(float distance, bool isCarryingFlag, BotSettings settings)
        {
            WeaponSettings special = Special;
            if (isCarryingFlag || special == null) return pistol;
            if (special.weaponType == WeaponType.Shotgun && distance > settings.shotgunMaxDistance) return pistol;
            return special;
        }

        /// <summary>The gun this bot would leave behind now, and its ammo.</summary>
        public bool TryGetDroppable(out PickupType kind, out int ammo)
        {
            kind = SpecialType == WeaponType.Shotgun ? PickupType.Shotgun : PickupType.Rifle;
            ammo = SpecialAmmo;
            return Special != null;
        }

        /// <summary>Adds a gun. droppedAmmo = what is left in a dropped gun, or 0 for a fresh one.</summary>
        public void Grant(PickupType kind, int droppedAmmo = 0)
        {
            WeaponSettings granted = GetWeapon(kind);
            if (granted == null) return;

            int carried = Special == granted ? SpecialAmmo : 0;
            SpecialType = granted.weaponType;
            SpecialAmmo = Mathf.Min(granted.maxAmmo, carried + (droppedAmmo > 0 ? droppedAmmo : granted.startingAmmo));
        }

        public void ConsumeShot(WeaponSettings fired)
        {
            if (fired == null || fired.infiniteAmmo || fired != Special) return;
            SpecialAmmo--;
        }

        public void ResetLoadout()
        {
            SpecialType = WeaponType.Pistol;
            SpecialAmmo = 0;
        }

        /// <summary>Bots use guns only; they leave grenades for humans.</summary>
        public static bool IsUsable(PickupType kind) => kind == PickupType.Rifle || kind == PickupType.Shotgun;

        private WeaponSettings GetWeapon(PickupType kind)
        {
            switch (kind)
            {
                case PickupType.Rifle: return rifle;
                case PickupType.Shotgun: return shotgun;
                default: return null;
            }
        }
    }
}
