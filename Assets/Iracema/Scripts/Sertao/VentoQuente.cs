using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Rajadas de vento quente do sertão (quadro 27): de tempos em tempos o vento sopra contra a Iracema
    /// dentro da zona. Antes de cada rajada passam alguns riscos de poeira como aviso; durante a rajada
    /// ela anda mais devagar e um pulo mal calculado fica curto.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class VentoQuente : MonoBehaviour
    {
        public Vector2 push = new Vector2(-2.4f, 0f);
        [Tooltip("Duração da rajada e da calmaria (s).")]
        public float gustTime = 2f, calmTime = 2.2f;
        [Tooltip("Aviso antes da rajada (s).")]
        public float warnTime = 0.7f;
        public float startDelay;
        public Sprite streak;
        public Color color = new Color(1f, 0.88f, 0.7f, 0.6f);

        BoxCollider2D box;
        float clock, fx;

        bool Blowing => Cycle >= calmTime;
        bool Warning => Cycle >= calmTime - warnTime && Cycle < calmTime;
        float Cycle => Mathf.Repeat(clock, gustTime + calmTime);

        void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            clock = -startDelay;
        }

        void Update()
        {
            clock += Time.deltaTime;
            if (streak == null || clock < 0f) return;
            float rate = Blowing ? 18f : Warning ? 4f : 0f;
            fx += Time.deltaTime * rate;
            var b = box.bounds;
            while (fx >= 1f)
            {
                fx -= 1f;
                float x = push.x < 0f ? b.max.x : b.min.x;
                var at = new Vector2(x + Random.Range(-2f, 2f) - push.x * Random.Range(0f, 2f), Random.Range(b.min.y, b.max.y));
                var a = AnimSprite.Spawn(new[] { streak }, at, Random.Range(2f, 3.5f), 1f, 30);
                a.loop = true;
                a.lifetime = 1.4f;
                a.velocity = push.normalized * Random.Range(7f, 11f);
                a.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(push.y, push.x) * Mathf.Rad2Deg);
                a.Renderer.color = color;
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (clock < 0f || !Blowing) return;
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p == null || p.IsDead) return;
            var rb = p.GetComponent<Rigidbody2D>();
            // somado à posição (como a correnteza): o controle da Iracema reescreve a velocidade todo quadro
            rb.position += push * Time.fixedDeltaTime;
        }
    }
}
