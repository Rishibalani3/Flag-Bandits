using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Owner of a set of touch controls that MobileLayoutEditorUI can edit: the live HUD
    /// (MobileControlsUI) or the main menu preview (MobileLayoutPreview).
    /// </summary>
    public interface IMobileLayoutHost
    {
        bool IsLiveMatch { get; }

        /// <summary>Shows one control at a placement without saving it.</summary>
        void PlaceControl(string id, MobileControlPlacement placement);

        /// <summary>Shows every control at full strength above the editor backdrop, or returns to normal.</summary>
        void SetLayoutEditPreview(bool active);

        /// <summary>Shows every control at this opacity without saving it. Only used while editing.</summary>
        void PreviewOpacity(float opacity);

        void ApplySavedLayout();
    }
}
