using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace FlagBandits.UI
{
    /// <summary>
    /// Five uppercase letter boxes for joining a Private Room code, supporting auto-advance, backspace, and paste.
    /// </summary>
    public class UICodeInput : MonoBehaviour
    {
        [SerializeField] private TMP_InputField[] boxes = new TMP_InputField[5];

        private bool isUpdating;

        public event Action<string> OnCodeChanged;
        public event Action<string> OnCodeComplete;
        /// <summary>Raised when the player types or pastes something that is not a letter.</summary>
        public event Action OnInvalidCharacter;

        public string Code
        {
            get
            {
                var sb = new StringBuilder(boxes.Length);
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] == null || string.IsNullOrEmpty(boxes[i].text)) continue;
                    sb.Append(boxes[i].text[0]);
                }
                return sb.ToString();
            }
        }

        private void Awake()
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                TMP_InputField box = boxes[i];
                if (box == null) continue;

                int index = i;
                box.characterLimit = 5; // Allow pasting a full 5-letter code into any box
                box.contentType = TMP_InputField.ContentType.Alphanumeric;
                box.onValidateInput = ValidateCharacter;
                box.onValueChanged.AddListener(val => HandleBoxChanged(index, val));
            }
        }

        private char ValidateCharacter(string text, int charIndex, char added)
        {
            if (IsCodeLetter(added)) return char.ToUpperInvariant(added);
            if (added == '\n') return added; // the phone keyboard's Done key
            if (!char.IsWhiteSpace(added) && !char.IsControl(added)) OnInvalidCharacter?.Invoke();
            return '\0';
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.backspaceKey.wasPressedThisFrame) return;

            for (int i = 1; i < boxes.Length; i++)
            {
                if (boxes[i] != null && boxes[i].isFocused && string.IsNullOrEmpty(boxes[i].text))
                {
                    FocusBox(i - 1);
                    if (boxes[i - 1] != null && !string.IsNullOrEmpty(boxes[i - 1].text))
                    {
                        SetBoxTextSilent(i - 1, string.Empty);
                        NotifyCodeState();
                    }
                    break;
                }
            }
        }

        public void SetCode(string rawCode)
        {
            string clean = SanitizeLetters(rawCode);
            isUpdating = true;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i] == null) continue;
                boxes[i].SetTextWithoutNotify(i < clean.Length ? clean[i].ToString() : string.Empty);
            }
            isUpdating = false;
            NotifyCodeState();
        }

        public void Clear()
        {
            SetCode(string.Empty);
            FocusBox(0);
        }

        private void HandleBoxChanged(int index, string rawValue)
        {
            if (isUpdating) return;

            string letters = SanitizeLetters(rawValue);
            if (letters.Length > 1)
            {
                // Spread pasted code starting at this box (or from start if 5 letters).
                int start = letters.Length >= boxes.Length ? 0 : index;
                isUpdating = true;
                for (int offset = 0; offset < letters.Length && start + offset < boxes.Length; offset++)
                {
                    SetBoxTextSilent(start + offset, letters[offset].ToString());
                }
                isUpdating = false;

                int nextFocus = Mathf.Clamp(start + letters.Length, 0, boxes.Length - 1);
                FocusBox(nextFocus);
                NotifyCodeState();
                return;
            }

            if (letters.Length == 1)
            {
                SetBoxTextSilent(index, letters);
                if (index + 1 < boxes.Length) FocusBox(index + 1);
            }
            else
            {
                SetBoxTextSilent(index, string.Empty);
            }

            NotifyCodeState();
        }

        private void SetBoxTextSilent(int index, string value)
        {
            if (index < 0 || index >= boxes.Length || boxes[index] == null) return;
            isUpdating = true;
            boxes[index].SetTextWithoutNotify(value);
            isUpdating = false;
        }

        private void FocusBox(int index)
        {
            if (index < 0 || index >= boxes.Length || boxes[index] == null) return;
            boxes[index].Select();
            boxes[index].ActivateInputField();
        }

        private void NotifyCodeState()
        {
            string code = Code;
            OnCodeChanged?.Invoke(code);
            if (code.Length == boxes.Length) OnCodeComplete?.Invoke(code);
        }

        private static bool IsCodeLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        private static string SanitizeLetters(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            var sb = new StringBuilder(input.Length);
            foreach (char c in input)
            {
                if (IsCodeLetter(c)) sb.Append(char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }
    }
}
