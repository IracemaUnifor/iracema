using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Base dos inimigos do rio. Usa a vida, o piscar e a barra de vilã de <see cref="EnemyBase"/>,
    /// mas se move direto pelo transform (corpo cinemático) e recebe golpes por caixa, como a canoa.
    /// Enquanto <see cref="Rio.Frozen"/> está ligado (falas), fica parado.
    /// </summary>
    public abstract class RioEnemy : EnemyBase
    {
        [Header("Rio")]
        public Vector2 hitHalfSize = new Vector2(1f, 0.5f);
        public Vector2 hitOffset;
        [Tooltip("Mordida / contato. Desligada enquanto o inimigo não ataca.")]
        public RioHazard contact;
        [Tooltip("Marcador \"!\" mostrado antes de cada ataque (estado Alerta do GDD).")]
        public SpriteRenderer alert;

        static readonly List<RioEnemy> all = new List<RioEnemy>();
        public static List<RioEnemy> All => all;

        protected float T;
        protected bool vulnerable = true;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            hitPush = 0f;
            if (alert != null) alert.enabled = false;
        }

        protected virtual void OnEnable() => all.Add(this);
        protected virtual void OnDisable() => all.Remove(this);

        protected override bool CanBeHit => vulnerable;

        public bool Contains(Vector2 p, float r)
        {
            if (IsDead || !vulnerable) return false;
            var c = (Vector2)transform.position + hitOffset;
            return Mathf.Abs(p.x - c.x) < hitHalfSize.x + r && Mathf.Abs(p.y - c.y) < hitHalfSize.y + r;
        }

        protected sealed override void Tick()
        {
            float dt = Rio.Dt;
            if (dt <= 0f) return;
            T += dt;
            Step(dt);
            if (body != null) body.sortingOrder = Rio.SortFor(transform.position.y);
        }

        protected abstract void Step(float dt);

        protected override void Die()
        {
            if (contact != null) contact.active = false;
            if (alert != null) alert.enabled = false;
            base.Die();
        }

        protected void ShowAlert(bool on)
        {
            if (alert == null) return;
            alert.enabled = on;
            if (on) alert.sortingOrder = 450;
        }

        protected static Vector2 CanoaPos => Canoa.Instance != null ? (Vector2)Canoa.Instance.transform.position : new Vector2(-5f, -3f);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + (Vector3)hitOffset, hitHalfSize * 2f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
