using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fantasma das Dunas (Fase 4, quadros 38 e 39): ergue-se da areia e conta o nascimento de Moacir.
    /// Flutua pela arena e alterna provas; depois de cada uma desce perto do chão e fica ao alcance da lança.
    ///   Fase 1: afunda na areia e ressurge embaixo da Iracema (a areia mexe antes, como aviso) e
    ///           joga rajadas de areia em leque.
    ///   Fase 2: + chama dois fantasmas da areia (o coro).
    ///   Fase 3: + onda de areia que varre a arena (pule, dê o dash ou use o amuleto). Tudo mais rápido.
    /// </summary>
    public class FantasmaDasDunas : ChefeDoRio
    {
        [Header("Arena")]
        public float minX = -8f, maxX = 8f, groundY = 0f;
        public float flyY = 2f;

        [Header("Visual")]
        public SpriteRenderer glow;
        public Sprite poeira;
        public float alpha = 0.9f;

        [Header("Onda de areia (modelo desligado na cena)")]
        public OndaDeAreia ondaTemplate;

        int round, shots, lastPhase = 1;
        float targetX, shotClock, dustClock, emergeX;
        bool submerged;
        readonly List<GameObject> ondas = new List<GameObject>();

        static readonly Color Ciano = new Color(0.55f, 0.95f, 1f, 0.35f);
        static readonly Color Areia = new Color(0.95f, 0.8f, 0.5f, 0.75f);

        public override void Activate()
        {
            base.Activate();
            Hud.ShowBoss(this); // a arena já mostra; garante a barra mesmo se o chefe for ativado direto
            lastPhase = 1;
            round = 0;
        }

        public override void ResetFight(Vector2 position)
        {
            LimparOndas();
            submerged = false;
            SetAlpha(alpha);
            base.ResetFight(position);
        }

        protected override void Die()
        {
            LimparOndas();
            SetVisible(true);
            for (int i = 0; i < 18; i++) Poeira(1.2f, 2.6f, transform.position.x, transform.position.y);
            base.Die();
        }

        void LimparOndas()
        {
            foreach (var o in ondas) if (o != null) Destroy(o);
            ondas.Clear();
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
            }
            Particulas(pos);

            switch (State)
            {
                case EnemyState.Patrulha: // flutua até um lado longe da Iracema
                    if (timer < Time.deltaTime * 1.5f)
                    {
                        float side = PlayerPos.x > (minX + maxX) / 2f ? -1f : 1f;
                        if (Random.value < 0.3f) side = -side;
                        targetX = side < 0f ? minX + 2.5f : maxX - 2.5f;
                    }
                    pos = Vector2.MoveTowards(pos, new Vector2(targetX, groundY + flyY + Mathf.Sin(Time.time * 2f) * 0.3f),
                                              (3f + Phase * 0.7f) * Time.deltaTime);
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

                case EnemyState.Alerta: // treme e junta areia: aviso do próximo golpe
                    transform.position = new Vector2(pos.x + Mathf.Sin(timer * 60f) * 0.04f, pos.y);
                    dustClock += Time.deltaTime;
                    if (dustClock > 0.06f) { dustClock = 0f; Poeira(0.8f, 1.6f, pos.x, groundY); }
                    if (timer >= (Phase == 3 ? 0.4f : 0.6f)) Go(EnemyState.Ataque);
                    break;

                case EnemyState.Ataque:
                    switch (round % Kinds)
                    {
                        case 1: Rajada(); break;
                        case 2: Coro(); break;
                        case 3: Onda(); break;
                        default: Bote(); break;
                    }
                    break;

                case EnemyState.Recuperando: // desce perto da areia, cansado: hora de atacar
                    pos = Vector2.MoveTowards(pos, new Vector2(pos.x, groundY + 0.2f), 3f * Time.deltaTime);
                    transform.position = pos;
                    if (glow != null) glow.color = new Color(Ciano.r, Ciano.g, Ciano.b, 0.12f);
                    if (timer >= (Phase == 3 ? 1.2f : Phase == 2 ? 1.6f : 2.1f)) Go(EnemyState.Patrulha);
                    break;
            }
        }

        /// <summary>Afunda na areia e ressurge embaixo da Iracema. A areia mexe antes, como aviso.</summary>
        void Bote()
        {
            float sink = 0.45f, warn = (Phase == 3 ? 0.6f : 0.85f) * Dificuldade.AvisoPerigos, rise = 0.35f;
            var pos = (Vector2)transform.position;
            if (timer < sink) // afundando
            {
                transform.position = Vector2.MoveTowards(pos, new Vector2(pos.x, groundY - 1.5f), 9f * Time.deltaTime);
                SetAlpha(alpha * (1f - timer / sink));
                return;
            }
            if (!submerged)
            {
                submerged = true;
                SetVisible(false);
                emergeX = Mathf.Clamp(PlayerPos.x, minX + 1f, maxX - 1f);
            }
            if (timer < sink + warn) // a areia mexe onde ele vai sair (segue a Iracema no começo do aviso)
            {
                if (timer < sink + warn * 0.5f) emergeX = Mathf.Clamp(PlayerPos.x, minX + 1f, maxX - 1f);
                dustClock += Time.deltaTime;
                if (dustClock > 0.04f) { dustClock = 0f; Poeira(0.7f, 1.3f, emergeX, groundY); }
                return;
            }
            if (submerged) // ressurge
            {
                submerged = false;
                transform.position = new Vector2(emergeX, groundY - 1.5f);
                SetVisible(true);
                CameraFollow.Shake(0.12f, 0.25f);
                for (int i = 0; i < 10; i++) Poeira(1f, 2f, emergeX, groundY);
            }
            float u = Mathf.Clamp01((timer - sink - warn) / rise);
            transform.position = new Vector2(emergeX, Mathf.Lerp(groundY - 1.5f, groundY + 0.6f, u));
            SetAlpha(alpha * u);
            if (u >= 1f) Go(EnemyState.Recuperando);
        }

        Vector2 Maos => (Vector2)transform.position + new Vector2(Facing * 0.8f, 1.6f);

        /// <summary>Rajadas de areia em leque na direção da Iracema.</summary>
        void Rajada()
        {
            FacePlayer();
            shotClock -= Time.deltaTime;
            if (shotClock > 0f) return;
            shotClock = Phase == 1 ? 0.8f : 0.6f;
            var from = Maos;
            var aim = (PlayerPos - from).normalized;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            var spread = Phase == 1 ? new[] { -14f, 0f, 14f } : new[] { -24f, -12f, 0f, 12f, 24f };
            foreach (var d in spread)
            {
                float a = (baseAngle + d) * Mathf.Deg2Rad;
                Shoot(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.5f, 0f, 1.4f);
            }
            AudioManager.Play(Sfx.Hit);
            if (++shots >= 3) Go(EnemyState.Recuperando);
        }

        /// <summary>O coro: dois fantasmas se erguem da areia, um de cada lado da Iracema.</summary>
        void Coro()
        {
            if (shots == 0)
            {
                shots = 1;
                foreach (float dx in new[] { -3f, 3f })
                {
                    float x = Mathf.Clamp(PlayerPos.x + dx, minX + 1f, maxX - 1f);
                    for (int i = 0; i < 6; i++) Poeira(0.8f, 1.5f, x, groundY);
                    Minion(new Vector2(x, groundY + 0.3f), 10f);
                }
            }
            if (timer >= 0.8f) Go(EnemyState.Recuperando);
        }

        /// <summary>Onda de areia de um lado ao outro da arena, vindo do lado em que o fantasma está.</summary>
        void Onda()
        {
            if (shots == 0)
            {
                shots = 1;
                if (ondaTemplate != null)
                {
                    bool fromLeft = transform.position.x < (minX + maxX) / 2f;
                    var o = Instantiate(ondaTemplate);
                    o.fromX = fromLeft ? minX : maxX;
                    o.toX = fromLeft ? maxX : minX;
                    o.groundY = groundY;
                    o.once = true;
                    o.rest = 0f;
                    o.startDelay = 0f;
                    o.gameObject.SetActive(true);
                    ondas.Add(o.gameObject);
                }
            }
            if (timer >= 2.4f) Go(EnemyState.Recuperando);
        }

        void SetAlpha(float a)
        {
            if (body != null) body.color = new Color(body.color.r, body.color.g, body.color.b, a);
            if (glow != null) glow.enabled = a > 0.05f;
        }

        void Particulas(Vector2 pos)
        {
            if (glow != null && State != EnemyState.Recuperando)
            {
                float pulse = Mathf.Sin(Time.time * 3f);
                glow.color = new Color(Ciano.r, Ciano.g, Ciano.b, 0.25f + Phase * 0.05f + pulse * 0.06f);
                glow.transform.localScale = Vector3.one * (5f + pulse * 0.4f + Phase * 0.3f);
            }
            if (!submerged && Random.value < Time.deltaTime * 10f)
                Efeitos.Brilho(pos + new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 2.6f)), Ciano,
                               Random.Range(0.25f, 0.5f), 0.7f);
            if (!submerged && Random.value < Time.deltaTime * 8f) Poeira(0.6f, 1.2f, pos.x, pos.y);
        }

        /// <summary>Areia levada pelo vento (sempre para a direita, como o vento do litoral).</summary>
        void Poeira(float minScale, float maxScale, float x, float y)
        {
            if (poeira == null) return;
            var at = new Vector2(x + Random.Range(-0.9f, 0.9f), y + Random.Range(0f, 0.6f));
            var a = AnimSprite.Spawn(new[] { poeira }, at, Random.Range(minScale, maxScale) * 2f, 1f, 25);
            a.loop = true;
            a.lifetime = Random.Range(0.6f, 1.1f);
            a.velocity = new Vector2(Random.Range(0.3f, 2f), Random.Range(0.4f, 1.6f));
            a.Renderer.color = Areia;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 1f, 1f);
            Gizmos.DrawLine(new Vector3(minX, groundY), new Vector3(maxX, groundY));
            Gizmos.DrawLine(new Vector3(minX, groundY + flyY), new Vector3(maxX, groundY + flyY));
        }
    }
}
