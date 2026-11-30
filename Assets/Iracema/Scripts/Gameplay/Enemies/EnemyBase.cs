using System;
using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>Estados da máquina de estados dos inimigos (GDD: parado → alerta → ataque).</summary>
    public enum EnemyState { Parado, Patrulha, Alerta, Ataque, Recuperando, Dano, Morto }

    /// <summary>
    /// Base dos inimigos: vida, máquina de estados, piscar ao levar golpe, morte com
    /// recompensa (Seiva/conchas). As subclasses implementam o comportamento de cada estado.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Vida")]
        public int maxHealth = 2;
        public int seivaDrop = 1;
        public int conchasDrop = 10;
        [Tooltip("Pequeno empurrão ao levar golpe (0 = não se mexe).")]
        public float hitPush = 2f;

        [Header("Visual")]
        public SpriteRenderer body;
        [Tooltip("O desenho original olha para a direita?")]
        public bool artFacesRight = true;
        [Tooltip("Cor do desenho fora do piscar de dano (os espíritos do rio usam tons de água).")]
        public Color tint = Color.white;
        [Tooltip("Quadros de animação (o significado de cada índice está em cada inimigo). Vazio = desenho parado.")]
        public Sprite[] frames;

        public int Health { get; protected set; }
        [System.NonSerialized] bool difficultyApplied;
        public EnemyState State { get; private set; } = EnemyState.Parado;
        public float StateTime { get; private set; }
        public int Facing { get; protected set; } = -1;
        public bool IsDead => State == EnemyState.Morto;

        public event Action<EnemyBase> Defeated;
        public event Action<EnemyBase> Damaged;

        protected Rigidbody2D rb;
        protected Vector3 baseScale;
        float flash;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.sharedMaterial = new PhysicsMaterial2D("SemAtrito") { friction = 0f };
            // Dificuldade: vida dos inimigos e quantos bichos comuns ficam na fase. Só os que já estão
            // na cena ao carregar podem sair (cópias criadas durante o jogo, como lacaios, ficam).
            if (!difficultyApplied)
            {
                difficultyApplied = true;
                maxHealth = Dificuldade.AjustarVida(maxHealth);
                // a cena ainda carregando = bicho colocado na fase (vindo de outra fase, o carregamento é
                // em segundo plano e o relógio da fase ainda é o da anterior: por isso não basta o tempo)
                bool placedInScene = !gameObject.scene.isLoaded || Time.timeSinceLevelLoad < 0.5f;
                if (!(this is IArenaBoss) && placedInScene && Dificuldade.Removido(transform.position))
                {
                    gameObject.SetActive(false);
                    return;
                }
            }
            Health = maxHealth;
            if (body != null) baseScale = body.transform.localScale;
        }

        protected virtual void Update()
        {
            StateTime += Time.deltaTime;
            if (State != EnemyState.Morto) Tick();

            if (body != null)
            {
                flash -= Time.deltaTime;
                // mantém a transparência (o jacaré do rio some ao mergulhar)
                float alpha = body.color.a;
                body.color = flash > 0f ? new Color(1f, 0.45f, 0.45f, alpha) : new Color(tint.r, tint.g, tint.b, alpha);
                body.flipX = artFacesRight ? Facing < 0 : Facing > 0;
            }
        }

        protected bool HasFrames => body != null && frames != null && frames.Length > 0;

        /// <summary>Mostra o quadro <paramref name="i"/> de <see cref="frames"/> (ignora índice fora da lista).</summary>
        protected void ShowFrame(int i)
        {
            if (HasFrames && i >= 0 && i < frames.Length && frames[i] != null) body.sprite = frames[i];
        }

        /// <summary>Lógica do estado atual (chamada todo quadro enquanto vivo).</summary>
        protected abstract void Tick();

        protected void ChangeState(EnemyState s)
        {
            if (State == s) return;
            var old = State;
            State = s;
            StateTime = 0f;
            OnStateChanged(old, s);
        }

        protected virtual void OnStateChanged(EnemyState from, EnemyState to) { }

        protected static IracemaCombat Player => IracemaCombat.Instance;

        protected float DistanceToPlayer => Player == null || Player.IsDead ? float.MaxValue
            : Vector2.Distance(Player.transform.position, transform.position);

        protected void FacePlayer()
        {
            if (Player != null) Facing = Player.transform.position.x >= transform.position.x ? 1 : -1;
        }

        public virtual void TakeHit(int amount, Vector2 from)
        {
            if (IsDead || !CanBeHit) return;
            Health -= amount;
            flash = 0.12f;
            Damaged?.Invoke(this);
            if (hitPush > 0f)
                rb.linearVelocity = new Vector2(Mathf.Sign(transform.position.x - from.x) * hitPush, rb.linearVelocity.y);

            if (Health <= 0) Die();
            else OnHurt();
        }

        /// <summary>Falso em momentos em que o inimigo não pode levar dano (ex.: antes da luta).</summary>
        protected virtual bool CanBeHit => true;

        protected virtual void OnHurt() { }

        protected virtual void Die()
        {
            ChangeState(EnemyState.Morto);
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            AudioManager.Play(Sfx.Break);
            Pickup.SpawnDrops(transform.position + Vector3.up * 0.6f, seivaDrop, conchasDrop);
            Defeated?.Invoke(this);
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                if (body != null)
                {
                    body.color = new Color(1f, 1f, 1f, 1f - t / 0.6f);
                    body.transform.localScale = new Vector3(baseScale.x * (1f + t), baseScale.y * (1f - t * 0.8f), 1f);
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
