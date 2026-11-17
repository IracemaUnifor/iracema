using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Criatura do Rio (quadro 19), na poça entre as pedras. Mergulha, surge perto de uma das margens
    /// ("!"), cospe água em arco e fica exposta; a cada três subidas salta por cima da Iracema.
    /// Estados: Parado → Recuperando (submersa) → Alerta (surgindo) → Ataque (cuspe/salto) → Patrulha (exposta).
    /// </summary>
    public class CriaturaDoRioChefe : ChefeDoRio
    {
        public float waterY = -1.6f;
        public float leftX = -3f;
        public float rightX = 3f;
        [Tooltip("Quanto o corpo sobe acima da água quando fica exposto (alcance da lança das plataformas baixas).")]
        public float exposed = 0.3f;

        int rounds;
        float x;
        Vector2 leapFrom, leapTo;
        bool leaping;

        public override void Activate()
        {
            base.Activate();
            Go(EnemyState.Recuperando);
        }

        protected override void Act()
        {
            var pos = transform.position;
            switch (State)
            {
                case EnemyState.Recuperando: // submersa
                    SetVisible(false);
                    if (timer >= (Furious ? 0.7f : 1.1f))
                    {
                        rounds++;
                        // surge num lado sorteado: às vezes perto da Iracema, às vezes do outro lado da poça
                        x = Random.value < 0.5f ? leftX : rightX;
                        Facing = PlayerPos.x < x ? -1 : 1;
                        transform.position = new Vector3(x, waterY - 1.2f, 0f);
                        SetVisible(true);
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta: // sobe da água tremendo
                    pos.y = Mathf.Lerp(waterY - 1.2f, waterY + exposed, timer / 0.6f);
                    pos.x = x + Mathf.Sin(timer * 50f) * 0.04f;
                    transform.position = pos;
                    if (timer >= 0.6f)
                    {
                        leaping = rounds % 3 == 0;
                        if (leaping)
                        {
                            leapFrom = transform.position;
                            leapTo = new Vector2(x == leftX ? rightX : leftX, waterY + exposed);
                        }
                        else Spit();
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    if (leaping)
                    {
                        float u = Mathf.Clamp01(timer / 1.1f);
                        var p = Vector2.Lerp(leapFrom, leapTo, u) + Vector2.up * (Mathf.Sin(Mathf.PI * u) * 4.2f);
                        Facing = leapTo.x > leapFrom.x ? 1 : -1;
                        transform.position = p;
                        if (u >= 1f) Go(EnemyState.Recuperando);
                    }
                    else if (timer >= 0.3f)
                    {
                        if (Furious && timer < 0.35f) Spit();
                        Go(EnemyState.Patrulha);
                    }
                    break;

                case EnemyState.Patrulha: // exposta, balançando: hora de acertar
                    pos.y = waterY + exposed + Mathf.Sin(timer * 3f) * 0.15f;
                    transform.position = pos;
                    if (timer >= (Furious ? 1.4f : 2f)) Go(EnemyState.Recuperando);
                    break;
            }
        }

        void Spit()
        {
            var mouth = (Vector2)transform.position + new Vector2(Facing * 1.2f, 1.4f);
            float dx = PlayerPos.x - mouth.x;
            foreach (var spread in new[] { -1.2f, 0f, 1.2f })
                Shoot(mouth, new Vector2(Mathf.Clamp(dx * 0.9f + spread, -9f, 9f), 6.5f), 2.2f);
            AudioManager.Play(Sfx.Roar);
        }
    }
}
