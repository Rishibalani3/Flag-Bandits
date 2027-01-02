using System.Collections.Generic;
using UnityEngine;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// What mines and oil do to the players and buggies this client owns: what you see is what hits you. Also
    /// notices when this player's bullets or grenades light a slick.
    /// </summary>
    [RequireComponent(typeof(MapGadgets))]
    public class GadgetHazard : SimulationBehaviour
    {
        private const float HalfBodyHeight = 1f;
        private const float TriggerHeight = 1.5f;
        private const float OilHeight = 0.5f;      // feet or wheels higher than this don't slip
        private const float FireHeight = 3f;       // a jump doesn't help against fire
        private const float IgniteHeight = 1f;
        private const float TriggerRepeat = 0.5f;  // seconds before the same mine is reported again
        private const string MineLabel = "Mine";
        private const string FireLabel = "Oil fire";

        private MapGadgets gadgets;
        private NetworkRunner registeredRunner;
        private readonly Dictionary<int, float> reportedMines = new Dictionary<int, float>(); // end tick -> time
        private readonly Dictionary<NetworkBuggy, int> lastSlick = new Dictionary<NetworkBuggy, int>(); // spins once per slick
        private readonly int[] seenFires = new int[MapGadgets.MaxSlicks];  // start tick of the fire seen in each place
        private readonly int[] firstBurns = new int[MapGadgets.MaxSlicks]; // when this client saw it
        private int seenShots = -1;

        // Someone on foot on an enemy's oil.
        private bool isSliding;
        private Vector3 slideVelocity;
        private Vector3 lastPosition;

        private void Awake()
        {
            gadgets = GetComponent<MapGadgets>();
        }

        private void Update()
        {
            if (registeredRunner != null || gadgets.Object == null || !gadgets.Object.IsValid) return;
            registeredRunner = gadgets.Runner;
            registeredRunner.AddGlobal(this);
        }

        private void OnDestroy()
        {
            if (registeredRunner != null && registeredRunner.IsRunning) registeredRunner.RemoveGlobal(this);
        }

        public override void FixedUpdateNetwork()
        {
            if (gadgets.Object == null || !gadgets.Object.IsValid || !MapClock.IsRoundLive) return;
            CheckMines();
            CheckSlicks();
            SlideOnFoot();
            LightOilWithShots();
        }

        // ---- Mines ----

        private void CheckMines()
        {
            for (int i = 0; i < MapGadgets.MaxMines; i++)
            {
                MineState mine = gadgets.Mines[i];
                if (!gadgets.IsArmed(mine)) continue;
                if (reportedMines.TryGetValue(mine.EndTick, out float time) && Time.time < time + TriggerRepeat) continue;
                if (!TryFindVictim(mine, out NetworkId victim)) continue;
                reportedMines[mine.EndTick] = Time.time;
                gadgets.RPC_TriggerMine(i, mine.EndTick, victim);
            }
        }

        private bool TryFindVictim(MineState mine, out NetworkId victim)
        {
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!IsMine(buggy) || !IsEnemy(buggy.GetCrewTeam(), mine.Team) || !IsInMine(buggy.transform.position, mine.Position)) continue;
                victim = buggy.Object.Id;
                return true;
            }

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (!IsMineOnFoot(player) || !IsEnemy(player.PlayerTeam, mine.Team) || !IsInMine(GetFeet(player), mine.Position)) continue;
                victim = player.Object.Id;
                return true;
            }
            victim = default;
            return false;
        }

        private bool IsInMine(Vector3 point, Vector3 mine)
        {
            float radius = gadgets.Settings.mineTriggerRadius;
            return Mathf.Abs(point.y - mine.y) <= TriggerHeight && MapGadgets.GetFlatSqrDistance(point, mine) <= radius * radius;
        }

        /// <summary>
        /// Runs on every client. Whoever set the mine off is hurt wherever they are by now: at 18 m/s a buggy is long
        /// gone when the answer of the Master Client arrives.
        /// </summary>
        public void TakeMineBlast(Vector3 position, Team team, NetworkId owner, NetworkId victim)
        {
            GadgetSettings settings = gadgets.Settings;
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!IsMine(buggy) || (buggy.Object.Id != victim && !IsInMine(buggy.transform.position, position))) continue;
                NetworkPlayer.TryGetPlayer(owner, out NetworkPlayer attacker);
                buggy.TakeBlast(settings.mineVehicleDamage, team, attacker, MineLabel);
            }

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (!IsMineOnFoot(player) || (player.Object.Id != victim && !IsInMine(GetFeet(player), position))) continue;
                Hurt(player, settings.minePlayerDamage, position, team, owner, MineLabel);
            }
        }

        // ---- Oil ----

        private void CheckSlicks()
        {
            for (int i = 0; i < MapGadgets.MaxSlicks; i++)
            {
                OilState slick = gadgets.Slicks[i];
                if (!gadgets.IsThere(slick)) continue;
                if (MapGadgets.IsBurning(slick)) Burn(i, slick);
                else SpinBuggies(slick);
            }
        }

        private void SpinBuggies(OilState slick)
        {
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!IsMine(buggy) || !IsEnemy(buggy.GetCrewTeam(), slick.Team) || !IsInOil(buggy.transform.position, slick, OilHeight)) continue;
                if (lastSlick.TryGetValue(buggy, out int seen) && seen == slick.EndTick) continue;
                lastSlick[buggy] = slick.EndTick;
                buggy.SpinOut(gadgets.Settings.oilSpinSeconds);
            }
        }

        private void Burn(int index, OilState slick)
        {
            // Counted from when this client sees the fire, so a late message doesn't swallow the first burn.
            if (seenFires[index] != slick.FireStartTick)
            {
                seenFires[index] = slick.FireStartTick;
                firstBurns[index] = Runner.Tick;
            }
            GadgetSettings settings = gadgets.Settings;
            int step = Mathf.Max(1, Mathf.RoundToInt(settings.oilFireTickSeconds / Runner.DeltaTime));
            if ((Runner.Tick - firstBurns[index]) % step != 0) return;
            float seconds = step * Runner.DeltaTime;

            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < buggies.Count; i++)
            {
                NetworkBuggy buggy = buggies[i];
                if (!IsMine(buggy) || !IsInOil(buggy.transform.position, slick, FireHeight)) continue;
                NetworkPlayer.TryGetPlayer(slick.FireOwner, out NetworkPlayer attacker);
                buggy.TakeBlast(settings.oilFireVehicleDamagePerSecond * seconds, slick.FireTeam, attacker, FireLabel);
            }

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (!IsMineOnFoot(player) || !IsInOil(GetFeet(player), slick, FireHeight)) continue;
                Hurt(player, settings.oilFirePlayerDamagePerSecond * seconds, slick.Position, slick.FireTeam, slick.FireOwner, FireLabel);
            }
        }

        private bool IsInOil(Vector3 point, OilState slick, float maxHeight)
        {
            float radius = gadgets.Settings.oilRadius;
            return Mathf.Abs(point.y - slick.Position.y) <= maxHeight && MapGadgets.GetFlatSqrDistance(point, slick.Position) <= radius * radius;
        }

        // The player walks as always and is then pushed on towards where they were already going, so turning takes time.
        private void SlideOnFoot()
        {
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            int index = IsMineOnFoot(player) ? gadgets.FindSlick(GetFeet(player), OilHeight) : -1;
            bool slips = index >= 0 && !MapGadgets.IsBurning(gadgets.Slicks[index]) && IsEnemy(player.PlayerTeam, gadgets.Slicks[index].Team);
            if (!slips || !player.TryGetComponent(out CharacterController body) || !body.enabled)
            {
                isSliding = false;
                if (player != null) lastPosition = player.transform.position;
                return;
            }

            Vector3 walked = (player.transform.position - lastPosition) / Runner.DeltaTime;
            walked.y = 0f;
            if (!isSliding)
            {
                isSliding = true;
                slideVelocity = walked;
            }
            slideVelocity = Vector3.MoveTowards(slideVelocity, walked, gadgets.Settings.oilFootGrip * Runner.DeltaTime);
            body.Move((slideVelocity - walked) * Runner.DeltaTime);
            lastPosition = player.transform.position;
        }

        // ---- Lighting oil ----

        private void LightOilWithShots()
        {
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            if (player == null || !player.TryGetComponent(out NetworkShooter shooter)) return;
            if (shooter.ShotCount == seenShots) return;
            bool isNewShot = seenShots >= 0 && shooter.ShotCount > seenShots;
            seenShots = shooter.ShotCount;
            if (isNewShot && shooter.LastShotWeapon != WeaponType.Melee) LightOil(shooter.LastHitPoint);
        }

        /// <summary>A bullet, rocket or grenade of this client's player landed here. Any team can light any slick.</summary>
        public static void LightOil(Vector3 point)
        {
            MapGadgets map = MapGadgets.Instance;
            NetworkPlayer player = NetworkPlayer.LocalHumanPlayer;
            if (map == null || player == null) return;
            int index = map.FindSlick(point, IgniteHeight);
            if (index >= 0 && !MapGadgets.IsBurning(map.Slicks[index])) map.RPC_Ignite(index, map.Slicks[index].EndTick, player.PlayerTeam, player.Object.Id);
        }

        // ---- Shared ----

        private static bool IsMine(NetworkBuggy buggy) => buggy.HasStateAuthority && !buggy.IsWrecked;

        // People in a buggy are covered by it.
        private static bool IsMineOnFoot(NetworkPlayer player)
        {
            return player != null && player.Object != null && player.Object.IsValid && player.HasStateAuthority
                && !player.IsDead && !NetworkBuggy.TryGetRide(player, out _, out _);
        }

        private static bool IsEnemy(Team team, Team other) => team != Team.None && team != other;

        private static Vector3 GetFeet(NetworkPlayer player) => player.transform.position + Vector3.down * HalfBodyHeight;

        private void Hurt(NetworkPlayer player, float damage, Vector3 source, Team team, NetworkId owner, string label)
        {
            bool isSelf = player.Object.Id == owner;
            if (!isSelf && player.PlayerTeam == team) return;
            if (!player.TryGetComponent(out NetworkHealth health)) return;
            health.ApplyDamage(isSelf ? damage * gadgets.Settings.selfDamageMultiplier : damage, source, isSelf ? Team.None : team, owner, label);
        }
    }
}
