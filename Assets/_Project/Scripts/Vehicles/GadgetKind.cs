namespace FlagBandits.Vehicles
{
    /// <summary>What a buggy can pick up. Don't change the numbers: pads in scenes and the network use them.</summary>
    public enum GadgetKind
    {
        None = 0,
        Rockets = 1, // the gunner fires them
        Mines = 2,   // the driver drops them
        Oil = 3      // the driver drops it
    }
}
