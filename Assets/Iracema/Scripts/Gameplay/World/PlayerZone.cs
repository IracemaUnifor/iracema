using UnityEngine;

namespace Iracema
{
    /// <summary>Base das zonas que reagem quando a Iracema entra.</summary>
    public abstract class PlayerZone : MonoBehaviour
    {
        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p != null && !p.IsDead) OnPlayerEnter(p);
        }

        protected virtual void OnTriggerExit2D(Collider2D other)
        {
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p != null) OnPlayerExit(p);
        }

        protected abstract void OnPlayerEnter(IracemaCombat p);
        protected virtual void OnPlayerExit(IracemaCombat p) { }
    }
}
