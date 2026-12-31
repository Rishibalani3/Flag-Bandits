using UnityEngine;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// An invisible wall only for buggies. Its collider is a trigger, so players, bullets and the camera
    /// ignore it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class VehicleBlocker : MonoBehaviour
    {
    }
}
