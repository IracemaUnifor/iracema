using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Iracema
{
    /// <summary>
    /// Pausa simples. Esc/P/Enter/Start pausa e continua; Q/Backspace (ou Select) volta ao menu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public CanvasGroup group;
        public string menuScene = SceneNames.MainMenu;

        bool paused;
        int openedFrame = -1;
        bool inputBefore;

        void Awake()
        {
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
        }

        static bool QuitPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                var pad = Gamepad.current;
                return (kb != null && (kb.qKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
                       || (pad != null && pad.selectButton.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton6);
#endif
            }
        }

        void Update()
        {
            if (SceneFader.IsBusy || DialogueBox.IsOpen) return;

            if (!paused)
            {
                // na Fase 2 quem está em cena é a canoa, não a IracemaCombat
                var p = IracemaCombat.Instance;
                var c = Canoa.Instance;
                bool alive = p != null ? !p.IsDead : c != null && !c.IsDead;
                if (GameInput.Pause && alive && GameInput.Enabled) SetPaused(true);
                return;
            }

            if (Time.frameCount == openedFrame) return;
            if (GameInput.Pause || MenuInput.Confirm)
            {
                AudioManager.Play(Sfx.Back);
                SetPaused(false);
            }
            else if (QuitPressed)
            {
                AudioManager.Play(Sfx.Confirm);
                SetPaused(false);
                GameInput.Enabled = false;
                SceneFader.LoadScene(menuScene);
            }
        }

        void SetPaused(bool on)
        {
            paused = on;
            openedFrame = Time.frameCount;
            if (on)
            {
                inputBefore = GameInput.Enabled;
                GameInput.Enabled = false;
                AudioManager.Play(Sfx.Confirm);
            }
            else
            {
                GameInput.Enabled = inputBefore;
            }
            Time.timeScale = on ? 0f : 1f;
            if (group != null) group.alpha = on ? 1f : 0f;
        }

        void OnDestroy() => Time.timeScale = 1f;
    }
}
