using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Projétil simples. Flecha: linha reta (sem gravidade). Veneno da cobra: arco
    /// parabólico (com gravidade). Some ao bater no chão/parede ou depois de <see cref="lifetime"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public int damage = 1;
        public float lifetime = 2.5f;
        public bool fromPlayer = true;
        /// <summary>Gira o sprite para apontar na direção do movimento.</summary>
        public bool alignToVelocity = true;
        /// <summary>Giro em graus/s (faca e tocha arremessadas). Ignora alignToVelocity.</summary>
        public float spin;
        /// <summary>Chamado onde o projétil se desfez (chão ou alvo): a tocha vira fogo.</summary>
        public System.Action<Vector2> Impact;

        Rigidbody2D rb;
        bool spent;

        public static Projectile Spawn(Sprite sprite, Vector2 position, Vector2 velocity, bool fromPlayer,
                                       int damage, float gravityScale, Vector2 colliderSize, float pixelsScale = 1f)
        {
            var go = new GameObject(fromPlayer ? "Flecha" : "Veneno")
            {
                layer = fromPlayer ? Layers.PlayerAttack : Layers.EnemyAttack
            };
            go.transform.position = position;
            go.transform.localScale = Vector3.one * pixelsScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 20;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravityScale;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.linearVelocity = velocity;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = colliderSize / Mathf.Max(0.01f, pixelsScale);

            var p = go.AddComponent<Projectile>();
            p.fromPlayer = fromPlayer;
            p.damage = damage;
            return p;
        }

        void Awake() => rb = GetComponent<Rigidbody2D>();

        void Start() => Destroy(gameObject, lifetime);

        void Update()
        {
            if (spin != 0f) transform.Rotate(0f, 0f, spin * Time.deltaTime);
            else if (alignToVelocity && rb.linearVelocity.sqrMagnitude > 0.01f)
            {
                var v = rb.linearVelocity;
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent) return;
            if (other.gameObject.layer == Layers.Ground && !other.isTrigger)
            {
                // plataformas de mão única não bloqueiam projéteis
                if (other.GetComponent<PlatformEffector2D>() != null) return;
                Spend();
                return;
            }

            if (fromPlayer)
            {
                var d = other.GetComponentInParent<IDamageable>();
                if (d == null) return;
                d.TakeHit(damage, transform.position - (Vector3)rb.linearVelocity.normalized);
                Spend();
            }
            else
            {
                var player = other.GetComponentInParent<IracemaCombat>();
                if (player == null) return;
                player.Hurt(damage, transform.position);
                Spend();
            }
        }

        void Spend()
        {
            spent = true;
            Impact?.Invoke(transform.position);
            Destroy(gameObject);
        }
    }
}
