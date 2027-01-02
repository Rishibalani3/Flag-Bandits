using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// The only way for UI and gameplay to reach coins, items and quests. While coins are switched off it
    /// pays nothing and everyone wears the standard look.
    /// </summary>
    public static class EconomyService
    {
        private static IEconomyBackend backend;

        /// <summary>The balance, the items, the quests or the worn items changed.</summary>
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

        private static IEconomyBackend Backend => backend ??= new LocalBackend(EconomyLocator.Settings, EconomyLocator.Catalog);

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

        /// <summary>Call when a screen opens, so a new day shows its new quests.</summary>
        public static void Refresh()
        {
            if (IsEnabled && Backend.Refresh()) OnChanged?.Invoke();
        }

        // ---- Items ----

        public static bool Owns(CosmeticItem item)
        {
            return HasCosmetics && item != null && Backend.Owns(item.id);
        }

        public static int GetPrice(CosmeticItem item)
        {
            return EconomyLocator.Catalog != null ? EconomyLocator.Catalog.GetPrice(item) : 0;
        }

        public static void Buy(CosmeticItem item, Action<PurchaseResult> onDone)
        {
            if (!HasCosmetics || item == null) return;
            Backend.BuyWithCoins(item.id, result =>
            {
                if (result == PurchaseResult.Bought) OnChanged?.Invoke();
                onDone?.Invoke(result);
            });
        }

        /// <summary>The item worn in a slot, or null for the standard look.</summary>
        public static CosmeticItem GetEquipped(CosmeticSlot slot)
        {
            CosmeticItem item = HasCosmetics ? EquipmentStore.Load(EconomyLocator.Catalog, slot) : null;
            return Owns(item) ? item : null;
        }

        /// <summary>Wears an owned item from the next match on.</summary>
        public static void Equip(CosmeticItem item)
        {
            if (!Owns(item)) return;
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

        // ---- Quests, weekly gift, chest and welcome gift ----

        public static IReadOnlyList<QuestState> Quests => IsEnabled ? Backend.Quests : Array.Empty<QuestState>();

        public static int WeekDays => IsEnabled ? Backend.WeekDays : 0;
        public static string WeeklyGiftClaimId => IsEnabled ? Backend.WeeklyGiftClaimId : null;
        public static int ChestProgress => IsEnabled ? Backend.ChestProgress : 0;
        public static int ChestsWaiting => IsEnabled ? Backend.ChestsWaiting : 0;
        public static string ChestClaimId => IsEnabled ? Backend.ChestClaimId : null;
        public static string WelcomeClaimId => IsEnabled ? Backend.WelcomeClaimId : null;

        public static bool IsComplete(QuestState state)
        {
            QuestDefinition quest = state != null ? QuestRules.Find(EconomyLocator.Settings, state.id) : null;
            return quest != null && state.progress >= quest.goal;
        }

        /// <summary>A finished quest, a weekly gift or a chest waits in the quests panel.</summary>
        public static bool HasSomethingToClaim
        {
            get
            {
                if (!IsEnabled) return false;
                if (Backend.WeeklyGiftClaimId != null || Backend.ChestClaimId != null) return true;
                foreach (QuestState state in Backend.Quests)
                {
                    if (IsComplete(state)) return true;
                }
                return false;
            }
        }

        public static void Claim(ClaimKind kind, string claimId, Action<ClaimResult> onDone)
        {
            if (!IsEnabled) return;
            Backend.Claim(kind, claimId, result =>
            {
                if (result.ok) OnChanged?.Invoke();
                onDone?.Invoke(result);
            });
        }

#if UNITY_EDITOR
        public static void AddCoinsForTesting(int amount)
        {
            (Backend as LocalBackend)?.AddCoinsForTesting(amount);
            OnChanged?.Invoke();
        }

        public static void GrantForTesting(CosmeticItem item)
        {
            if (item != null) (Backend as LocalBackend)?.GrantForTesting(item.id);
            OnChanged?.Invoke();
        }

        /// <summary>Reads the saved data again, after a test menu deleted it or moved the clock.</summary>
        public static void ReloadForTesting()
        {
            backend = null;
            Refresh();
            OnChanged?.Invoke();
        }
#endif
    }
}
