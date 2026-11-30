using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Pedras que despencam do barranco (rio) ou estalactites que se soltam do teto (caverna) enquanto a
    /// Iracema passa entre <see cref="fromX"/> e <see cref="toX"/>. Uma sombra no chão avisa onde vai cair.
    /// Os chefes também chamam <see cref="Drop"/> (o Jacaré, ao bater na parede).
    /// </summary>
    public class ChuvaDePedras : MonoBehaviour
    {
        public Sprite rock;
        public float rockScale = 2f;
        public float fromX, toX;
        public float interval = 1.6f;
        [Tooltip("Altura de onde a pedra cai, acima do chão.")]
        public float dropHeight = 8f;
        public float warn = 0.7f;
        public bool active = true;

        float clock;

        void Start()
        {
            interval *= Dificuldade.IntervaloPerigos;
            warn *= Dificuldade.AvisoPerigos;
        }

        void Update()
        {
            var p = IracemaCombat.Instance;
            if (!active || p == null || p.IsDead) return;
            float x = p.transform.position.x;
            if (x < fromX || x > toX) return;
            clock += Time.deltaTime;
            if (clock < interval) return;
            clock = 0f;
            // cai um pouco à frente de quem corre, para não dar para ignorar
            var rb = p.GetComponent<Rigidbody2D>();
            float lead = rb != null ? Mathf.Clamp(rb.linearVelocity.x * 0.5f, -2f, 2f) : 0f;
            Drop(new Vector2(Mathf.Clamp(x + lead + Random.Range(-1.2f, 1.2f), fromX, toX), p.transform.position.y));
        }

        /// <summary>Solta uma pedra sobre <paramref name="ground"/> (x e altura aproximada do chão).</summary>
        public void Drop(Vector2 ground)
        {
            var hit = Physics2D.Raycast(new Vector2(ground.x, ground.y + 3f), Vector2.down, 20f, Layers.GroundMask);
            float floor = hit.collider != null ? hit.point.y : ground.y;
            var go = new GameObject("Pedra caindo") { layer = Layers.EnemyAttack };
            go.transform.position = new Vector3(ground.x, floor + dropHeight, 0f);
            var f = go.AddComponent<PedraQueda>();
            f.floor = floor;
            f.warn = warn;
            f.Setup(rock, rockScale);
        }
    }

    /// <summary>Uma pedra/estalactite caindo: sombra crescendo, queda, quebra no chão.</summary>
    public class PedraQueda : MonoBehaviour
    {
        public float floor;
        public float warn = 0.7f;
        float t, speed;
        SpriteRenderer body, shadow;
        BoxCollider2D box;

        public void Setup(Sprite rock, float scale)
        {
            body = new GameObject("Pedra").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform, false);
            body.transform.localScale = Vector3.one * scale;
            body.sprite = rock;
            body.sortingOrder = 14;
            body.enabled = false;
            if (Efeitos.Sombra != null)
            {
                shadow = new GameObject("Sombra").AddComponent<SpriteRenderer>();
                shadow.sprite = Efeitos.Sombra;
                shadow.sortingOrder = 6;
                shadow.transform.position = new Vector3(transform.position.x, floor + 0.05f, 0f);
                shadow.transform.SetParent(transform, true);
            }
            box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.6f * scale / 2f, 0.8f * scale / 2f);
            box.enabled = false;
            gameObject.AddComponent<Hazard>().damage = 1;
            var rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (shadow != null)
            {
                shadow.transform.position = new Vector3(transform.position.x, floor + 0.05f, 0f);
                float k = Mathf.Clamp01(t / warn);
                shadow.transform.localScale = new Vector3(0.6f + k * 1.4f, 2f, 1f);
            }
            if (t < warn) return;
            body.enabled = true;
            box.enabled = true;
            speed += 30f * Time.deltaTime;
            transform.position += Vector3.down * (speed * Time.deltaTime);
            if (transform.position.y <= floor + 0.2f)
            {
                Efeitos.Respingo(new Vector2(transform.position.x, floor), 2f);
                AudioManager.Play(Sfx.Break);
                CameraFollow.Shake(0.06f, 0.08f);
                Destroy(gameObject);
            }
        }
    }
}
