using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Jacaré Gigante (quadro 24), na entrada da caverna. Anda até a Iracema, treme ("!") e dá um bote
    /// pelo chão. Se o bote acaba na parede, a caverna treme, estalactites despencam e ele fica tonto.
    /// Fase 2: salta sobre a Iracema e, ao cair, solta ondas de choque pelo chão (é preciso pular).
    /// Fase 3: dois botes seguidos, mais rápidos, e salta com mais frequência.
    /// </summary>
    public class JacareChefe : ChefeDoRio
    {
        public float walkSpeed = 1.6f;
        public float dashSpeed = 10f;
        [Tooltip("Paredes da arena (x).")]
        public float minX = -10f, maxX = 10f;
        public float groundY;

        int dashes, round;
        bool leaping, stunned;

        protected override void Act()
        {
            switch (State)
            {
                case EnemyState.Patrulha:
                    Facing = PlayerPos.x >= transform.position.x ? 1 : -1;
                    rb.linearVelocity = new Vector2(Facing * walkSpeed * (Phase == 3 ? 1.6f : 1f) * Dificuldade.VelocidadeBichos, rb.linearVelocity.y);
                    if (timer >= 1.4f || Mathf.Abs(PlayerPos.x - transform.position.x) < 4f)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        round++;
                        leaping = Phase >= 2 && round % (Phase == 3 ? 2 : 3) == 0;
                        dashes = Phase == 3 ? 2 : 1;
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta:
                    Facing = PlayerPos.x >= transform.position.x ? 1 : -1;
                    if (body != null) body.transform.localPosition = new Vector3(Mathf.Sin(timer * 60f) * 0.05f, 0f, 0f);
                    if (timer >= (Phase == 3 ? 0.45f : 0.7f))
                    {
                        if (body != null) body.transform.localPosition = Vector3.zero;
                        AudioManager.Play(Sfx.Roar);
                        if (leaping)
                        {
                            // salto em arco até onde a Iracema está
                            var from = (Vector2)transform.position;
                            var to = new Vector2(Mathf.Clamp(PlayerPos.x, minX + 2f, maxX - 2f), groundY);
                            rb.linearVelocity = Ballistics.LaunchVelocity(from, to, Physics2D.gravity.y * -rb.gravityScale, 3.2f);
                        }
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    if (leaping)
                    {
                        // aterrissou: ondas de choque para os dois lados
                        // pousou: encostando no chão e sem subir (vale também na beirada de uma plataforma);
                        // o limite de tempo evita ficar preso se algo der errado no salto
                        bool onGround = rb.IsTouchingLayers(Layers.GroundMask) && rb.linearVelocity.y <= 0.01f;
                        if ((timer > 0.3f && onGround) || timer > 3f)
                        {
                            rb.linearVelocity = Vector2.zero;
                            Shockwaves();
                            Go(EnemyState.Recuperando);
                        }
                        break;
                    }
                    float speed = dashSpeed * (Phase == 3 ? 1.3f : 1f) * Dificuldade.VelocidadeBichos;
                    rb.linearVelocity = new Vector2(Facing * speed, rb.linearVelocity.y);
                    bool wall = (Facing > 0 && transform.position.x > maxX - 2.2f) || (Facing < 0 && transform.position.x < minX + 2.2f);
                    if (wall)
                    {
                        // bateu na parede: a caverna treme e as estalactites caem
                        rb.linearVelocity = Vector2.zero;
                        CameraFollow.Shake(0.25f, 0.35f);
                        AudioManager.Play(Sfx.Break);
                        if (pedras != null)
                            for (int i = 0; i < 2 + Phase; i++)
                                pedras.Drop(new Vector2(Random.Range(minX + 1.5f, maxX - 1.5f), groundY));
                        stunned = true;
                        Go(EnemyState.Recuperando);
                    }
                    else if (timer >= 1.2f)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        dashes--;
                        Go(dashes > 0 ? EnemyState.Alerta : EnemyState.Recuperando);
                    }
                    break;

                case EnemyState.Recuperando: // cansado (ou tonto depois da parede): a hora da lança
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (stunned && body != null) body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(timer * 8f) * 4f);
                    float rest = stunned ? 2.2f : Phase == 3 ? 0.9f : 1.4f;
                    if (timer >= rest)
                    {
                        stunned = false;
                        if (body != null) body.transform.localRotation = Quaternion.identity;
                        Go(EnemyState.Patrulha);
                    }
                    break;
            }
        }

        void Shockwaves()
        {
            CameraFollow.Shake(0.2f, 0.25f);
            AudioManager.Play(Sfx.Break);
            var sprite = Efeitos.OndaChoque;
            if (sprite == null) return;
            foreach (var dir in new[] { -1f, 1f })
            {
                var a = AnimSprite.Spawn(new[] { sprite }, new Vector2(transform.position.x + dir * 1.5f, groundY + 0.2f), 2.2f, 1f, 16);
                a.loop = true;
                a.fade = false;
                a.lifetime = (maxX - minX) / 7f;
                a.velocity = new Vector2(dir * 7f, 0f);
                a.Renderer.flipX = dir < 0f;
                a.gameObject.layer = Layers.EnemyAttack;
                var box = a.gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(0.35f, 0.25f);
                box.offset = new Vector2(0f, 0.05f);
                var body2 = a.gameObject.AddComponent<Rigidbody2D>();
                body2.bodyType = RigidbodyType2D.Kinematic;
                a.gameObject.AddComponent<Hazard>().damage = 1;
            }
        }
    }
}
