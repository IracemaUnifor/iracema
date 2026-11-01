using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// Transição em fade para preto entre cenas. Criado automaticamente e persistente.
    /// Uso: SceneFader.LoadScene("MenuPrincipal");  SceneFader.FadeIn(); (no Start de uma cena)
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        static SceneFader instance;
        CanvasGroup group;

        /// <summary>Verdadeiro durante uma troca de cena (menus ignoram entrada).</summary>
        public static bool IsBusy { get; private set; }

        static SceneFader Get()
        {
            if (instance != null) return instance;

            var go = new GameObject("[SceneFader]");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            go.AddComponent<GraphicRaycaster>();

            var black = new GameObject("Preto", typeof(RectTransform)).AddComponent<Image>();
            black.transform.SetParent(go.transform, false);
            black.color = Color.black;
            var rt = black.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            instance = go.AddComponent<SceneFader>();
            instance.group = go.AddComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            return instance;
        }

        /// <summary>Começa a cena no preto e clareia. Ignorado se já houver uma transição em curso.</summary>
        public static void FadeIn(float duration = 0.8f)
        {
            if (IsBusy) return;
            var f = Get();
            f.StopAllCoroutines();
            f.group.alpha = 1f;
            f.StartCoroutine(f.Fade(1f, 0f, duration));
        }

        /// <summary>Escurece, carrega a cena e clareia.</summary>
        public static void LoadScene(string sceneName, float duration = 0.6f)
        {
            if (IsBusy) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[Iracema] A cena \"{sceneName}\" não está na lista de cenas do build. " +
                               "Rode o menu Iracema > Gerar Telas Iniciais ou adicione-a em Build Settings.");
                return;
            }
            var f = Get();
            f.StopAllCoroutines();
            f.StartCoroutine(f.LoadRoutine(sceneName, duration));
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            group.blocksRaycasts = true;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            group.alpha = to;
            group.blocksRaycasts = to > 0.01f;
        }

        IEnumerator LoadRoutine(string sceneName, float duration)
        {
            IsBusy = true;
            yield return Fade(group.alpha, 1f, duration);
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;
            yield return Fade(1f, 0f, duration);
            IsBusy = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            IsBusy = false;
        }
    }
}
