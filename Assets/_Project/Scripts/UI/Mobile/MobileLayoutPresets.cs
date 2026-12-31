using System.Collections.Generic;
using FlagBandits.Player;

namespace FlagBandits.UI
{
    /// <summary>
    /// Ready-made control layouts (UI_DESIGN.md 7.11). Thumbs is the catalog default, Lefty is Thumbs
    /// mirrored, and Claw is tunable data in MobileControlsSettings.
    /// </summary>
    public static class MobileLayoutPresets
    {
        public const string Thumbs = "thumbs";
        public const string Claw = "claw";
        public const string Lefty = "lefty";

        public static MobileControlPlacement Get(string presetId, MobileControlSpec spec)
        {
            MobileControlPlacement placement = spec.Default;
            if (presetId == Lefty)
            {
                placement.side = placement.side == MobileControlPlacement.Right
                    ? MobileControlPlacement.Left
                    : MobileControlPlacement.Right;
            }
            else if (presetId == Claw)
            {
                IReadOnlyList<MobileControlPlacement> claw = MobileControlsSettings.Active.clawPreset;
                for (int i = 0; i < claw.Count; i++)
                {
                    if (claw[i].id == spec.Id) return claw[i];
                }
            }
            return placement;
        }
    }
}
