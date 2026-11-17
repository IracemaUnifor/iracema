using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Pedra solta sobre o rio (quadro 20, "cada salto é um risco"): ao ser pisada treme por um
    /// instante, afunda na correnteza e volta ao lugar depois de alguns segundos.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlataformaQueda : MonoBehaviour
    {
        public float shakeTime = 0.5f;
        public float respawnTime = 3f;
        public Transform visual;

        Vector3 home;
        float timer, fallSpeed;
        enum State { Parada, Tremendo, Caindo, Sumida }
        State state;
        Collider2D col;
        SpriteRenderer[] renderers;

        void Awake()
        {
            home = transform.position;
            col = GetComponent<Collider2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>();
            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        void OnCollisionStay2D(Collision2D c)
        {
            if (state != State.Parada || c.collider.GetComponentInParent<IracemaCombat>() == null) return;
            // só conta quem está em cima
            if (c.transform.position.y < transform.position.y) return;
            state = State.Tremendo;
            timer = 0f;
        }

        void Update()
        {
            timer += Time.deltaTime;
            switch (state)
            {
                case State.Tremendo:
                    if (visual != null) visual.localPosition = new Vector3(Mathf.Sin(timer * 70f) * 0.05f, 0f, 0f);
                    if (timer >= shakeTime) { state = State.Caindo; fallSpeed = 0f; timer = 0f; }
                    break;
                case State.Caindo:
                    fallSpeed += 18f * Time.deltaTime;
                    transform.position += Vector3.down * (fallSpeed * Time.deltaTime);
                    if (timer > 0.35f) col.enabled = false;
                    if (timer >= 1.2f) { state = State.Sumida; timer = 0f; Show(false); }
                    break;
                case State.Sumida:
                    if (timer >= respawnTime)
                    {
                        transform.position = home;
                        if (visual != null) visual.localPosition = Vector3.zero;
                        col.enabled = true;
                        Show(true);
                        state = State.Parada;
                    }
                    break;
            }
        }

        void Show(bool on)
        {
            foreach (var r in renderers) r.enabled = on;
        }
    }
}
