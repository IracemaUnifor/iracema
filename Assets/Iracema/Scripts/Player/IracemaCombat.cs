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
        public Vector2 spearBox = new Vector2(1.8f, 1.3f);
        [Tooltip("Distância do centro da caixa de golpe à frente da Iracema.")]
        public float spearForward = 1f;
        public float spearHeight = 0.95f;
        public float crouchSpearHeight = 0.5f;

        [Header("Combo: golpe 2 (cabo em arco para cima) e golpe 3 (lança para baixo, dano dobrado)")]
        public Vector2 combo2Window = new Vector2(0.22f, 0.7f);
        public Vector2 combo2Box = new Vector2(1.2f, 1.6f);
        public Vector2 combo2Offset = new Vector2(0.5f, 1.25f);
        public Vector2 combo3Window = new Vector2(0.34f, 0.76f);
        public Vector2 combo3Box = new Vector2(1.7f, 1.2f);
        public Vector2 combo3Offset = new Vector2(0.9f, 0.55f);

        [Header("Combo: golpe 2 (cabo em arco para cima) e golpe 3 (lança para baixo, dano dobrado)")]
        public Vector2 combo2Window = new Vector2(0.22f, 0.7f);
        public Vector2 combo2Box = new Vector2(1.3f, 1.8f);
        public Vector2 combo2Offset = new Vector2(0.55f, 1.4f);
        public Vector2 combo3Window = new Vector2(0.34f, 0.76f);
        public Vector2 combo3Box = new Vector2(1.9f, 1.3f);
        public Vector2 combo3Offset = new Vector2(1f, 0.6f);

        [Header("Subarma (arco)")]
        public Sprite arrowSprite;
        public int arrowDamage = 2;
        public float arrowSpeed = 14f;
        public float shootDuration = 0.5f;
        [Tooltip("Altura (a partir dos pés) de onde a flecha sai, em pé e agachada.")]
        public float arrowHeight = 1.05f;
        public float crouchArrowHeight = 0.6f;

        [Header("Subarma (faca): arremesso rápido e curto, dano alto")]
        public Sprite knifeSprite;
        public int knifeDamage = 3;
        public float knifeSpeed = 16f;
        public float knifeRange = 6f;

        [Header("Subarma (tocha): jogada no chão à frente dos pés (água benta do Castlevania), vira fogo")]
        public Sprite torchSprite;
        public Sprite[] fireFrames;
        public int torchDamage = 2;
        [Tooltip("Velocidade do arremesso (x para frente, y para cima). Arco curto: cai ~1,5 m à frente dos pés.")]
        public Vector2 torchToss = new Vector2(2.4f, 3.4f);
        public float throwDuration = 0.35f;

        [Header("Dano")]
        public float hurtDuration = 0.4f;
        public float invulnerableTime = 1.3f;
        public Vector2 knockback = new Vector2(4f, 6f);
        public float deathDelay = 2.4f;
        [Tooltip("Segundos intangível ao usar o Amuleto Sagrado.")]
        public float amuletoSeconds = 3f;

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
        float dashGuard; // iframes do dash (sem piscar)
        bool busy; // dano ou tiro em andamento
        readonly HashSet<IDamageable> swingHits = new HashSet<IDamageable>();
        bool wasAttacking;
        int lastStep = -1;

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
            dashGuard -= Time.deltaTime;
            if (sr != null)
                sr.enabled = IsDead || invulnerable <= 0f || Mathf.Repeat(Time.time, 0.12f) < 0.08f;
            if (IsDead || busy) return;

            SpearDamage();
            SwitchSubweapon();

            if (GameInput.SubweaponPressed && !controller.Attacking) TryShoot();
        }

        // ---------------------------------------------------------------- Lança

        void SpearDamage()
        {
            bool attacking = controller.Attacking;
            if (attacking && !wasAttacking) lastStep = -1;
            wasAttacking = attacking;
            if (!attacking) return;

            var info = anim.GetCurrentAnimatorStateInfo(0);
            int h = info.shortNameHash;
            int step = h == AttackState ? 0 : h == IracemaController.Combo2State ? 1 : h == IracemaController.Combo3State ? 2 : -1;
            if (step < 0) return;
            if (step != lastStep)
            {
                // cada golpe do combo pode acertar de novo o mesmo inimigo
                lastStep = step;
                swingHits.Clear();
                AudioManager.Play(Sfx.Spear);
            }
            float t = info.normalizedTime;
            Vector2 window = step == 0 ? activeWindow : step == 1 ? combo2Window : combo3Window;
            if (t < window.x || t > window.y) return;

            Vector2 offset = step == 0 ? new Vector2(spearForward, SpearY) : step == 1 ? combo2Offset : combo3Offset;
            Vector2 box = step == 0 ? spearBox : step == 1 ? combo2Box : combo3Box;
            int damage = step == 2 ? spearDamage * 2 : spearDamage;
            var center = (Vector2)transform.position + new Vector2(Facing * offset.x, offset.y);
            if (Hits.Box(center, box, Layers.EnemyMask, damage, transform.position, swingHits) > 0)
            {
                AudioManager.Play(Sfx.Hit);
                if (step == 2) CameraFollow.Shake(0.12f, 0.12f);
            }
        }

        float SpearY => controller.Crouching ? crouchSpearHeight : spearHeight;

        // ---------------------------------------------------------------- Subarma

        /// <summary>Inventário: Tab/RB próxima, LB anterior, 1-3 direto.</summary>
        void SwitchSubweapon()
        {
            var slot = GameInput.SlotPressed;
            bool changed = slot != Subweapon.Nenhuma ? RunState.Select(slot) : RunState.Cycle(GameInput.CycleSubweapon);
            if (changed) AudioManager.Play(Sfx.Move);
        }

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
            if (w == Subweapon.Amuleto)
            {
                // GDD: o amuleto torna intangível por um curto período
                invulnerable = amuletoSeconds;
                AudioManager.Play(Sfx.Pickup);
                Hud.ShowHint("O AMULETO AQUECE: NADA TE TOCA POR UM INSTANTE.", 1.5f);
                return;
            }
            StartCoroutine(Shoot(w));
        }

        IEnumerator Shoot(Subweapon w)
        {
            busy = true;
            bool crouched = controller.Crouching; // Lock() desfaz o agachamento
            Lock();
            if (controller.Grounded) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            bool bow = w == Subweapon.Arco;
            int state = bow ? BowState : AttackState; // faca e tocha: arremesso com o gesto da lança
            if (anim.HasState(0, state)) anim.Play(state, 0, 0f);
            float duration = bow ? shootDuration : throwDuration;

            yield return new WaitForSeconds(duration * 0.45f);
            if (!IsDead)
            {
                var pos = (Vector2)transform.position + new Vector2(Facing * 0.5f, crouched ? crouchArrowHeight : arrowHeight);
                Launch(w, pos);
            }
            yield return new WaitForSeconds(duration * 0.55f);
            if (!IsDead) Unlock();
            busy = false;
        }

        void Launch(Subweapon w, Vector2 pos)
        {
            switch (w)
            {
                case Subweapon.Arco:
                {
                    AudioManager.Play(Sfx.Arrow);
                    var p = Projectile.Spawn(arrowSprite, pos, new Vector2(Facing * arrowSpeed, 0f), true, arrowDamage,
                                             0f, new Vector2(0.6f, 0.45f), 1.5f); // flecha com área generosa para bichos pequenos
                    p.lifetime = 1.6f;
                    break;
                }
                case Subweapon.Faca:
                {
                    AudioManager.Play(Sfx.Spear);
                    var p = Projectile.Spawn(knifeSprite, pos, new Vector2(Facing * knifeSpeed, 0f), true, knifeDamage,
                                             0f, new Vector2(0.6f, 0.6f), 1.6f);
                    p.lifetime = knifeRange / knifeSpeed;
                    p.spin = -Facing * 1080f;
                    break;
                }
                case Subweapon.Tocha:
                {
                    AudioManager.Play(Sfx.Jump);
                    // arco curto e baixo (estilo Castlevania): sai da mão, cai logo à frente dos pés
                    // e acende o fogo no chão (y = vy·t − g·t²/2). Agachada, sai mais rente ao chão.
                    var p = Projectile.Spawn(torchSprite, pos, new Vector2(Facing * torchToss.x, torchToss.y), true,
                                             torchDamage, 1.6f, new Vector2(0.45f, 0.45f), 1.9f);
                    p.lifetime = 3f;
                    p.spin = -Facing * 540f;
                    var frames = fireFrames;
                    p.Impact = at => Fogo.Spawn(at, frames);
                    break;
                }
            }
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
            if (IsDead || invulnerable > 0f || dashGuard > 0f) return;
            RunState.Damage(amount);
            AudioManager.Play(Sfx.Hurt);
            CameraFollow.Shake(0.15f, 0.12f);
            Hud.FlashDamage();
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
            Hud.FlashDamage();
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
                // a animação de morte é em loop: para no último quadro
                yield return new WaitForSeconds(0.6f);
                anim.speed = 0f;
                yield return new WaitForSeconds(Mathf.Max(0f, deathDelay - 1.6f));
                // Tela de morte: Enter tenta de novo na última tocha, Esc volta ao menu.
                Hud.ShowDeath(true);
                yield return new WaitForSeconds(0.4f); // evita pular a tela com a tecla que já estava apertada
                while (true)
                {
                    if (MenuInput.Confirm) break;
                    if (MenuInput.Back)
                    {
                        SceneFader.LoadScene(SceneNames.MainMenu, 1f);
                        yield break;
                    }
                    yield return null;
                }
                AudioManager.Play(Sfx.Confirm);
                Hud.ShowDeath(false);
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

        /// <summary>Iframes do dash: nada machuca a Iracema por <paramref name="seconds"/> (sem piscar o sprite).</summary>
        public void DashGuard(float seconds) => dashGuard = Mathf.Max(dashGuard, seconds);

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
