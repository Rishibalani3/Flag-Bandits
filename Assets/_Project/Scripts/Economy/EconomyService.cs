using System;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// The only way for UI and gameplay to reach coins and worn items. While coins are switched off it pays
    /// nothing and everyone wears the standard look.
    /// </summary>
    public static class EconomyService
    {
        private static IEconomyBackend backend;

        /// <summary>The balance or the worn items changed.</summary>
        public static event Action OnChanged;

        /// <summary>A finished match was worked out. It may have paid 0; the reward says why.</summary>
        public static event Action<MatchReward> OnMatchPaid;

        public static bool IsEnabled => EconomyLocator.Settings != null && EconomyLocator.Settings.ShowCoins;

        public static int Coins => IsEnabled ? Backend.Coins : 0;

        private static bool HasCosmetics => IsEnabled && EconomyLocator.Catalog != null;

        /// <summary>What the local player wears, ready to send to the others.</summary>
        public static CosmeticLoadout MyLoadout
        {
            get
            {
                var loadout = new CosmeticLoadout();
                if (!HasCosmetics) return loadout;
                for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++)
                {
                    CosmeticItem item = GetEquipped(slot);
                    if (item != null) loadout.Set(slot, item.networkId);
                }
                return loadout;
            }
        }

        private static IEconomyBackend Backend => backend ??= new LocalBackend(EconomyLocator.Settings);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            backend = null;
            OnChanged = null;
            OnMatchPaid = null;
        }

        public static void ReportMatch(MatchReport report)
        {
            if (!IsEnabled) return;
            Backend.ReportMatch(report, reward =>
            {
                OnChanged?.Invoke();
                OnMatchPaid?.Invoke(reward);
            });
        }

        /// <summary>The item worn in a slot, or null for the standard look.</summary>
        public static CosmeticItem GetEquipped(CosmeticSlot slot)
        {
            return HasCosmetics ? EquipmentStore.Load(EconomyLocator.Catalog, slot) : null;
        }

        /// <summary>Wears an item from the next match on. The shop (build step 4) must check that it is owned.</summary>
        public static void Equip(CosmeticItem item)
        {
            if (item == null) return;
            EquipmentStore.Save(item.slot, item.id);
            OnChanged?.Invoke();
        }

        public static void Unequip(CosmeticSlot slot)
        {
            EquipmentStore.Save(slot, null);
            OnChanged?.Invoke();
        }

        public static CosmeticLoadout PickBotLoadout()
        {
            return HasCosmetics ? EconomyLocator.Catalog.PickForBot() : default;
        }

        /// <summary>The badge picture for a network number, or null for no or an unknown badge.</summary>
        public static Sprite GetBadgeIcon(int networkId)
        {
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            CosmeticItem badge = catalog != null ? catalog.Find(CosmeticSlot.Badge, networkId) : null;
            return badge != null ? badge.icon : null;
        }
    }
}
