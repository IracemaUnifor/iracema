using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Camada de fundo com efeito parallax: anda uma fração do movimento da câmera
    /// (0 = presa ao mundo, 1 = presa à câmera). Camadas mais distantes usam fator maior.
    /// </summary>
    // Roda depois da CameraFollow (ordem 0): antes, metade dos quadros usava a posição da câmera do
    // quadro anterior e o fundo "tremia"/escorregava em relação ao cenário.
    [DefaultExecutionOrder(100)]
    public class Parallax : MonoBehaviour
    {
        [Range(0f, 1f)] public float factorX = 0.5f;
        [Range(0f, 1f)] public float factorY = 0.8f;

        Transform cam;
        Vector3 start;
        Vector3 camStart;

        void Start()
        {
            cam = Camera.main != null ? Camera.main.transform : null;
            start = transform.position;
            if (cam != null) camStart = cam.position;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var d = cam.position - camStart;
            transform.position = new Vector3(start.x + d.x * factorX, start.y + d.y * factorY, start.z);
        }
    }
}
