using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Poraquê (enguia-elétrica) do fundo do rio. Nada em vaivém e, de tempos em tempos, pisca
    /// (aviso) e solta uma descarga em volta de si. Durante o choque não dá para chegar perto.
    /// </summary>
    public class Poraque : EnemyBase
    {
        public float range = 3f;
        public float speed = 1.6f;
        public float shockRadius = 2.2f;
        public float shockEvery = 3.2f;
        public SpriteRenderer aura;
        public CircleCollider2D shock;

        Vector2 home;
        float t, clock;
        enum Fase { Nada, Pisca, Choque }
        Fase fase;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            home = transform.position;
            speed *= Dificuldade.VelocidadeBichos;
            shockEvery *= Dificuldade.IntervaloPerigos;
            clock = Random.Range(0f, shockEvery);
            if (shock != null) { shock.radius = shockRadius; shock.enabled = false; }
            if (aura != null) aura.enabled = false;
        }

        protected override void Tick()
        {
            t += Time.deltaTime;
            clock += Time.deltaTime;
            switch (fase)
            {
                case Fase.Nada:
                    float x = home.x + Mathf.Sin(t * speed / Mathf.Max(0.5f, range)) * range;
                    Facing = x >= transform.position.x ? 1 : -1;
                    transform.position = new Vector3(x, home.y + Mathf.Sin(t * 3f) * 0.25f, 0f);
                    if (clock >= shockEvery) { fase = Fase.Pisca; clock = 0f; }
                    break;
                case Fase.Pisca:
                    if (aura != null)
                    {
                        aura.enabled = Mathf.Repeat(clock, 0.16f) < 0.08f;
                        aura.color = new Color(1f, 0.95f, 0.4f, 0.35f);
                        aura.transform.localScale = Vector3.one * (shockRadius * 0.9f); // brilho de 1,5 un: escala 1,35 x raio cobre o choque
                    }
                    if (clock >= 0.8f) { fase = Fase.Choque; clock = 0f; if (shock != null) shock.enabled = true; AudioManager.Play(Sfx.Hit); }
                    break;
                case Fase.Choque:
                    if (aura != null)
                    {
                        aura.enabled = true;
                        aura.color = new Color(1f, 1f, 0.55f, 0.55f + Mathf.Sin(clock * 60f) * 0.25f);
                        aura.transform.localScale = Vector3.one * (shockRadius * 1.35f * (0.92f + Mathf.Sin(clock * 40f) * 0.08f));
                    }
                    if (clock >= 0.9f)
                    {
                        fase = Fase.Nada;
                        clock = 0f;
                        if (shock != null) shock.enabled = false;
                        if (aura != null) aura.enabled = false;
                    }
                    break;
            }
        }
    }
}
