using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Criatura do Rio (quadro 19). Nada em vaivém ondulado à frente da canoa (GDD: "as criaturas
    /// aquáticas se movem em um vaivém ondulado"), cospe água e às vezes avança rio acima pela faixa
    /// da Iracema. Com menos da metade da vida cospe em leque e avança mais vezes.
    /// Máquina de estados: Parado (surgindo) → Patrulha (vaivém) → Alerta ("!") → Ataque → Recuperando.
    /// </summary>
    public class CriaturaDoRio : RioEnemy
    {
        public float homeX = 6.2f;
        public float swimAmplitude = 1.1f;
        public Sprite[] orbFrames;
        public Transform projectiles;

        enum Attack { Cuspe, Investida }

        Attack next;
        float timer, emergeFrom, dashY;
        int attacksDone;

        bool Furious => Health <= maxHealth / 2;
        float MidY => Rio.Bounds.center.y;

        void Start() => BeginEmerge(11.5f);

        void BeginEmerge(float fromX)
        {
            emergeFrom = fromX;
            transform.position = new Vector3(fromX, MidY, 0f);
            vulnerable = false;
            if (contact != null) contact.active = false;
            ChangeState(EnemyState.Parado);
            timer = 0f;
        }

        protected override void Step(float dt)
        {
            timer += dt;
            Facing = -1;
            var pos = transform.position;
            switch (State)
            {
                case EnemyState.Parado: // surge da correnteza
                    pos.x = Mathf.Lerp(emergeFrom, homeX, Mathf.SmoothStep(0f, 1f, timer / 1.2f));
                    pos.y = MidY + Mathf.Sin(T * 1.6f) * 0.4f;
                    if (timer >= 1.2f)
                    {
                        vulnerable = true;
                        if (contact != null) { contact.active = true; contact.damage = 1; }
                        ChangeState(EnemyState.Patrulha);
                        timer = 0f;
                    }
                    break;

                case EnemyState.Patrulha:
                    pos.x = homeX + Mathf.Sin(T * 0.8f) * 1.0f;
                    pos.y = MidY + Mathf.Sin(T * 1.6f) * swimAmplitude;
                    if (timer >= (Furious ? 1.6f : 2.4f))
                    {
                        attacksDone++;
                        next = attacksDone % (Furious ? 2 : 3) == 0 ? Attack.Investida : Attack.Cuspe;
                        ShowAlert(true);
                        ChangeState(EnemyState.Alerta);
                        timer = 0f;
                    }
                    break;

                case EnemyState.Alerta:
                    // treme e, se vai avançar, mira a faixa da canoa
                    pos.x += Mathf.Sin(timer * 60f) * 0.02f;
                    if (next == Attack.Investida) pos.y = Mathf.MoveTowards(pos.y, CanoaPos.y, 2.5f * dt);
                    if (timer >= (next == Attack.Investida ? 0.8f : 0.5f))
                    {
                        ShowAlert(false);
                        if (next == Attack.Cuspe) Spit();
                        else
                        {
                            dashY = pos.y;
                            if (contact != null) contact.damage = 2;
                        }
                        ChangeState(next == Attack.Cuspe ? EnemyState.Recuperando : EnemyState.Ataque);
                        timer = 0f;
                    }
                    break;

                case EnemyState.Ataque: // investida rio acima
                    pos.x -= 10f * dt;
                    pos.y = dashY;
                    if (pos.x < -12f)
                    {
                        if (contact != null) contact.damage = 1;
                        transform.position = pos;
                        BeginEmerge(12f);
                        return;
                    }
                    break;

                case EnemyState.Recuperando:
                    pos.y = MidY + Mathf.Sin(T * 1.6f) * swimAmplitude;
                    if (timer >= 0.6f)
                    {
                        ChangeState(EnemyState.Patrulha);
                        timer = 0f;
                    }
                    break;
            }
            transform.position = pos;
        }

        void Spit()
        {
            var from = (Vector2)transform.position + new Vector2(-1.4f, 1.1f);
            var aim = CanoaPos + Vector2.up * 0.9f - from;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            var angles = Furious ? new[] { -14f, 0f, 14f } : new[] { 0f };
            foreach (var a in angles)
            {
                var v = (Vector2)(Quaternion.Euler(0f, 0f, baseAngle + a) * Vector3.right) * 6.5f;
                var o = RioProjectile.Spawn(orbFrames[0], from, v, 1, false, 2.2f, projectiles);
                o.frames = orbFrames;
                o.lifetime = 4f;
                o.radius = 0.25f;
            }
            AudioManager.Play(Sfx.Hit);
        }
    }
}
