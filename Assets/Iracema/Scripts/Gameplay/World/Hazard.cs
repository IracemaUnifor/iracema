using UnityEngine;

namespace Iracema
{
    /// <summary>Machuca a Iracema ao encostar (espinhos, corpo dos inimigos).</summary>
    public class Hazard : MonoBehaviour
    {
        public int damage = 1;

        void OnTriggerStay2D(Collider2D other)
        {
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p != null) p.Hurt(damage, transform.position);
        }
    }
}
