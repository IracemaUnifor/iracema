using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fogo deixado pela tocha: queima no chão por alguns segundos e machuca, a cada
    /// <see cref="tick"/>, os inimigos (e quebráveis) que estiverem dentro da área.
    /// </summary>
    public class Fogo : MonoBehaviour
    {
        public Sprite[] frames;
        public int damage = 1;
        public float duration = 2.6f;
        public float tick = 0.45f;
        public Vector2 area = new Vector2(2.6f, 1.1f);
        [Tooltip("Tempo para o fogo se espalhar do centro para as laterais.")]
        public float spread = 0.18f;

        readonly List<SpriteRenderer> flames = new List<SpriteRenderer>();
        readonly HashSet<IDamageable> hitThisTick = new HashSet<IDamageable>();
        float t, nextTick;

        /// <summary>Acende o fogo no chão logo abaixo de <paramref name="at"/>. Sem chão perto (buraco), não acende.</summary>
        public static Fogo Spawn(Vector2 at, Sprite[] frames)
        {
            if (frames == null || frames.Length == 0) return null;
            var ground = Physics2D.Raycast(at + Vector2.up * 0.3f, Vector2.down, 3f, Layers.GroundMask);
            if (ground.collider == null) return null;

            var go = new GameObject("Fogo");
            go.transform.position = new Vector3(at.x, ground.point.y, 0f);
            var f = go.AddComponent<Fogo>();
            f.frames = frames;
            // centro primeiro, depois as laterais: o fogo "espalha" pelo chão como a água benta
            foreach (float x in new[] { 0f, -0.55f, 0.55f, -1.1f, 1.1f })
            {
                var child = new GameObject("Chama");
                child.transform.SetParent(go.transform, false);
                child.transform.localPosition = new Vector3(x, 0f, 0f);
                var sr = child.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sortingOrder = 18;
                f.flames.Add(sr);
            }
            return f;
        }

        void Update()
        {
            t += Time.deltaTime;
            for (int i = 0; i < flames.Count; i++)
            {
                var sr = flames[i];
                // cada chama nasce um pouco depois (espalhando) e todas apagam juntas
                float born = (i == 0 ? 0f : i <= 2 ? 0.5f : 1f) * spread;
                float life = Mathf.Clamp01(Mathf.Min((t - born) / 0.12f, (duration - t) / 0.4f));
                sr.sprite = frames[((int)(t * 10f) + i) % frames.Length];
                // altura: ~1,1 m no centro, menor nas pontas (a Iracema tem ~1,6 m)
                float h = (i == 0 ? 2.3f : i <= 2 ? 1.95f : 1.5f) * life * (1f + Mathf.Sin(t * 18f + i * 2f) * 0.08f);
                sr.transform.localScale = new Vector3(2.1f, h, 1f);
                // sprite com pivô no centro: sobe metade da altura para a base ficar no chão
                sr.transform.localPosition = new Vector3(sr.transform.localPosition.x, sr.sprite.bounds.extents.y * h, 0f);
            }

            if (t >= nextTick)
            {
                nextTick += tick;
                hitThisTick.Clear();
                var center = (Vector2)transform.position + Vector2.up * area.y * 0.5f;
                Hits.Box(center, area, Layers.EnemyMask, damage, transform.position, hitThisTick);
            }
            if (t >= duration) Destroy(gameObject);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * area.y * 0.5f, area);
        }
    }
}
