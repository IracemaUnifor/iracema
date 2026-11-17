using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Partículas de ambiente ao redor da câmera enquanto ela está entre <see cref="fromX"/> e <see cref="toX"/>:
    /// vaga-lumes no rio, bolhas subindo no fundo, poeira caindo na caverna.
    /// </summary>
    public class Ambiente : MonoBehaviour
    {
        public Sprite sprite;
        public float fromX, toX;
        public float perSecond = 4f;
        public Vector2 velocityMin = new Vector2(-0.3f, -0.2f);
        public Vector2 velocityMax = new Vector2(0.3f, 0.4f);
        public Vector2 scaleRange = new Vector2(1.5f, 2.5f);
        public float lifetime = 4f;
        public Color color = Color.white;
        [Tooltip("Vertical: de onde nascem, relativo ao centro da câmera (mín, máx).")]
        public Vector2 heightRange = new Vector2(-4f, 4f);

        Camera cam;
        float clock;

        void Start() => cam = Camera.main;

        void Update()
        {
            if (cam == null || sprite == null) return;
            var c = cam.transform.position;
            if (c.x < fromX || c.x > toX) return;
            clock += Time.deltaTime * perSecond;
            float halfW = cam.orthographicSize * cam.aspect;
            while (clock >= 1f)
            {
                clock -= 1f;
                var at = new Vector2(c.x + Random.Range(-halfW, halfW), c.y + Random.Range(heightRange.x, heightRange.y));
                var a = AnimSprite.Spawn(new[] { sprite }, at, Random.Range(scaleRange.x, scaleRange.y), 1f, 30);
                a.loop = true;
                a.lifetime = lifetime * Random.Range(0.7f, 1.3f);
                a.velocity = new Vector2(Random.Range(velocityMin.x, velocityMax.x), Random.Range(velocityMin.y, velocityMax.y));
                a.Renderer.color = color;
            }
        }
    }
}
