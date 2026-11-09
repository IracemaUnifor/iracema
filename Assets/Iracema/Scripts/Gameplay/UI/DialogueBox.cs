using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        [TextArea(2, 4)] public string text;

        public DialogueLine() { }
        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    /// <summary>
    /// Caixa de diálogo dos vilões (GDD: "cada vilão conta um capítulo da história de Iracema").
    /// Uso: <c>yield return DialogueBox.Play(linhas);</c> Confirmar completa o texto / avança.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        public CanvasGroup group;
        public Text speakerText;
        public Text bodyText;
        public Text promptText;
        public float charactersPerSecond = 40f;
        public Color iracemaColor = new Color32(255, 211, 107, 255);
        public Color otherColor = new Color32(230, 120, 90, 255);

        static DialogueBox instance;
        public static bool IsOpen { get; private set; }

        void Awake()
        {
            instance = this;
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
        }

        void OnDestroy()
        {
            if (instance == this) { instance = null; IsOpen = false; }
        }

        public static IEnumerator Play(DialogueLine[] lines)
        {
            if (instance == null || lines == null || lines.Length == 0) yield break;
            yield return instance.Run(lines);
        }

        static bool Advance => MenuInput.Confirm || MenuInput.Click;

        IEnumerator Run(DialogueLine[] lines)
        {
            IsOpen = true;
            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { group.alpha = t / 0.2f; yield return null; }
            group.alpha = 1f;

            foreach (var line in lines)
            {
                speakerText.text = (line.speaker ?? "").ToUpperInvariant();
                speakerText.color = line.speaker != null && line.speaker.ToUpperInvariant() == "IRACEMA"
                    ? iracemaColor : otherColor;
                if (promptText != null) promptText.enabled = false;

                string full = line.text ?? "";
                float time = 0f;
                int shown = 0;
                yield return null;
                while (shown < full.Length)
                {
                    if (Advance) break;
                    time += Time.deltaTime;
                    shown = Mathf.Min(full.Length, Mathf.FloorToInt(time * charactersPerSecond));
                    bodyText.text = full.Substring(0, shown) + "<color=#00000000>" + full.Substring(shown) + "</color>";
                    yield return null;
                }
                bodyText.text = full;
                if (promptText != null) promptText.enabled = true;
                yield return null;
                while (!Advance) yield return null;
                AudioManager.Play(Sfx.Move);
            }

            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { group.alpha = 1f - t / 0.2f; yield return null; }
            group.alpha = 0f;
            yield return null; // não deixa o mesmo Enter abrir a pausa
            IsOpen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            IsOpen = false;
        }
    }
}
