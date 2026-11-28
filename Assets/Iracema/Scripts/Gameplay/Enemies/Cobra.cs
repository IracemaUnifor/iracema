using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Cobra da mata (inimigo natural). Estados:
    /// Patrulha (vai e volta) → Alerta (vê a Iracema, ergue o corpo) → Ataque (bote rápido para a frente
    /// ou, se for cuspideira, cospe veneno em arco) → Recuperando → Patrulha.
    /// Quadros (<see cref="EnemyBase.frames"/>): 0-3 parada balançando, 4 recolhida para o bote,
    /// 5 boca aberta, 6 bote esticado, 7 voltando.
    /// </summary>
    public class Cobra : EnemyBase
    {
        [Header("Cobra")]
        public float patrolSpeed = 1.2f;
        [Tooltip("Distância máxima, para cada lado, a partir do ponto inicial.")]
        public float patrolRange = 2.5f;
        public float sightRange = 5f;
        public float alertTime = 0.45f;
        public float strikeSpeed = 9f;
        public float strikeTime = 0.22f;
        public float recoverTime = 0.8f;

        [Header("Cuspideira (inimigo distante)")]
        public bool spitter;
        public Sprite venomSprite;
        public float spitRange = 11f;
        public float spitCooldown = 2.2f;

        float homeX;
        float bobPhase;

        protected override void Awake()
        {
            base.Awake();
            homeX = transform.position.x;
            bobPhase = Random.value * 10f;
            ChangeState(spitter ? EnemyState.Parado : EnemyState.Patrulha);
        }

        protected override void Tick()
        {
            float dist = DistanceToPlayer;
            float range = spitter ? spitRange : sightRange;

            switch (State)
            {
                case EnemyState.Parado:
                    Halt();
                    if (dist < range) ChangeState(EnemyState.Alerta);
                    break;

                case EnemyState.Patrulha:
                    float target = homeX + Facing * patrolRange;
                    if ((target - transform.position.x) * Facing <= 0f) Facing = -Facing;
                    rb.linearVelocity = new Vector2(Facing * patrolSpeed, rb.linearVelocity.y);
                    if (dist < range && PlayerInFront()) ChangeState(EnemyState.Alerta);
                    break;

                case EnemyState.Alerta:
                    Halt();
                    FacePlayer();
                    if (dist > range * 1.3f) ChangeState(spitter ? EnemyState.Parado : EnemyState.Patrulha);
                    else if (StateTime >= alertTime) ChangeState(EnemyState.Ataque);
                    break;

                case EnemyState.Ataque:
                    if (spitter)
                    {
                        Spit();
                        ChangeState(EnemyState.Recuperando);
                    }
                    else
                    {
                        rb.linearVelocity = new Vector2(Facing * strikeSpeed, rb.linearVelocity.y);
                        if (StateTime >= strikeTime) ChangeState(EnemyState.Recuperando);
                    }
                    break;

                case EnemyState.Recuperando:
                    Halt();
                    if (StateTime >= (spitter ? spitCooldown : recoverTime))
                        ChangeState(dist < range ? EnemyState.Alerta : spitter ? EnemyState.Parado : EnemyState.Patrulha);
                    break;

                case EnemyState.Dano:
                    if (StateTime >= 0.25f) ChangeState(EnemyState.Alerta);
                    break;
            }

            if (HasFrames) Animate();
            else if (body != null) // sem quadros: vaivém do corpo (ergue mais no alerta)
            {
                bobPhase += Time.deltaTime * (State == EnemyState.Alerta ? 14f : 5f);
                float stretch = State == EnemyState.Alerta ? 1.08f : State == EnemyState.Ataque ? 0.92f : 1f;
                body.transform.localScale = new Vector3(baseScale.x * (2f - stretch),
                    baseScale.y * (stretch + Mathf.Sin(bobPhase) * 0.03f), 1f);
            }
        }

        void Animate()
        {
            int idle = (int)((Time.time + bobPhase) * 6f) % 4;
            switch (State)
            {
                case EnemyState.Alerta:
                case EnemyState.Dano:
                    ShowFrame(4);
                    break;
                case EnemyState.Ataque:
                    ShowFrame(spitter || StateTime < strikeTime * 0.4f ? 5 : 6);
                    break;
                case EnemyState.Recuperando:
                    ShowFrame(spitter ? (StateTime < 0.35f ? 5 : idle) : (StateTime < 0.2f ? 7 : idle));
                    break;
                default:
                    ShowFrame(idle);
                    break;
            }
        }

        bool PlayerInFront() =>
            Player != null && (Player.transform.position.x - transform.position.x) * Facing > -1f;

        void Halt() => rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        void Spit()
        {
            if (Player == null) return;
            var from = (Vector2)transform.position + new Vector2(Facing * 0.4f, 0.85f); // boca da cobra (escala 0,55)
            var to = (Vector2)Player.transform.position + Vector2.up * 0.8f;
            const float gScale = 1.4f;
            var v = Ballistics.LaunchVelocity(from, to, Physics2D.gravity.y * gScale, 1.5f);
            var p = Projectile.Spawn(venomSprite, from, v, false, 1, gScale, new Vector2(0.3f, 0.3f), 3f);
            p.alignToVelocity = false;
            p.lifetime = 4f;
            AudioManager.Play(Sfx.Arrow);
        }

        protected override void OnHurt() => ChangeState(EnemyState.Dano);
    }
}
