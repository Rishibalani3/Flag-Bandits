using Fusion;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// The networked part of the Cracker Bridge, owned by the Master Client: the tick at which each stone was first
    /// touched. Every client works the fall and the return out from it. CrackerBridge spawns it.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class CrackerBridgeState : NetworkBehaviour
    {
        public const int StoneCount = 9;

        public static CrackerBridgeState Instance { get; private set; }

        [SerializeField] private CrumbleSettings settings;

        [Networked, Capacity(StoneCount)] private NetworkArray<int> TouchTicks => default;
        [Networked] private int MatchRound { get; set; }

        public override void Spawned()
        {
            Instance = this;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Seconds since the stone was first touched, or -1 while nobody has touched it.</summary>
        public float SecondsSinceTouch(int stone)
        {
            int tick = TouchTicks.Get(stone);
            if (tick == 0) return -1f;
            return Mathf.Max(0f, (Runner.Tick - tick) * Runner.DeltaTime);
        }

        /// <summary>Sent by the owner of the player who stepped on the stone.</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Touch(int stone)
        {
            if (stone < 0 || stone >= StoneCount || TouchTicks.Get(stone) != 0) return;
            TouchTicks.Set(stone, Runner.Tick);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // A new round starts with a whole bridge.
            var match = NetworkMatchManager.Instance;
            bool newRound = match != null && match.Object != null && match.Object.IsValid && match.MatchRound != MatchRound;
            if (newRound) MatchRound = match.MatchRound;

            float back = settings.fallDelay + settings.returnSeconds;
            for (int i = 0; i < StoneCount; i++)
            {
                if (TouchTicks.Get(i) != 0 && (newRound || SecondsSinceTouch(i) >= back)) TouchTicks.Set(i, 0);
            }
        }
    }
}
