using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>Tela de título: "PRESS START" piscando; qualquer tecla/clique vai ao menu principal.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public BlinkGraphic pressStart;
        [Tooltip("Tempo antes de aceitar entrada (evita pular a tela sem querer).")]
        public float inputDelay = 0.6f;
        public string nextScene = SceneNames.MainMenu;

        float elapsed;
        bool started;

        void Start()
        {
            SceneFader.FadeIn(1.2f);
            AudioManager.PlaySceneMusic(SceneNames.Title);
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (started || elapsed < inputDelay || SceneFader.IsBusy) return;

            if (MenuInput.AnyStart)
            {
                started = true;
                AudioManager.Play(Sfx.Start);
                if (pressStart != null) pressStart.SetFast();
                StartCoroutine(GoToMenu());
            }
        }

        IEnumerator GoToMenu()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            SceneFader.LoadScene(nextScene);
        }
    }
}
