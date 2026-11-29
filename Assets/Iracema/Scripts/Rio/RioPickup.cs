using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>Coletável que desce o rio: Seiva, fruto (vida), conchas ou subarma.</summary>
    public class RioPickup : MonoBehaviour
    {
        public PickupKind kind = PickupKind.Seiva;
        public int amount = 1;
        public Subweapon subweapon = Subweapon.Faca;
        public float radius = 0.5f;
        [TextArea] public string message;
        public Transform visual;

        static readonly List<RioPickup> all = new List<RioPickup>();
        public static List<RioPickup> All => all;

        float phase;

        void OnEnable()
        {
            all.Add(this);
            phase = Random.value * 6f;
        }

        void OnDisable() => all.Remove(this);

        void Update()
        {
            if (visual != null) visual.localPosition = Vector3.up * (0.25f + Mathf.Sin(Time.time * 3f + phase) * 0.08f);
        }

        public void Collect()
        {
            switch (kind)
            {
                case PickupKind.Seiva: RunState.AddSeiva(amount); break;
                case PickupKind.Fruto: RunState.Heal(amount); break;
                case PickupKind.Coracao: RunState.AddHeart(amount); break;
                case PickupKind.Concha: RunState.AddConchas(amount); break;
                case PickupKind.Subarma: RunState.Collect(subweapon); break;
            }
            AudioManager.Play(Sfx.Pickup);
            if (!string.IsNullOrEmpty(message)) Hud.ShowHint(message, 4.5f);
            Destroy(gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
