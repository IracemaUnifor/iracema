using UnityEngine;

namespace Iracema
{
    /// <summary>Balança suavemente um elemento de UI (ex.: o marcador ◆ do item selecionado).</summary>
    public class UIBob : MonoBehaviour
    {
        public Vector2 amplitude = new Vector2(3f, 0f);
        public float speed = 6f;

        RectTransform rect;
        Vector2 basePosition;

        void Awake()
        {
            rect = (RectTransform)transform;
            basePosition = rect.anchoredPosition;
        }

        void OnDisable()
        {
            if (rect != null) rect.anchoredPosition = basePosition;
        }

        void Update()
        {
            rect.anchoredPosition = basePosition + amplitude * Mathf.Sin(Time.unscaledTime * speed);
        }
    }
}
