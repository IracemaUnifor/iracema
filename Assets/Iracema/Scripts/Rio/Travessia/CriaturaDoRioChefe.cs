using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Criatura do Rio (quadro 19), na poça entre as pedras. Mergulha, surge num dos lados ("!"),
    /// cospe água em leque e fica exposta; de tempos em tempos salta por cima da poça.
    /// Fase 2: jatos d'água sobem sob as plataformas baixas e o leque abre mais.
    /// Fase 3: chama piranhas, salta com mais frequência e mergulha mais rápido.
    /// Estados: Recuperando (submersa) → Alerta (surgindo) → Ataque (cuspe/salto) → Patrulha (exposta).
    /// </summary>
    public class CriaturaDoRioChefe : ChefeDoRio
    {
        public float waterY = -1.6f;
        public float leftX = -3f;
        public float rightX = 3f;
        [Tooltip("Quanto o corpo sobe acima da água quando fica exposto (alcance da lança das plataformas baixas).")]
        public float exposed = 0.3f;
        [Tooltip("Onde ficam as plataformas baixas (x de cada uma): os jatos sobem ali.")]
        public float[] lowPlatforms = { -5f, 5f };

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
                    if (timer >= (Phase == 3 ? 0.5f : Phase == 2 ? 0.8f : 1.1f))
                    {
                        rounds++;
                        // surge num lado sorteado: às vezes perto da Iracema, às vezes do outro lado da poça
                        x = Random.value < 0.5f ? leftX : rightX;
                        Facing = PlayerPos.x < x ? -1 : 1;
                        transform.position = new Vector3(x, waterY - 1.2f, 0f);
                        SetVisible(true);
                        if (Phase >= 2)
                            foreach (var px in lowPlatforms) Geyser(px + Random.Range(-0.6f, 0.6f), waterY, 4.5f, 0.9f);
                        if (Phase == 3 && rounds % 2 == 0)
                        {
                            Minion(new Vector2(leftX - 1.5f, waterY - 0.5f));
                            Minion(new Vector2(rightX + 1.5f, waterY - 0.5f));
                        }
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta: // sobe da água tremendo
                    pos.y = Mathf.Lerp(waterY - 1.2f, waterY + exposed, timer / 0.6f);
                    pos.x = x + Mathf.Sin(timer * 50f) * 0.04f;
                    transform.position = pos;
                    if (timer >= 0.6f)
                    {
                        leaping = rounds % (Phase == 3 ? 2 : 3) == 0;
                        if (leaping)
                        {
                            leapFrom = transform.position;
                            leapTo = new Vector2(x == leftX ? rightX : leftX, waterY + exposed);
                            Efeitos.Respingo(leapFrom + Vector2.up * 0.5f, 4f);
                        }
                        else Spit();
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    if (leaping)
                    {
                        float u = Mathf.Clamp01(timer / (Phase == 3 ? 0.85f : 1.1f));
                        var p = Vector2.Lerp(leapFrom, leapTo, u) + Vector2.up * (Mathf.Sin(Mathf.PI * u) * 4.6f);
                        Facing = leapTo.x > leapFrom.x ? 1 : -1;
                        transform.position = p;
                        if (u >= 1f)
                        {
                            Efeitos.Respingo(leapTo + Vector2.up * 0.5f, 4f);
                            Go(EnemyState.Recuperando);
                        }
                    }
                    else if (timer >= 0.3f)
                    {
                        if (Phase >= 2 && timer < 0.35f) Spit();
                        Go(EnemyState.Patrulha);
                    }
                    break;

                case EnemyState.Patrulha: // exposta, balançando: hora de acertar
                    pos.y = waterY + exposed + Mathf.Sin(timer * 3f) * 0.15f;
                    transform.position = pos;
                    if (timer >= (Phase == 3 ? 1.2f : 1.8f)) Go(EnemyState.Recuperando);
                    break;
            }
        }

        void Spit()
        {
            var mouth = (Vector2)transform.position + new Vector2(Facing * 1.2f, 1.4f);
            float dx = PlayerPos.x - mouth.x;
            var spreads = Phase == 1 ? new[] { -1.2f, 0f, 1.2f } : new[] { -2.4f, -1.2f, 0f, 1.2f, 2.4f };
            foreach (var spread in spreads)
                Shoot(mouth, new Vector2(Mathf.Clamp(dx * 0.9f + spread, -10f, 10f), 6.5f), 2.2f);
            AudioManager.Play(Sfx.Roar);
        }
    }
}
