using UnityEngine;
using Fusion;
using FlagBandits.Network;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Kills players the train runs over. Every client checks only the players it owns, so what you see is
    /// what hits you.
    /// </summary>
    [RequireComponent(typeof(MapTrain))]
    public class TrainHazard : SimulationBehaviour
    {
        private const float HalfBodyHeight = 1f;
        private const float BodyRadius = 0.5f;

        private MapTrain train;
        private NetworkRunner registeredRunner;

        private void Awake()
        {
            train = GetComponent<MapTrain>();
        }

        // The runner only exists once the match has started, so sign up for network ticks when it appears.
        private void Update()
        {
            if (registeredRunner != null) return;

            var match = NetworkMatchManager.Instance;
            NetworkRunner runner = match != null ? match.Runner : null;
            if (runner == null || !runner.IsRunning) return;

            registeredRunner = runner;
            runner.AddGlobal(this);
        }

        private void OnDestroy()
        {
            if (registeredRunner != null && registeredRunner.IsRunning) registeredRunner.RemoveGlobal(this);
        }

        public override void FixedUpdateNetwork()
        {
            if (!MapClock.IsRoundLive || !MapClock.TryGetTickTime(out float time)) return;

            var players = NetworkPlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                NetworkPlayer player = players[i];
                if (player == null || player.Object == null || !player.Object.IsValid) continue;
                if (!player.HasStateAuthority || player.IsDead) continue;

                Vector3 position = player.transform.position;
                if (!train.Touches(position, position.y - HalfBodyHeight, BodyRadius, time)) continue;
                if (!player.TryGetComponent(out NetworkHealth health)) continue;

                TrainSettings settings = train.Settings;
                var trainCenter = new Vector3(train.transform.position.x, position.y, position.z);
                health.ApplyHazardDamage(settings.playerDamage, trainCenter, settings.killerName, settings.killLabel);
            }
        }
    }
}
