using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Iracema
{
    /// <summary>
    /// Entradas da fase além da movimentação (que fica no IracemaController:
    /// ←→/AD anda, ↓/S agacha, Espaço/Z pula, J/C ataca com a lança).
    /// Aqui: K/L ou Y (Norte) usa a subarma; Tab ou RB/LB troca de subarma; 1, 2, 3 escolhe direto;
    /// Esc/P/Enter ou Start pausa.
    /// <see cref="Enabled"/> = falso desliga toda a entrada da Iracema (diálogos, pausa, fim de fase).
    /// </summary>
    public static class GameInput
    {
        public static bool Enabled = true;

#if ENABLE_INPUT_SYSTEM
        static bool Down(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        static Gamepad Pad => Gamepad.current;

        static bool RawSub => Down(Key.K) || Down(Key.L) || Down(Key.E)
                              || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);
        static int RawCycle => Down(Key.Tab) || (Pad != null && Pad.rightShoulder.wasPressedThisFrame) ? 1
                             : Pad != null && Pad.leftShoulder.wasPressedThisFrame ? -1 : 0;
        static Subweapon RawSlot => Down(Key.Digit1) || Down(Key.Numpad1) ? Subweapon.Arco
                                  : Down(Key.Digit2) || Down(Key.Numpad2) ? Subweapon.Faca
                                  : Down(Key.Digit3) || Down(Key.Numpad3) ? Subweapon.Tocha
                                  : Down(Key.Digit4) || Down(Key.Numpad4) ? Subweapon.Amuleto
                                  : Subweapon.Nenhuma;
        public static bool Pause => Down(Key.Escape) || Down(Key.P) || Down(Key.Enter)
                                    || (Pad != null && Pad.startButton.wasPressedThisFrame);
#else
        static bool RawSub => Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.E)
                              || Input.GetKeyDown(KeyCode.JoystickButton3);
        static int RawCycle => Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.JoystickButton5) ? 1
                             : Input.GetKeyDown(KeyCode.JoystickButton4) ? -1 : 0;
        static Subweapon RawSlot => Input.GetKeyDown(KeyCode.Alpha1) ? Subweapon.Arco
                                  : Input.GetKeyDown(KeyCode.Alpha2) ? Subweapon.Faca
                                  : Input.GetKeyDown(KeyCode.Alpha3) ? Subweapon.Tocha
                                  : Input.GetKeyDown(KeyCode.Alpha4) ? Subweapon.Amuleto
                                  : Subweapon.Nenhuma;
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)
                                    || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton7);
#endif

        public static bool SubweaponPressed => Enabled && RawSub;
        /// <summary>1 = próxima subarma, -1 = anterior, 0 = nada.</summary>
        public static int CycleSubweapon => Enabled ? RawCycle : 0;
        /// <summary>Subarma escolhida direto pelas teclas 1 a 3 (Nenhuma se nada foi apertado).</summary>
        public static Subweapon SlotPressed => Enabled ? RawSlot : Subweapon.Nenhuma;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Enabled = true;
    }
}
