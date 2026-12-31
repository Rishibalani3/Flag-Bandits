using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Sends Android back and desktop Escape to the menu. MenuController adds it to itself, so it only
    /// exists in the Lobby scene. GameHudUI handles back during a match.
    /// </summary>
    [RequireComponent(typeof(MenuController))]
    public class BackNavigation : MonoBehaviour
    {
        private MenuController menu;
        private bool wasTyping;
        private bool wasEditingLayout;

        private void Awake()
        {
            menu = GetComponent<MenuController>();
        }

        private void Update()
        {
            // Android reports its back button as the Escape key.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (wasEditingLayout || MobileInputState.IsEditingLayout) return; // the layout editor closes itself
            menu.HandleBack(wasTyping || IsTyping());
        }

        private void LateUpdate()
        {
            // Both can end on the same key press before Update sees it.
            wasTyping = IsTyping();
            wasEditingLayout = MobileInputState.IsEditingLayout;
        }

        private static bool IsTyping()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
        }
    }
}
