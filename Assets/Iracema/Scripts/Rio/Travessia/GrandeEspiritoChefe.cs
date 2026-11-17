using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Grande Espírito do Rio (quadros 24_5 e 24_6), chefe da Fase 2. Paira diante da cachoeira e
    /// alterna três provas: rajada de água mirada, chuva de gotas sobre a arena e um mergulho em
    /// voo rasante. Depois de cada prova desce um pouco e fica ao alcance da lança.
    /// </summary>
    public class GrandeEspiritoChefe : ChefeDoRio
    {
        [Tooltip("Arena: x mínimo e máximo, altura do voo e do chão.")]
        public float minX = -8f, maxX = 8f, flyY = 4f, groundY = 0f;
        public SpriteRenderer glow;

        int round, shots;
        float targetX, shotClock;
        Vector2 diveFrom;

        protected override void Act()
        {
            var pos = (Vector2)transform.position;
            if (glow != null) glow.color = new Color(0.6f, 0.95f, 1f, (Furious ? 0.6f : 0.45f) + Mathf.Sin(Time.time * 3f) * 0.1f);

            switch (State)
            {
                case EnemyState.Patrulha: // escolhe um lado e voa até lá
                    if (timer < Time.deltaTime * 1.5f) targetX = Random.value < 0.5f ? minX + 2f : maxX - 2f;
                    pos = Vector2.MoveTowards(pos, new Vector2(targetX, flyY + Mathf.Sin(Time.time * 2f) * 0.4f), 5f * Time.deltaTime);
                    Facing = PlayerPos.x >= pos.x ? 1 : -1;
                    transform.position = pos;
                    if (timer >= 1.2f)
                    {
                        round++;
                        shots = 0;
                        shotClock = 0f;
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta:
                    transform.position = pos + new Vector2(Mathf.Sin(timer * 50f) * 0.04f, 0f);
                    if (timer >= 0.6f)
                    {
                        diveFrom = pos;
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    switch (round % 3)
                    {
                        case 1: Rajada(); break;
                        case 2: Chuva(); break;
                        default: Rasante(); break;
                    }
                    break;

                case EnemyState.Recuperando: // desce e fica ao alcance
                    pos = Vector2.MoveTowards(pos, new Vector2(pos.x, groundY + 1.2f), 6f * Time.deltaTime);
                    transform.position = pos;
                    if (timer >= (Furious ? 1.4f : 2.2f)) Go(EnemyState.Patrulha);
                    break;
            }
        }

        Vector2 Mouth => (Vector2)transform.position + new Vector2(Facing * 1.6f, 1.6f);

        void Rajada()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Furious ? 0.35f : 0.5f;
            var dir = (PlayerPos - Mouth).normalized;
            float a0 = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            foreach (var a in Furious ? new[] { -18f, -6f, 6f, 18f } : new[] { -12f, 0f, 12f })
                Shoot(Mouth, (Vector2)(Quaternion.Euler(0f, 0f, a0 + a) * Vector3.right) * 7f, 0f);
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 3) Go(EnemyState.Recuperando);
        }

        void Chuva()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = 0.18f;
            float x = Random.Range(minX + 0.5f, maxX - 0.5f);
            Shoot(new Vector2(x, flyY + 4f), new Vector2(0f, -2f), 1.2f, 1.8f);
            if (++shots >= (Furious ? 16 : 11)) Go(EnemyState.Recuperando);
        }

        void Rasante()
        {
            // atravessa a arena na altura da Iracema e volta ao alto
            float u = Mathf.Clamp01(timer / 1.8f);
            float endX = diveFrom.x < (minX + maxX) / 2f ? maxX - 1f : minX + 1f;
            float y = Mathf.Lerp(diveFrom.y, groundY + 0.3f, Mathf.Sin(Mathf.PI * u));
            transform.position = new Vector2(Mathf.Lerp(diveFrom.x, endX, u), y);
            Facing = endX > diveFrom.x ? 1 : -1;
            if (u >= 1f) Go(EnemyState.Recuperando);
        }
    }
}
