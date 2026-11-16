using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fundo da Fase 2: os sete trechos do rio (Drive: Iracema_Fundos_Sequenciais_Unity/02_O_Rio)
    /// trocam com um esmaecer conforme a Iracema desce. Cada trecho desliza devagar para a esquerda
    /// enquanto a correnteza corre, e espuma passa pela água para dar a sensação de velocidade.
    /// </summary>
    public class RioFundo : MonoBehaviour
    {
        public SpriteRenderer front;
        public SpriteRenderer back;
        public Sprite[] trechos;
        public Sprite foam;
        [Tooltip("Quanto o trecho desliza (em unidades) a cada unidade de correnteza.")]
        public float panPerUnit = 0.012f;
        public float foamPerSecond = 9f;

        public int Current { get; private set; } = -1;

        Camera cam;
        float pan, maxPan, foamClock;

        void Awake() => cam = Camera.main;

        public void Show(int index, float fade = 1.5f)
        {
            if (index == Current || trechos == null || index < 0 || index >= trechos.Length) return;
            Current = index;
            StopAllCoroutines();
            StartCoroutine(Fade(trechos[index], fade));
        }

        IEnumerator Fade(Sprite sprite, float duration)
        {
            // o atual vai para trás, o novo entra por cima
            back.sprite = front.sprite;
            back.transform.position = front.transform.position;
            back.transform.localScale = front.transform.localScale;
            back.color = Color.white;
            front.sprite = sprite;
            Fit(front);
            pan = 0f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                front.color = new Color(1f, 1f, 1f, duration <= 0f ? 1f : t / duration);
                yield return null;
            }
            front.color = Color.white;
            back.sprite = null;
        }

        /// <summary>Cobre a tela e encosta a água do trecho no pé da tela; sobra largura para deslizar.</summary>
        void Fit(SpriteRenderer sr)
        {
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            var size = sr.sprite.bounds.size;
            float scale = Mathf.Max(w * 1.12f / size.x, h / size.y);
            sr.transform.localScale = Vector3.one * scale;
            maxPan = size.x * scale - w;
            float y = -h / 2f + size.y * scale / 2f;
            sr.transform.position = new Vector3(maxPan / 2f, y, 0f);
        }

        void Update()
        {
            float dt = Rio.Dt;
            if (front.sprite != null && dt > 0f)
            {
                pan = Mathf.Min(maxPan, pan + Rio.Speed * panPerUnit * dt);
                var p = front.transform.position;
                front.transform.position = new Vector3(maxPan / 2f - pan, p.y, p.z);
            }

            // espuma correndo na água
            if (foam == null || dt <= 0f || Rio.Speed < 0.5f) return;
            foamClock += dt * foamPerSecond * Mathf.Clamp01(Rio.Speed / 5f);
            while (foamClock >= 1f)
            {
                foamClock -= 1f;
                SpawnFoam();
            }
        }

        void SpawnFoam()
        {
            var b = Rio.Bounds;
            float y = Random.Range(b.yMin - 0.5f, b.yMax + 0.3f);
            var go = new GameObject("Espuma");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(11f, y, 0f);
            go.transform.localScale = new Vector3(Random.Range(2.5f, 5f), 2.5f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = foam;
            sr.color = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.75f));
            sr.sortingOrder = Rio.SortFor(y) - 8;
            var d = go.AddComponent<RioDrift>();
            d.factor = Random.Range(1.2f, 1.7f);
        }
    }
}
