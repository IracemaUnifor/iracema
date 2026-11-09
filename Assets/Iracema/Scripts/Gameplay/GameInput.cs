using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Iracema
{
    /// <summary>
    /// Entradas da fase além da movimentação (que fica no IracemaController:
    /// ←→/AD anda, ↓/S agacha, Espaço/Z pula, J/C ataca com a lança).
    /// Aqui: K/L ou Y (Norte) usa a subarma; Esc/P/Enter ou Start pausa.
    /// <see cref="Enabled"/> = falso desliga toda a entrada da Iracema (diálogos, pausa, fim de fase).
    /// </summary>
    public static class GameInput
    {
        public static bool Enabled = true;

#if ENABLE_INPUT_SYSTEM
        static bool Down(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        static Gamepad Pad => Gamepad.current;

        static bool RawSub => Down(Key.E) || Down(Key.L) || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);
        public static bool Pause => Down(Key.Escape) || Down(Key.P) || Down(Key.Enter)
                                    || (Pad != null && Pad.startButton.wasPressedThisFrame);
#else
        static bool RawSub => Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.JoystickButton3);
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)
                                    || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton7);
#endif

        public static bool SubweaponPressed => Enabled && RawSub;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Enabled = true;
    }
}
