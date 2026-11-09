using UnityEngine;
using UnityEngine.InputSystem;

namespace Iracema
{
    /// <summary>
    /// Movimentação da Iracema: andar, pular, agachar e atacar (lança).
    /// Teclado: ←/→ ou A/D anda, Espaço/Z pula, ↓/S agacha, J/C ataca (X fica livre: é "Voltar" nos menus).
    /// Controle: analógico/direcional anda e agacha, A (Sul) pula, X (Oeste) ataca.
    /// As animações são tocadas por nome direto no Animator (sem transições no controller).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Animator))]
    public class IracemaController : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float jumpSpeed = 11f;
        [Tooltip("Fração da altura do colisor enquanto agachada.")]
        [SerializeField, Range(0.3f, 1f)] float crouchHeight = 0.6f;

        static readonly int Idle = Animator.StringToHash("Idle_Iracema");
        static readonly int Walk = Animator.StringToHash("Andando_Iracema");
        static readonly int Jump = Animator.StringToHash("Pulando_Iracema");
        static readonly int Crouch = Animator.StringToHash("Agachando_Iracema");
        static readonly int Attack = Animator.StringToHash("Ataque_Lanca_Iracema");

        Rigidbody2D rb;
        CapsuleCollider2D col;
        Animator anim;
        SpriteRenderer sr;
        Vector2 standSize, standOffset;
        ContactFilter2D groundFilter;
        readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        float moveX;
        bool grounded, crouching, attacking;
        int current;

        public bool Grounded => grounded;
        public bool Crouching => crouching;
        public bool Attacking => attacking;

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
            rb.freezeRotation = true;
            // Sem atrito: não gruda em paredes nem perde velocidade no chão.
            col.sharedMaterial = new PhysicsMaterial2D("Iracema") { friction = 0f };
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
            bool attackPressed = (kb != null && (kb.wKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame))
                                 || (pad != null && pad.buttonWest.wasPressedThisFrame);
            // Diálogos, pausa e transições desligam a entrada (GameInput.Enabled).
            if (!GameInput.Enabled) { moveX = 0f; down = jumpPressed = attackPressed = false; }

            // Cast curto para baixo: não depende do contato da física, que some por um frame quando o colisor muda de tamanho.
            grounded = rb.linearVelocity.y <= 0.01f && rb.Cast(Vector2.down, groundFilter, groundHits, 0.05f) > 0;
            SetCrouch(grounded && down && !attacking);

            if (attacking && current == Attack && anim.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
                attacking = false;
            if (attackPressed && !attacking)
            {
                attacking = true;
                Play(Attack, true);
            }

            if (jumpPressed && grounded && !crouching && !attacking)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
                grounded = false;
            }

            if (moveX != 0f && !attacking) sr.flipX = moveX < 0f;
            Animate();
        }

        void FixedUpdate()
        {
            if (Locked) return;
            // Ataque no chão e agachada travam o passo; no ar mantém o controle horizontal.
            bool locked = crouching || (attacking && grounded);
            rb.linearVelocity = new Vector2(locked ? 0f : moveX * walkSpeed, rb.linearVelocity.y);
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
            anim.speed = 1f;
            Play(crouching ? Crouch : moveX != 0f ? Walk : Idle);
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
