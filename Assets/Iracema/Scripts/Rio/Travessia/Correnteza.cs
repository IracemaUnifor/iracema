using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Correnteza no fundo do rio: enquanto a Iracema está dentro, a água a empurra para um lado.
    /// Riscos de espuma correm na direção do empurrão para mostrar onde a corrente passa.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Correnteza : MonoBehaviour
    {
        public Vector2 push = new Vector2(-3f, 0f);
        public Sprite streak;

        BoxCollider2D box;
        float clock;

        void Awake() => box = GetComponent<BoxCollider2D>();

        void OnTriggerStay2D(Collider2D other)
        {
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p == null || p.IsDead) return;
            var rb = p.GetComponent<Rigidbody2D>();
            // somado à posição: o controle da Iracema reescreve a velocidade horizontal todo quadro
            rb.position += push * Time.fixedDeltaTime;
        }

        void Update()
        {
            if (streak == null) return;
            clock += Time.deltaTime * 6f;
            var b = box.bounds;
            while (clock >= 1f)
            {
                clock -= 1f;
                var at = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
                var a = AnimSprite.Spawn(new[] { streak }, at, 2.5f, 1f, 12);
                a.loop = true;
                a.lifetime = 0.9f;
                a.velocity = push * 1.6f;
                a.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(push.y, push.x) * Mathf.Rad2Deg);
                a.Renderer.color = new Color(0.85f, 0.95f, 1f, 0.55f);
            }
        }
    }
}
