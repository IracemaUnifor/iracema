using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>Menu principal: Novo Jogo, Carregar Jogo, Opções e Sair.</summary>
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

        public void NewGame()
        {
            SaveSystem.DeleteSave();
            mainList.acceptInput = false;
            SceneFader.LoadScene(newGameScene);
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
