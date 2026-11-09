using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Câmera ortográfica que segue a Iracema com suavização e um pouco de antecipação na
    /// direção em que ela olha, presa aos limites da fase (ou da arena durante a luta).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.6f);
        public float lookAhead = 1.5f;
        public float smoothTime = 0.18f;
        [Tooltip("Limites do mundo que a câmera pode mostrar (x, y, largura, altura).")]
        public Rect bounds = new Rect(-10, -6, 200, 30);

        static CameraFollow instance;
        Camera cam;
        Rect activeBounds;
        Vector3 velocity;
        float lead, shakeTime, shakeAmount;

        void Awake()
        {
            instance = this;
            cam = GetComponent<Camera>();
            activeBounds = bounds;
        }

        void Start() => SnapToTarget();

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        Vector3 Desired()
        {
            if (target == null) return transform.position;
            var p = target.GetComponent<IracemaCombat>();
            float facing = p != null ? p.Facing : 1f;
            lead = Mathf.MoveTowards(lead, facing * lookAhead, Time.deltaTime * 3f);
            var d = (Vector2)target.position + offset + new Vector2(lead, 0f);
            return Clamp(new Vector3(d.x, d.y, transform.position.z));
        }

        Vector3 Clamp(Vector3 p)
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            float minX = activeBounds.xMin + w, maxX = activeBounds.xMax - w;
            float minY = activeBounds.yMin + h, maxY = activeBounds.yMax - h;
            p.x = minX > maxX ? activeBounds.center.x : Mathf.Clamp(p.x, minX, maxX);
            p.y = minY > maxY ? activeBounds.center.y : Mathf.Clamp(p.y, minY, maxY);
            return p;
        }

        void LateUpdate()
        {
            var pos = Vector3.SmoothDamp(transform.position - ShakeOffset(false), Desired(), ref velocity, smoothTime);
            transform.position = pos + ShakeOffset(true);
        }

        Vector3 lastShake;
        Vector3 ShakeOffset(bool advance)
        {
            if (!advance) return lastShake;
            shakeTime -= Time.deltaTime;
            float amount = GameSettings.ReduceShake ? 0f : shakeAmount;
            lastShake = shakeTime > 0f ? (Vector3)(Random.insideUnitCircle * amount) : Vector3.zero;
            return lastShake;
        }

        public static void Shake(float amount, float duration)
        {
            if (instance == null) return;
            instance.shakeAmount = amount;
            instance.shakeTime = Mathf.Max(instance.shakeTime, duration);
        }

        public static void SnapToTarget()
        {
            if (instance == null || instance.target == null) return;
            instance.velocity = Vector3.zero;
            instance.lastShake = Vector3.zero;
            instance.transform.position = instance.Desired();
        }

        public static void SetBounds(Rect r)
        {
            if (instance != null) instance.activeBounds = r;
        }

        public static void ResetBounds()
        {
            if (instance != null) instance.activeBounds = instance.bounds;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
