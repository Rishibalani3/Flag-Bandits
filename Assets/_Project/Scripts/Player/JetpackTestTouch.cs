using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Player
{
    /// <summary>
    /// Runs the real touch controls in the jetpack test scene. MobileControlsUI only shows them for an online player,
    /// so this does its job here: show them on touch devices, pass on the Jump press and let go when the phone is locked.
    /// </summary>
    public class JetpackTestTouch : MonoBehaviour
    {
        [SerializeField] private GameObject controlsRoot;
        [SerializeField] private MobileActionButton jumpButton;

        private void OnEnable()
        {
            jumpButton.OnPressedDown += MobileInputState.TriggerJumpPressed;
        }

        private void OnDisable()
        {
            jumpButton.OnPressedDown -= MobileInputState.TriggerJumpPressed;
            MobileInputState.ResetAll();
        }

        private void Update()
        {
            if (!MobileInputState.TouchInputDetected && MobileInputState.HasActiveTouchDevice()) MobileInputState.MarkTouchDetected();

            bool show = MobileInputState.ShouldShowTouchControls;
            if (controlsRoot.activeSelf != show) controlsRoot.SetActive(show);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) LetGo();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) LetGo();
        }

        // Update shows the controls again.
        private void LetGo()
        {
            controlsRoot.SetActive(false);
            MobileInputState.ResetAll();
        }
    }
}
