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

        [MenuItem("Flag Bandits/Testing/Delete Test Coins")]
        public static void DeleteCoins()
        {
            PlayerPrefs.DeleteKey(LocalBackend.SaveKey);
            PlayerPrefs.Save();
            Debug.Log("[EconomyTestMenu] Test coins deleted.");
        }

        [MenuItem("Flag Bandits/Testing/Delete Test Coins", true)]
        private static bool CanDelete()
        {
            return !EditorApplication.isPlaying; // the running game would save its own copy again
        }

        [MenuItem("Flag Bandits/Testing/Wear Test Items")]
        public static void WearTestItems()
        {
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            if (catalog == null)
            {
                Debug.LogError("[EconomyTestMenu] No catalog yet. Run Flag Bandits > Setup Cosmetics.");
                return;
            }
            foreach (string id in new[] { "hat_straw", "wrap_sandstorm", "fx_coins", "badge_paw" }) EconomyService.Equip(catalog.Find(id));
            Debug.Log("[EconomyTestMenu] Worn from the next match on. They only show while Show Coins In Editor is ticked.");
        }

        [MenuItem("Flag Bandits/Testing/Wear Nothing")]
        public static void WearNothing()
        {
            for (CosmeticSlot slot = CosmeticSlot.Hat; slot <= CosmeticSlot.Badge; slot++) EconomyService.Unequip(slot);
        }

        private static bool IsOn => EditorPrefs.GetBool(EconomySettings.EditorTestKey, false);
    }
}
#endif
