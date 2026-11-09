using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Combate e vida da Iracema, por cima da movimentação do <see cref="IracemaController"/>
    /// (que continua cuidando de andar, pular, agachar e da animação do ataque).
    /// Aqui: dano da lança sincronizado com a animação "Ataque_Lanca_Iracema", subarma (arco),
    /// levar dano (empurrão, "Hit_Iracema", invencibilidade), morte ("Morrendo_Iracema") e
    /// retorno ao checkpoint.
    /// </summary>
    [RequireComponent(typeof(IracemaController))]
    public class IracemaCombat : MonoBehaviour
    {
        static readonly int AttackState = Animator.StringToHash("Ataque_Lanca_Iracema");
        static readonly int HitState = Animator.StringToHash("Hit_Iracema");
        static readonly int DeathState = Animator.StringToHash("Morrendo_Iracema");
        /// <summary>Estado criado pelo menu "Iracema > Gerar Fase 1" (quadros attack_bow).</summary>
        public static readonly int BowState = Animator.StringToHash("Arco_Iracema");

        [Header("Lança")]
        public int spearDamage = 1;
        [Tooltip("Trecho da animação de ataque (0..1) em que a lança machuca.")]
        public Vector2 activeWindow = new Vector2(0.3f, 0.85f);
        public Vector2 spearBox = new Vector2(1.6f, 0.7f);
        [Tooltip("Distância do centro da caixa de golpe à frente da Iracema.")]
        public float spearForward = 0.95f;
        public float spearHeight = 1.1f;
        public float crouchSpearHeight = 0.55f;

        [Header("Subarma (arco)")]
        public Sprite arrowSprite;
        public int arrowDamage = 2;
        public float arrowSpeed = 14f;
        public float shootDuration = 0.5f;
        [Tooltip("Altura (a partir dos pés) de onde a flecha sai, em pé e agachada.")]
        public float arrowHeight = 1.05f;
        public float crouchArrowHeight = 0.6f;

        [Header("Dano")]
        public float hurtDuration = 0.4f;
        public float invulnerableTime = 1.3f;
        public Vector2 knockback = new Vector2(4f, 6f);
        public float deathDelay = 2.4f;

        public static IracemaCombat Instance { get; private set; }
        public static event Action Died;
        public static event Action Respawned;

        public bool IsDead { get; private set; }
        public int Facing => controller.Facing;

        IracemaController controller;
        Rigidbody2D rb;
        Animator anim;
        SpriteRenderer sr;
        float invulnerable;
        bool busy; // dano ou tiro em andamento
        readonly HashSet<IDamageable> swingHits = new HashSet<IDamageable>();
        bool wasAttacking;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<IracemaController>();
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            sr = GetComponent<SpriteRenderer>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            invulnerable -= Time.deltaTime;
            if (sr != null)
                sr.enabled = IsDead || invulnerable <= 0f || Mathf.Repeat(Time.time, 0.12f) < 0.08f;
            if (IsDead || busy) return;

            SpearDamage();

            if (GameInput.SubweaponPressed && !controller.Attacking) TryShoot();
        }

        // ---------------------------------------------------------------- Lança

        void SpearDamage()
        {
            bool attacking = controller.Attacking;
            if (attacking && !wasAttacking)
            {
                swingHits.Clear();
                AudioManager.Play(Sfx.Spear);
            }
            wasAttacking = attacking;
            if (!attacking) return;

            var info = anim.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash != AttackState) return;
            float t = info.normalizedTime;
            if (t < activeWindow.x || t > activeWindow.y) return;

            var center = (Vector2)transform.position + new Vector2(Facing * spearForward, SpearY);
            if (Hits.Box(center, spearBox, Layers.EnemyMask, spearDamage, transform.position, swingHits) > 0)
                AudioManager.Play(Sfx.Hit);
        }

        float SpearY => controller.Crouching ? crouchSpearHeight : spearHeight;

        // ---------------------------------------------------------------- Subarma

        void TryShoot()
        {
            var w = RunState.Equipped;
            if (w == Subweapon.Nenhuma) return;
            if (!RunState.SpendSeiva(RunState.Cost(w)))
            {
                Hud.ShowHint("SEM SEIVA! QUEBRE FOGUEIRAS E PLANTAS SAGRADAS.", 2f);
                AudioManager.Play(Sfx.Back);
                return;
            }
            StartCoroutine(Shoot());
        }

        IEnumerator Shoot()
        {
            busy = true;
            bool crouched = controller.Crouching; // Lock() desfaz o agachamento
            Lock();
            if (controller.Grounded) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (anim.HasState(0, BowState)) anim.Play(BowState, 0, 0f);

            yield return new WaitForSeconds(shootDuration * 0.45f);
            if (!IsDead)
            {
                AudioManager.Play(Sfx.Arrow);
                var pos = (Vector2)transform.position + new Vector2(Facing * 0.5f, crouched ? crouchArrowHeight : arrowHeight);
                var p = Projectile.Spawn(arrowSprite, pos, new Vector2(Facing * arrowSpeed, 0f), true, arrowDamage,
                                         0f, new Vector2(0.6f, 0.15f), 1.5f);
                p.lifetime = 1.6f;
            }
            yield return new WaitForSeconds(shootDuration * 0.55f);
            if (!IsDead) Unlock();
            busy = false;
        }

        // ---------------------------------------------------------------- Dano

        void Lock()
        {
            controller.ResetState();
            controller.Locked = true;
            wasAttacking = false;
        }

        void Unlock()
        {
            controller.ResetState();
            controller.Locked = false;
        }

        public void Hurt(int amount, Vector2 from)
        {
            if (IsDead || invulnerable > 0f) return;
            RunState.Damage(amount);
            AudioManager.Play(Sfx.Hurt);
            CameraFollow.Shake(0.15f, 0.12f);
            StopAllCoroutines();
            busy = false;

            if (RunState.Health <= 0)
            {
                Die();
                return;
            }
            invulnerable = invulnerableTime;
            StartCoroutine(HurtRoutine(from));
        }

        IEnumerator HurtRoutine(Vector2 from)
        {
            busy = true;
            Lock();
            float dir = Mathf.Sign(transform.position.x - from.x);
            if (dir == 0f) dir = -Facing;
            rb.linearVelocity = new Vector2(dir * knockback.x, knockback.y);
            anim.Play(HitState, 0, 0f);
            yield return new WaitForSeconds(hurtDuration);
            Unlock();
            busy = false;
        }

        /// <summary>Caiu num buraco: perde vida e volta ao checkpoint.</summary>
        public void FellIntoPit(int damage)
        {
            if (IsDead) return;
            RunState.Damage(damage);
            AudioManager.Play(Sfx.Hurt);
            StopAllCoroutines();
            if (RunState.Health <= 0) { Die(); return; }
            StartCoroutine(ReturnToCheckpoint(false));
        }

        void Die()
        {
            IsDead = true;
            Lock();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            anim.Play(DeathState, 0, 0f);
            Died?.Invoke();
            StartCoroutine(ReturnToCheckpoint(true));
        }

        IEnumerator ReturnToCheckpoint(bool died)
        {
            busy = true;
            GameInput.Enabled = false;
            if (died)
            {
                Hud.ShowHint("IRACEMA CAIU... MAS A LENDA CONTINUA.", deathDelay);
                // a animação de morte é em loop: para no último quadro
                yield return new WaitForSeconds(0.6f);
                anim.speed = 0f;
                yield return new WaitForSeconds(deathDelay - 0.6f);
            }
            else
            {
                Lock();
                yield return new WaitForSeconds(0.4f);
            }

            SceneFader.FadeIn(0.6f);
            transform.position = RunState.Checkpoint;
            rb.linearVelocity = Vector2.zero;
            if (died) RunState.RestoreHealth();
            IsDead = false;
            invulnerable = invulnerableTime;
            Unlock();
            CameraFollow.SnapToTarget();
            GameInput.Enabled = true;
            busy = false;
            Respawned?.Invoke();
        }

        /// <summary>Para a Iracema no lugar (diálogos e fim de fase; use com GameInput.Enabled = false).</summary>
        public void Freeze()
        {
            if (IsDead) return;
            StopAllCoroutines();
            busy = false;
            Unlock();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        public void FaceTowards(float x) => controller.Face(x >= transform.position.x ? 1 : -1);

        void OnDrawGizmosSelected()
        {
            int f = Application.isPlaying ? Facing : 1;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube((Vector2)transform.position + new Vector2(f * spearForward, spearHeight), spearBox);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Died = null;
            Respawned = null;
            Instance = null;
        }
    }
}
