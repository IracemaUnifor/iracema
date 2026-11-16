using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// A Iracema descendo o rio (Fase 2): primeiro na canoa do seu povo, depois de pé num tronco
    /// quando a correnteza parte a canoa (quadro 17_5). Conduz em oito direções dentro de
    /// <see cref="Rio.Bounds"/>, arremessa a lança para a frente e usa as subarmas da pilha.
    /// Vida, Seiva e conchas são as mesmas da jornada (<see cref="RunState"/>).
    /// </summary>
    public class Canoa : MonoBehaviour
    {
        public static Canoa Instance { get; private set; }

        [Header("Visual")]
        public SpriteRenderer boat;
        public SpriteRenderer iracema;
        public SpriteRenderer shield;
        public Sprite canoaSprite;
        public Sprite jangadaSprite;
        public Sprite[] idleFrames;
        public Sprite[] throwFrames;
        public Sprite hurtFrame;

        [Header("Movimento")]
        public float speed = 5.5f;
        [Tooltip("Na linha d'água o \"subir/descer\" é profundidade: anda mais devagar que na horizontal.")]
        public float verticalFactor = 0.7f;
        public float accel = 24f;
        public Vector2 halfSize = new Vector2(1.1f, 0.3f);

        [Header("Armas")]
        public Sprite spearSprite;
        public Sprite arrowSprite;
        public Sprite knifeSprite;
        public Sprite torchSprite;
        public int spearDamage = 1;
        public float throwCooldown = 0.32f;
        public float amuletoSeconds = 3f;
        public Transform projectiles;

        public bool IsDead { get; private set; }
        public bool IsRaft { get; private set; }

        Vector2 vel, push;
        float invulnerable, intangible, cooldown, throwAnim, hurtAnim, frameClock;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Place(Vector2 p)
        {
            transform.position = p;
            vel = push = Vector2.zero;
        }

        public void SetRaft(bool raft)
        {
            IsRaft = raft;
            boat.sprite = raft ? jangadaSprite : canoaSprite;
        }

        public void Respawn(Vector2 p)
        {
            StopAllCoroutines();
            IsDead = false;
            Place(p);
            transform.rotation = Quaternion.identity;
            boat.color = iracema.color = Color.white;
            invulnerable = 2f;
            intangible = 0f;
        }

        public Rect Box => new Rect((Vector2)transform.position - halfSize, halfSize * 2f);

        public bool Overlaps(Vector2 p, float r) =>
            !IsDead && Mathf.Abs(p.x - transform.position.x) < halfSize.x + r
                    && Mathf.Abs(p.y - (transform.position.y + 0.5f)) < halfSize.y + 0.5f + r;

        void Update()
        {
            float dt = Rio.Dt;
            Animate();
            if (IsDead || dt <= 0f) return;

            invulnerable -= dt;
            intangible -= dt;
            cooldown -= dt;

            // ---- conduzir
            var input = RioInput.Move;
            float s = IsRaft ? speed * 0.88f : speed;
            var target = new Vector2(input.x * s, input.y * s * verticalFactor);
            vel = Vector2.MoveTowards(vel, target, accel * dt);
            push = Vector2.MoveTowards(push, Vector2.zero, 6f * dt);
            var drift = IsRaft ? new Vector2(0f, Mathf.Sin(Time.time * 1.3f) * 0.25f) : Vector2.zero;
            var p = (Vector2)transform.position + (vel + push + drift) * dt;
            var b = Rio.Bounds;
            p.x = Mathf.Clamp(p.x, b.xMin, b.xMax);
            p.y = Mathf.Clamp(p.y, b.yMin, b.yMax);
            transform.position = p;

            // ---- armas
            if (RioInput.Throw && cooldown <= 0f) ThrowSpear();
            if (GameInput.SubweaponPressed) UseSubweapon();
            int cycle = GameInput.CycleSubweapon;
            if (cycle != 0 && RunState.Cycle(cycle)) AudioManager.Play(Sfx.Move);
            var slot = GameInput.SlotPressed;
            if (slot != Subweapon.Nenhuma && RunState.Select(slot)) AudioManager.Play(Sfx.Move);

            // ---- obstáculos e coletáveis
            var box = Box;
            var hazards = RioHazard.All;
            for (int i = hazards.Count - 1; i >= 0 && i < hazards.Count; i--)
            {
                var h = hazards[i];
                if (h == null || !h.active || !box.Overlaps(h.Box)) continue;
                Hurt(h.damage, h.transform.position);
                if (h.destroyOnHit) Destroy(h.gameObject);
            }
            var pickups = RioPickup.All;
            for (int i = pickups.Count - 1; i >= 0 && i < pickups.Count; i--)
            {
                var k = pickups[i];
                if (k == null) continue;
                var d = (Vector2)k.transform.position - p;
                if (Mathf.Abs(d.x) < halfSize.x + k.radius && Mathf.Abs(d.y) < 0.55f + k.radius) k.Collect();
            }
        }

        void Animate()
        {
            float t = Time.time;
            var y = transform.position.y;
            boat.sortingOrder = Rio.SortFor(y) + 1;
            iracema.sortingOrder = Rio.SortFor(y);
            if (shield != null)
            {
                shield.enabled = intangible > 0f && !IsDead;
                shield.sortingOrder = Rio.SortFor(y) + 2;
                if (shield.enabled) shield.color = new Color(1f, 0.85f, 0.4f, 0.35f + Mathf.Sin(t * 12f) * 0.12f);
            }
            if (IsDead) return;

            float rock = IsRaft ? 4f : 2f;
            boat.transform.localPosition = new Vector3(0f, Mathf.Sin(t * 3f) * 0.04f, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f) * rock + vel.y * 0.6f);

            if (!Rio.Frozen) { throwAnim -= Time.deltaTime; hurtAnim -= Time.deltaTime; }
            frameClock += Time.deltaTime;
            if (hurtAnim > 0f && hurtFrame != null) iracema.sprite = hurtFrame;
            else if (throwAnim > 0f && throwFrames != null && throwFrames.Length > 0)
            {
                int i = Mathf.Clamp((int)((1f - throwAnim / 0.3f) * throwFrames.Length), 0, throwFrames.Length - 1);
                iracema.sprite = throwFrames[i];
            }
            else if (idleFrames != null && idleFrames.Length > 0)
                iracema.sprite = idleFrames[(int)(frameClock * 8f) % idleFrames.Length];

            bool blink = invulnerable > 0f && Mathf.Repeat(t, 0.12f) > 0.07f;
            iracema.enabled = boat.enabled = !blink;
        }

        Vector2 Hand => (Vector2)transform.position + new Vector2(0.7f, 1.05f);

        void ThrowSpear()
        {
            cooldown = throwCooldown;
            throwAnim = 0.3f;
            AudioManager.Play(Sfx.Spear);
            var s = RioProjectile.Spawn(spearSprite, Hand, new Vector2(14f, 0f), spearDamage, true, 1f, projectiles);
            s.radius = 0.25f;
            s.lifetime = 1.4f;
        }

        void UseSubweapon()
        {
            var w = RunState.Equipped;
            if (w == Subweapon.Nenhuma)
            {
                Hud.ShowHint("Nenhuma subarma ainda.", 1.5f);
                return;
            }
            if (!RunState.SpendSeiva(RunState.Cost(w)))
            {
                AudioManager.Play(Sfx.Back);
                Hud.ShowHint($"Falta Seiva: {w.ToString().ToUpperInvariant()} gasta {RunState.Cost(w)}.", 1.8f);
                return;
            }
            throwAnim = 0.3f;
            switch (w)
            {
                case Subweapon.Arco:
                    AudioManager.Play(Sfx.Arrow);
                    RioProjectile.Spawn(arrowSprite, Hand, new Vector2(18f, 0f), 2, true, 1.6f, projectiles).lifetime = 1.2f;
                    break;
                case Subweapon.Faca:
                    // GDD: faca em leque, três pontos (diagonal acima, reto, diagonal abaixo)
                    AudioManager.Play(Sfx.Spear);
                    foreach (float a in new[] { 14f, 0f, -14f })
                    {
                        var v = (Vector2)(Quaternion.Euler(0f, 0f, a) * Vector3.right) * 12f;
                        var k = RioProjectile.Spawn(knifeSprite, Hand, v, 2, true, 1.5f, projectiles);
                        k.lifetime = 0.7f;
                        k.spin = -900f;
                    }
                    break;
                case Subweapon.Tocha:
                    AudioManager.Play(Sfx.Spear);
                    var tocha = RioProjectile.Spawn(torchSprite, Hand, new Vector2(9f, 6f), 4, true, 1.6f, projectiles);
                    tocha.gravity = 12f;
                    tocha.spin = -540f;
                    tocha.pierce = true;
                    tocha.radius = 0.5f;
                    tocha.lifetime = 1.6f;
                    break;
                case Subweapon.Amuleto:
                    // GDD: torna intangível por um curto período
                    AudioManager.Play(Sfx.Pickup);
                    intangible = amuletoSeconds;
                    break;
            }
        }

        public void Hurt(int amount, Vector2 from)
        {
            if (IsDead || Rio.Frozen || invulnerable > 0f || intangible > 0f) return;
            RunState.Damage(amount);
            invulnerable = 1.3f;
            hurtAnim = 0.35f;
            Hud.FlashDamage();
            AudioManager.Play(Sfx.Hurt);
            var away = (Vector2)transform.position - from;
            push = new Vector2(-2.5f, Mathf.Sign(away.y == 0f ? 1f : away.y) * 1.2f);
            if (RunState.Health <= 0) StartCoroutine(Sink());
        }

        IEnumerator Sink()
        {
            IsDead = true;
            iracema.enabled = boat.enabled = true;
            if (hurtFrame != null) iracema.sprite = hurtFrame;
            var start = transform.position;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -25f, t / 1.2f));
                transform.position = start + Vector3.down * (t * 0.5f);
                var c = new Color(1f, 1f, 1f, 1f - t / 1.2f);
                iracema.color = boat.color = c;
                yield return null;
            }
        }
    }
}
