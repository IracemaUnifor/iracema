using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// Pausa (Esc / P / Start). Abre um menu: continuar, salvar, carregar, volume da música e dos
    /// efeitos, tela cheia e voltar ao menu principal. ↑↓ escolhe, ←→ ajusta, Enter confirma,
    /// Esc continua o jogo. O menu é montado na hora, em cima da tela "PAUSA" que cada fase já tem.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public CanvasGroup group;
        public string menuScene = SceneNames.MainMenu;

        static readonly Color Cream = new Color32(235, 217, 180, 255);
        static readonly Color Gold = new Color32(255, 211, 107, 255);
        static readonly Color Dim = new Color32(120, 104, 85, 255);

        enum Item { Continuar, Salvar, Carregar, Musica, Efeitos, TelaCheia, Menu }
        static readonly Item[] Items =
            { Item.Continuar, Item.Salvar, Item.Carregar, Item.Musica, Item.Efeitos, Item.TelaCheia, Item.Menu };

        bool paused;
        int openedFrame = -1;
        bool inputBefore;
        int index;
        readonly List<Text> rows = new List<Text>();
        Text feedback;
        float feedbackTime;

        void Awake()
        {
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
            BuildMenu();
        }

        void Update()
        {
            if (SceneFader.IsBusy || DialogueBox.IsOpen) return;

            if (!paused)
            {
                // na Fase 2 quem está em cena é a canoa, não a IracemaCombat
                var p = IracemaCombat.Instance;
                var c = Canoa.Instance;
                bool alive = p != null ? !p.IsDead : c != null && !c.IsDead;
                if (GameInput.Pause && alive && GameInput.Enabled) SetPaused(true);
                return;
            }

            if (Time.frameCount == openedFrame) return;
            feedbackTime -= Time.unscaledDeltaTime;
            if (feedback != null && feedbackTime <= 0f) feedback.text = "";

            if (MenuInput.Back) { Resume(); return; }
            if (MenuInput.Up) Move(-1);
            else if (MenuInput.Down) Move(1);
            else if (MenuInput.Left) Adjust(-1);
            else if (MenuInput.Right) Adjust(1);
            else if (MenuInput.Confirm || MenuInput.Click) Confirm();
        }

        void Move(int dir)
        {
            index = (index + dir + Items.Length) % Items.Length;
            if (Items[index] == Item.Carregar && !SaveSystem.HasSave) index = (index + dir + Items.Length) % Items.Length;
            AudioManager.Play(Sfx.Move);
            Refresh();
        }

        void Adjust(int dir)
        {
            switch (Items[index])
            {
                case Item.Musica: GameSettings.MusicVolume += dir; break;
                case Item.Efeitos: GameSettings.SfxVolume += dir; break;
                case Item.TelaCheia: GameSettings.Fullscreen = !GameSettings.Fullscreen; break;
                default: return;
            }
            AudioManager.Play(Sfx.Move);
            Refresh();
        }

        void Confirm()
        {
            switch (Items[index])
            {
                case Item.Continuar:
                    Resume();
                    break;
                case Item.Salvar:
                    RunState.Save(SceneManager.GetActiveScene().name);
                    AudioManager.Play(Sfx.Confirm);
                    Say("JOGO SALVO! AO CARREGAR, A JORNADA RECOMEÇA NO INÍCIO DESTA FASE.");
                    Refresh();
                    break;
                case Item.Carregar:
                    if (!SaveSystem.HasSave) return;
                    AudioManager.Play(Sfx.Confirm);
                    LeaveTo(SaveSystem.SavedScene);
                    break;
                case Item.TelaCheia:
                    Adjust(1);
                    break;
                case Item.Menu:
                    AudioManager.Play(Sfx.Confirm);
                    LeaveTo(menuScene);
                    break;
                default:
                    Adjust(1);
                    break;
            }
        }

        void Resume()
        {
            AudioManager.Play(Sfx.Back);
            SetPaused(false);
        }

        void LeaveTo(string scene)
        {
            SetPaused(false);
            GameInput.Enabled = false;
            SceneFader.LoadScene(scene);
        }

        void Say(string text)
        {
            if (feedback == null) return;
            feedback.text = text;
            feedbackTime = 3f;
        }

        void SetPaused(bool on)
        {
            paused = on;
            openedFrame = Time.frameCount;
            if (on)
            {
                inputBefore = GameInput.Enabled;
                GameInput.Enabled = false;
                index = 0;
                if (feedback != null) feedback.text = "";
                AudioManager.Play(Sfx.Confirm);
                Refresh();
            }
            else
            {
                GameInput.Enabled = inputBefore;
            }
            Time.timeScale = on ? 0f : 1f;
            if (group != null) { group.alpha = on ? 1f : 0f; group.blocksRaycasts = false; }
        }

        void OnDestroy() => Time.timeScale = 1f;

        // ---------------------------------------------------------------- montagem

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var item = Items[i];
                bool on = i == index;
                bool usable = item != Item.Carregar || SaveSystem.HasSave;
                rows[i].text = (on ? "◆  " : "") + Label(item) + (on ? "  ◆" : "");
                rows[i].color = !usable ? Dim : on ? Gold : Cream;
            }
        }

        static string Label(Item item) => item switch
        {
            Item.Continuar => "CONTINUAR",
            Item.Salvar => "SALVAR JOGO",
            Item.Carregar => "CARREGAR JOGO",
            Item.Musica => "MÚSICA   ◀ " + Bar(GameSettings.MusicVolume) + " ▶",
            Item.Efeitos => "EFEITOS   ◀ " + Bar(GameSettings.SfxVolume) + " ▶",
            Item.TelaCheia => "TELA CHEIA:  " + (GameSettings.Fullscreen ? "SIM" : "NÃO"),
            _ => "SAIR PARA O MENU",
        };

        static string Bar(int value) =>
            new string('■', value) + new string('□', GameSettings.VolumeSteps - value);

        void BuildMenu()
        {
            if (group == null) return;
            var root = group.transform;
            Font font = null;
            foreach (var t in root.GetComponentsInChildren<Text>(true))
            {
                if (font == null) font = t.font;
                // a ajuda antiga (Enter/Esc, Q para sair) dá lugar ao menu
                if (t.name == "Ajuda") t.gameObject.SetActive(false);
                if (t.name == "Titulo") Place(t.rectTransform, 0f, 210f);
                if (t.name == "Controles") Place(t.rectTransform, 0f, -205f);
                if (t.name == "Controles2")
                {
                    Place(t.rectTransform, 0f, -232f);
                    if (!t.text.Contains("1 2 3 4")) t.text = t.text.Replace("1 2 3", "1 2 3 4");
                }
            }

            for (int i = 0; i < Items.Length; i++)
                rows.Add(NewText(root, "Opcao " + Items[i], font, 22, 130f - i * 36f));
            feedback = NewText(root, "Aviso", font, 16, -160f);
            feedback.color = Gold;
            feedback.text = "";
            var help = NewText(root, "Ajuda do menu", font, 15, 170f);
            help.text = "↑ ↓ ESCOLHER    ← → AJUSTAR    ENTER CONFIRMAR    ESC CONTINUAR";
            help.color = new Color(Cream.r, Cream.g, Cream.b, 0.8f);
            Refresh();
        }

        static void Place(RectTransform rt, float x, float y) => rt.anchoredPosition = new Vector2(x, y);

        static Text NewText(Transform parent, string name, Font font, int size, float y)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.color = Cream;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(900f, size + 12f);
            go.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            return t;
        }
    }
}
