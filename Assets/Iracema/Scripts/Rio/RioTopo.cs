using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Começo da Fase 2 (quadro 17_4, canoa nas corredeiras), visto de cima: o rio corre para baixo
    /// e a Iracema só conduz a canoa desviando de pedras e troncos. Sem combate.
    /// Se a vida acaba, o trecho recomeça. Termina quando a correnteza parte a canoa (17_5).
    /// </summary>
    public class RioTopo : MonoBehaviour
    {
        public SpriteRenderer canoa;
        public Transform things;
        public Sprite tronco, seiva, espuma;
        public Sprite[] pedras;
        [Tooltip("Moitas que passam nas margens.")]
        public Sprite[] moitas;
        public float duration = 40f;
        public float halfWidth = 5.2f;
        public float speed = 6.5f;

        class Obstacle { public Transform t; public float radius; public bool pickup; }

        readonly List<Obstacle> list = new List<Obstacle>();
        float flow, invulnerable;
        Vector2 vel;

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            Hud.ShowHint("← → ↑ ↓: CONDUZIR A CANOA — DESVIE DAS PEDRAS", 5f);
            while (true)
            {
                Clear();
                canoa.transform.position = new Vector3(0f, -3.6f, 0f);
                RunState.RestoreHealth();
                bool lost = false;
                float t = 0f, spawn = 0f, foam = 0f, bush = 0f;
                while (t < duration)
                {
                    float dt = Rio.Dt;
                    t += dt;
                    float k = t / duration;
                    flow = Mathf.Lerp(5f, 9f, k);
                    Steer(dt);
                    spawn -= dt;
                    if (spawn <= 0f)
                    {
                        spawn = Mathf.Lerp(1.1f, 0.45f, k);
                        Spawn(Random.value < 0.25f ? tronco : pedras[Random.Range(0, pedras.Length)], false);
                        if (Random.value < 0.18f) Spawn(seiva, true);
                    }
                    foam -= dt;
                    if (foam <= 0f) { foam = 0.08f; Foam(); }
                    bush -= dt;
                    if (bush <= 0f && moitas != null && moitas.Length > 0) { bush = 0.35f; Bush(); }
                    if (Move(dt)) { lost = true; break; }
                    yield return null;
                }
                if (!lost) break;
                Hud.ShowHint("A correnteza venceu... tente de novo.", 2.5f);
                yield return new WaitForSeconds(1.5f);
            }
            Clear();
            gameObject.SetActive(false);
        }

        void Steer(float dt)
        {
            var input = RioInput.Move;
            vel = Vector2.MoveTowards(vel, input * speed, 30f * dt);
            var p = (Vector2)canoa.transform.position + vel * dt;
            p.x = Mathf.Clamp(p.x, -halfWidth + 0.5f, halfWidth - 0.5f);
            p.y = Mathf.Clamp(p.y, -4.6f, 1.5f);
            canoa.transform.position = p;
            canoa.transform.rotation = Quaternion.Euler(0f, 0f, -vel.x * 3f);
            invulnerable -= dt;
            canoa.enabled = invulnerable <= 0f || Mathf.Repeat(Time.time, 0.12f) < 0.07f;
        }

        void Spawn(Sprite s, bool pickup)
        {
            var go = new GameObject(pickup ? "Seiva" : "Obstaculo");
            go.transform.SetParent(things, false);
            go.transform.position = new Vector3(Random.Range(-halfWidth + 0.8f, halfWidth - 0.8f), 6.5f, 0f);
            float scale = pickup ? 2.4f : s == tronco ? 1.5f : Random.Range(1.3f, 1.9f);
            go.transform.localScale = Vector3.one * scale;
            go.transform.rotation = Quaternion.Euler(0f, 0f, s == tronco ? Random.Range(-20f, 20f) : Random.Range(0f, 360f));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = 10;
            float r = pickup ? 0.5f : s == tronco ? 0.6f * scale : 0.45f * scale;
            list.Add(new Obstacle { t = go.transform, radius = r, pickup = pickup });
        }

        void Foam()
        {
            var go = new GameObject("Espuma");
            go.transform.SetParent(things, false);
            go.transform.position = new Vector3(Random.Range(-halfWidth, halfWidth), 6.5f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(Random.Range(2f, 4f), 2.5f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = espuma;
            sr.color = new Color(1f, 1f, 1f, 0.5f);
            sr.sortingOrder = 1;
            list.Add(new Obstacle { t = go.transform, radius = -1f });
        }

        void Bush()
        {
            var go = new GameObject("Moita");
            go.transform.SetParent(things, false);
            float side = Random.value < 0.5f ? -1f : 1f;
            go.transform.position = new Vector3(side * Random.Range(halfWidth + 0.6f, halfWidth + 4f), 6.8f, 0f);
            go.transform.localScale = Vector3.one * Random.Range(1.6f, 2.6f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = moitas[Random.Range(0, moitas.Length)];
            sr.sortingOrder = 35;
            list.Add(new Obstacle { t = go.transform, radius = -2f });
        }

        /// <summary>Desce tudo; devolve verdadeiro se a vida acabou.</summary>
        bool Move(float dt)
        {
            var c = (Vector2)canoa.transform.position;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var o = list[i];
                o.t.position += Vector3.down * (flow * (o.radius == -1f ? 1.3f : 1f) * dt);
                if (o.t.position.y < -7f) { Destroy(o.t.gameObject); list.RemoveAt(i); continue; }
                if (o.radius < 0f) continue;
                // canoa vista de cima: cápsula vertical (~0,45 de largura, ~1,6 de comprimento)
                var d = (Vector2)o.t.position - c;
                bool hit = Mathf.Abs(d.x) < 0.35f + o.radius * 0.85f && Mathf.Abs(d.y) < 1.1f + o.radius * 0.6f;
                if (!hit) continue;
                if (o.pickup)
                {
                    RunState.AddSeiva(1);
                    AudioManager.Play(Sfx.Pickup);
                    Destroy(o.t.gameObject);
                    list.RemoveAt(i);
                }
                else if (invulnerable <= 0f)
                {
                    invulnerable = 1.2f;
                    RunState.Damage(1);
                    Hud.FlashDamage();
                    AudioManager.Play(Sfx.Hurt);
                    if (RunState.Health <= 0) return true;
                }
            }
            return false;
        }

        void Clear()
        {
            foreach (var o in list) if (o.t != null) Destroy(o.t.gameObject);
            list.Clear();
        }
    }
}
