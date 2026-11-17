using System.Collections;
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

        protected bool active;
        protected float timer;
        bool talked, talking;
        Collider2D[] cols;

        protected bool Furious => Health <= maxHealth / 2;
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
            timer += Time.deltaTime;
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

        protected void Shoot(Vector2 from, Vector2 velocity, float gravity, float scale = 2.2f)
        {
            if (projectileSprite == null) return;
            var p = Projectile.Spawn(projectileSprite, from, velocity, false, 1, gravity, new Vector2(0.4f, 0.4f), scale);
            p.lifetime = 5f;
        }
    }
}
