using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Obstáculo ou ataque que fere a canoa ao encostar (pedra, tronco, mordida, orbe d'água).
    /// A colisão é por caixa na linha d'água, sem física, para valer também entre objetos cinemáticos.
    /// </summary>
    public class RioHazard : MonoBehaviour
    {
        public Vector2 halfSize = new Vector2(0.6f, 0.28f);
        public Vector2 offset;
        public int damage = 1;
        [Tooltip("Some ao acertar (orbes). Pedras e troncos continuam no lugar.")]
        public bool destroyOnHit;
        public bool active = true;

        static readonly List<RioHazard> all = new List<RioHazard>();
        public static List<RioHazard> All => all;

        public Rect Box => new Rect((Vector2)transform.position + offset - halfSize, halfSize * 2f);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            var b = Box;
            Gizmos.DrawWireCube(b.center, b.size);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
