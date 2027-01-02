using System;
using UnityEngine;
using Fusion;
using FlagBandits.Combat;
using FlagBandits.Gameplay;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    public struct MineState : INetworkStruct
    {
        public Vector3 Position;
        public Team Team;
        public NetworkId Owner;
        public int ArmedTick;
        /// <summary>When it disappears. 0 = this place in the list is free.</summary>
        public int EndTick;
    }

    public struct OilState : INetworkStruct
    {
        public Vector3 Position;
        public Team Team;
        /// <summary>When it disappears. 0 = this place in the list is free.</summary>
        public int EndTick;
        /// <summary>0 = not burning.</summary>
        public int FireStartTick;
        public Team FireTeam;
        public NetworkId FireOwner;
    }

    /// <summary>
    /// The pads, mines and oil slicks of the map. The Master Client owns the lists. Whether someone is hit is
    /// decided by the client that owns the victim (GadgetHazard), like for the train and the worm.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class MapGadgets : NetworkBehaviour
    {
        public const int MaxPads = 8;
        public const int MaxMines = 16;
        public const int MaxSlicks = 8;
        private const float PadHeight = 2f;
        private const float MineBlastLook = 1.2f; // the explosion is drawn a bit bigger than it is

        public static MapGadgets Instance { get; private set; }

        [SerializeField] private GadgetSettings settings;

        [Networked, Capacity(MaxPads)] private NetworkArray<int> PadReadyTicks => default;
        [Networked, Capacity(MaxMines)] public NetworkArray<MineState> Mines => default;
        [Networked, Capacity(MaxSlicks)] public NetworkArray<OilState> Slicks => default;
        [Networked] private int Round { get; set; }

        private GadgetPad[] pads = Array.Empty<GadgetPad>();

        public GadgetSettings Settings => settings;
        public GadgetPad[] Pads => pads;

        public void Configure(GadgetSettings gadgetSettings)
        {
            settings = gadgetSettings;
        }

        public override void Spawned()
        {
            Instance = this;
            FindPads();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this) Instance = null;
        }

        // Sorted by name, so a pad has the same number on every client.
        private void FindPads()
        {
            pads = FindObjectsByType<GadgetPad>(FindObjectsSortMode.None);
            Array.Sort(pads, (a, b) => string.CompareOrdinal(a.name, b.name));
        }

        public bool IsPadReady(int pad) => pad < MaxPads && Runner.Tick >= PadReadyTicks[pad];
        public bool IsArmed(MineState mine) => mine.EndTick > Runner.Tick && Runner.Tick >= mine.ArmedTick;
        public bool IsThere(OilState slick) => slick.EndTick > Runner.Tick;
        public static bool IsBurning(OilState slick) => slick.FireStartTick > 0;

        /// <summary>The slick under this point, or -1.</summary>
        public int FindSlick(Vector3 point, float maxHeight)
        {
            for (int i = 0; i < MaxSlicks; i++)
            {
                OilState slick = Slicks[i];
                if (!IsThere(slick) || Mathf.Abs(point.y - slick.Position.y) > maxHeight) continue;
                if (GetFlatSqrDistance(point, slick.Position) <= settings.oilRadius * settings.oilRadius) return i;
            }
            return -1;
        }

        public static float GetFlatSqrDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude;

        // ---- Master Client ----

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            var match = NetworkMatchManager.Instance;
            int round = match != null && match.Object != null && match.Object.IsValid ? match.MatchRound : 0;
            if (Round != round)
            {
                Round = round;
                ClearAll();
            }

            GivePadsAway();
            RemoveOld();
        }

        private void ClearAll()
        {
            for (int i = 0; i < MaxPads; i++) PadReadyTicks.Set(i, 0);
            for (int i = 0; i < MaxMines; i++) Mines.Set(i, default);
            for (int i = 0; i < MaxSlicks; i++) Slicks.Set(i, default);
        }

        private void GivePadsAway()
        {
            var buggies = NetworkBuggy.ActiveBuggies;
            for (int i = 0; i < pads.Length && i < MaxPads; i++)
            {
                if (!IsPadReady(i)) continue;
                Vector3 pad = pads[i].transform.position;
                for (int b = 0; b < buggies.Count; b++)
                {
                    NetworkBuggy buggy = buggies[b];
                    if (buggy.IsWrecked || !buggy.DriverId.IsValid || buggy.Gadgets == null || !buggy.Gadgets.CanTake(pads[i].Kind)) continue;
                    Vector3 position = buggy.transform.position;
                    if (Mathf.Abs(position.y - pad.y) > PadHeight || GetFlatSqrDistance(position, pad) > settings.padRadius * settings.padRadius) continue;

                    PadReadyTicks.Set(i, Runner.Tick + ToTicks(settings.padRespawnSeconds));
                    buggy.Gadgets.RPC_Give(pads[i].Kind);
                    break;
                }
            }
        }

        private void RemoveOld()
        {
            for (int i = 0; i < MaxMines; i++)
            {
                if (Mines[i].EndTick > 0 && Mines[i].EndTick <= Runner.Tick) Mines.Set(i, default);
            }
            for (int i = 0; i < MaxSlicks; i++)
            {
                if (Slicks[i].EndTick > 0 && Slicks[i].EndTick <= Runner.Tick) Slicks.Set(i, default);
            }
        }

        private int ToTicks(float seconds) => Mathf.CeilToInt(seconds / Runner.DeltaTime);

        // ---- Requests to the Master Client ----

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_PlaceMine(Vector3 position, Team team, NetworkId owner)
        {
            // With a full list the oldest mine makes room.
            int place = 0;
            for (int i = 1; i < MaxMines; i++)
            {
                if (Mines[i].EndTick < Mines[place].EndTick) place = i;
            }
            Mines.Set(place, new MineState
            {
                Position = position,
                Team = team,
                Owner = owner,
                ArmedTick = Runner.Tick + ToTicks(settings.mineArmSeconds),
                EndTick = Runner.Tick + ToTicks(settings.mineLifeSeconds)
            });
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_PlaceOil(Vector3 position, Team team)
        {
            int place = 0;
            for (int i = 1; i < MaxSlicks; i++)
            {
                if (Slicks[i].EndTick < Slicks[place].EndTick) place = i;
            }
            Slicks.Set(place, new OilState { Position = position, Team = team, EndTick = Runner.Tick + ToTicks(settings.oilLifeSeconds) });
        }

        /// <summary>The victim's client saw it touch this mine. endTick tells this mine from a later one in the same place.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_TriggerMine(int index, int endTick, NetworkId victim)
        {
            if (index < 0 || index >= MaxMines) return;
            MineState mine = Mines[index];
            if (mine.EndTick != endTick || !IsArmed(mine)) return; // someone else was faster
            Mines.Set(index, default);
            RPC_MineExploded(mine.Position, mine.Team, mine.Owner, victim);
        }

        /// <summary>A shot, rocket or grenade landed in this slick.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Ignite(int index, int endTick, Team team, NetworkId owner)
        {
            if (index < 0 || index >= MaxSlicks) return;
            OilState slick = Slicks[index];
            if (slick.EndTick != endTick || !IsThere(slick) || IsBurning(slick)) return;
            slick.FireStartTick = Runner.Tick;
            slick.EndTick = Runner.Tick + ToTicks(settings.oilFireSeconds);
            slick.FireTeam = team;
            slick.FireOwner = owner;
            Slicks.Set(index, slick);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_MineExploded(Vector3 position, Team team, NetworkId owner, NetworkId victim)
        {
            ShowExplosion(position, settings.mineTriggerRadius * MineBlastLook);
            if (TryGetComponent(out GadgetHazard hazard)) hazard.TakeMineBlast(position, team, owner, victim);
        }

        public static void ShowExplosion(Vector3 position, float radius)
        {
            var explosion = new GameObject("GadgetExplosion");
            explosion.transform.position = position;
            explosion.AddComponent<GrenadeExplosionVisual>().Initialize(radius);
        }
    }
}
