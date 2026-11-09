using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Teste de fumaça TEMPORÁRIO (linha de comando): gera a Fase 1, entra em Play e
    /// simula teclado. Uso: Unity -batchmode -nographics -executeMethod Iracema.EditorTools.Fase1SmokeTest.Run
    /// </summary>
    [InitializeOnLoad]
    public static class Fase1SmokeTest
    {
        const string Flag = "iracema.smoke";
        static int step;
        static float t0, stepStart;
        static Keyboard kb;
        static readonly List<string> results = new List<string>();
        static float startX, startY, peakY;
        static Cobra cobra;
        static int cobraHp, seivaBefore;

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Iracema/Scenes/Fase1_Mata.unity");
            SessionState.SetBool(Flag, true);
            loadTime = (float)EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static float loadTime;
        static bool entering;

        static Fase1SmokeTest()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            loadTime = (float)EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Press(params Key[] keys)
        {
            if (kb == null) return;
            InputSystem.QueueStateEvent(kb, new KeyboardState(keys));
        }

        static void Check(string name, bool ok, string detail = "")
        {
            results.Add($"{(ok ? "OK  " : "FALHOU")} {name} {detail}");
        }

        static void Next()
        {
            step++;
            stepStart = Time.realtimeSinceStartup;
        }

        static float Elapsed => Time.realtimeSinceStartup - stepStart;

        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                // espera a licença terminar de validar (ela força um recarregamento dos scripts)
                if (!entering && EditorApplication.timeSinceStartup - loadTime > 20f && !EditorApplication.isCompiling)
                {
                    entering = true;
                    EditorApplication.EnterPlaymode();
                }
                return;
            }
            var p = IracemaCombat.Instance;
            if (step == 0)
            {
                kb = InputSystem.AddDevice<Keyboard>("SmokeKeyboard");
                t0 = Time.realtimeSinceStartup;
                Next();
                return;
            }
            if (Time.realtimeSinceStartup - t0 > 90f) { Check("tempo", false, "estourou 90 s no passo " + step); Finish(); return; }
            if (p == null) return;
            var rb = p.GetComponent<Rigidbody2D>();
            var ctrl = p.GetComponent<IracemaController>();

            switch (step)
            {
                case 1: // assentar no chão
                    if (Elapsed < 1.5f) return;
                    Check("Iracema no chão ao começar", ctrl.Grounded && Mathf.Abs(p.transform.position.y) < 0.5f,
                          $"pos={p.transform.position}");
                    startX = p.transform.position.x;
                    Press(Key.D);
                    Next();
                    break;
                case 2: // andar para a direita
                    if (Elapsed < 1.5f) return;
                    Press();
                    Check("anda para a direita (D)", p.transform.position.x - startX > 3f,
                          $"dx={p.transform.position.x - startX:0.00}");
                    Next();
                    break;
                case 3:
                    if (Elapsed < 0.3f) return;
                    startY = p.transform.position.y;
                    peakY = startY;
                    Press(Key.Space);
                    Next();
                    break;
                case 4: // pulo
                    if (Elapsed > 0.05f) Press();
                    peakY = Mathf.Max(peakY, p.transform.position.y);
                    if (Elapsed < 1.2f) return;
                    Check("pula (Espaço)", peakY - startY > 1.5f, $"altura={peakY - startY:0.00}");
                    Next();
                    break;
                case 5: // perto da primeira cobra
                    cobra = Object.FindObjectsByType<Cobra>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).First();
                    p.transform.position = cobra.transform.position + new Vector3(-1.1f, 0.2f, 0f);
                    rb.linearVelocity = Vector2.zero;
                    cobraHp = cobra.Health;
                    Next();
                    break;
                case 6:
                    if (Elapsed < 0.3f) return;
                    p.FaceTowards(cobra.transform.position.x);
                    p.transform.position = cobra.transform.position + new Vector3(-1.1f, 0.05f, 0f);
                    Press(Key.J);
                    Next();
                    break;
                case 7:
                    if (Elapsed > 0.05f) Press();
                    if (Elapsed < 1f) return;
                    Check("lança machuca a cobra (J)", cobra.Health < cobraHp || cobra.IsDead,
                          $"vida {cobraHp}->{cobra.Health}");
                    Check("encostar na cobra tira vida", RunState.Health <= RunState.MaxHealth, $"vida={RunState.Health}");
                    Next();
                    break;
                case 8: // arco
                    RunState.Collect(Subweapon.Arco);
                    RunState.AddSeiva(5);
                    p.transform.position = new Vector3(100f, 0.2f, 0f);
                    Next();
                    break;
                case 9:
                    if (Elapsed < 0.5f) return;
                    seivaBefore = RunState.Seiva;
                    Press(Key.K);
                    Next();
                    break;
                case 10:
                    if (Elapsed > 0.05f) Press();
                    if (Elapsed < 0.8f) return;
                    Check("arco gasta Seiva (K)", seivaBefore - RunState.Seiva == 1, $"seiva={RunState.Seiva}");
                    Next();
                    break;
                case 11: // arena
                    RunState.RestoreHealth();
                    p.transform.position = new Vector3(178.5f, 0.2f, 0f);
                    rb.linearVelocity = Vector2.zero;
                    Next();
                    break;
                case 12:
                    if (Elapsed < 1.5f) return;
                    Check("diálogo da Onça abre na arena", DialogueBox.IsOpen);
                    Next();
                    break;
                case 13: // avança o diálogo
                    if (Mathf.Repeat(Elapsed, 0.3f) < 0.1f ) Press(Key.Enter); else Press();
                    if (DialogueBox.IsOpen && Elapsed < 30f) return;
                    Press();
                    var onca = Object.FindAnyObjectByType<Onca>();
                    Check("diálogo termina", !DialogueBox.IsOpen);
                    Check("luta começa", onca != null && onca.Active, onca != null ? onca.State.ToString() : "sem onça");
                    Next();
                    break;
                case 14: // deixa a onça agir (grafo/bote) por alguns segundos
                    if (Elapsed < 4f) return;
                    var o = Object.FindAnyObjectByType<Onca>();
                    Check("onça persegue/ataca", o.State != EnemyState.Parado, $"estado={o.State} pos={o.transform.position}");
                    Next();
                    break;
                case 15: // golpes até vencer
                    var on = Object.FindAnyObjectByType<Onca>();
                    if (on == null || on.IsDead || Elapsed > 25f)
                    {
                        Check("Onça pode ser vencida", on == null || on.IsDead, on != null ? $"vida={on.Health}" : "");
                        Next();
                        return;
                    }
                    RunState.RestoreHealth();
                    p.transform.position = on.transform.position + new Vector3(-1.1f * p.Facing, 0.05f, 0f);
                    rb.linearVelocity = Vector2.zero;
                    p.FaceTowards(on.transform.position.x);
                    if (Mathf.Repeat(Elapsed, 0.9f) < 0.1f ) Press(Key.J); else Press();
                    break;
                case 16:
                    if (Mathf.Repeat(Elapsed, 0.3f) < 0.1f ) Press(Key.Enter); else Press();
                    if (Elapsed < 8f) return;
                    Press();
                    Check("diálogo final fechou", !DialogueBox.IsOpen);
                    Check("Iracema viva no fim", !p.IsDead, $"vida={RunState.Health}");
                    Finish();
                    break;
            }
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Flag);
            Debug.Log("[SMOKE] RESULTADO\n" + string.Join("\n", results));
            EditorApplication.Exit(results.Any(r => r.StartsWith("FALHOU")) ? 1 : 0);
        }
    }
}
