using UnityEngine;

namespace Iracema
{
    public enum PickupKind { Seiva, Fruto, Concha, Subarma }

    /// <summary>
    /// Item coletável: Seiva (munição das subarmas), Fruto (cura), Concha (pontuação) ou Subarma.
    /// Coleta por proximidade (não depende de colisão). Flutua de leve no lugar.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind = PickupKind.Seiva;
        public int amount = 1;
        public Subweapon subweapon = Subweapon.Arco;
        public float radius = 0.75f;
        public bool bob = true;
        [TextArea] public string message;

        /// <summary>Sprites usados pelas recompensas que os inimigos soltam (definidos pela fase).</summary>
        public static Sprite SeivaSprite, ConchaSprite;

        /// <summary>Escala dos itens pequenos gerados (Seiva, fruto, concha) e das subarmas no chão.</summary>
        public const float ItemScale = 1.3f, SubweaponScale = 1.8f;

        Vector3 start;
        float phase;
        float armDelay;

        void Start()
        {
            start = transform.position;
            phase = Random.value * 6f;
        }

        void Update()
        {
            armDelay -= Time.deltaTime;
            if (bob && GetComponent<Rigidbody2D>() == null)
                transform.position = start + Vector3.up * (Mathf.Sin(Time.time * 3f + phase) * 0.08f);

            var p = IracemaCombat.Instance;
            if (p == null || p.IsDead || armDelay > 0f) return;
            var center = (Vector2)p.transform.position + Vector2.up * 0.9f;
            if (Mathf.Abs(center.x - transform.position.x) < radius + 0.3f
                && Mathf.Abs(center.y - transform.position.y) < radius + 0.9f)
                Collect();
        }

        void Collect()
        {
            switch (kind)
            {
                case PickupKind.Seiva: RunState.AddSeiva(amount); break;
                case PickupKind.Fruto: RunState.Heal(amount); break;
                case PickupKind.Concha: RunState.AddConchas(amount); break;
                case PickupKind.Subarma: RunState.Collect(subweapon); break;
            }
            AudioManager.Play(Sfx.Pickup);
            if (!string.IsNullOrEmpty(message)) Hud.ShowHint(message, 4f);
            Destroy(gameObject);
        }

        /// <summary>Solta Seiva e conchas que pulam para os lados (inimigos e quebráveis).</summary>
        public static void SpawnDrops(Vector3 at, int seiva, int conchas)
        {
            // escala 1,3 (sprites de 32 px/unidade): Seiva/concha com ~0,5 m, bem visíveis ao lado da Iracema (~1,6 m)
            for (int i = 0; i < seiva; i++) Drop(at, PickupKind.Seiva, 1, SeivaSprite, ItemScale);
            if (conchas > 0) Drop(at, PickupKind.Concha, conchas, ConchaSprite, ItemScale);
        }

        static void Drop(Vector3 at, PickupKind kind, int amount, Sprite sprite, float scale)
        {
            if (sprite == null) return;
            var go = new GameObject(kind.ToString()) { layer = Layers.Pickup };
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 15;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.5f;
            rb.freezeRotation = true;
            rb.linearVelocity = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(5f, 7f));
            var col = go.AddComponent<BoxCollider2D>();
            col.size = sprite.bounds.size * 0.8f;
            var p = go.AddComponent<Pickup>();
            p.kind = kind;
            p.amount = amount;
            p.armDelay = 0.35f;
            Destroy(go, 12f);
        }
    }
}
