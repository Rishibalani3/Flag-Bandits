using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// App-wide popups and toasts that work in every scene. The overlay is built from UITheme the first
    /// time it is needed and survives scene changes. Popups close when the scene changes.
    /// </summary>
    public static class AppDialogs
    {
        private static UITheme theme;
        private static AppDialogsOverlay overlay;
        private static bool suspended;
        private static bool quitting;

        public static bool IsPopupOpen => overlay != null && overlay.IsPopupOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            theme = null;
            overlay = null;
            suspended = false;
            quitting = false;
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
        }

        private static void HandleQuitting()
        {
            quitting = true;
        }

        /// <summary>
        /// Supplies the theme asset. UITheme.asset is not in a Resources folder, so LoadFallback() alone finds nothing.
        /// </summary>
        public static void UseTheme(UITheme uiTheme)
        {
            if (uiTheme != null) theme = uiTheme;
        }

        public static void ShowPopup(
            string title,
            string message,
            string primaryLabel,
            Action onPrimary,
            string secondaryLabel = null,
            Action onSecondary = null)
        {
            if (!EnsureOverlay()) return;
            overlay.ShowPopup(title, message, primaryLabel, onPrimary, secondaryLabel, onSecondary);
        }

        /// <summary>Shows a short message at the top. Several messages wait their turn.</summary>
        public static void ShowToast(string message, float seconds = -1f)
        {
            if (string.IsNullOrEmpty(message) || !EnsureOverlay()) return;
            overlay.QueueToast(message, seconds);
        }

        /// <summary>Closes the popup without running either action.</summary>
        public static void HidePopup()
        {
            if (overlay != null) overlay.HidePopup();
        }

        /// <summary>
        /// Back button: runs the secondary action, or just closes a one-button popup. False when no popup is open.
        /// </summary>
        public static bool TryDismissPopup()
        {
            return overlay != null && overlay.TryDismissPopup();
        }

        /// <summary>
        /// Clears the screen while a match scene is loading. Toasts wait until it ends. CrosshairUI attaches
        /// itself to any active canvas when the map wakes up, so this one must be inactive at that moment.
        /// </summary>
        internal static void SetSuspended(bool value)
        {
            if (suspended == value) return;
            suspended = value;
            if (overlay != null) overlay.SetSuspended(value);
        }

        private static bool EnsureOverlay()
        {
            if (overlay != null) return true;
            if (quitting || !Application.isPlaying) return false;

            var go = new GameObject("AppDialogs");
            UnityEngine.Object.DontDestroyOnLoad(go);
            overlay = go.AddComponent<AppDialogsOverlay>();
            overlay.Build(ResolveTheme());
            overlay.SetSuspended(suspended);
            return true;
        }

        private static UITheme ResolveTheme()
        {
            if (theme == null) theme = UITheme.LoadFallback();
            if (theme == null)
            {
                // Map scene started directly: the HUD already has the real asset in memory.
                foreach (UITheme loaded in Resources.FindObjectsOfTypeAll<UITheme>())
                {
                    if (loaded.roundedPanelSprite == null) continue;
                    theme = loaded;
                    break;
                }
            }
            if (theme == null) theme = ScriptableObject.CreateInstance<UITheme>(); // default colours, no sprites
            return theme;
        }
    }

    /// <summary>Owns the overlay canvas, its popup and its toast queue. Created by AppDialogs.</summary>
    internal sealed class AppDialogsOverlay : MonoBehaviour
    {
        private struct ToastRequest
        {
            public string Message;
            public float Seconds;
        }

        // TMP dropdown lists draw at 30000, so popups must be above that.
        private const int SortingOrder = 31000;
        private const int MaxQueuedToasts = 4;

        // Same layout as Popup.prefab and Toast.prefab (1920x1080 reference).
        private static readonly Vector2 CardSize = new Vector2(940f, 540f);
        private const float MenuToastY = -84f;
        private const float MatchToastY = -195f; // below the score, same slot as the HUD toast

        private readonly Queue<ToastRequest> toastQueue = new Queue<ToastRequest>();

        private UITheme theme;
        private GameObject canvasObject;
        private UIPopup popup;
        private UIToast toast;
        private RectTransform toastRect;
        private string currentToast;
        private float toastShownAt;
        private bool isSuspended;
        private bool relockCursor;

        public bool IsPopupOpen => popup != null && popup.IsOpen;

        public void Build(UITheme uiTheme)
        {
            theme = uiTheme;

            canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.SetActive(false);
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            theme.ApplyCanvasScaler(canvasObject.AddComponent<CanvasScaler>());
            canvasObject.AddComponent<GraphicRaycaster>();

            BuildPopup(canvasObject.transform);
            BuildToast(canvasObject.transform);

            SceneManager.activeSceneChanged += HandleSceneChanged;
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= HandleSceneChanged;
        }

        private void Update()
        {
            if (isSuspended) return;

            if (toastQueue.Count > 0)
            {
                if (!toast.IsShowing) ShowNextToast();
                else if (Time.unscaledTime - toastShownAt > theme.toastHoldSeconds * 0.5f) toast.EndHold();
            }

            bool needed = popup.IsOpen || toast.IsShowing;
            if (canvasObject.activeSelf != needed) canvasObject.SetActive(needed);
        }

        private void LateUpdate()
        {
            // The match camera locks the cursor again on every click.
            if (popup.IsOpen) ReleaseCursor();
        }

        public void ShowPopup(
            string title,
            string message,
            string primaryLabel,
            Action onPrimary,
            string secondaryLabel,
            Action onSecondary)
        {
            EnsureEventSystem();
            canvasObject.SetActive(true);
            ReleaseCursor();

            // Otherwise Enter would press the button behind the popup again.
            EventSystem events = EventSystem.current;
            if (events != null && !events.alreadySelecting) events.SetSelectedGameObject(null);

            popup.Show(title, message, string.IsNullOrEmpty(primaryLabel) ? "OK" : primaryLabel, onPrimary, secondaryLabel, onSecondary);
        }

        public void HidePopup()
        {
            popup.Hide();
        }

        public bool TryDismissPopup()
        {
            if (!popup.IsOpen) return false;
            popup.Dismiss();
            return true;
        }

        public void QueueToast(string message, float seconds)
        {
            if (toast.IsShowing && currentToast == message) return;
            foreach (ToastRequest waiting in toastQueue)
            {
                if (waiting.Message == message) return;
            }

            if (toastQueue.Count >= MaxQueuedToasts) toastQueue.Dequeue();
            toastQueue.Enqueue(new ToastRequest { Message = message, Seconds = seconds });
            if (!isSuspended && !toast.IsShowing) ShowNextToast();
        }

        public void SetSuspended(bool value)
        {
            isSuspended = value;
            if (!value) return;

            relockCursor = false;
            popup.Hide();
            toast.HideImmediate();
            canvasObject.SetActive(false);
        }

        private void ShowNextToast()
        {
            ToastRequest next = toastQueue.Dequeue();
            currentToast = next.Message;
            toastShownAt = Time.unscaledTime;
            canvasObject.SetActive(true);
            toastRect.anchoredPosition = new Vector2(0f, HudEvents.IsGameHudActive ? MatchToastY : MenuToastY);
            toast.Show(next.Message, next.Seconds);
        }

        private void HandleSceneChanged(Scene previous, Scene next)
        {
            // A question about the old scene, such as "Leave room?", means nothing in the new one.
            relockCursor = false;
            popup.Hide();
        }

        private void HandlePopupHidden()
        {
            if (!relockCursor) return;
            relockCursor = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ReleaseCursor()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            relockCursor = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

            // Belongs to the open scene, so it never meets another scene's own EventSystem.
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // ------------------------------------------------------------------
        // Construction
        // ------------------------------------------------------------------

        private void BuildPopup(Transform parent)
        {
            RectTransform root = CreateRect("Popup", parent);
            Stretch(root, 0f, 0f, 0f, 0f);
            root.gameObject.SetActive(false);

            RectTransform scrimRect = CreateRect("Scrim", root);
            Stretch(scrimRect, 0f, 0f, 0f, 0f);
            var scrim = scrimRect.gameObject.AddComponent<Image>();
            scrim.color = theme.scrimColor;

            RectTransform safe = CreateSafeArea(root);
            RectTransform card = CreateRect("Card", safe);
            card.sizeDelta = CardSize;
            AddPanelImage(card, theme.panel);

            TMP_Text title = CreateText("Title", card, theme.headingFont, theme.headingFontSize, theme.bodyFontSize, theme.text);
            Stretch(title.rectTransform, 48f, 400f, 48f, 44f);

            TMP_Text message = CreateText("Message", card, theme.bodyFont, theme.bodyFontSize, theme.minFontSize, theme.textDim);
            Stretch(message.rectTransform, 56f, 180f, 56f, 156f);

            RectTransform row = CreateRect("Buttons", card);
            row.anchorMin = new Vector2(0.5f, 0f);
            row.anchorMax = new Vector2(0.5f, 0f);
            row.anchoredPosition = new Vector2(0f, 96f);
            row.sizeDelta = new Vector2(780f, 128f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 32f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            UIButtonWidget secondary = CreateButton("SecondaryButton", row, theme.panelLight, theme.text, out TMP_Text secondaryLabel);
            UIButtonWidget primary = CreateButton("PrimaryButton", row, theme.accent, theme.darkTextOnAccent, out TMP_Text primaryLabel);

            popup = root.gameObject.AddComponent<UIPopup>();
            popup.Bind(theme, scrim, card, title, message, primary, primaryLabel, secondary, secondaryLabel);
            popup.OnHidden += HandlePopupHidden;
        }

        private void BuildToast(Transform parent)
        {
            RectTransform safe = CreateSafeArea(parent);
            toastRect = CreateRect("Toast", safe);
            toastRect.gameObject.SetActive(false);
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            AddPanelImage(toastRect, theme.panelLight).raycastTarget = false;

            var group = toastRect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            TMP_Text message = CreateText("Message", toastRect, theme.bodyFont, theme.minFontSize, theme.minFontSize, theme.text);
            message.richText = false; // toasts contain player names
            Stretch(message.rectTransform, 48f, 20f, 48f, 20f);

            toast = toastRect.gameObject.AddComponent<UIToast>();
            toast.Bind(theme, group, message);
        }

        private RectTransform CreateSafeArea(Transform parent)
        {
            RectTransform safe = CreateRect("SafeArea", parent);
            safe.gameObject.AddComponent<SafeAreaFitter>().Configure(theme, true);
            return safe;
        }

        private UIButtonWidget CreateButton(string objectName, Transform parent, Color background, Color content, out TMP_Text label)
        {
            RectTransform rect = CreateRect(objectName, parent);
            rect.sizeDelta = Vector2.Max(theme.standardButtonSize, theme.minTouchTarget);
            Image image = AddPanelImage(rect, background);
            rect.gameObject.AddComponent<Button>().targetGraphic = image;
            rect.gameObject.AddComponent<UIButtonFeedback>().SetTheme(theme);

            label = CreateText("Label", rect, theme.headingFont, theme.bodyFontSize, theme.minFontSize, content);
            Stretch(label.rectTransform, 24f, 24f, 24f, 24f);
            return rect.gameObject.AddComponent<UIButtonWidget>();
        }

        private Image AddPanelImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = theme.roundedPanelSprite;
            image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(string objectName, Transform parent, TMP_FontAsset font, float size, float minSize, Color color)
        {
            RectTransform rect = CreateRect(objectName, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = minSize;
            text.enableAutoSizing = minSize < size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform CreateRect(string objectName, Transform parent)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
