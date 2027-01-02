#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using FlagBandits.Economy;

namespace FlagBandits.Editor
{
    /// <summary>
    /// Shows coins in this editor only. EconomySettings.coinsEnabled stays off, so a build never shows them
    /// by accident.
    /// </summary>
    public static class EconomyTestMenu
    {
        private const string ShowCoinsItem = "Flag Bandits/Testing/Show Coins In Editor";

        [MenuItem(ShowCoinsItem)]
        public static void ToggleCoins()
        {
            EditorPrefs.SetBool(EconomySettings.EditorTestKey, !IsOn);
        }

        [MenuItem(ShowCoinsItem, true)]
        private static bool ShowTick()
        {
            Menu.SetChecked(ShowCoinsItem, IsOn);
            return !EditorApplication.isPlaying; // the results card is laid out once, at the start of a match
        }

        [MenuItem("Flag Bandits/Testing/Add 1,000 Test Coins")]
        public static void AddCoins()
        {
            if (Blocked()) return;
            EconomyService.AddCoinsForTesting(1000);
            Debug.Log($"[EconomyTestMenu] Coins now: {EconomyService.Coins}");
        }

        /// <summary>Coins, items, quests, gifts and what is worn: back to a new player.</summary>
        [MenuItem("Flag Bandits/Testing/Delete Test Coins")]
        public static void DeleteCoins()
        {
            PlayerPrefs.DeleteKey(LocalBackend.SaveKey);
            for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++) EconomyService.Unequip(slot);
            EconomyService.ReloadForTesting();
            Debug.Log("[EconomyTestMenu] Test coins and items deleted.");
        }

        [MenuItem("Flag Bandits/Testing/Delete Test Coins", true)]
        private static bool CanDelete()
        {
            return !EditorApplication.isPlaying; // the running game would save its own copy again
        }

        // The test clock moves the day the shop sees, until the editor closes. It changes nothing else.

        [MenuItem("Flag Bandits/Testing/Next Day (test clock)")]
        public static void NextDay()
        {
            MoveClock(1);
        }

        [MenuItem("Flag Bandits/Testing/Next Week (test clock)")]
        public static void NextWeek()
        {
            MoveClock(7);
        }

        [MenuItem("Flag Bandits/Testing/Reset Test Clock")]
        public static void ResetClock()
        {
            MoveClock(-SessionState.GetInt(UtcDay.TestClockKey, 0));
        }

        [MenuItem("Flag Bandits/Testing/Wear Test Items")]
        public static void WearTestItems()
        {
            if (Blocked()) return;
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            if (catalog == null)
            {
                Debug.LogError("[EconomyTestMenu] No catalog yet. Run Flag Bandits > Setup Cosmetics.");
                return;
            }
            foreach (string id in new[] { "hat_straw", "wrap_sandstorm", "fx_coins", "badge_paw" })
            {
                CosmeticItem item = catalog.Find(id);
                EconomyService.GrantForTesting(item);
                EconomyService.Equip(item);
            }
            Debug.Log("[EconomyTestMenu] Worn from the next match on.");
        }

        [MenuItem("Flag Bandits/Testing/Wear Nothing")]
        public static void WearNothing()
        {
            for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++) EconomyService.Unequip(slot);
        }

        private static void MoveClock(int days)
        {
            SessionState.SetInt(UtcDay.TestClockKey, SessionState.GetInt(UtcDay.TestClockKey, 0) + days);
            EconomyService.Refresh();
            Debug.Log($"[EconomyTestMenu] The shop now sees today + {SessionState.GetInt(UtcDay.TestClockKey, 0)} days.");
        }

        private static bool Blocked()
        {
            if (IsOn) return false;
            Debug.LogWarning("[EconomyTestMenu] Tick Flag Bandits > Testing > Show Coins In Editor first.");
            return true;
        }

        private static bool IsOn => EditorPrefs.GetBool(EconomySettings.EditorTestKey, false);
    }
}
#endif
