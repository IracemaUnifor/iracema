using UnityEngine;

namespace Iracema
{
    /// <summary>Buraco: a Iracema perde vida e volta ao checkpoint.</summary>
    public class KillZone : PlayerZone
    {
        public int damage = 2;
        protected override void OnPlayerEnter(IracemaCombat p) => p.FellIntoPit(damage);
    }
}
