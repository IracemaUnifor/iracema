using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// Menu principal: Novo Jogo (com a escolha de dificuldade), Carregar Jogo, Opções e Sair.
    /// A tela de dificuldade é uma cópia do menu principal feita na hora, com os mesmos botões.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [Header("Menu principal")]
        public GameObject mainGroup;
        public MenuList mainList;
        public MenuEntry loadButton;

        [Header("Opções")]
        public OptionsScreen options;

        [Header("Fundo")]
        public Image background;
        public Sprite menuBackground;
        public Sprite optionsBackground;

        [Header("Destinos")]
        public string newGameScene = SceneNames.Intro;
        public string titleScene = SceneNames.Title;

        void Start()
        {
            SceneFader.FadeIn();
            AudioManager.PlaySceneMusic(SceneNames.Title);
            if (loadButton != null) loadButton.SetInteractable(SaveSystem.HasSave);
            ShowMain();
        }

        // ---- ações dos botões (ligadas nos eventos onConfirm, editáveis no Inspector)

        GameObject difficultyGroup;
        MenuList difficultyList;
        Text difficultyInfo;
        static readonly Nivel[] Niveis = { Nivel.Estudante, Nivel.Lutadora, Nivel.GuerreiraLendaria };

        /// <summary>Novo Jogo: primeiro escolhe a dificuldade.</summary>
        public void NewGame()
        {
            if (difficultyGroup == null) BuildDifficulty();
            mainGroup.SetActive(false);
            difficultyGroup.SetActive(true);
            difficultyList.ResetSelection();
        }

        void StartGame(Nivel nivel)
        {
            Dificuldade.Atual = nivel;
            SaveSystem.DeleteSave();
            difficultyList.acceptInput = false;
            SceneFader.LoadScene(newGameScene);
        }

        void BuildDifficulty()
        {
            difficultyGroup = Instantiate(mainGroup, mainGroup.transform.parent);
            difficultyGroup.name = "Dificuldade";
            difficultyList = difficultyGroup.GetComponent<MenuList>();
            difficultyList.onBack = new UnityEvent();
            difficultyList.onBack.AddListener(ShowMain);
            var entries = difficultyList.items;
            string[] labels = { "ESTUDANTE", "LUTADORA", "GUERREIRA LENDÁRIA", "VOLTAR" };
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null) continue;
                e.owner = difficultyList;
                e.onConfirm = new UnityEvent();
                e.SetInteractable(true);
                if (i >= labels.Length) { e.gameObject.SetActive(false); continue; }
                if (e.label != null)
                {
                    e.label.text = labels[i];
                    e.label.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                if (i < Niveis.Length)
                {
                    var nivel = Niveis[i];
                    e.onConfirm.AddListener(() => StartGame(nivel));
                }
                else e.onConfirm.AddListener(ShowMain);
            }

            // título em cima e a descrição do nível marcado embaixo, com a fonte do menu
            var sample = entries.Count > 0 && entries[0] != null ? entries[0].label : null;
            var first = (RectTransform)entries[0].transform;
            var last = (RectTransform)entries[Mathf.Min(labels.Length, entries.Count) - 1].transform;
            NewText("Titulo", "ESCOLHA A DIFICULDADE", 26, new Color32(255, 211, 107, 255),
                    first.anchoredPosition + new Vector2(0f, first.sizeDelta.y * 0.5f + 20f), sample);
            difficultyInfo = NewText("Descricao", "", 16, new Color32(235, 217, 180, 255),
                    last.anchoredPosition - new Vector2(0f, last.sizeDelta.y + 22f), sample);
            difficultyGroup.SetActive(false);
        }

        Text NewText(string name, string text, int size, Color color, Vector2 pos, Text sample)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(difficultyGroup.transform, false);
            var t = go.AddComponent<Text>();
            if (sample != null) t.font = sample.font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            var reference = sample != null ? (RectTransform)sample.transform.parent : null;
            rt.anchorMin = rt.anchorMax = reference != null ? reference.anchorMin : new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(620f, size * 3f);
            go.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            return t;
        }

        void Update()
        {
            if (difficultyInfo == null || difficultyGroup == null || !difficultyGroup.activeSelf) return;
            var cur = difficultyList.Current;
            int i = cur != null ? difficultyList.items.IndexOf(cur) : -1;
            difficultyInfo.text = i >= 0 && i < Niveis.Length ? Dificuldade.Descricao(Niveis[i]) : "";
        }

        public void LoadGame()
        {
            if (!SaveSystem.HasSave) return;
            mainList.acceptInput = false;
            SceneFader.LoadScene(SaveSystem.SavedScene);
        }

        public void OpenOptions()
        {
            mainGroup.SetActive(false);
            if (background != null && optionsBackground != null) background.sprite = optionsBackground;
            options.Open(ShowMain);
        }

        public void ShowMain()
        {
            if (difficultyGroup != null) difficultyGroup.SetActive(false);
            if (options != null) options.gameObject.SetActive(false);
            if (background != null && menuBackground != null) background.sprite = menuBackground;
            mainGroup.SetActive(true);
        }

        public void BackToTitle()
        {
            mainList.acceptInput = false;
            SceneFader.LoadScene(titleScene);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
