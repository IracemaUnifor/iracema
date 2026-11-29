using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Espírito do Sertão (Fase 3, quadros 32 e 33): um redemoinho de poeira e brasas que ganha forma
    /// ao anoitecer e luta ao lado de uma cascavel. Desliza rente ao chão e alterna provas; depois de
    /// cada uma assenta a poeira e fica ao alcance da lança.
    ///   Fase 1: redemoinho que atravessa a arena (pule por cima!) e brasas em arco.
    ///   Fase 2: + chuva de brasas caindo do céu; chama outra cascavel.
    ///   Fase 3: + anéis de brasas em espiral; tudo mais rápido.
    /// </summary>
    public class EspiritoDoSertao : ChefeDoRio
    {
        [Header("Arena")]
        public float minX = -8f, maxX = 8f, groundY = 0f;

        [Header("Visual")]
        public SpriteRenderer glow;
        [Tooltip("Nuvem de poeira que gira aos pés do espírito.")]
        public Sprite poeira;

        [Header("Cascavel")]
        [Tooltip("Onde a cascavel aparece (relativo ao centro da arena).")]
        public float cascavelOffset = -4f;

        int round, shots, lastPhase = 1;
        float targetX, shotClock, dustClock, spin;
        float dashFrom, dashTo;
        EnemyBase cascavel;

        static readonly Color Brasa = new Color(1f, 0.55f, 0.15f, 0.7f);
        static readonly Color Areia = new Color(0.9f, 0.68f, 0.45f, 0.65f);

        float Hover => groundY + 0.15f;

        public override void Activate()
        {
            base.Activate();
            Hud.ShowBoss(this); // a arena já mostra; garante a barra de vida mesmo se o chefe for ativado direto
            lastPhase = 1;
            round = 0;
            ChamarCascavel();
        }

        public override void ResetFight(Vector2 position)
        {
            if (cascavel != null) Destroy(cascavel.gameObject);
            cascavel = null;
            if (body != null) body.transform.localRotation = Quaternion.identity;
            base.ResetFight(position);
        }

        protected override void Die()
        {
            if (cascavel != null && !cascavel.IsDead) cascavel.TakeHit(999, transform.position);
            if (body != null) body.transform.localRotation = Quaternion.identity;
            // as brasas se apagam: um último sopro de poeira
            for (int i = 0; i < 14; i++) Poeira(1.4f, 2.5f);
            base.Die();
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead || body == null) return;
            // corpo de vento: balança, "respira" e tremula mesmo parado
            float t = Time.time;
            float sway = State == EnemyState.Ataque && round % Kinds == 0 ? 14f : 5f;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.1f) * sway);
            float breathe = 1f + Mathf.Sin(t * 5.3f) * 0.03f;
            body.transform.localScale = new Vector3(baseScale.x * (2f - breathe), baseScale.y * breathe, 1f);
            var c = body.color;
            body.color = new Color(c.r, c.g, c.b, 0.82f + Mathf.Sin(t * 17f) * 0.08f);
        }

        int Kinds => Phase == 1 ? 2 : Phase == 2 ? 3 : 4;

        protected override void Act()
        {
            var pos = (Vector2)transform.position;
            if (Phase != lastPhase)
            {
                lastPhase = Phase;
                CameraFollow.Shake(0.15f, 0.4f);
                AudioManager.Play(Sfx.Roar);
                if (Phase >= 2) ChamarCascavel();
            }
            Particulas(pos);

            switch (State)
            {
                case EnemyState.Patrulha: // escolhe um lado longe da Iracema e desliza até lá
                    if (timer < Time.deltaTime * 1.5f)
                    {
                        float side = PlayerPos.x > (minX + maxX) / 2f ? -1f : 1f;
                        if (Random.value < 0.3f) side = -side;
                        targetX = side < 0f ? minX + 2.5f : maxX - 2.5f;
                    }
                    pos = Vector2.MoveTowards(pos, new Vector2(targetX, Hover + Mathf.Sin(Time.time * 2.4f) * 0.15f),
                                              (3.2f + Phase * 0.8f) * Time.deltaTime);
                    transform.position = pos;
                    FacePlayer();
                    if (timer >= (Phase == 3 ? 0.9f : 1.3f) && Mathf.Abs(pos.x - targetX) < 0.3f)
                    {
                        round++;
                        shots = 0;
                        shotClock = 0f;
                        Go(EnemyState.Alerta);
                    }
                    break;

                case EnemyState.Alerta: // junta poeira e brasas: aviso do próximo golpe
                    transform.position = new Vector2(pos.x + Mathf.Sin(timer * 60f) * 0.04f, pos.y);
                    dustClock += Time.deltaTime;
                    if (dustClock > 0.05f) { dustClock = 0f; Poeira(0.8f, 1.6f); }
                    if (timer >= (Phase == 3 ? 0.4f : 0.6f))
                    {
                        dashFrom = pos.x;
                        dashTo = pos.x < (minX + maxX) / 2f ? maxX - 1.2f : minX + 1.2f;
                        Go(EnemyState.Ataque);
                    }
                    break;

                case EnemyState.Ataque:
                    switch (round % Kinds)
                    {
                        case 1: Brasas(); break;
                        case 2: Chuva(); break;
                        case 3: Espiral(); break;
                        default: Redemoinho(); break;
                    }
                    break;

                case EnemyState.Recuperando: // a poeira assenta: hora de atacar
                    pos = Vector2.MoveTowards(pos, new Vector2(pos.x, groundY), 3f * Time.deltaTime);
                    transform.position = pos;
                    if (glow != null) glow.color = new Color(1f, 0.5f, 0.2f, 0.15f);
                    if (timer >= (Phase == 3 ? 1.2f : Phase == 2 ? 1.6f : 2.1f)) Go(EnemyState.Patrulha);
                    break;
            }
        }

        /// <summary>Atravessa a arena rente ao chão girando: a Iracema precisa pular por cima ou subir numa pedra.</summary>
        void Redemoinho()
        {
            float dur = Phase == 3 ? 1.0f : 1.4f;
            float u = Mathf.Clamp01(timer / dur);
            float e = u * u * (3f - 2f * u);
            transform.position = new Vector2(Mathf.Lerp(dashFrom, dashTo, e), Hover);
            Facing = dashTo > dashFrom ? 1 : -1;
            dustClock += Time.deltaTime;
            if (dustClock > 0.03f) { dustClock = 0f; Poeira(1f, 2f); }
            if (u >= 1f) Go(EnemyState.Recuperando);
        }

        Vector2 Maos => (Vector2)transform.position + new Vector2(Facing * 0.6f, 2f);

        /// <summary>Joga brasas em arco que caem onde a Iracema está (e um pouco antes e depois).</summary>
        void Brasas()
        {
            FacePlayer();
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Phase == 1 ? 0.75f : 0.55f;
            var from = Maos;
            var spread = Phase == 1 ? new[] { 0f } : new[] { -1.6f, 0f, 1.6f };
            foreach (var dx in spread)
            {
                var target = new Vector2(PlayerPos.x + dx, groundY + 0.3f);
                Shoot(from, Arco(from, target, 0.95f, 1f), 1f, 2.2f);
            }
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 3) Go(EnemyState.Recuperando);
        }

        /// <summary>Brasas caindo do céu escuro: algumas aleatórias e uma sempre em cima da Iracema.</summary>
        void Chuva()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Phase == 3 ? 0.13f : 0.18f;
            float x = shots % 4 == 0 ? PlayerPos.x : Random.Range(minX + 0.5f, maxX - 0.5f);
            Shoot(new Vector2(x, groundY + 9f), new Vector2(Random.Range(-0.4f, 0.4f), -2.5f), 0.8f, 2f);
            if (++shots >= 10 + Phase * 3) Go(EnemyState.Recuperando);
        }

        /// <summary>Anéis de brasas girando, cada um um pouco torto em relação ao anterior.</summary>
        void Espiral()
        {
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = 0.45f;
            spin += 15f;
            var c = (Vector2)transform.position + Vector2.up * 1.4f;
            for (int i = 0; i < 10; i++)
            {
                float a = (spin + i * 36f) * Mathf.Deg2Rad;
                Shoot(c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f, 0f, 2f);
            }
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 4) Go(EnemyState.Recuperando);
        }

        /// <summary>Velocidade para ir de <paramref name="from"/> a <paramref name="to"/> em <paramref name="time"/> s com gravidade.</summary>
        static Vector2 Arco(Vector2 from, Vector2 to, float time, float gravityScale)
        {
            float g = -Physics2D.gravity.y * gravityScale;
            return new Vector2((to.x - from.x) / time, (to.y - from.y + 0.5f * g * time * time) / time);
        }

        void ChamarCascavel()
        {
            if (minionTemplate == null || (cascavel != null && !cascavel.IsDead)) return;
            float x = Mathf.Clamp((minX + maxX) / 2f + cascavelOffset * (Random.value < 0.5f ? 1f : -1f), minX + 1f, maxX - 1f);
            if (cascavel != null) Destroy(cascavel.gameObject);
            cascavel = Instantiate(minionTemplate, new Vector3(x, groundY + 0.05f, 0f), Quaternion.identity);
            cascavel.name = "Cascavel";
            cascavel.gameObject.SetActive(true);
            for (int i = 0; i < 6; i++) Poeira(0.8f, 1.5f, x);
        }

        void Particulas(Vector2 pos)
        {
            if (glow != null && State != EnemyState.Recuperando)
            {
                float pulse = Mathf.Sin(Time.time * 4f);
                glow.color = new Color(1f, 0.5f, 0.2f, 0.3f + Phase * 0.06f + pulse * 0.08f);
                glow.transform.localScale = Vector3.one * (6f + pulse * 0.5f + Phase * 0.4f);
            }
            if (Random.value < Time.deltaTime * 14f)
                Efeitos.Brilho(pos + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0.3f, 2.6f)), Brasa,
                               Random.Range(0.25f, 0.5f), 0.7f);
            if (Random.value < Time.deltaTime * 8f) Poeira(0.6f, 1.2f);
        }

        /// <summary>Nuvem de poeira girando ao redor dos pés.</summary>
        void Poeira(float minScale, float maxScale, float? atX = null)
        {
            if (poeira == null) return;
            float x = atX ?? transform.position.x;
            var at = new Vector2(x + Random.Range(-0.9f, 0.9f), groundY + Random.Range(0f, 0.6f));
            var a = AnimSprite.Spawn(new[] { poeira }, at, Random.Range(minScale, maxScale) * 2f, 1f, 25);
            a.loop = true;
            a.lifetime = Random.Range(0.6f, 1.1f);
            a.velocity = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(0.4f, 1.6f));
            a.Renderer.color = Areia;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.1f);
            Gizmos.DrawLine(new Vector3(minX, groundY), new Vector3(maxX, groundY));
        }
    }
}
