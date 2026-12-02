using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fantasma das dunas comum (Fase 4, quadros 38, 39 e 41): fica escondido sob a areia (só um
    /// montinho que solta poeira) e, quando a Iracema chega perto, mostra o "!", se ergue e flutua
    /// até ela em vaivém ondulado, atravessando chão e plataformas (corpo cinemático).
    /// Depois de encostar recua um pouco antes de voltar. Também é o lacaio do Fantasma das Dunas.
    /// </summary>
    public class Fantasma : EnemyBase
    {
        [Header("Fantasma")]
        [Tooltip("Distância em que sai da areia (o lacaio do chefe usa um valor grande para sair na hora).")]
        public float wakeRange = 4.5f;
        public float riseTime = 0.6f;
        public float speed = 1.9f;
        public float waveAmplitude = 0.35f;
        public float waveSpeed = 3f;
        [Tooltip("Transparência do corpo já erguido.")]
        public float alpha = 0.85f;

        [Header("Visual")]
        public SpriteRenderer alert;
        [Tooltip("Poeira de areia (montinho escondido, ao se erguer e ao se desfazer).")]
        public Sprite poeira;
        [Tooltip("Luz própria (Light2D): só acende depois de erguido.")]
        public Behaviour luz;

        static readonly Color Areia = new Color(0.95f, 0.8f, 0.5f, 0.7f);

        Collider2D[] cols;
        float dust, phase;
        Vector2 retreat;

        protected override void Awake()
        {
            base.Awake();
            if (!gameObject.activeSelf) return; // tirado da fase pela dificuldade
            cols = GetComponentsInChildren<Collider2D>();
            phase = Random.value * 6f;
            Hide(true);
        }

        protected override bool CanBeHit => State == EnemyState.Ataque || State == EnemyState.Recuperando;

        void Hide(bool hidden)
        {
            foreach (var c in cols) if (c != null) c.enabled = !hidden;
            if (luz != null) luz.enabled = !hidden;
            if (body != null) body.color = new Color(tint.r, tint.g, tint.b, hidden ? 0f : alpha);
            if (alert != null) alert.enabled = false;
        }

        protected override void Tick()
        {
            float dt = Time.deltaTime;
            float v = Dificuldade.VelocidadeBichos;
            switch (State)
            {
                case EnemyState.Parado: // escondido: a areia mexe de vez em quando
                    dust -= dt;
                    if (dust <= 0f) { dust = Random.Range(0.4f, 0.9f); Poeira(1, 0.6f); }
                    if (DistanceToPlayer < wakeRange)
                    {
                        FacePlayer();
                        if (alert != null) { alert.enabled = true; alert.sortingOrder = 450; }
                        Poeira(6, 1.2f);
                        ChangeState(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta: // se ergue da areia
                {
                    float u = Mathf.Clamp01(StateTime / riseTime);
                    if (body != null)
                    {
                        body.color = new Color(tint.r, tint.g, tint.b, alpha * u);
                        body.transform.localPosition = new Vector3(0f, Mathf.Lerp(-0.7f, 0f, u), 0f);
                    }
                    if (u >= 1f)
                    {
                        Hide(false);
                        ChangeState(EnemyState.Ataque);
                    }
                    break;
                }

                case EnemyState.Ataque: // flutua até a Iracema ondulando
                {
                    if (Player == null || Player.IsDead) break;
                    FacePlayer();
                    var target = (Vector2)Player.transform.position + Vector2.up * 0.8f;
                    var pos = Vector2.MoveTowards(transform.position, target, speed * v * dt);
                    pos.y += Mathf.Sin((Time.time + phase) * waveSpeed) * waveAmplitude * waveSpeed * dt;
                    transform.position = pos;
                    Animate();
                    if (Vector2.Distance(pos, target) < 0.55f)
                    {
                        // encostou: recua para não grudar nela
                        retreat = new Vector2(-Facing * 2.2f, 0.9f);
                        ChangeState(EnemyState.Recuperando);
                    }
                    break;
                }

                case EnemyState.Recuperando:
                    transform.position = (Vector2)transform.position + retreat * dt * (1f - StateTime);
                    Animate();
                    if (StateTime >= 0.9f) ChangeState(EnemyState.Ataque);
                    break;
            }
        }

        void Animate()
        {
            if (HasFrames) ShowFrame((int)((Time.time + phase) * 6f) % frames.Length);
        }

        protected override void Die()
        {
            if (alert != null) alert.enabled = false;
            if (luz != null) luz.enabled = false;
            Poeira(10, 1.6f); // se desfaz em areia levada pelo vento
            base.Die();
        }

        void Poeira(int count, float spread)
        {
            if (poeira == null) return;
            for (int i = 0; i < count; i++)
            {
                var at = (Vector2)transform.position + new Vector2(Random.Range(-spread, spread) * 0.5f, Random.Range(0f, 0.5f));
                var a = AnimSprite.Spawn(new[] { poeira }, at, Random.Range(1.6f, 3f), 1f, 25);
                a.loop = true;
                a.lifetime = Random.Range(0.5f, 1f);
                a.velocity = new Vector2(Random.Range(0.6f, 2.2f), Random.Range(0.2f, 1.2f)); // o vento leva para a direita
                a.Renderer.color = Areia;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 1f, 1f);
            Gizmos.DrawWireSphere(transform.position, wakeRange);
        }
    }
}
