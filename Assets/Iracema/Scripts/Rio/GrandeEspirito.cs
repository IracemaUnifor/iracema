using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Grande Espírito do Rio (quadros 24_5 a 24_7), chefe da Fase 2. Paira diante da cachoeira e
    /// alterna três provas: rajada de orbes mirada, muralha de água com uma brecha e redemoinho.
    /// Abaixo da metade da vida fica mais rápido e a muralha vem dobrada.
    /// </summary>
    public class GrandeEspirito : RioEnemy
    {
        public float homeX = 6.4f;
        public Sprite[] orbFrames;
        public Sprite[] whirlFrames;
        public Transform projectiles;
        public SpriteRenderer glow;

        enum Prova { Rajada, Muralha, Redemoinho }

        float timer, enter;
        int round, shotsLeft;
        float shotTimer;
        Prova current;

        bool Furious => Health <= maxHealth / 2;
        float MidY => Rio.Bounds.center.y + 0.2f;

        void Start()
        {
            transform.position = new Vector3(12f, MidY, 0f);
            vulnerable = false;
            ChangeState(EnemyState.Parado);
        }

        protected override void Step(float dt)
        {
            timer += dt;
            var pos = transform.position;
            Facing = -1;
            if (glow != null)
            {
                glow.sortingOrder = Rio.SortFor(pos.y) - 1;
                float pulse = 0.45f + Mathf.Sin(T * 3f) * 0.12f;
                glow.color = new Color(0.55f, 0.95f, 1f, Furious ? pulse + 0.15f : pulse);
            }

            if (State == EnemyState.Parado)
            {
                enter += dt;
                pos.x = Mathf.Lerp(12f, homeX, Mathf.SmoothStep(0f, 1f, enter / 2f));
                pos.y = MidY + Mathf.Sin(T * 1.2f) * 0.5f;
                transform.position = pos;
                if (enter >= 2f)
                {
                    vulnerable = true;
                    if (contact != null) contact.active = true;
                    ChangeState(EnemyState.Patrulha);
                    timer = 0f;
                }
                return;
            }

            pos.x = homeX + Mathf.Sin(T * 0.7f) * 0.6f;
            pos.y = MidY + Mathf.Sin(T * 1.2f) * 0.9f;
            transform.position = pos;

            switch (State)
            {
                case EnemyState.Patrulha:
                    if (timer >= (Furious ? 1.1f : 1.8f))
                    {
                        current = (Prova)(round++ % 3);
                        ShowAlert(true);
                        ChangeState(EnemyState.Alerta);
                        timer = 0f;
                    }
                    break;

                case EnemyState.Alerta:
                    if (timer >= 0.6f)
                    {
                        ShowAlert(false);
                        shotsLeft = current == Prova.Rajada ? (Furious ? 4 : 3) : current == Prova.Muralha ? (Furious ? 2 : 1) : 1;
                        shotTimer = 0f;
                        ChangeState(EnemyState.Ataque);
                        timer = 0f;
                    }
                    break;

                case EnemyState.Ataque:
                    shotTimer -= dt;
                    if (shotTimer <= 0f && shotsLeft > 0)
                    {
                        shotsLeft--;
                        switch (current)
                        {
                            case Prova.Rajada: Rajada(); shotTimer = Furious ? 0.45f : 0.6f; break;
                            case Prova.Muralha: Muralha(); shotTimer = 1.6f; break;
                            case Prova.Redemoinho: Redemoinho(); shotTimer = 0.5f; break;
                        }
                    }
                    if (shotsLeft == 0 && shotTimer <= 0f)
                    {
                        ChangeState(EnemyState.Patrulha);
                        timer = 0f;
                    }
                    break;
            }
        }

        Vector2 Mouth => (Vector2)transform.position + new Vector2(-1.8f, 1.4f);

        RioProjectile Orb(Vector2 from, Vector2 velocity)
        {
            var o = RioProjectile.Spawn(orbFrames[0], from, velocity, 1, false, 2.4f, projectiles);
            o.frames = orbFrames;
            o.lifetime = 6f;
            o.radius = 0.25f;
            return o;
        }

        void Rajada()
        {
            var from = Mouth;
            var aim = CanoaPos + Vector2.up * 0.9f - from;
            float a0 = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            foreach (var a in new[] { -10f, 0f, 10f })
                Orb(from, (Vector2)(Quaternion.Euler(0f, 0f, a0 + a) * Vector3.right) * 7f);
            AudioManager.Play(Sfx.Hit);
        }

        /// <summary>Uma coluna de orbes cobrindo a altura do rio, com uma brecha na faixa sorteada.</summary>
        void Muralha()
        {
            int gap = Random.Range(0, 4);
            for (int lane = 0; lane < 4; lane++)
            {
                if (lane == gap) continue;
                float y = Rio.Lane(lane);
                Orb(new Vector2(11f, y + 0.5f), new Vector2(-5.5f, 0f));
                Orb(new Vector2(11f, y + 1.2f), new Vector2(-5.5f, 0f));
            }
            AudioManager.Play(Sfx.Roar);
        }

        void Redemoinho()
        {
            var go = new GameObject("Redemoinho do Espirito");
            go.transform.SetParent(projectiles, true);
            go.transform.position = new Vector3(10.5f, CanoaPos.y, 0f);
            go.transform.localScale = Vector3.one * 3.4f;
            go.AddComponent<SpriteRenderer>().sprite = whirlFrames[0];
            var r = go.AddComponent<Redemoinho>();
            r.frames = whirlFrames;
            r.pullStrength = Furious ? 5.5f : 4.5f;
            go.AddComponent<RioDrift>().extraSpeed = 2f;
        }
    }
}
