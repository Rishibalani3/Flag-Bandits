using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Gameplay;

namespace FlagBandits.Economy
{
    /// <summary>
    /// Plays the scoring player's capture effect at their flag stand. Each effect is created once per match
    /// and then reused. GameHudUI adds it to itself and shows the standard confetti when this plays nothing.
    /// </summary>
    public class CaptureEffectPlayer : MonoBehaviour
    {
        private readonly Dictionary<CosmeticItem, ParticleSystem> effects = new Dictionary<CosmeticItem, ParticleSystem>();
        private TeamBaseZone[] bases;

        /// <summary>False for no effect, an unknown effect or a map without flag stands.</summary>
        public bool TryPlay(int networkId, Team scoringTeam)
        {
            CosmeticCatalog catalog = EconomyLocator.Catalog;
            CosmeticItem item = catalog != null ? catalog.Find(CosmeticSlot.CaptureEffect, networkId) : null;
            if (item == null || item.prefab == null || !TryGetStand(scoringTeam, out Vector3 stand)) return false;

            if (!effects.TryGetValue(item, out ParticleSystem effect) || effect == null)
            {
                effect = Instantiate(item.prefab).GetComponent<ParticleSystem>();
                if (effect == null) return false;
                effects[item] = effect;
            }

            effect.transform.position = stand + Vector3.up * catalog.effectHeight;
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.Play(true);
            return true;
        }

        private void OnDestroy()
        {
            foreach (ParticleSystem effect in effects.Values)
            {
                if (effect != null) Destroy(effect.gameObject);
            }
        }

        private bool TryGetStand(Team team, out Vector3 position)
        {
            if (bases == null) bases = FindObjectsByType<TeamBaseZone>(FindObjectsSortMode.None);
            foreach (TeamBaseZone zone in bases)
            {
                if (zone == null || zone.Team != team) continue;
                position = zone.FlagPedestal.position;
                return true;
            }
            position = Vector3.zero;
            return false;
        }
    }
}
