using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    [System.Serializable]
    public class IntroPanel
    {
        [Tooltip("Arte do quadro do storyboard (opcional; sem imagem mostra só a narração).")]
        public Sprite image;
        [TextArea(2, 4)] public string text;
        [Tooltip("Segundos que o quadro fica na tela depois do texto completo.")]
        public float hold = 4f;
    }

    /// <summary>
    /// Introdução no acervo da UNIFOR (quadros 1 a 6): imagem + narração com efeito de digitação.
    /// Confirmar avança, Voltar pula a introdução inteira.
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        public IntroPanel[] panels;
        public Image picture;
        public CanvasGroup content;
        public Text caption;
        public float charactersPerSecond = 35f;
        public string nextScene = SceneNames.Fase1;

        bool finished;

        void Start()
        {
            SceneFader.FadeIn();
            AudioManager.StopMusic();
            StartCoroutine(Play());
        }

        void Update()
        {
            if (!finished && !SceneFader.IsBusy && MenuInput.Back) Finish();
        }

        static bool AdvancePressed() => MenuInput.Confirm || MenuInput.Click;

        IEnumerator Play()
        {
            foreach (var panel in panels)
            {
                picture.sprite = panel.image;
                picture.enabled = panel.image != null;
                caption.text = "";
                yield return FadeContent(0f, 1f, 0.6f);

                // Digitação: o resto do texto fica transparente para as linhas não "pularem".
                string full = panel.text ?? "";
                float t = 0f;
                int shown = 0;
                while (shown < full.Length)
                {
                    if (AdvancePressed()) break;
                    t += Time.deltaTime;
                    shown = Mathf.Min(full.Length, Mathf.FloorToInt(t * charactersPerSecond));
                    caption.text = full.Substring(0, shown) + "<color=#00000000>" + full.Substring(shown) + "</color>";
                    yield return null;
                }
                caption.text = full;
                yield return null; // não reaproveita o mesmo clique/tecla

                for (float wait = 0f; wait < panel.hold; wait += Time.deltaTime)
                {
                    if (AdvancePressed()) break;
                    yield return null;
                }
                AudioManager.Play(Sfx.Move);
                yield return FadeContent(1f, 0f, 0.4f);
            }
            Finish();
        }

        IEnumerator FadeContent(float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                content.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            content.alpha = to;
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            StopAllCoroutines();
            SceneFader.LoadScene(nextScene, 0.8f);
        }
    }
}
