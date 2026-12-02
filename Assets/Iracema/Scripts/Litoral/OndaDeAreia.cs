using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Onda de areia (Fase 4, quadro 40): de tempos em tempos a areia se levanta numa ponta do corredor
    /// (aviso) e varre o chão até a outra ponta. Machuca ao encostar (<see cref="Hazard"/> no mesmo objeto).
    /// No corredor baixo não dá para pular: passa com o amuleto (intangível) ou com o dash.
    /// O Fantasma das Dunas cria cópias com <see cref="once"/> (uma passada e some).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class OndaDeAreia : MonoBehaviour
    {
        public float fromX, toX, groundY;
        public float speed = 7f;
        [Tooltip("Aviso antes de cada passada e descanso entre elas (s).")]
        public float warn = 0.9f, rest = 1.6f;
        public float startDelay;
        [Tooltip("Uma passada só e some (onda do chefe).")]
        public bool once;
        public SpriteRenderer visual;
        public Sprite poeira;
        public Color color = new Color(0.95f, 0.8f, 0.5f, 0.85f);

        BoxCollider2D hurt;
        float clock, fx;
        bool passing;

        void Awake()
        {
            hurt = GetComponent<BoxCollider2D>();
            warn *= Dificuldade.AvisoPerigos;
            if (!once) rest *= Dificuldade.IntervaloPerigos;
            speed *= Dificuldade.VelocidadeBichos;
            clock = -startDelay;
            Show(false);
        }

        void Show(bool on)
        {
            passing = on;
            hurt.enabled = on;
            if (visual != null) visual.enabled = on;
            transform.position = new Vector3(fromX, groundY, 0f);
        }

        void Update()
        {
            clock += Time.deltaTime;
            if (clock < 0f) return;
            float dir = Mathf.Sign(toX - fromX);

            if (!passing)
            {
                if (clock >= rest) // aviso: a areia se levanta na ponta de onde a onda vem
                {
                    fx += Time.deltaTime * 14f;
                    while (fx >= 1f) { fx -= 1f; Poeira(new Vector2(fromX + dir * Random.Range(0f, 1.2f), groundY), 0.6f); }
                }
                if (clock >= rest + warn) Show(true);
                return;
            }

            var p = transform.position;
            p.x += dir * speed * Time.deltaTime;
            transform.position = p;
            if (visual != null) visual.flipX = dir < 0f;
            fx += Time.deltaTime * 30f;
            while (fx >= 1f) { fx -= 1f; Poeira(new Vector2(p.x - dir * Random.Range(0f, 1f), groundY + Random.Range(0f, 1f)), 1.4f); }

            if ((toX - p.x) * dir <= 0f)
            {
                if (once) { Destroy(gameObject); return; }
                Show(false);
                clock = 0f;
            }
        }

        void Poeira(Vector2 at, float up)
        {
            if (poeira == null) return;
            var a = AnimSprite.Spawn(new[] { poeira }, at, Random.Range(2f, 3.6f), 1f, 26);
            a.loop = true;
            a.lifetime = Random.Range(0.4f, 0.8f);
            a.velocity = new Vector2(Random.Range(-1f, 1f), Random.Range(0.4f, 1f) * up * 2f);
            a.Renderer.color = color;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.4f);
            Gizmos.DrawLine(new Vector3(fromX, groundY), new Vector3(toX, groundY));
        }
    }
}
