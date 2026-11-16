using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Jacaré Gigante (quadro 24): "surge do nada no trecho mais difícil da fase".
    /// Persegue a canoa por trás, colado na margem esquerda da tela (morde quem fica para trás),
    /// mergulha e reaparece à frente com a boca aberta: é aí que a lança acerta. Depois avança
    /// rio acima pela faixa da Iracema. Com menos da metade da vida, avança duas vezes seguidas.
    /// </summary>
    public class JacareGigante : RioEnemy
    {
        [Tooltip("Onde ele espera atrás da canoa (borda esquerda da tela).")]
        public float chaseX = -8.6f;
        public float frontX = 7f;
        public float chaseSeconds = 4.5f;
        public float dashSpeed = 11f;
        public SpriteRenderer ripple;

        enum Phase { Chegando, Persegue, Mergulha, Surge, BocaAberta, Investida }

        Phase phase;
        float timer, laneY;
        int dashesLeft;

        bool Furious => Health <= maxHealth / 2;

        void Start()
        {
            transform.position = new Vector3(-12f, CanoaPos.y, 0f);
            Go(Phase.Chegando);
        }

        void Go(Phase p)
        {
            phase = p;
            timer = 0f;
            vulnerable = p == Phase.Surge || p == Phase.BocaAberta || p == Phase.Investida;
            if (contact != null)
            {
                contact.active = p == Phase.Persegue || p == Phase.Investida;
                contact.damage = p == Phase.Investida ? 2 : 1;
            }
            if (ripple != null) ripple.enabled = p == Phase.Surge;
            if (p != Phase.Mergulha && p != Phase.Surge) SetAlpha(1f);
            ShowAlert(p == Phase.Surge);
            ChangeState(p switch
            {
                Phase.Persegue => EnemyState.Patrulha,
                Phase.Surge => EnemyState.Alerta,
                Phase.BocaAberta => EnemyState.Alerta,
                Phase.Investida => EnemyState.Ataque,
                Phase.Mergulha => EnemyState.Recuperando,
                _ => EnemyState.Parado,
            });
        }

        protected override void Step(float dt)
        {
            timer += dt;
            var pos = transform.position;
            var c = CanoaPos;

            switch (phase)
            {
                case Phase.Chegando:
                    Facing = 1;
                    pos.x = Mathf.MoveTowards(pos.x, chaseX, 5f * dt);
                    pos.y = Mathf.MoveTowards(pos.y, c.y, 1.5f * dt);
                    if (pos.x <= chaseX + 0.01f) Go(Phase.Persegue);
                    break;

                case Phase.Persegue:
                    Facing = 1;
                    // segue a faixa da canoa com atraso e dá botes curtos para a frente
                    pos.y = Mathf.MoveTowards(pos.y, c.y, 1.4f * dt);
                    pos.x = chaseX + Mathf.Max(0f, Mathf.Sin(timer * 2.2f)) * 1.1f;
                    if (timer >= (Furious ? chaseSeconds * 0.6f : chaseSeconds)) Go(Phase.Mergulha);
                    break;

                case Phase.Mergulha:
                    pos.y -= 1.2f * dt;
                    SetAlpha(1f - timer / 0.6f);
                    if (timer >= 0.6f)
                    {
                        laneY = Mathf.Clamp(c.y, Rio.Bounds.yMin, Rio.Bounds.yMax);
                        pos = new Vector3(frontX, laneY, 0f);
                        dashesLeft = Furious ? 2 : 1;
                        Go(Phase.Surge);
                    }
                    break;

                case Phase.Surge: // a água borbulha à frente: "!"
                    Facing = -1;
                    SetAlpha(Mathf.Clamp01(timer / 0.5f));
                    pos.y = Mathf.MoveTowards(pos.y, c.y, 1f * dt);
                    if (timer >= 0.9f) Go(Phase.BocaAberta);
                    break;

                case Phase.BocaAberta:
                    Facing = -1;
                    pos.x = frontX + Mathf.Sin(timer * 30f) * 0.03f;
                    if (timer >= (Furious ? 0.9f : 1.4f))
                    {
                        laneY = pos.y;
                        AudioManager.Play(Sfx.Roar);
                        Go(Phase.Investida);
                    }
                    break;

                case Phase.Investida:
                    Facing = -1;
                    pos.x -= dashSpeed * dt;
                    pos.y = laneY;
                    if (pos.x < -12f)
                    {
                        dashesLeft--;
                        if (dashesLeft > 0)
                        {
                            pos = new Vector3(frontX + 3f, Mathf.Clamp(c.y, Rio.Bounds.yMin, Rio.Bounds.yMax), 0f);
                            Go(Phase.Surge);
                        }
                        else
                        {
                            pos = new Vector3(-12f, c.y, 0f);
                            Go(Phase.Chegando);
                        }
                    }
                    break;
            }
            transform.position = pos;
            if (ripple != null && ripple.enabled) ripple.sortingOrder = Rio.SortFor(pos.y) - 4;
        }

        void SetAlpha(float a)
        {
            if (body != null) body.color = new Color(1f, 1f, 1f, a);
        }
    }
}
