using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Efeitos curtos da travessia: respingo na água, rastro de luz do Espírito, poeira do bote.
    /// Fica na cena com os sprites; os outros scripts chamam os métodos estáticos.
    /// </summary>
    public class Efeitos : MonoBehaviour
    {
        public Sprite[] respingo;
        public Sprite brilho;
        public Sprite ondaChoque;
        public Sprite sombra;

        static Efeitos instance;

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static Sprite Sombra => instance != null ? instance.sombra : null;
        public static Sprite OndaChoque => instance != null ? instance.ondaChoque : null;

        public static void Respingo(Vector2 at, float scale = 2.5f)
        {
            if (instance == null || instance.respingo == null || instance.respingo.Length == 0) return;
            AnimSprite.Spawn(instance.respingo, at, scale, 14f, 40).fade = false;
        }

        /// <summary>Ponto de luz que some devagar (rastro do Grande Espírito, brilho das águas-vivas).</summary>
        public static void Brilho(Vector2 at, Color color, float scale, float life)
        {
            if (instance == null || instance.brilho == null) return;
            var a = AnimSprite.Spawn(new[] { instance.brilho }, at, scale, 1f, 9);
            a.lifetime = life;
            a.loop = true;
            a.Renderer.color = color;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }

    /// <summary>Sprite animado de vida curta: toca os quadros, anda, some aos poucos e se apaga.</summary>
    public class AnimSprite : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 12f;
        public bool loop;
        public float lifetime = -1f;
        public bool fade = true;
        public Vector2 velocity;
        public float gravity;

        public SpriteRenderer Renderer { get; private set; }
        float t;
        Color baseColor = Color.white;
        bool started;

        public static AnimSprite Spawn(Sprite[] frames, Vector2 at, float scale, float fps, int order)
        {
            var go = new GameObject("Efeito");
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = order;
            var a = go.AddComponent<AnimSprite>();
            a.Renderer = sr;
            a.frames = frames;
            a.fps = fps;
            return a;
        }

        void Awake()
        {
            if (Renderer == null) Renderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (!started) { started = true; baseColor = Renderer.color; }
            t += Time.deltaTime;
            velocity.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);

            float life = lifetime > 0f ? lifetime : frames.Length / fps;
            int i = (int)(t * fps);
            if (loop) i %= frames.Length;
            if (i < frames.Length) Renderer.sprite = frames[i];
            if (fade) Renderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * Mathf.Clamp01(1f - t / life));
            if (t >= life) Destroy(gameObject);
        }
    }
}
