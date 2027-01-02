using UnityEngine;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Remembers on this device which item is worn in each slot. Harmless if changed or lost, so it is not
    /// kept on the server (SHOP_ECONOMY.md section 8).
    /// </summary>
    internal static class EquipmentStore
    {
        private const string KeyPrefix = "FB_Equipped_";

        public static void Save(CosmeticSlot slot, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) PlayerPrefs.DeleteKey(KeyPrefix + slot);
            else PlayerPrefs.SetString(KeyPrefix + slot, itemId);
            PlayerPrefs.Save();
        }

        public static CosmeticItem Load(CosmeticCatalog catalog, CosmeticSlot slot)
        {
            CosmeticItem item = catalog.Find(PlayerPrefs.GetString(KeyPrefix + slot, string.Empty));
            return item != null && item.slot == slot ? item : null;
        }
    }
}
