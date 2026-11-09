using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fogueira ou planta sagrada: um golpe da lança (ou flecha) libera Seiva (GDD/quadro 12).
    /// Fica num objeto da camada Inimigo com um collider de gatilho.
    /// </summary>
    public class Breakable : MonoBehaviour, IDamageable
    {
        public int seiva = 3;
        public int conchas = 0;
        public SpriteRenderer body;
        [Tooltip("Brilho pulsante para chamar a atenção da jogadora.")]
        public bool glow = true;

        bool broken;
        Vector3 baseScale;

        void Awake()
        {
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            if (body != null) baseScale = body.transform.localScale;
        }

        void Update()
        {
            if (broken || !glow || body == null) return;
            float k = (Mathf.Sin(Time.time * 4f) + 1f) * 0.5f;
            body.color = Color.Lerp(Color.white, new Color(0.75f, 1f, 0.75f), k * 0.6f);
        }

        public void TakeHit(int amount, Vector2 from)
        {
            if (broken) return;
            broken = true;
            AudioManager.Play(Sfx.Break);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Pickup.SpawnDrops(transform.position + Vector3.up * 0.5f, seiva, conchas);
            StartCoroutine(Vanish());
        }

        IEnumerator Vanish()
        {
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                if (body != null)
                {
                    body.color = new Color(0.7f, 1f, 0.7f, 1f - t / 0.4f);
                    body.transform.localScale = baseScale * (1f + t);
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
