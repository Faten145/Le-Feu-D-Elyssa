using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tunisie.Intro
{
    /// <summary>
    /// Entrées unifiées : fonctionne avec le nouvel Input System (si
    /// ENABLE_INPUT_SYSTEM) ou l'ancien Input Manager. Contrôles du jeu :
    /// déplacement (ZQSD / WASD / flèches / stick gauche) + UN bouton
    /// (Espace / Entrée / bouton Sud de la manette / clic gauche).
    /// N'utilise pas les axes nommés de l'Input Manager (évite les exceptions
    /// si le projet les a supprimés).
    /// </summary>
    public static class InputBridge
    {
        /// <summary>Déplacement normalisé (x = droite, y = avant).</summary>
        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    // L'Input System lit des touches PHYSIQUES (position US) :
                    // wKey/aKey = Z/Q sur un clavier AZERTY, automatiquement.
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
                }
                Gamepad pad = Gamepad.current;
                if (pad != null)
                {
                    Vector2 stick = pad.leftStick.ReadValue();
                    if (stick.sqrMagnitude > v.sqrMagnitude) v = stick;
                }
#else
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
#endif
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        /// <summary>Le bouton unique est maintenu.</summary>
        public static bool ActionHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                Gamepad pad = Gamepad.current;
                return (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed))
                       || (pad != null && pad.buttonSouth.isPressed);
#else
                return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.JoystickButton0);
#endif
            }
        }

        /// <summary>Le bouton unique vient d'être pressé.</summary>
        public static bool ActionDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                Gamepad pad = Gamepad.current;
                return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                       || (pad != null && pad.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
            }
        }

        /// <summary>Position du pointeur en pixels écran (découpe interactive).</summary>
        public static Vector2 PointerPosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Mouse m = Mouse.current;
                return m != null ? m.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        public static bool PointerHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Mouse m = Mouse.current;
                return m != null && m.leftButton.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        // ---------------------------------------------------------- debug
#if ENABLE_INPUT_SYSTEM
        private static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };
        private static readonly Key[] NumpadKeys =
        {
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5,
            Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };
#else
        private static readonly KeyCode[] DigitKeys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
            KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9
        };
        private static readonly KeyCode[] NumpadKeys =
        {
            KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5,
            KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9
        };
#endif

        /// <summary>Touche chiffre n (1..9, rangée du haut ou pavé numérique).</summary>
        public static bool DigitDown(int n)
        {
            if (n < 1 || n > 9) return false;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && (kb[DigitKeys[n - 1]].wasPressedThisFrame || kb[NumpadKeys[n - 1]].wasPressedThisFrame);
#else
            return Input.GetKeyDown(DigitKeys[n - 1]) || Input.GetKeyDown(NumpadKeys[n - 1]);
#endif
        }

        public static bool ToggleOverlayDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && kb.f1Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F1);
#endif
            }
        }

        public static bool FastForwardDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && kb.f2Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F2);
#endif
            }
        }

        public static bool RunHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
#else
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            }
        }

        public static bool JumpDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && kb.spaceKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        public static bool InteractDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                Gamepad pad = Gamepad.current;
                return (kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                       || (pad != null && pad.buttonSouth.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
            }
        }

        public static bool MenuDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && (kb.mKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static bool NotebookDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && kb.cKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.C);
#endif
            }
        }

        public static bool HintDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                return kb != null && kb.hKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.H);
#endif
            }
        }

        public static float CameraYawAxis
        {
            get
            {
                float axis = 0f;
#if ENABLE_INPUT_SYSTEM
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.qKey.isPressed) axis -= 1f;
                    if (kb.eKey.isPressed) axis += 1f;
                }
#else
                if (Input.GetKey(KeyCode.PageUp) || Input.GetKey(KeyCode.Comma)) axis -= 1f;
                if (Input.GetKey(KeyCode.PageDown) || Input.GetKey(KeyCode.Period)) axis += 1f;
#endif
                return axis;
            }
        }
    }
}
