using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Bicho do rio. Dois jeitos (GDD: "as criaturas aquáticas se movem em um vaivém ondulado"):
    /// <see cref="jumper"/> falso = nada de um lado para o outro ondulando (fundo do rio: peixes, águas-vivas);
    /// verdadeiro = fica escondido na água e salta em arco por cima das pedras (piranhas da correnteza).
    /// </summary>
    public class Nadador : EnemyBase
    {
        [Header("Vaivém")]
        public float range = 3f;
        public float speed = 2f;
        public float waveAmplitude = 0.4f;
        public float waveSpeed = 2.5f;

        [Header("Salto (piranha)")]
        public bool jumper;
        public float waterY = -1.6f;
        public float jumpHeight = 3.6f;
        public float airTime = 1.3f;
        public Vector2 restTime = new Vector2(1.2f, 2.4f);
        public float drift = 1.5f;

        [Header("Mergulho (morcego)")]
        [Tooltip("Voa no vaivém e, quando a Iracema chega perto, mergulha na direção dela e volta.")]
        public bool swoop;
        public float swoopRange = 5f;
        public float swoopSpeed = 7f;
        [Tooltip("Quadros de bater de asas / nadar (opcional).")]
        public Sprite[] anim;

        Vector2 home;
        float t, wait;
        bool inAir;
        Collider2D[] cols;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            home = transform.position;
            // dificuldade: bichos mais lentos e piranhas saltando mais baixo e com mais pausa
            float v = Dificuldade.VelocidadeBichos;
            speed *= v;
            waveSpeed *= v;
            swoopSpeed *= v;
            airTime /= v;
            jumpHeight *= Mathf.Lerp(0.85f, 1f, (v - 0.7f) / 0.3f);
            restTime *= Dificuldade.IntervaloPerigos;
            cols = GetComponentsInChildren<Collider2D>();
            t = Random.value * 5f;
            if (jumper) Hide(true);
            wait = Random.Range(restTime.x, restTime.y);
        }

        protected override bool CanBeHit => !jumper || inAir;

        protected override void Tick()
        {
            t += Time.deltaTime;
            if (anim != null && anim.Length > 0 && body != null) body.sprite = anim[(int)(t * 8f) % anim.Length];
            if (swoop && Swoop()) return;
            if (!jumper)
            {
                float x = home.x + Mathf.Sin(t * speed / Mathf.Max(0.5f, range)) * range;
                float y = home.y + Mathf.Sin(t * waveSpeed) * waveAmplitude;
                Facing = x >= transform.position.x ? 1 : -1;
                transform.position = new Vector3(x, y, 0f);
                return;
            }

            if (!inAir)
            {
                wait -= Time.deltaTime;
                if (wait > 0f) return;
                inAir = true;
                t = 0f;
                Facing = Random.value < 0.5f ? -1 : 1;
                Hide(false);
                ChangeState(EnemyState.Ataque);
                return;
            }

            float u = t / airTime;
            float py = waterY - 0.6f + jumpHeight * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
            float px = home.x + Facing * drift * (u - 0.5f);
            transform.position = new Vector3(px, py, 0f);
            if (body != null)
                body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(50f, -50f, u) * Facing);
            if (u >= 1f)
            {
                inAir = false;
                Hide(true);
                wait = Random.Range(restTime.x, restTime.y);
                ChangeState(EnemyState.Parado);
            }
        }

        Vector2 swoopFrom, swoopTo;
        float swoopT = -1f, swoopCool;

        /// <summary>Mergulho do morcego: desce em arco até onde a Iracema estava e volta ao vaivém.</summary>
        bool Swoop()
        {
            swoopCool -= Time.deltaTime;
            if (swoopT < 0f)
            {
                if (swoopCool > 0f || Player == null || Player.IsDead) return false;
                var target = (Vector2)Player.transform.position + Vector2.up * 0.9f;
                if (Vector2.Distance(target, transform.position) > swoopRange) return false;
                swoopFrom = transform.position;
                swoopTo = target;
                swoopT = 0f;
                ChangeState(EnemyState.Ataque);
            }
            float dur = Vector2.Distance(swoopFrom, swoopTo) * 2f / swoopSpeed;
            swoopT += Time.deltaTime / Mathf.Max(0.3f, dur);
            float u = Mathf.Clamp01(swoopT);
            // vai e volta: 0 → alvo (meio) → origem
            float k = Mathf.Sin(Mathf.PI * u);
            transform.position = Vector2.Lerp(swoopFrom, swoopTo, k) + Vector2.right * ((swoopTo.x - swoopFrom.x) * (u - 0.5f) * 0.6f);
            Facing = swoopTo.x >= swoopFrom.x ? (u < 0.5f ? 1 : -1) : (u < 0.5f ? -1 : 1);
            if (u >= 1f)
            {
                swoopT = -1f;
                swoopCool = 2.2f;
                transform.position = swoopFrom;
                ChangeState(EnemyState.Patrulha);
            }
            return true;
        }

        void Hide(bool hidden)
        {
            if (body != null) body.enabled = !hidden;
            foreach (var c in cols) if (c != null) c.enabled = !hidden;
        }
    }
}
