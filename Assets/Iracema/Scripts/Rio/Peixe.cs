using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Peixe que salta da água em arco por cima da canoa (quadro 23: "peixes que surgem em grupos").
    /// Fere ao encostar; um golpe derruba e solta Seiva.
    /// </summary>
    public class Peixe : RioEnemy
    {
        public Vector2 velocity = new Vector2(-4f, 8f);
        public float gravity = 9f;

        protected override void Step(float dt)
        {
            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt) + Vector3.left * (Rio.Speed * 0.5f * dt);
            Facing = velocity.x < 0f ? -1 : 1;
            if (body != null) body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg * -Facing);
            // no ar: acerta pela altura da tela (o corpo da Iracema), não pela linha d'água
            var c = Canoa.Instance;
            if (c != null && c.Overlaps(transform.position, 0.3f)) c.Hurt(1, transform.position);
            if (transform.position.y < Rio.Bounds.yMin - 1.5f && velocity.y < 0f) Destroy(gameObject);
        }

        protected override void Die()
        {
            RunState.AddSeiva(1);
            base.Die();
        }
    }
}
