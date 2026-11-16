using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Redemoinho (quadro 22): desce o rio puxando a canoa para o centro. No centro, fere e
    /// cospe a canoa para fora. O redemoinho gigante do fim do trecho 3 puxa forte demais para
    /// escapar e leva a Iracema ao fundo do rio (<see cref="Swallowed"/>).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Redemoinho : MonoBehaviour
    {
        public Sprite[] frames;
        public float pullRadius = 2.4f;
        public float pullStrength = 4.5f;
        public float coreRadius = 0.45f;
        public int damage = 1;

        /// <summary>A canoa chegou ao centro (usado pelo redemoinho gigante).</summary>
        public bool Swallowed { get; private set; }

        SpriteRenderer sr;
        float cooldown;

        void Awake() => sr = GetComponent<SpriteRenderer>();

        void Update()
        {
            if (frames != null && frames.Length > 0) sr.sprite = frames[(int)(Time.time * 9f) % frames.Length];
            sr.sortingOrder = Rio.SortFor(transform.position.y) - 5;
            float dt = Rio.Dt;
            var c = Canoa.Instance;
            if (dt <= 0f || c == null || c.IsDead) return;

            cooldown -= dt;
            // a água é vista de lado: a distância vertical "vale" o dobro
            var d = (Vector2)transform.position - (Vector2)c.transform.position;
            var squashed = new Vector2(d.x, d.y * 2f);
            float dist = squashed.magnitude;
            if (dist > pullRadius) return;

            float k = 1f - dist / pullRadius;
            c.transform.position += (Vector3)(d.normalized * (pullStrength * k * dt));
            if (dist < coreRadius)
            {
                Swallowed = true;
                if (cooldown <= 0f && damage > 0)
                {
                    cooldown = 1.5f;
                    c.Hurt(damage, transform.position);
                }
            }
        }
    }
}
