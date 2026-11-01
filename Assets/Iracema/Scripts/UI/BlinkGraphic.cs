using UnityEngine;

namespace Iracema
{
    /// <summary>Pisca um elemento no estilo arcade (liga/desliga). SetFast() acelera ao confirmar.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BlinkGraphic : MonoBehaviour
    {
        [Tooltip("Duração de um ciclo completo, em segundos.")]
        public float period = 1.2f;
        [Range(0f, 1f), Tooltip("Fração do ciclo em que fica visível.")]
        public float visibleFraction = 0.7f;
        public float fastPeriod = 0.1f;

        CanvasGroup group;
        float time;
        bool fast;

        void Awake() => group = GetComponent<CanvasGroup>();

        public void SetFast()
        {
            fast = true;
            time = 0f;
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            float p = fast ? fastPeriod : period;
            float fraction = fast ? 0.5f : visibleFraction;
            group.alpha = (time % p) < p * fraction ? 1f : 0f;
        }
    }
}
