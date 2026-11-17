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

        Vector2 home;
        float t, wait;
        bool inAir;
        Collider2D[] cols;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            home = transform.position;
            cols = GetComponentsInChildren<Collider2D>();
            t = Random.value * 5f;
            if (jumper) Hide(true);
            wait = Random.Range(restTime.x, restTime.y);
        }

        protected override bool CanBeHit => !jumper || inAir;

        protected override void Tick()
        {
            t += Time.deltaTime;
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

        void Hide(bool hidden)
        {
            if (body != null) body.enabled = !hidden;
            foreach (var c in cols) if (c != null) c.enabled = !hidden;
        }
    }
}
