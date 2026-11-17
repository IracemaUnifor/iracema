using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Onça da Mata — vilã da Fase 1. Fica Parada até a arena começar; então:
    /// Alerta (rugido) → Patrulha (persegue a Iracema pelo grafo da arena com A*, pulando entre
    /// plataformas) → Ataque (bote em arco parabólico) → Recuperando → Patrulha...
    /// Abaixo da metade da vida entra em fúria: mais rápida, descansa menos e dá botes seguidos.
    /// Quadros (<see cref="EnemyBase.frames"/>): 0-3 correndo, 4 parada, 5 rugido, 6 agachada, 7 saltando.
    /// </summary>
    public class Onca : EnemyBase, IArenaBoss
    {
        [Header("Onça")]
        public LevelGraph graph;
        public float runSpeed = 4.2f;
        public float pounceRange = 5.5f;
        public float pounceApex = 1.4f;
        public float pounceCooldown = 1.6f;
        public float recoverTime = 0.75f;
        public float roarTime = 1.1f;
        [Tooltip("Fração da vida em que a onça entra em fúria (fase 2).")]
        public float enrageAt = 0.5f;

        public bool Enraged { get; private set; }
        public bool Active => State != EnemyState.Parado;
        public string displayName = "ONÇA DA MATA";

        BoxCollider2D col;
        List<int> path = new List<int>();
        int targetIndex;
        float repath, cooldown, bob;
        bool airborne;
        float airTime;

        float Speed => runSpeed * (Enraged ? 1.4f : 1f);
        float Gravity => Physics2D.gravity.y * rb.gravityScale;

        protected override void Awake()
        {
            base.Awake();
            col = GetComponent<BoxCollider2D>();
            artFacesRight = true;
        }

        /// <summary>Começa a luta (chamado pela arena depois do diálogo).</summary>
        public void Activate()
        {
            if (State == EnemyState.Parado) ChangeState(EnemyState.Alerta);
        }

        /// <summary>Volta ao início (a Iracema caiu durante a luta).</summary>
        public void ResetFight(Vector2 position)
        {
            Health = maxHealth;
            Enraged = false;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            ChangeState(EnemyState.Parado);
        }

        protected override bool CanBeHit => State != EnemyState.Parado;

        bool Grounded
        {
            get
            {
                var b = col.bounds;
                return Physics2D.BoxCast(new Vector2(b.center.x, b.min.y + 0.1f), new Vector2(b.size.x * 0.8f, 0.1f),
                                         0f, Vector2.down, 0.15f, Layers.GroundMask).collider != null
                       && rb.linearVelocity.y <= 0.1f;
            }
        }

        protected override void Tick()
        {
            cooldown -= Time.deltaTime;
            bool grounded = Grounded;

            switch (State)
            {
                case EnemyState.Parado:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    break;

                case EnemyState.Alerta:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    FacePlayer();
                    if (StateTime >= roarTime) ChangeState(EnemyState.Patrulha);
                    break;

                case EnemyState.Patrulha:
                    Chase(grounded);
                    break;

                case EnemyState.Ataque:
                    airTime += Time.deltaTime;
                    if (grounded && airTime > 0.15f)
                    {
                        rb.linearVelocity = Vector2.zero;
                        CameraFollow.Shake(0.12f, 0.08f);
                        ChangeState(EnemyState.Recuperando);
                    }
                    break;

                case EnemyState.Recuperando:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (StateTime >= recoverTime * (Enraged ? 0.5f : 1f)) ChangeState(EnemyState.Patrulha);
                    break;

                case EnemyState.Dano:
                    if (StateTime >= 0.2f) ChangeState(EnemyState.Patrulha);
                    break;
            }

            Animate(grounded);
        }

        void Chase(bool grounded)
        {
            if (Player == null || Player.IsDead)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (airborne)
            {
                airTime += Time.deltaTime;
                if (grounded && airTime > 0.15f) airborne = false;
                else return;
            }

            Vector2 me = transform.position, target = Player.transform.position;

            // bote quando a Iracema está perto e mais ou menos na mesma altura
            if (grounded && cooldown <= 0f && Mathf.Abs(target.y - me.y) < 1.5f
                && Mathf.Abs(target.x - me.x) < pounceRange)
            {
                Pounce(target);
                return;
            }

            // A* pelo grafo da arena
            repath -= Time.deltaTime;
            if (repath <= 0f && graph != null)
            {
                repath = 0.35f;
                path = graph.FindPath(graph.Nearest(me), graph.Nearest(target));
                targetIndex = 0;
            }

            Vector2 goal = target;
            bool jump = false;
            if (graph != null && path.Count > 0)
            {
                // pula nós já alcançados
                while (targetIndex < path.Count - 1 && Reached(graph.nodes[path[targetIndex]])) targetIndex++;
                goal = graph.nodes[path[targetIndex]];
                if (targetIndex > 0) jump = graph.IsJump(path[targetIndex - 1], path[targetIndex]);
                if (targetIndex == path.Count - 1 && Reached(goal)) goal = target; // mesmo trecho: vai direto
            }

            Facing = goal.x >= me.x ? 1 : -1;
            if (jump && grounded && Mathf.Abs(goal.y - me.y) > 0.4f)
            {
                rb.linearVelocity = Ballistics.LaunchVelocity(me, goal + Vector2.up * 0.1f, Gravity, 0.8f);
                airborne = true;
                airTime = 0f;
                return;
            }
            rb.linearVelocity = new Vector2(Mathf.Abs(goal.x - me.x) < 0.15f ? 0f : Facing * Speed, rb.linearVelocity.y);
        }

        protected override void OnStateChanged(EnemyState from, EnemyState to)
        {
            if (to == EnemyState.Alerta)
            {
                AudioManager.Play(Sfx.Roar);
                CameraFollow.Shake(0.35f, 0.15f);
            }
            if (to != EnemyState.Patrulha) airborne = false;
        }

        bool Reached(Vector2 node) =>
            Mathf.Abs(node.x - transform.position.x) < 0.5f && Mathf.Abs(node.y - transform.position.y) < 0.8f;

        void Pounce(Vector2 target)
        {
            FacePlayer();
            // mira um pouco além da Iracema para passar por ela se ela não reagir
            var land = new Vector2(target.x + Facing * 0.8f, transform.position.y);
            rb.linearVelocity = Ballistics.LaunchVelocity(transform.position, land, Gravity, pounceApex);
            airTime = 0f;
            cooldown = pounceCooldown * (Enraged ? 0.55f : 1f);
            AudioManager.Play(Sfx.Spear);
            ChangeState(EnemyState.Ataque);
        }

        void Animate(bool grounded)
        {
            if (body == null) return;
            if (HasFrames) ShowFrame(FrameFor(grounded));
            else Squash(grounded);
            if (Enraged && State != EnemyState.Morto && body.color == Color.white)
                body.color = new Color(1f, 0.8f, 0.75f);
        }

        int FrameFor(bool grounded)
        {
            switch (State)
            {
                case EnemyState.Parado: return 4;
                case EnemyState.Alerta: return 5;
                case EnemyState.Ataque: return grounded && airTime < 0.05f ? 6 : 7;
                case EnemyState.Recuperando:
                case EnemyState.Dano: return 6;
                case EnemyState.Patrulha:
                    if (!grounded) return 7;
                    if (Mathf.Abs(rb.linearVelocity.x) < 0.1f) return 4;
                    bob += Time.deltaTime * 10f * (Enraged ? 1.4f : 1f);
                    return (int)bob % 4;
                default: return 4;
            }
        }

        /// <summary>Sem quadros: estica e achata o desenho único conforme o estado.</summary>
        void Squash(bool grounded)
        {
            float sx = 1f, sy = 1f;
            switch (State)
            {
                case EnemyState.Alerta:
                    sy = 1f + Mathf.Sin(StateTime * 30f) * 0.04f;
                    break;
                case EnemyState.Patrulha when grounded && Mathf.Abs(rb.linearVelocity.x) > 0.1f:
                    bob += Time.deltaTime * 16f;
                    sy = 1f + Mathf.Sin(bob) * 0.05f;
                    sx = 1f - Mathf.Sin(bob) * 0.03f;
                    break;
                case EnemyState.Ataque:
                    sx = 1.15f; sy = 0.88f;
                    break;
                case EnemyState.Recuperando:
                    sy = 0.94f;
                    break;
            }
            body.transform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, 1f);
        }

        protected override void OnHurt()
        {
            if (!Enraged && Health <= maxHealth * enrageAt)
            {
                Enraged = true;
                ChangeState(EnemyState.Alerta); // ruge de novo
                return;
            }
            if (State == EnemyState.Recuperando || State == EnemyState.Patrulha) ChangeState(EnemyState.Dano);
        }
    }
}
