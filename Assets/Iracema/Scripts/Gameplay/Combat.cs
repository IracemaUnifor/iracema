using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>Algo que pode levar golpes da Iracema (inimigos, plantas sagradas, fogueiras).</summary>
    public interface IDamageable
    {
        /// <param name="amount">Dano.</param>
        /// <param name="from">Posição de onde veio o golpe (para empurrão).</param>
        void TakeHit(int amount, Vector2 from);
    }

    /// <summary>Fórmulas de movimento usadas por projéteis e saltos dos inimigos.</summary>
    public static class Ballistics
    {
        /// <summary>
        /// Velocidade inicial para ir de <paramref name="from"/> até <paramref name="to"/> num arco
        /// cujo ponto mais alto fica <paramref name="apex"/> unidades acima do mais alto dos dois pontos.
        /// Sobe: vy = √(2·g·h₁); desce: t₂ = √(2·h₂/g); vx = Δx / (t₁ + t₂).
        /// </summary>
        public static Vector2 LaunchVelocity(Vector2 from, Vector2 to, float gravity, float apex = 1f)
        {
            float g = Mathf.Abs(gravity);
            float top = Mathf.Max(from.y, to.y) + Mathf.Max(0.1f, apex);
            float up = top - from.y, down = top - to.y;
            float vy = Mathf.Sqrt(2f * g * up);
            float t = vy / g + Mathf.Sqrt(2f * down / g);
            return new Vector2((to.x - from.x) / t, vy);
        }

        /// <summary>Tempo de voo do arco calculado em <see cref="LaunchVelocity"/>.</summary>
        public static float FlightTime(Vector2 from, Vector2 to, float gravity, float apex = 1f)
        {
            float g = Mathf.Abs(gravity);
            float top = Mathf.Max(from.y, to.y) + Mathf.Max(0.1f, apex);
            return Mathf.Sqrt(2f * (top - from.y) / g) + Mathf.Sqrt(2f * (top - to.y) / g);
        }
    }

    public static class Hits
    {
        static readonly List<Collider2D> buffer = new List<Collider2D>();
        static readonly HashSet<IDamageable> done = new HashSet<IDamageable>();

        /// <summary>Acerta tudo que for IDamageable dentro da caixa. Retorna quantos foram atingidos.</summary>
        public static int Box(Vector2 center, Vector2 size, int mask, int damage, Vector2 from,
                              HashSet<IDamageable> alreadyHit = null)
        {
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = mask };
            buffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, filter, buffer);
            done.Clear();
            int count = 0;
            foreach (var col in buffer)
            {
                var d = col.GetComponentInParent<IDamageable>();
                if (d == null || done.Contains(d)) continue;
                if (alreadyHit != null && !alreadyHit.Add(d)) continue;
                done.Add(d);
                d.TakeHit(damage, from);
                count++;
            }
            return count;
        }
    }
}
