using System.Collections.Generic;
using UnityEngine;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;
using FlagBandits.Vehicles;

namespace FlagBandits.UI
{
    /// <summary>
    /// Buggy health (UI_DESIGN.md 15.4): small bars above other buggies, a big one for the crew and the gun's heat
    /// for the gunner. Built in code, so GameHUD.prefab stays as it is. Does nothing on maps without buggies.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the camera has moved
    public class BuggyHealthBars : MonoBehaviour
    {
        private const int MaxWorldBars = 6;
        private const float WorldBarWidth = 180f;
        private const float WorldBarHeight = 18f;
        private const float WorldBarLift = 40f;      // px above the buggy on the screen
        private const float WorldBarAnchorY = 2.4f;  // m, the gunner's head
        private const float CrewBarWidth = 452f;
        private const float CrewBarHeight = 36f;
        private const float HeatBarHeight = 14f;
        private const float CrewBarGap = 16f;
        private const float HeatBarGap = 6f;
        private const float HeatTextHeight = 40f;
        private const float Outline = 4f;

        private const float ShowSeconds = 4f;
        private const float MaxDistance = 60f;
        private const float SightInterval = 0.1f;
        private const float LowHealth = 0.3f;
        private const float DamageThreshold = 0.5f;

        private class WorldBar
        {
            public UIHealthBar Bar;
            public NetworkBuggy Buggy;
        }

        // What this client remembers about one buggy.
        private class Sighting
        {
            public float LastHealth;
            public float TrailFrom; // health before the hit that made the bar appear
            public float ShowUntil;
            public bool IsInSight;
        }

        private readonly List<WorldBar> worldBars = new List<WorldBar>(MaxWorldBars);
        private readonly Dictionary<NetworkBuggy, Sighting> sightings = new Dictionary<NetworkBuggy, Sighting>();
        private readonly List<NetworkBuggy> goneBuggies = new List<NetworkBuggy>();
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Vector3[] corners = new Vector3[4];

        private UITheme theme;
        private UIStrings strings;
        private RectTransform root;
        private UIHealthBar crewBar;
        private UIHealthBar heatBar;
        private RectTransform healthBarArea;
        private RectTransform teamBadge;
        private Camera view;
        private NetworkBuggy aimedAt;
        private float nextSightTime;
        private string shownCrewText;
        private int shownHealth = -1;

        private void LateUpdate()
        {
            bool hasBuggies = NetworkBuggy.ActiveBuggies.Count > 0;
            if (!hasBuggies && root == null) return;
            if (root == null) Build();
            if (view == null) view = Camera.main;

            NetworkPlayer local = NetworkPlayer.LocalHumanPlayer;
            bool isPlaying = hasBuggies && view != null && local != null && !local.IsDead
                && (NetworkMatchManager.Instance == null || NetworkMatchManager.Instance.State == MatchState.Playing);
            if (root.gameObject.activeSelf != isPlaying) root.gameObject.SetActive(isPlaying);
            if (!isPlaying) return;

            NetworkBuggy ride = NetworkBuggy.TryGetRide(local, out NetworkBuggy found, out _) && !found.IsWrecked ? found : null;
            ForgetGoneBuggies();
            LookAround(local, ride);
            DrawWorldBars(ride);
            DrawCrewBar(local, ride);
        }

        // ---- Which buggies get a bar ----

        private void ForgetGoneBuggies()
        {
            goneBuggies.Clear();
            foreach (NetworkBuggy buggy in sightings.Keys)
            {
                if (buggy == null || buggy.Object == null || !buggy.Object.IsValid) goneBuggies.Add(buggy);
            }
            foreach (NetworkBuggy buggy in goneBuggies) sightings.Remove(buggy);
        }

        private void LookAround(NetworkPlayer local, NetworkBuggy ride)
        {
            bool looksNow = Time.time >= nextSightTime;
            if (looksNow)
            {
                nextSightTime = Time.time + SightInterval;
                aimedAt = FindAimedBuggy(local, ride);
            }

            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!sightings.TryGetValue(buggy, out Sighting sighting))
                {
                    sightings[buggy] = sighting = new Sighting { LastHealth = buggy.Health };
                }

                bool wasHit = buggy.Health < sighting.LastHealth - DamageThreshold;
                if (wasHit || buggy == aimedAt)
                {
                    if (Time.time >= sighting.ShowUntil) sighting.TrailFrom = sighting.LastHealth;
                    // Aiming at it only shows the bar while the crosshair is there.
                    sighting.ShowUntil = Mathf.Max(sighting.ShowUntil, Time.time + (wasHit ? ShowSeconds : 2f * SightInterval));
                }
                sighting.LastHealth = buggy.Health;
                if (looksNow) sighting.IsInSight = Time.time < sighting.ShowUntil && IsInSight(buggy);
            }
        }

        private NetworkBuggy FindAimedBuggy(NetworkPlayer local, NetworkBuggy ride)
        {
            Transform eye = view.transform;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, hits, MaxDistance, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            NetworkBuggy result = null;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= nearest) continue;
                var player = hits[i].collider.GetComponentInParent<NetworkPlayer>();
                if (player == local) continue;
                NetworkBuggy buggy = NetworkBuggy.TryGetRide(player, out NetworkBuggy ridden, out _)
                    ? ridden
                    : hits[i].collider.GetComponentInParent<NetworkBuggy>();
                if (buggy != null && buggy == ride) continue;
                nearest = hits[i].distance;
                result = buggy;
            }
            return result;
        }

        private bool IsInSight(NetworkBuggy buggy)
        {
            Vector3 eye = view.transform.position;
            Vector3 toBuggy = buggy.transform.position + Vector3.up * buggy.Settings.height - eye;
            float distance = toBuggy.magnitude;
            if (distance > MaxDistance) return false;

            int count = Physics.RaycastNonAlloc(eye, toBuggy, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = hits[i].collider;
                if (collider.GetComponentInParent<NetworkPlayer>() == null && collider.GetComponentInParent<NetworkBuggy>() == null) return false;
            }
            return true;
        }

        // ---- Drawing ----

        private void DrawWorldBars(NetworkBuggy ride)
        {
            int used = 0;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count && used < MaxWorldBars; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (buggy == ride || buggy.IsWrecked) continue;
                Sighting sighting = sightings[buggy];
                if (Time.time >= sighting.ShowUntil || !sighting.IsInSight) continue;

                Vector3 screen = view.WorldToScreenPoint(buggy.transform.position + Vector3.up * WorldBarAnchorY);
                if (screen.z <= 0f) continue;

                WorldBar bar = worldBars[used++];
                bool isNew = bar.Buggy != buggy || !bar.Bar.IsShown;
                bar.Buggy = buggy;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 position);
                bar.Bar.Show(position + Vector2.up * WorldBarLift);
                Color color = theme.GetTeamColor(buggy.GetCrewTeam()); // dim when nobody sits in it
                if (isNew) bar.Bar.SetValue(sighting.TrailFrom / buggy.Settings.maxHealth, color, true);
                bar.Bar.SetValue(buggy.Health / buggy.Settings.maxHealth, color, false);
            }
            for (int i = used; i < worldBars.Count; i++)
            {
                worldBars[i].Buggy = null;
                worldBars[i].Bar.Hide();
            }
        }

        private void DrawCrewBar(NetworkPlayer local, NetworkBuggy ride)
        {
            if (ride == null)
            {
                crewBar.Hide();
                heatBar.Hide();
                return;
            }

            bool justGotIn = !crewBar.IsShown;
            float y = GetHealthBarTop() + CrewBarGap + CrewBarHeight * 0.5f;
            crewBar.Show(new Vector2(GetHealthBarCenterX(), y));

            float share = ride.Health / ride.Settings.maxHealth;
            bool isLow = share < LowHealth;
            Color color = isLow ? Color.Lerp(theme.danger, theme.text, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f)) : theme.success;
            crewBar.SetValue(share, color, justGotIn);
            int health = Mathf.CeilToInt(ride.Health);
            if (health != shownHealth)
            {
                shownHealth = health;
                shownCrewText = string.Format(strings.buggyHealthFormat, health, Mathf.RoundToInt(ride.Settings.maxHealth));
            }
            crewBar.SetText(shownCrewText);

            MountedGun gun = local.TryGetComponent(out VehicleRider rider) ? rider.Gun : null;
            bool isUsingGun = gun != null && local.TryGetComponent(out WeaponLoadout loadout) && loadout.IsUsingMountedWeapon;
            if (!isUsingGun)
            {
                heatBar.Hide();
                return;
            }
            heatBar.Show(new Vector2(crewBar.Position.x, y + (CrewBarHeight + HeatBarHeight) * 0.5f + HeatBarGap));
            heatBar.SetValue(gun.Heat, gun.IsOverheated ? theme.danger : theme.accent, true);
            heatBar.SetText(gun.IsOverheated ? strings.gunHot : string.Empty);
        }

        // The health bar moves with the screen's safe area, so ask it where it is. On desktop a team badge sits on top of it.
        private float GetHealthBarTop()
        {
            if (healthBarArea == null) return -root.rect.height * 0.5f + 214f;
            float top = GetTop(healthBarArea);
            return teamBadge != null && teamBadge.gameObject.activeInHierarchy ? Mathf.Max(top, GetTop(teamBadge)) : top;
        }

        private float GetHealthBarCenterX()
        {
            return healthBarArea != null ? root.InverseTransformPoint(healthBarArea.TransformPoint(healthBarArea.rect.center)).x : 0f;
        }

        private float GetTop(RectTransform area)
        {
            area.GetWorldCorners(corners);
            return root.InverseTransformPoint(corners[1]).y;
        }

        // ---- Setup ----

        private void Build()
        {
            theme = MobileUiFactory.ResolveTheme();
            var locator = UIThemeLocator.Load();
            strings = locator != null && locator.strings != null ? locator.strings : ScriptableObject.CreateInstance<UIStrings>();

            root = MobileUiFactory.CreateStretched("BuggyHealthBars", transform);
            root.SetAsFirstSibling(); // under everything else
            root.gameObject.AddComponent<Canvas>(); // bars move every frame, so the rest of the HUD isn't rebuilt with them

            for (int i = 0; i < MaxWorldBars; i++)
            {
                worldBars.Add(new WorldBar { Bar = UIHealthBar.Create($"Buggy_{i}", root, theme, new Vector2(WorldBarWidth, WorldBarHeight), Outline) });
            }
            crewBar = UIHealthBar.Create("MyBuggy", root, theme, new Vector2(CrewBarWidth, CrewBarHeight), Outline);
            crewBar.AddText(theme, theme.minFontSize);
            crewBar.AddBuggyIcon(theme);
            crewBar.ShakesWhenHit = true;
            heatBar = UIHealthBar.Create("GunHeat", root, theme, new Vector2(CrewBarWidth, HeatBarHeight), Outline);
            heatBar.AddText(theme, theme.minFontSize, HeatTextHeight);

            var healthBar = GetComponentInChildren<HudHealthWeaponBar>(true);
            if (healthBar == null) return;
            healthBarArea = FindChild(healthBar.transform, "HealthBarBg");
            var badge = healthBar.GetComponentInChildren<UITeamBadge>(true);
            if (badge != null) teamBadge = (RectTransform)badge.transform;
        }

        private static RectTransform FindChild(Transform parent, string childName)
        {
            foreach (RectTransform child in parent.GetComponentsInChildren<RectTransform>(true))
            {
                if (child.name == childName) return child;
            }
            return null;
        }
    }
}
