using UnityEngine;
using UnityEngine.InputSystem;

namespace Iracema
{
    /// <summary>
    /// Movimentação da Iracema: andar, pular, agachar, atacar (lança) e dash.
    /// Teclado: ←/→ ou A/D anda (toque duplo corre), Espaço/Z pula (segurar = mais alto), ↓/S agacha,
    /// J/W/C ataca (X fica livre: é "Voltar" nos menus), Shift faz o dash para frente.
    /// Controle: analógico/direcional anda e agacha, A (Sul) pula, X (Oeste) ataca, RT ou B (Leste) dash.
    /// As animações são tocadas por nome direto no Animator (sem transições no controller).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Animator))]
    public class IracemaController : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float jumpSpeed = 11f;
        [Header("Correr (toque duplo na direção)")]
        [SerializeField] float runSpeed = 6f;
        [Tooltip("Tempo máximo entre os dois toques para correr.")]
        [SerializeField] float doubleTapTime = 0.35f;
        [Header("Pulo segurando o botão")]
        [Tooltip("Enquanto segura o pulo (até este tempo), a gravidade cai pela metade: pulo um pouco mais alto.")]
        [SerializeField] float jumpHoldTime = 0.18f;
        [SerializeField, Range(0.2f, 1f)] float jumpHoldGravity = 0.5f;
        [Header("Dash (aperta Shift / RT ou B; segurando, continua correndo)")]
        [SerializeField] float velocidadeDash = 11f;
        [SerializeField] float duracaoDash = 0.32f;
        [SerializeField] float recargaDash = 0.3f;
        [Tooltip("Iframes: o dash inteiro é invulnerável e mais este tempo depois que ele acaba.")]
        [SerializeField] float protecaoAposDash = 0.3f;
        [Tooltip("Tempo para a velocidade do dash virar a de andar/correr (sem tranco ao sair do dash ou ao aterrissar).")]
        [SerializeField] float transicaoDash = 0.16f;
        [Tooltip("Apertar o pulo até este tempo depois do dash ainda conta como dash-pulo.")]
        [SerializeField] float puloAposDash = 0.12f;
        [SerializeField] float ghostInterval = 0.035f;
        [Tooltip("Fração da altura do colisor enquanto agachada.")]
        [SerializeField, Range(0.3f, 1f)] float crouchHeight = 0.6f;

        static readonly int Idle = Animator.StringToHash("Idle_Iracema");
        static readonly int Walk = Animator.StringToHash("Andando_Iracema");
        static readonly int Run = Animator.StringToHash("Correndo_Iracema");
        static readonly int Jump = Animator.StringToHash("Pulando_Iracema");
        static readonly int Crouch = Animator.StringToHash("Agachando_Iracema");
        static readonly int Attack = Animator.StringToHash("Ataque_Lanca_Iracema");
        /// <summary>Criado pelo menu "Iracema > Gerar Fase…" (quadros run_lanca); sem ele usa a corrida.</summary>
        public static readonly int DashState = Animator.StringToHash("Dash_Iracema");
        /// <summary>Combo da lança: golpe 1 = Ataque_Lanca, 2 = cabo da lança em arco para cima, 3 = lança para baixo.</summary>
        public static readonly int Combo2State = Animator.StringToHash("Combo2_Iracema");
        public static readonly int Combo3State = Animator.StringToHash("Combo3_Iracema");

        Rigidbody2D rb;
        CapsuleCollider2D col;
        Animator anim;
        SpriteRenderer sr;
        Vector2 standSize, standOffset;
        ContactFilter2D groundFilter;
        readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        float moveX;
        bool grounded, crouching, attacking, running;
        int lastTapDir;
        bool wasMoving, tapRun;
        float lastTapTime = -1f, jumpHeld, baseGravity;
        int current;
        bool dashing, airDashUsed, dashMomentum;
        float dashLeft, dashCd, ghostT, dashEndTime = -10f;
        int dashDir = 1;
        IracemaCombat combat;
        int comboStep;
        bool comboQueued;

        public bool Grounded => grounded;
        /// <summary>0, 1 ou 2: qual golpe do combo está saindo.</summary>
        public int ComboStep => comboStep;
        public bool Dashing => dashing;
        public bool Crouching => crouching;
        public bool Attacking => attacking;
        public bool Running => running;

        /// <summary>Embaixo d'água (Fase 2): gravidade leve, o pulo vira braçada (também no ar) e ↓ mergulha.</summary>
        public bool Swimming { get; set; }

        /// <summary>
        /// Travada por dano, morte ou cena (usado por IracemaCombat): enquanto verdadeiro,
        /// este script não lê entrada nem mexe em velocidade/animação.
        /// </summary>
        public bool Locked { get; set; }

        /// <summary>1 = olhando para a direita, -1 = esquerda.</summary>
        public int Facing => sr != null && sr.flipX ? -1 : 1;

        public void Face(int dir)
        {
            if (dir != 0) sr.flipX = dir < 0;
        }

        /// <summary>Esquece o estado de ataque/animação (depois de dano, morte ou cena).</summary>
        public void ResetState()
        {
            attacking = false;
            running = tapRun = false;
            dashing = dashMomentum = false;
            comboStep = 0;
            comboQueued = false;
            if (rb != null && baseGravity > 0f) rb.gravityScale = baseGravity;
            current = 0;
            anim.speed = 1f;
            SetCrouch(false);
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<CapsuleCollider2D>();
            anim = GetComponent<Animator>();
            sr = GetComponent<SpriteRenderer>();
            combat = GetComponent<IracemaCombat>();
            rb.freezeRotation = true;
            // Sem atrito: não gruda em paredes nem perde velocidade no chão.
            col.sharedMaterial = new PhysicsMaterial2D("Iracema") { friction = 0f };
            baseGravity = rb.gravityScale;
            standSize = col.size;
            standOffset = col.offset;
            // Chão = qualquer contato com normal apontando para cima (dispensa layer "Ground").
            groundFilter.useNormalAngle = true;
            groundFilter.SetNormalAngle(45f, 135f);
        }

        void Update()
        {
            if (Locked) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            float stick = pad != null ? pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue() : 0f;
            moveX = Mathf.Clamp((kb != null ? (Held(kb.rightArrowKey, kb.dKey) - Held(kb.leftArrowKey, kb.aKey)) : 0f) + stick, -1f, 1f);
            if (Mathf.Abs(moveX) < 0.2f) moveX = 0f;

            bool down = (kb != null && (kb.downArrowKey.isPressed || kb.sKey.isPressed))
                        || (pad != null && (pad.dpad.down.isPressed || pad.leftStick.y.ReadValue() < -0.5f));
            bool jumpPressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame))
                               || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool jumpHeldNow = (kb != null && (kb.spaceKey.isPressed || kb.zKey.isPressed))
                               || (pad != null && pad.buttonSouth.isPressed);
            bool attackPressed = (kb != null && (kb.jKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame
                                                 || kb.cKey.wasPressedThisFrame))
                                 || (pad != null && pad.buttonWest.wasPressedThisFrame);
            bool dashPressed = (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame))
                               || (pad != null && (pad.rightTrigger.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame));
            // Diálogos, pausa e transições desligam a entrada (GameInput.Enabled).
            if (!GameInput.Enabled) { moveX = 0f; down = jumpPressed = jumpHeldNow = attackPressed = dashPressed = false; }

            // Correr: segundo toque na mesma direção logo depois do primeiro, ou Shift segurado
            // (apertar o Shift dá o dash; continuar segurando emenda na corrida). Para ao soltar ou virar.
            int dir = moveX > 0f ? 1 : moveX < 0f ? -1 : 0;
            bool shift = GameInput.Enabled && ((kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed))
                                               || (pad != null && pad.rightTrigger.isPressed));
            if (dir == 0) tapRun = false;
            else if (dir != lastTapDir || !wasMoving)
            {
                tapRun = dir == lastTapDir && Time.time - lastTapTime <= doubleTapTime;
                lastTapDir = dir;
                lastTapTime = Time.time;
            }
            wasMoving = dir != 0;
            running = dir != 0 && (tapRun || shift);

            // Cast curto para baixo: não depende do contato da física, que some por um frame quando o colisor muda de tamanho.
            // Tolerância de 0,15 m/s: em cima de vitória-régia/tronco que sobe, a física empurra a Iracema um
            // pouquinho para cima e ela "perdia o chão" (pose de pulo e pulo que falhava).
            grounded = rb.linearVelocity.y <= 0.15f && rb.Cast(Vector2.down, groundFilter, groundHits, 0.05f) > 0;
            if (grounded)
            {
                airDashUsed = false;
                // aterrissou de um dash-pulo: a velocidade desacelera suave (ver FixedUpdate), sem tranco
                if (!dashing && dashMomentum && rb.linearVelocity.y <= 0.01f) { dashMomentum = false; dashEndTime = Time.time; }
            }
            dashCd -= Time.deltaTime;

            // ---- Dash: impulso reto para frente, sem gravidade, com iframes no começo.
            if (dashing)
            {
                dashLeft -= Time.deltaTime;
                ghostT -= Time.deltaTime;
                if (ghostT <= 0f) { ghostT = ghostInterval; DashGhost.Spawn(sr); }
                if (jumpPressed && grounded)
                {
                    // dash-pulo: o pulo mantém a velocidade do dash até tocar o chão
                    EndDash();
                    dashMomentum = true;
                    rb.linearVelocity = new Vector2(dashDir * velocidadeDash, jumpSpeed);
                    grounded = false;
                    jumpHeld = 0f;
                }
                else if (attackPressed) { EndDash(); StartAttack(); return; }
                else if (dashLeft <= 0f) EndDash();
                else { Play(anim.HasState(0, DashState) ? DashState : Run); return; }
            }
            bool canCancelAttack = attacking && IsAttackState(current) && AttackTime() >= 0.55f;
            if (dashPressed && !Swimming && dashCd <= 0f && (!attacking || canCancelAttack) && (grounded || !airDashUsed))
            {
                StartDash();
                return;
            }
            SetCrouch(grounded && down && !attacking);

            // Combo: apertar de novo durante um golpe guarda o próximo; ele sai quando o atual passa do
            // ponto de encadear. Sem novo toque, o golpe termina e o combo recomeça do golpe 1.
            if (attacking && IsAttackState(current))
            {
                float nt = AttackTime();
                if (attackPressed && comboStep < 2 && nt > 0.12f) comboQueued = true;
                int next = comboStep == 0 ? Combo2State : Combo3State;
                float chainAt = comboStep == 0 ? 0.6f : 0.68f;
                if (comboQueued && comboStep < 2 && nt >= chainAt && anim.HasState(0, next))
                {
                    comboStep++;
                    comboQueued = false;
                    Play(next, true);
                }
                else if (nt >= 1f)
                {
                    attacking = false;
                    comboStep = 0;
                    comboQueued = false;
                }
            }
            if (attackPressed && !attacking) StartAttack();

            if (Swimming)
            {
                if (jumpPressed && !attacking)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed * 0.5f);
                    grounded = false;
                }
                rb.gravityScale = baseGravity * 0.2f;
                float vy = rb.linearVelocity.y;
                vy = down && !grounded ? Mathf.Max(vy - 14f * Time.deltaTime, -3.5f) : Mathf.Max(vy, -2f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
                if (moveX != 0f && !attacking) sr.flipX = moveX < 0f;
                Animate();
                return;
            }

            if (jumpPressed && grounded && !crouching && !attacking)
            {
                // pulou logo depois do dash: conta como dash-pulo (mantém o embalo)
                if (Time.time - dashEndTime < puloAposDash) dashMomentum = true;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
                grounded = false;
                jumpHeld = 0f;
            }
            // Pulo variável: segurando, subida com gravidade menor por um instante.
            bool boosting = jumpHeldNow && !grounded && rb.linearVelocity.y > 0f && jumpHeld < jumpHoldTime;
            if (boosting) jumpHeld += Time.deltaTime;
            else jumpHeld = jumpHoldTime;
            rb.gravityScale = baseGravity * (boosting ? jumpHoldGravity : 1f);

            if (moveX != 0f && !attacking) sr.flipX = moveX < 0f;
            Animate();
        }

        void StartAttack()
        {
            attacking = true;
            comboStep = 0;
            comboQueued = false;
            Play(Attack, true);
        }

        static bool IsAttackState(int s) => s == Attack || s == Combo2State || s == Combo3State;

        /// <summary>Tempo normalizado do golpe atual (0 se o Animator ainda não trocou de estado).</summary>
        float AttackTime()
        {
            var info = anim.GetCurrentAnimatorStateInfo(0);
            return info.shortNameHash == current ? info.normalizedTime : 0f;
        }

        void StartDash()
        {
            attacking = false;
            SetCrouch(false);
            if (moveX != 0f) sr.flipX = moveX < 0f;
            dashDir = Facing;
            dashing = true;
            dashLeft = duracaoDash;
            dashCd = duracaoDash + recargaDash;
            ghostT = 0f;
            if (!grounded) airDashUsed = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashDir * velocidadeDash, 0f);
            if (combat != null) combat.DashGuard(duracaoDash + protecaoAposDash);
            AudioManager.Play(Sfx.Jump);
            Play(anim.HasState(0, DashState) ? DashState : Run, true);
        }

        void EndDash()
        {
            dashing = false;
            rb.gravityScale = baseGravity;
            dashEndTime = Time.time; // a velocidade cai aos poucos no FixedUpdate (transicaoDash)
        }

        void FixedUpdate()
        {
            if (Locked) return;
            if (dashing)
            {
                rb.linearVelocity = new Vector2(dashDir * velocidadeDash, 0f);
                return;
            }
            // Ataque no chão e agachada travam o passo; no ar mantém o controle horizontal.
            bool locked = crouching || (attacking && grounded);
            float speed = dashMomentum ? velocidadeDash : running ? runSpeed : walkSpeed;
            float target = locked ? 0f : moveX * speed;
            float vx = rb.linearVelocity.x;
            if (locked) vx = 0f;
            else if (dashMomentum && !grounded)
                // no ar depois do dash-pulo: solto, plana com o embalo; virando, freia rápido
                vx = Mathf.MoveTowards(vx, target, (moveX == 0f ? 10f : 45f) * Time.fixedDeltaTime);
            else if (Time.time - dashEndTime < transicaoDash)
                // saída do dash / aterrissagem: da velocidade do dash até a de andar/correr, sem degrau
                vx = Mathf.MoveTowards(vx, target, velocidadeDash / Mathf.Max(0.01f, transicaoDash) * Time.fixedDeltaTime);
            else vx = target;
            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
        }

        void Animate()
        {
            if (attacking) return;
            if (!grounded)
            {
                // Escolhe o quadro do pulo pela velocidade: subindo = quadros 2-3, caindo = 4-5.
                float t = Mathf.Lerp(0.25f, 0.7f, Mathf.InverseLerp(jumpSpeed, -jumpSpeed, rb.linearVelocity.y));
                anim.Play(Jump, 0, t);
                anim.speed = 0f;
                current = Jump;
                return;
            }
            bool hasRun = anim.HasState(0, Run);
            Play(crouching ? Crouch : moveX == 0f ? Idle : running && hasRun ? Run : Walk);
            // sem o estado de corrida no Animator, acelera o andar como reserva
            if (current == Walk && running && !hasRun) anim.speed = runSpeed / walkSpeed;
        }

        void Play(int state, bool restart = false)
        {
            anim.speed = 1f;
            if (state == current && !restart) return;
            anim.Play(state, 0, 0f);
            current = state;
        }

        void SetCrouch(bool on)
        {
            if (on == crouching) return;
            crouching = on;
            // Encolhe o colisor mantendo os pés no mesmo lugar.
            col.size = on ? new Vector2(standSize.x, standSize.y * crouchHeight) : standSize;
            col.offset = on ? standOffset - new Vector2(0f, standSize.y * (1f - crouchHeight) / 2f) : standOffset;
        }

        static float Held(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b)
            => a.isPressed || b.isPressed ? 1f : 0f;
    }
}
