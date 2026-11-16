using UnityEngine;

namespace Iracema
{
    /// <summary>Leva o objeto rio abaixo (para a esquerda) e o apaga quando sai da tela.</summary>
    public class RioDrift : MonoBehaviour
    {
        [Tooltip("1 = velocidade da correnteza. Troncos boiam um pouco mais rápido que as pedras.")]
        public float factor = 1f;
        public float extraSpeed;
        public float destroyBelowX = -13f;

        void Update()
        {
            transform.position += Vector3.left * ((Rio.Speed * factor + extraSpeed) * Rio.Dt);
            if (transform.position.x < destroyBelowX) Destroy(gameObject);
        }
    }
}
