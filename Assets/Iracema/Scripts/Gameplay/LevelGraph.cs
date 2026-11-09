using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Grafo de navegação de um trecho da fase (GDD: "cada trecho é um ponto e cada passagem uma
    /// ligação"). Nós são posições no chão; arestas dizem se a passagem é andando ou pulando.
    /// Os inimigos usam <see cref="FindPath"/> (A*) para chegar até a Iracema.
    /// </summary>
    public class LevelGraph : MonoBehaviour
    {
        [Serializable]
        public struct Edge
        {
            public int a, b;
            [Tooltip("Verdadeiro se for preciso pular para ir de um nó ao outro.")]
            public bool jump;
        }

        [Tooltip("Posições dos nós (coordenadas do mundo, no nível do chão).")]
        public List<Vector2> nodes = new List<Vector2>();
        public List<Edge> edges = new List<Edge>();

        List<List<(int to, bool jump)>> adjacency;

        public int AddNode(Vector2 p)
        {
            nodes.Add(p);
            adjacency = null;
            return nodes.Count - 1;
        }

        public void Link(int a, int b, bool jump)
        {
            edges.Add(new Edge { a = a, b = b, jump = jump });
            adjacency = null;
        }

        void Build()
        {
            adjacency = new List<List<(int, bool)>>();
            for (int i = 0; i < nodes.Count; i++) adjacency.Add(new List<(int, bool)>());
            foreach (var e in edges)
            {
                adjacency[e.a].Add((e.b, e.jump));
                adjacency[e.b].Add((e.a, e.jump));
            }
        }

        public bool IsJump(int a, int b)
        {
            foreach (var e in edges)
                if ((e.a == a && e.b == b) || (e.a == b && e.b == a)) return e.jump;
            return false;
        }

        /// <summary>Nó mais próximo de uma posição (preferindo nós abaixo ou na mesma altura).</summary>
        public int Nearest(Vector2 p)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                var d = nodes[i] - p;
                // estar acima do nó (em pé sobre a plataforma) pesa menos que estar abaixo dele
                float cost = d.x * d.x + (d.y > 0.5f ? d.y * d.y * 4f : d.y * d.y);
                if (cost < bestD) { bestD = cost; best = i; }
            }
            return best;
        }

        /// <summary>
        /// A* do nó <paramref name="start"/> ao nó <paramref name="goal"/>. Custo = distância,
        /// pulos custam um pouco mais. Heurística = distância em linha reta.
        /// Retorna a lista de nós (incluindo início e fim) ou vazia se não houver caminho.
        /// </summary>
        public List<int> FindPath(int start, int goal)
        {
            var path = new List<int>();
            if (start < 0 || goal < 0) return path;
            if (adjacency == null || adjacency.Count != nodes.Count) Build();

            var g = new Dictionary<int, float> { [start] = 0f };
            var came = new Dictionary<int, int>();
            var open = new List<int> { start };
            var closed = new HashSet<int>();

            while (open.Count > 0)
            {
                int current = open[0];
                float bestF = g[current] + Vector2.Distance(nodes[current], nodes[goal]);
                for (int i = 1; i < open.Count; i++)
                {
                    float f = g[open[i]] + Vector2.Distance(nodes[open[i]], nodes[goal]);
                    if (f < bestF) { bestF = f; current = open[i]; }
                }

                if (current == goal)
                {
                    path.Add(current);
                    while (came.TryGetValue(current, out current)) path.Add(current);
                    path.Reverse();
                    return path;
                }

                open.Remove(current);
                closed.Add(current);
                foreach (var (to, jump) in adjacency[current])
                {
                    if (closed.Contains(to)) continue;
                    float cost = g[current] + Vector2.Distance(nodes[current], nodes[to]) * (jump ? 1.5f : 1f);
                    if (g.TryGetValue(to, out float old) && cost >= old) continue;
                    g[to] = cost;
                    came[to] = current;
                    if (!open.Contains(to)) open.Add(to);
                }
            }
            return path;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            foreach (var n in nodes) Gizmos.DrawWireSphere(n, 0.2f);
            foreach (var e in edges)
            {
                if (e.a >= nodes.Count || e.b >= nodes.Count) continue;
                Gizmos.color = e.jump ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.8f, 0.2f);
                Gizmos.DrawLine(nodes[e.a], nodes[e.b]);
            }
        }
    }
}
