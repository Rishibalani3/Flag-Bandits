using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>Scene marker of a drive-through pad. MapGadgets decides when it has something to take.</summary>
    public class GadgetPad : MonoBehaviour
    {
        [SerializeField] private GadgetKind kind = GadgetKind.Rockets;
        [Tooltip("Floats above the pad while there is something to take")]
        [SerializeField] private GameObject item;

        public GadgetKind Kind => kind;
        public GameObject Item => item;

        public void Configure(GadgetKind gadget, GameObject floatingItem)
        {
            kind = gadget;
            item = floatingItem;
        }
    }
}
