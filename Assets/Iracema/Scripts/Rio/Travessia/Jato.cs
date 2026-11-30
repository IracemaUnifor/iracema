using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Jato d'água que explode da correnteza. Borbulha antes (aviso), sobe como uma coluna que machuca
    /// e baixa. Fica repetindo; com <see cref="once"/> sobe uma vez só e some (jatos chamados pelos chefes).
    /// </summary>
    public class Jato : MonoBehaviour
    {
        public float height = 5f;
        public float warn = 0.9f;
        public float up = 1.1f;
        public float rest = 2.2f;
        public float startDelay;
        public bool once;
        public SpriteRenderer column;
        public SpriteRenderer crest;
        public BoxCollider2D hurtBox;
        public Sprite bubble;

        float t;
        enum State { Espera, Aviso, Sobe }
        State state;

        void Start()
        {
            // dificuldade: mais tempo borbulhando antes de subir e, nos jatos fixos, mais folga entre um e outro
            warn *= Dificuldade.AvisoPerigos;
            if (!once) rest *= Dificuldade.IntervaloPerigos;
            t = -startDelay;
            Set(0f);
        }

        void Update()
        {
            t += Time.deltaTime;
            switch (state)
            {
                case State.Espera:
                    if (t >= rest) { state = State.Aviso; t = 0f; }
                    break;
                case State.Aviso: // a água borbulha: o jogador vê onde vai subir
                    if (bubble != null && Random.value < 0.4f)
                    {
                        var b = AnimSprite.Spawn(new[] { bubble }, (Vector2)transform.position + new Vector2(Random.Range(-0.4f, 0.4f), 0f), 2f, 1f, 41);
                        b.loop = true;
                        b.lifetime = 0.5f;
                        b.velocity = new Vector2(0f, Random.Range(1.5f, 3f));
                    }
                    if (t >= warn)
                    {
                        state = State.Sobe;
                        t = 0f;
                        Efeitos.Respingo(transform.position, 3f);
                    }
                    break;
                case State.Sobe:
                    // no fácil a coluna sobe mais devagar (dá tempo de sair de cima)
                    float rise = 0.15f / (Dificuldade.VelocidadeBichos * Dificuldade.VelocidadeBichos);
                    float k = t < rise ? t / rise : t > up - 0.25f ? Mathf.Clamp01((up - t) / 0.25f) : 1f;
                    Set(k);
                    if (t >= up)
                    {
                        Set(0f);
                        if (once) { Destroy(gameObject); return; }
                        state = State.Espera;
                        t = 0f;
                    }
                    break;
            }
        }

        void Set(float k)
        {
            float h = height * k;
            if (column != null)
            {
                column.enabled = h > 0.05f;
                column.size = new Vector2(column.size.x, Mathf.Max(0.01f, h / column.transform.lossyScale.y));
                column.transform.localPosition = new Vector3(0f, h / 2f / transform.lossyScale.y, 0f);
            }
            if (crest != null)
            {
                crest.enabled = h > 0.05f;
                crest.transform.localPosition = new Vector3(0f, h / transform.lossyScale.y, 0f);
            }
            if (hurtBox != null)
            {
                hurtBox.enabled = h > 0.3f;
                hurtBox.size = new Vector2(hurtBox.size.x, Mathf.Max(0.1f, h));
                hurtBox.offset = new Vector2(0f, h / 2f);
            }
        }
    }
}
