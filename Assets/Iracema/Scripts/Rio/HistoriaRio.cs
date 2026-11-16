using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// Quadros de história no meio da fase (storyboard da Fase 2, quadros 17 a 25). O jogo congela
    /// (timeScale 0) enquanto os quadros passam. Confirmar avança; Voltar pula a sequência.
    /// Os quadros já trazem o texto desenhado, então aqui só se mostra a imagem.
    /// </summary>
    public class HistoriaRio : MonoBehaviour
    {
        public CanvasGroup group;
        public Image picture;
        public Text prompt;

        static HistoriaRio instance;
        public static bool IsOpen { get; private set; }

        void Awake()
        {
            instance = this;
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
        }

        void OnDestroy()
        {
            if (instance == this) { instance = null; IsOpen = false; }
        }

        public static IEnumerator Play(params Sprite[] quadros)
        {
            if (instance == null || quadros == null || quadros.Length == 0) yield break;
            yield return instance.Run(quadros);
        }

        static bool Advance => MenuInput.Confirm || MenuInput.Click;

        IEnumerator Run(Sprite[] quadros)
        {
            IsOpen = true;
            bool inputBefore = GameInput.Enabled;
            GameInput.Enabled = false;
            Time.timeScale = 0f;
            group.blocksRaycasts = true;
            yield return FadeGroup(0f, 1f, 0.35f);

            bool skip = false;
            foreach (var q in quadros)
            {
                if (skip) break;
                if (q == null) continue;
                picture.sprite = q;
                picture.color = new Color(1f, 1f, 1f, 0f);
                for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
                {
                    picture.color = new Color(1f, 1f, 1f, t / 0.4f);
                    yield return null;
                }
                picture.color = Color.white;

                // espera um instante antes de aceitar o avanço (não pular sem querer)
                for (float t = 0f; ; t += Time.unscaledDeltaTime)
                {
                    if (prompt != null) prompt.enabled = t > 0.6f && Mathf.Repeat(t, 1f) < 0.65f;
                    if (t > 0.35f && Advance) break;
                    if (t > 0.35f && MenuInput.Back) { skip = true; break; }
                    yield return null;
                }
                AudioManager.Play(Sfx.Move);
                yield return null;
            }

            yield return FadeGroup(1f, 0f, 0.35f);
            group.blocksRaycasts = false;
            Time.timeScale = 1f;
            yield return null; // o mesmo Enter não abre a pausa
            GameInput.Enabled = inputBefore;
            IsOpen = false;
        }

        IEnumerator FadeGroup(float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            group.alpha = to;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            IsOpen = false;
        }
    }
}
