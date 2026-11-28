using UnityEngine;

namespace Iracema
{
    /// <summary>Rastro do dash: cópia do quadro atual da Iracema que some em ~0,2 s.</summary>
    public class DashGhost : MonoBehaviour
    {
        static readonly Color Start = new Color(0.55f, 0.85f, 1f, 0.55f);
        const float Life = 0.2f;
        SpriteRenderer sr;
        float t;

        public static void Spawn(SpriteRenderer from)
        {
            if (from == null || from.sprite == null) return;
            var go = new GameObject("Rastro do dash");
            go.transform.SetPositionAndRotation(from.transform.position, from.transform.rotation);
            go.transform.localScale = from.transform.lossyScale;
            var s = go.AddComponent<SpriteRenderer>();
            s.sprite = from.sprite;
            s.flipX = from.flipX;
            s.sortingLayerID = from.sortingLayerID;
            s.sortingOrder = from.sortingOrder - 1;
            s.color = Start;
            go.AddComponent<DashGhost>().sr = s;
        }

        void Update()
        {
            t += Time.deltaTime;
            var c = Start;
            c.a = Mathf.Lerp(Start.a, 0f, t / Life);
            sr.color = c;
            if (t >= Life) Destroy(gameObject);
        }
    }
}
