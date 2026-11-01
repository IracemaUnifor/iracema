using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Cena provisória da Fase 1: mostra a cartela de título e grava o save.
    /// Substitua pela fase jogável quando ela existir. Voltar retorna ao menu.
    /// </summary>
    public class PhasePlaceholder : MonoBehaviour
    {
        public string saveAs = SceneNames.Fase1;
        public string menuScene = SceneNames.MainMenu;

        void Start()
        {
            SaveSystem.Save(saveAs);
            SceneFader.FadeIn();
        }

        void Update()
        {
            if (!SceneFader.IsBusy && MenuInput.Back) SceneFader.LoadScene(menuScene);
        }
    }
}
