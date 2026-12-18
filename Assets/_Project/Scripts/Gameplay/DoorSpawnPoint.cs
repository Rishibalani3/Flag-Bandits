using UnityEngine;
using UnityEngine.AI;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Scene marker placed on each lockable doorway (D1_W/E, D2_W/E) holding references
    /// to its collider, NavMeshObstacle, and animated door slab visual.
    /// </summary>
    public class DoorSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string doorId = "D1_W";
        [SerializeField] private BoxCollider blockingCollider;
        [SerializeField] private NavMeshObstacle navObstacle;
        [SerializeField] private Transform panelVisual;
        [SerializeField] private Renderer panelRenderer;

        public string DoorId => doorId;
        public BoxCollider BlockingCollider => blockingCollider;
        public NavMeshObstacle NavObstacle => navObstacle;
        public Transform PanelVisual => panelVisual;
        public Renderer PanelRenderer => panelRenderer;

        public void Configure(
            string id,
            BoxCollider blocker,
            NavMeshObstacle obstacle,
            Transform visual,
            Renderer renderer)
        {
            doorId = id;
            blockingCollider = blocker;
            navObstacle = obstacle;
            panelVisual = visual;
            panelRenderer = renderer;
        }
    }
}
