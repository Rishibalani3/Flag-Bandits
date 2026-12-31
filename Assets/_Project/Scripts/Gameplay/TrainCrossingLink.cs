using UnityEngine;
using Unity.AI.Navigation;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Marks a NavMeshLink that crosses the track. BotMotor waits in front of it while IsClosed is true.
    /// The link itself stays on: switching it off would leave bots with half a path that they never renew.
    /// </summary>
    [RequireComponent(typeof(NavMeshLink))]
    public class TrainCrossingLink : MonoBehaviour
    {
        private float halfWidth;

        public bool IsClosed => MapTrain.Instance != null && MapTrain.Instance.IsClosedForBots(transform.position.z, halfWidth);

        private void Awake()
        {
            halfWidth = GetComponent<NavMeshLink>().width * 0.5f;
        }
    }
}
