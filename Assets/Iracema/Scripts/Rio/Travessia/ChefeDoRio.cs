using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Base dos vilões da travessia (Criatura do Rio, Jacaré Gigante, Grande Espírito do Rio).
    /// Ficam parados até a <see cref="BossArena"/> chamar <see cref="Activate"/>; ao cair, a Iracema
    /// recomeça a luta (<see cref="ResetFight"/>). Com menos da metade da vida ficam furiosos e,
    /// se houver <see cref="halfLines"/>, param para falar uma vez.
    /// </summary>
    public abstract class ChefeDoRio : EnemyBase, IArenaBoss
    {
        public Sprite projectileSprite;
        public DialogueLine[] halfLines;

        [Header("Reforços (modelos desligados na cena)")]
        [Tooltip("Jato d'água que o chefe faz subir do chão/da água.")]
        public Jato jatoTemplate;
        [Tooltip("Bicho que o chefe chama (piranhas da Criatura).")]
        public EnemyBase minionTemplate;
        [Tooltip("Pedras/estalactites que caem quando o chefe sacode a arena.")]
        public ChuvaDePedras pedras;

        protected bool active;
        protected float timer;
        bool talked, talking;
        Collider2D[] cols;

        protected bool Furious => Health <= maxHealth / 2;
        /// <summary>1 até 2/3 da vida, 2 até 1/3, 3 no fim: cada fase acrescenta um ataque.</summary>
        protected int Phase => Health > maxHealth * 2 / 3 ? 1 : Health > maxHealth / 3 ? 2 : 3;
        readonly List<GameObject> spawned = new List<GameObject>();
        protected static Vector2 PlayerPos =>
            Player != null ? (Vector2)Player.transform.position + Vector2.up * 0.9f : Vector2.zero;

        protected override void Awake()
        {
            base.Awake();
            cols = GetComponentsInChildren<Collider2D>();
        }

        public virtual void Activate()
        {
            active = true;
            timer = 0f;
            ChangeState(EnemyState.Patrulha);
        }

        public virtual void ResetFight(Vector2 position)
        {
            StopAllCoroutines();
            foreach (var g in spawned) if (g != null) Destroy(g);
            spawned.Clear();
            active = false;
            talking = false;
            Health = maxHealth;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            SetVisible(true);
            ChangeState(EnemyState.Parado);
        }

        protected override bool CanBeHit => active && !talking;

        protected override void Tick()
        {
            if (!active || talking) return;
            if (Player == null || Player.IsDead) return;
            // dificuldade: o relógio dos ataques anda mais devagar (aviso, ataque e descanso mais longos)
            timer += Time.deltaTime * Dificuldade.VelocidadeBichos;
            Act();
        }

        protected abstract void Act();

        protected override void OnHurt()
        {
            if (!talked && Furious && halfLines != null && halfLines.Length > 0)
            {
                talked = true;
                StartCoroutine(Talk());
            }
        }

        IEnumerator Talk()
        {
            talking = true;
            rb.linearVelocity = Vector2.zero;
            while (Time.timeScale <= 0f) yield return null; // não abre a fala com o jogo pausado
            GameInput.Enabled = false;
            if (Player != null) Player.Freeze();
            yield return DialogueBox.Play(halfLines);
            GameInput.Enabled = true;
            talking = false;
        }

        protected void Go(EnemyState s)
        {
            ChangeState(s);
            timer = 0f;
        }

        protected void SetVisible(bool on)
        {
            if (body != null) body.enabled = on;
            foreach (var c in cols) if (c != null) c.enabled = on;
        }

        /// <summary>Faz subir um jato d'água em <paramref name="x"/> (borbulha antes, como aviso).</summary>
        protected void Geyser(float x, float groundY, float height = 5f, float warn = 0.8f)
        {
            if (jatoTemplate == null) return;
            var j = Instantiate(jatoTemplate, new Vector3(x, groundY, 0f), Quaternion.identity);
            j.once = true;
            j.rest = 0f;
            j.warn = warn;
            j.height = height;
            j.gameObject.SetActive(true);
            spawned.Add(j.gameObject);
        }

        protected void Minion(Vector2 at, float life = 9f)
        {
            if (minionTemplate == null || !Allowed()) return;
            var m = Instantiate(minionTemplate, at, Quaternion.identity);
            m.gameObject.SetActive(true);
            spawned.Add(m.gameObject);
            Destroy(m.gameObject, life);
        }

        protected override void Die()
        {
            foreach (var g in spawned) if (g != null) Destroy(g);
            spawned.Clear();
            base.Die();
        }

        float shotBudget;

        /// <summary>Dificuldade: deixa passar só uma fração dos projéteis/lacaios, de forma regular.</summary>
        bool Allowed()
        {
            shotBudget += Dificuldade.ProjeteisChefes;
            if (shotBudget < 1f) return false;
            shotBudget -= 1f;
            return true;
        }

        protected void Shoot(Vector2 from, Vector2 velocity, float gravity, float scale = 2.2f)
        {
            if (!Allowed()) return;
            // mais lento, com a mesma curva: velocidade × v, gravidade × v²
            float v = Dificuldade.VelocidadeBichos;
            velocity *= v;
            gravity *= v * v;
            if (projectileSprite == null) return;
            var p = Projectile.Spawn(projectileSprite, from, velocity, false, 1, gravity, new Vector2(0.4f, 0.4f), scale);
            p.lifetime = 5f;
        }
    }
}
