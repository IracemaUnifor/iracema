using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Iracema
{
    /// <summary>
    /// Estado da descida do rio (Fase 2). A canoa fica na metade de baixo da tela e o mundo
    /// "desce" para a esquerda na velocidade da correnteza. Tudo que se move no rio usa
    /// <see cref="Dt"/>, que vale zero enquanto uma fala ou quadro de história está aberto.
    /// </summary>
    public static class Rio
    {
        /// <summary>Área navegável da canoa (linha d'água). Em cima fica a margem do fundo.</summary>
        public static readonly Rect Bounds = new Rect(-8.4f, -4.75f, 11f, 3.35f);

        /// <summary>Velocidade da correnteza, em unidades por segundo.</summary>
        public static float Speed;

        /// <summary>Verdadeiro durante falas e quadros: o rio, os inimigos e os projéteis param.</summary>
        public static bool Frozen;

        public static float Dt => Frozen ? 0f : Time.deltaTime;

        /// <summary>Quatro faixas de referência para posicionar obstáculos (0 = mais perto da câmera).</summary>
        public static float Lane(int i) => Mathf.Lerp(Bounds.yMin + 0.25f, Bounds.yMax - 0.2f, Mathf.Clamp(i, 0, 3) / 3f);

        /// <summary>Quem está mais embaixo (mais perto da câmera) é desenhado na frente.</summary>
        public static int SortFor(float y) => 100 + Mathf.RoundToInt(-y * 10f);

        public static void Reset()
        {
            Speed = 0f;
            Frozen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Reset();
    }

    /// <summary>
    /// Entradas da canoa: ↑↓ / W S e ←→ / A D (ou analógico) conduzem; J / C / Espaço / Z (ou X do
    /// controle) arremessa a lança. Subarma, troca de arma e pausa são as mesmas da Fase 1 (<see cref="GameInput"/>).
    /// </summary>
    public static class RioInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Held(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
        static bool Down(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        static Gamepad Pad => Gamepad.current;

        static Vector2 RawMove
        {
            get
            {
                var v = new Vector2(
                    (Held(Key.RightArrow) || Held(Key.D) ? 1f : 0f) - (Held(Key.LeftArrow) || Held(Key.A) ? 1f : 0f),
                    (Held(Key.UpArrow) || Held(Key.W) ? 1f : 0f) - (Held(Key.DownArrow) || Held(Key.S) ? 1f : 0f));
                if (Pad != null) v += Pad.leftStick.ReadValue() + Pad.dpad.ReadValue();
                return v;
            }
        }

        static bool RawThrow => Down(Key.J) || Down(Key.C) || Down(Key.Space) || Down(Key.Z)
                                || (Pad != null && (Pad.buttonWest.wasPressedThisFrame || Pad.buttonSouth.wasPressedThisFrame));
#else
        static Vector2 RawMove => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

        static bool RawThrow => Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Space)
                                || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.JoystickButton0)
                                || Input.GetKeyDown(KeyCode.JoystickButton2);
#endif

        public static Vector2 Move => GameInput.Enabled ? Vector2.ClampMagnitude(RawMove, 1f) : Vector2.zero;
        public static bool Throw => GameInput.Enabled && RawThrow;
    }
}
