using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.UI
{
    /// <summary>
    /// Top-left HUD kill feed pooling/managing up to maxEntries UIKillFeedItem rows with timed expiry.
    /// </summary>
    public class HudKillFeed : MonoBehaviour
    {
        private struct ActiveEntry
        {
            public UIKillFeedItem Item;
            public float ExpiresAt;
        }

        [SerializeField] private UIKillFeedItem itemPrefab;
        [SerializeField] private Transform listContainer;
        [SerializeField] private int maxEntries = 4;
        [SerializeField] private float entryLifetime = 4.5f;

        private readonly List<ActiveEntry> activeEntries = new List<ActiveEntry>();

        private void OnEnable()
        {
            HudEvents.OnPlayerKilled += HandlePlayerKilled;
        }

        private void OnDisable()
        {
            HudEvents.OnPlayerKilled -= HandlePlayerKilled;
            ClearAll();
        }

        private void Update()
        {
            for (int i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime >= activeEntries[i].ExpiresAt)
                {
                    if (activeEntries[i].Item != null) Destroy(activeEntries[i].Item.gameObject);
                    activeEntries.RemoveAt(i);
                }
            }
        }

        private void HandlePlayerKilled(KillEventInfo info)
        {
            if (itemPrefab == null || listContainer == null) return;

            while (activeEntries.Count >= maxEntries && activeEntries.Count > 0)
            {
                if (activeEntries[0].Item != null) Destroy(activeEntries[0].Item.gameObject);
                activeEntries.RemoveAt(0);
            }

            UIKillFeedItem item = Instantiate(itemPrefab, listContainer);
            item.gameObject.SetActive(true);
            item.SetData(info.KillerName, info.KillerTeam, info.WeaponName, info.VictimName, info.VictimTeam);

            activeEntries.Add(new ActiveEntry
            {
                Item = item,
                ExpiresAt = Time.unscaledTime + entryLifetime
            });
        }

        private void ClearAll()
        {
            for (int i = 0; i < activeEntries.Count; i++)
            {
                if (activeEntries[i].Item != null) Destroy(activeEntries[i].Item.gameObject);
            }
            activeEntries.Clear();
        }
    }
}
