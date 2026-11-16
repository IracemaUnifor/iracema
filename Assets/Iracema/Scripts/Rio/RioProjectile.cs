using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Projétil do rio: lança, flecha, faca e tocha da Iracema (acertam <see cref="RioEnemy"/>) e
    /// orbes d'água dos espíritos (acertam a canoa). Reta ou parábola, conforme <see cref="gravity"/>.
    /// </summary>
    public class RioProjectile : MonoBehaviour
    {
        public Vector2 velocity;
        public float gravity;
        public int damage = 1;
        public float lifetime = 2f;
        public float radius = 0.3f;
        public bool fromPlayer = true;
        [Tooltip("Atravessa os alvos (tocha).")]
        public bool pierce;
        public float spin;
        public Sprite[] frames;

        SpriteRenderer sr;
        readonly HashSet<RioEnemy> hitAlready = new HashSet<RioEnemy>();

        public static RioProjectile Spawn(Sprite sprite, Vector2 position, Vector2 velocity, int damage, bool fromPlayer,
                                          float scale, Transform parent)
        {
            var go = new GameObject(fromPlayer ? "Arremesso" : "Orbe");
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = 400;
            var p = go.AddComponent<RioProjectile>();
            p.velocity = velocity;
            p.damage = damage;
            p.fromPlayer = fromPlayer;
            return p;
        }

        void Awake() => sr = GetComponent<SpriteRenderer>();

        void Update()
        {
            float dt = Rio.Dt;
            if (dt <= 0f) return;
            velocity.y -= gravity * dt;
            transform.position += (Vector3)(velocity * dt);
            if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);
            else if (velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            if (frames != null && frames.Length > 0)
                sr.sprite = frames[(int)(Time.time * 10f) % frames.Length];

            lifetime -= dt;
            var pos = (Vector2)transform.position;
            if (lifetime <= 0f || Mathf.Abs(pos.x) > 13f || pos.y < -7f || pos.y > 7f)
            {
                Destroy(gameObject);
                return;
            }

            if (fromPlayer)
            {
                var targets = RioEnemy.All;
                for (int i = targets.Count - 1; i >= 0; i--)
                {
                    var e = targets[i];
                    if (e == null || hitAlready.Contains(e) || !e.Contains(pos, radius)) continue;
                    e.TakeHit(damage, pos - velocity.normalized);
                    AudioManager.Play(Sfx.Hit);
                    hitAlready.Add(e);
                    if (!pierce)
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            else
            {
                var canoa = Canoa.Instance;
                if (canoa != null && canoa.Overlaps(pos, radius))
                {
                    canoa.Hurt(damage, pos);
                    Destroy(gameObject);
                }
            }
        }
    }
}
