using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Iracema
{
    /// <summary>
    /// Entrada de menus para teclado, controle e mouse. Funciona tanto com o
    /// Input System novo quanto com o Input Manager antigo (Project Settings > Player >
    /// Active Input Handling).
    /// Teclado: setas/WASD, Enter/Espaço/Z confirma, Esc/Backspace/X volta.
    /// Controle: direcional/analógico, A (Sul) confirma, B (Leste) volta, Start confirma.
    /// </summary>
    public static class MenuInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Pressed(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].wasPressedThisFrame;
        }

        static Gamepad Pad => Gamepad.current;

        public static bool Up => Pressed(Key.UpArrow) || Pressed(Key.W)
            || (Pad != null && (Pad.dpad.up.wasPressedThisFrame || Pad.leftStick.up.wasPressedThisFrame));

        public static bool Down => Pressed(Key.DownArrow) || Pressed(Key.S)
            || (Pad != null && (Pad.dpad.down.wasPressedThisFrame || Pad.leftStick.down.wasPressedThisFrame));

        public static bool Left => Pressed(Key.LeftArrow) || Pressed(Key.A)
            || (Pad != null && (Pad.dpad.left.wasPressedThisFrame || Pad.leftStick.left.wasPressedThisFrame));

        public static bool Right => Pressed(Key.RightArrow) || Pressed(Key.D)
            || (Pad != null && (Pad.dpad.right.wasPressedThisFrame || Pad.leftStick.right.wasPressedThisFrame));

        public static bool Confirm => Pressed(Key.Enter) || Pressed(Key.NumpadEnter)
            || Pressed(Key.Space) || Pressed(Key.Z)
            || (Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.startButton.wasPressedThisFrame));

        public static bool Back => Pressed(Key.Escape) || Pressed(Key.Backspace)
            || Pressed(Key.X)
            || (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        /// <summary>Qualquer tecla, botão do controle ou clique (tela "PRESS START").</summary>
        public static bool AnyStart =>
            (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || Click
            || (Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.buttonEast.wasPressedThisFrame
                                || Pad.buttonNorth.wasPressedThisFrame || Pad.buttonWest.wasPressedThisFrame
                                || Pad.startButton.wasPressedThisFrame));
#else
        // Input Manager antigo: teclas + eixos "Horizontal"/"Vertical" (analógico do controle).
        static int polledFrame = -1;
        static float prevH, prevV, curH, curV;

        static void Poll()
        {
            if (polledFrame == Time.frameCount) return;
            polledFrame = Time.frameCount;
            prevH = curH; prevV = curV;
            curH = Input.GetAxisRaw("Horizontal");
            curV = Input.GetAxisRaw("Vertical");
        }

        static bool AxisPressed(bool horizontal, int sign)
        {
            Poll();
            float prev = horizontal ? prevH : prevV;
            float cur = horizontal ? curH : curV;
            return cur * sign > 0.5f && prev * sign <= 0.5f;
        }

        public static bool Up => Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || AxisPressed(false, 1);
        public static bool Down => Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || AxisPressed(false, -1);
        public static bool Left => Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || AxisPressed(true, -1);
        public static bool Right => Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || AxisPressed(true, 1);

        public static bool Confirm => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Z)
            || Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton7);

        public static bool Back => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)
            || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.JoystickButton1);

        public static bool Click => Input.GetMouseButtonDown(0);

        public static bool AnyStart => Input.anyKeyDown;
#endif
    }
}
