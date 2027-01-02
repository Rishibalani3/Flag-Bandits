using UnityEngine;
using Fusion;

namespace FlagBandits.Vehicles
{
    /// <summary>Draws the mines, the oil with its fire, and what floats above the pads. Placeholder looks.</summary>
    [RequireComponent(typeof(MapGadgets))]
    public class GadgetVisuals : MonoBehaviour
    {
        private const float ItemTurnSpeed = 90f;

        [SerializeField] private GameObject mineLook;
        [SerializeField] private GameObject oilLook;
        [SerializeField] private ParticleSystem fireLook;

        private MapGadgets gadgets;
        private readonly GameObject[] mines = new GameObject[MapGadgets.MaxMines];
        private readonly GameObject[] slicks = new GameObject[MapGadgets.MaxSlicks];
        private readonly ParticleSystem[] fires = new ParticleSystem[MapGadgets.MaxSlicks];

        public void Configure(GameObject mine, GameObject oil, ParticleSystem fire)
        {
            mineLook = mine;
            oilLook = oil;
            fireLook = fire;
        }

        private void Awake()
        {
            gadgets = GetComponent<MapGadgets>();
        }

        private void LateUpdate()
        {
            if (gadgets.Object == null || !gadgets.Object.IsValid) return;
            NetworkRunner runner = gadgets.Runner;

            for (int i = 0; i < mines.Length; i++)
            {
                MineState mine = gadgets.Mines[i];
                Show(ref mines[i], mineLook, mine.EndTick > runner.Tick, mine.Position);
            }

            for (int i = 0; i < slicks.Length; i++)
            {
                OilState slick = gadgets.Slicks[i];
                bool isThere = gadgets.IsThere(slick);
                Show(ref slicks[i], oilLook, isThere, slick.Position);
                ShowFire(i, isThere && MapGadgets.IsBurning(slick), slick.Position);
            }

            GadgetPad[] pads = gadgets.Pads;
            for (int i = 0; i < pads.Length; i++)
            {
                GameObject item = pads[i].Item;
                bool isReady = gadgets.IsPadReady(i);
                if (item.activeSelf != isReady) item.SetActive(isReady);
                if (isReady) item.transform.Rotate(0f, ItemTurnSpeed * Time.deltaTime, 0f, Space.World);
            }
        }

        // Each one is made when it is first needed and then used again.
        private void Show(ref GameObject shown, GameObject look, bool isVisible, Vector3 position)
        {
            if (isVisible && shown == null) shown = Instantiate(look, transform);
            if (shown == null) return;
            if (shown.activeSelf != isVisible) shown.SetActive(isVisible);
            if (isVisible) shown.transform.position = position;
        }

        private void ShowFire(int index, bool isBurning, Vector3 position)
        {
            if (isBurning && fires[index] == null)
            {
                fires[index] = Instantiate(fireLook, transform);
                fires[index].gameObject.SetActive(true);
            }
            ParticleSystem fire = fires[index];
            if (fire == null || fire.isEmitting == isBurning) return;
            fire.transform.position = position;
            if (isBurning) fire.Play();
            else fire.Stop();
        }
    }
}
