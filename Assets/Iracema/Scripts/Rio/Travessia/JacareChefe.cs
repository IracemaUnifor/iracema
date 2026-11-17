using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Jacaré Gigante (quadro 24), na entrada da caverna. Anda devagar até a Iracema, treme ("!") e
    /// dispara num bote pelo chão; depois do bote fica parado, cansado. Furioso, dá dois botes seguidos.
    /// </summary>
    public class JacareChefe : ChefeDoRio
    {
        public float walkSpeed = 1.6f;
        public float dashSpeed = 10f;

        int dashes;

        protected override void Act()
        {
            switch (State)
            {
                case EnemyState.Patrulha:
                    Facing = PlayerPos.x >= transform.position.x ? 1 : -1;
                    rb.linearVelocity = new Vector2(Facing * walkSpeed, rb.linearVelocity.y);
                    if (timer >= 1.6f || Mathf.Abs(PlayerPos.x - transform.position.x) < 4f)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        dashes = Furious ? 2 : 1;
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta:
                    Facing = PlayerPos.x >= transform.position.x ? 1 : -1;
                    if (body != null) body.transform.localPosition = new Vector3(Mathf.Sin(timer * 60f) * 0.05f, 0f, 0f);
                    if (timer >= (Furious ? 0.5f : 0.75f))
                    {
                        if (body != null) body.transform.localPosition = Vector3.zero;
                        AudioManager.Play(Sfx.Roar);
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    rb.linearVelocity = new Vector2(Facing * dashSpeed, rb.linearVelocity.y);
                    if (timer >= 1.1f)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        dashes--;
                        Go(dashes > 0 ? EnemyState.Alerta : EnemyState.Recuperando);
                    }
                    break;

                case EnemyState.Recuperando: // cansado: a hora da lança
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (timer >= (Furious ? 1.2f : 1.8f)) Go(EnemyState.Patrulha);
                    break;
            }
        }
    }
}
