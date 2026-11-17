using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Tronco boiando que vai e volta na correnteza (quadro 20, "tronco instável").
    /// Leva junto quem estiver em pé em cima dele.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlataformaMovel : MonoBehaviour
    {
        public Vector2 travel = new Vector2(4f, 0f);
        public float period = 4f;
        [Tooltip("Balanço vertical do tronco na água. Zero: com balanço a Iracema perde o chão por um instante e fica na pose de pulo.")]
        public float bob;

        Rigidbody2D rb;
        BoxCollider2D box;
        Vector2 home;
        float t;
        readonly Collider2D[] hits = new Collider2D[8];
        readonly HashSet<Rigidbody2D> moved = new HashSet<Rigidbody2D>();
        ContactFilter2D filter;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            home = rb.position;
            filter = new ContactFilter2D { useTriggers = false };
        }

        void FixedUpdate()
        {
            t += Time.fixedDeltaTime;
            float k = (1f - Mathf.Cos(t / period * Mathf.PI * 2f)) * 0.5f;
            var target = home + travel * k + Vector2.up * (Mathf.Sin(t * 2.3f) * bob);
            var delta = target - rb.position;

            // Quem está em pé em cima agora (faixa fina logo acima do tronco), e não subindo num pulo.
            // Checado a cada passo: guardar "quem encostou" fazia a Iracema ser arrastada depois de sair.
            var b = box.bounds;
            int n = Physics2D.OverlapBox(new Vector2(b.center.x, b.max.y + 0.06f), new Vector2(b.size.x - 0.1f, 0.12f), 0f, filter, hits);
            moved.Clear();
            for (int i = 0; i < n; i++)
            {
                var other = hits[i].attachedRigidbody;
                if (other == null || other == rb || other.bodyType != RigidbodyType2D.Dynamic) continue;
                if (other.linearVelocity.y > 0.5f || !moved.Add(other)) continue;
                other.position += delta;
                if (other.linearVelocity.y > 0f) other.linearVelocity = new Vector2(other.linearVelocity.x, 0f);
            }
            rb.MovePosition(target);
        }
    }
}
