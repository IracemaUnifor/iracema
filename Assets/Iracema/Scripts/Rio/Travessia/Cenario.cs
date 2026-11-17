using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fundo pintado da travessia (trechos do rio do Drive), preso à câmera. Cada parte da fase
    /// troca o trecho e a cor: rio ao entardecer, fundo do rio azul, caverna escura, cachoeira do chefe.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Cenario : MonoBehaviour
    {
        static Cenario instance;
        SpriteRenderer sr;
        Camera cam;

        void Awake()
        {
            instance = this;
            sr = GetComponent<SpriteRenderer>();
            cam = GetComponentInParent<Camera>();
            Fit();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Show(Sprite sprite, Color tint, float fade = 0.8f)
        {
            if (instance != null) { instance.StopAllCoroutines(); instance.StartCoroutine(instance.Swap(sprite, tint, fade)); }
        }

        IEnumerator Swap(Sprite sprite, Color tint, float fade)
        {
            var from = sr.color;
            if (sr.sprite != sprite)
            {
                for (float t = 0f; t < fade / 2f; t += Time.unscaledDeltaTime)
                {
                    sr.color = Color.Lerp(from, Color.black, t / (fade / 2f));
                    yield return null;
                }
                sr.sprite = sprite;
                Fit();
                from = Color.black;
            }
            for (float t = 0f; t < fade / 2f; t += Time.unscaledDeltaTime)
            {
                sr.color = Color.Lerp(from, tint, t / (fade / 2f));
                yield return null;
            }
            sr.color = tint;
        }

        void Fit()
        {
            if (sr.sprite == null || cam == null) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            var size = sr.sprite.bounds.size;
            transform.localScale = Vector3.one * Mathf.Max(w / size.x, h / size.y) * 1.02f;
            transform.localPosition = new Vector3(0f, 0f, 20f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
