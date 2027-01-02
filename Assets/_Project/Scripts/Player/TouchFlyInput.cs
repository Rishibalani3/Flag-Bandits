using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    /// <summary>
    /// Tells whether a touch player holds the jetpack on: with the move stick at its edge, with the Jump button, or both.
    /// Rules: docs/design/MAP_SKY_ISLANDS.md, section 17.3.
    /// </summary>
    public class TouchFlyInput
    {
        private bool isStickAtEdge;

        /// <summary>The last check: the stick holds the jetpack on.</summary>
        public bool IsHeldByStick { get; private set; }

        public bool IsHeld(TouchFlyMode mode, bool hasPressedJumpSinceGround)
        {
            // Uses the stick itself and not "sprint held", because the sprint button gets its own rules.
            float deflection = MobileInputState.IsEditingLayout ? 0f : MobileInputState.MoveVector.magnitude;
            MobileControlsSettings tuning = MobileControlsSettings.Active;
            isStickAtEdge = deflection > 0f && deflection >= (isStickAtEdge ? tuning.sprintStopDeflection : tuning.sprintStartDeflection);

            IsHeldByStick = mode != TouchFlyMode.HoldJump && isStickAtEdge && hasPressedJumpSinceGround;
            bool byButton = mode != TouchFlyMode.Stick && MobileInputState.JumpHeld && !MobileInputState.IsEditingLayout;
            return IsHeldByStick || byButton;
        }
    }
}
