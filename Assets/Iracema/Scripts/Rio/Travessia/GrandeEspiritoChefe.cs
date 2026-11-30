using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Grande Espírito do Rio (quadros 24_5 e 24_6), chefe da Fase 2. Paira diante da cachoeira deixando
    /// um rastro de luz e alterna provas; depois de cada uma desce e fica ao alcance da lança.
    ///   Fase 1: rajada mirada, chuva de gotas e voo rasante.
    ///   Fase 2: + gêiseres que sobem sob a Iracema enquanto ele voa; rajadas mais largas.
    ///   Fase 3: + anéis de orbes em espiral; tudo mais rápido.
    /// </summary>
    public class GrandeEspiritoChefe : ChefeDoRio
    {
        [Tooltip("Arena: x mínimo e máximo, altura do voo e do chão.")]
        public float minX = -8f, maxX = 8f, flyY = 4f, groundY = 0f;
        public SpriteRenderer glow;

        int round, shots;
        float targetX, shotClock, geyserClock, trailClock, spin;
        Vector2 diveFrom;

        protected override void Act()
        {
            var pos = (Vector2)transform.position;
            if (glow != null)
            {
                float pulse = Mathf.Sin(Time.time * 3f);
                glow.color = new Color(0.6f, 0.95f, 1f, 0.35f + Phase * 0.1f + pulse * 0.1f);
                glow.transform.localScale = Vector3.one * (7f + pulse * 0.6f + Phase * 0.5f);
            }
            trailClock += Time.deltaTime;
            if (trailClock > 0.06f)
            {
                trailClock = 0f;
                Efeitos.Brilho(pos + new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 2.5f)),
                               new Color(0.6f, 0.95f, 1f, 0.5f), Random.Range(0.6f, 1.2f), 0.6f);
            }

            switch (State)
            {
                case EnemyState.Patrulha: // escolhe um lado e voa até lá
                    if (timer < Time.deltaTime * 1.5f) targetX = Random.value < 0.5f ? minX + 2f : maxX - 2f;
                    pos = Vector2.MoveTowards(pos, new Vector2(targetX, flyY + Mathf.Sin(Time.time * 2f) * 0.4f), (4f + Phase) * Dificuldade.VelocidadeBichos * Time.deltaTime);
                    Facing = PlayerPos.x >= pos.x ? 1 : -1;
                    transform.position = pos;
                    if (Phase >= 2)
                    {
                        geyserClock += Time.deltaTime;
                        if (geyserClock >= (Phase == 3 ? 1.1f : 1.6f) * Dificuldade.IntervaloPerigos)
                        {
                            geyserClock = 0f;
                            Geyser(Mathf.Clamp(PlayerPos.x, minX + 0.5f, maxX - 0.5f), groundY, 6f, 0.75f);
                        }
                    }
                    if (timer >= (Phase == 3 ? 0.8f : 1.2f))
                    {
                        round++;
                        shots = 0;
                        shotClock = 0f;
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta:
                    transform.position = pos + new Vector2(Mathf.Sin(timer * 50f) * 0.04f, 0f);
                    if (timer >= (Phase == 3 ? 0.4f : 0.6f))
                    {
                        diveFrom = pos;
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    int kinds = Phase == 3 ? 4 : 3;
                    switch (round % kinds)
                    {
                        case 1: Rajada(); break;
                        case 2: Chuva(); break;
                        case 3: Espiral(); break;
                        default: Rasante(); break;
                    }
                    break;

                case EnemyState.Recuperando: // desce e fica ao alcance
                    pos = Vector2.MoveTowards(pos, new Vector2(pos.x, groundY + 1.2f), 6f * Time.deltaTime);
                    transform.position = pos;
                    if (timer >= (Phase == 3 ? 1.1f : Phase == 2 ? 1.6f : 2.2f)) Go(EnemyState.Patrulha);
                    break;
            }
        }

        Vector2 Mouth => (Vector2)transform.position + new Vector2(Facing * 1.6f, 1.6f);

        void Rajada()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Phase == 3 ? 0.3f : 0.45f;
            var dir = (PlayerPos - Mouth).normalized;
            float a0 = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var fan = Phase == 1 ? new[] { -12f, 0f, 12f } : new[] { -24f, -12f, 0f, 12f, 24f };
            foreach (var a in fan)
                Shoot(Mouth, (Vector2)(Quaternion.Euler(0f, 0f, a0 + a) * Vector3.right) * (6.5f + Phase * 0.8f), 0f);
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 3) Go(EnemyState.Recuperando);
        }

        void Chuva()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Phase == 3 ? 0.12f : 0.17f;
            float x = Random.Range(minX + 0.5f, maxX - 0.5f);
            Shoot(new Vector2(x, flyY + 4f), new Vector2(0f, -2f), 1.2f, 1.8f);
            if (++shots >= 8 + Phase * 4) Go(EnemyState.Recuperando);
        }

        /// <summary>Anéis de orbes girando (fase 3): cada anel começa um pouco girado em relação ao anterior.</summary>
        void Espiral()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = 0.4f;
            spin += 14f;
            var c = (Vector2)transform.position + Vector2.up * 1.6f;
            for (int i = 0; i < 10; i++)
            {
                float a = (spin + i * 36f) * Mathf.Deg2Rad;
                Shoot(c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.5f, 0f, 2f);
            }
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 5) Go(EnemyState.Recuperando);
        }

        void Rasante()
        {
            // atravessa a arena na altura da Iracema e volta ao alto
            float u = Mathf.Clamp01(timer / (Phase == 3 ? 1.2f : 1.8f));
            float endX = diveFrom.x < (minX + maxX) / 2f ? maxX - 1f : minX + 1f;
            float y = Mathf.Lerp(diveFrom.y, groundY + 0.3f, Mathf.Sin(Mathf.PI * u));
            transform.position = new Vector2(Mathf.Lerp(diveFrom.x, endX, u), y);
            Facing = endX > diveFrom.x ? 1 : -1;
            if (u >= 1f) Go(EnemyState.Recuperando);
        }
    }
}
