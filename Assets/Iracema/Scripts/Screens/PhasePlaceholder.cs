using System.Collections;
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
        [Tooltip("Segundos com a cartela de título na tela antes de ela sumir e liberar a fase jogável.")]
        public float cartelaSeconds = 3f;

        IEnumerator Start()
        {
            SaveSystem.Save(saveAs);
            SceneFader.FadeIn();

            var card = GameObject.Find("Cartela");
            if (card == null) yield break;
            yield return new WaitForSeconds(cartelaSeconds);
            var group = card.GetComponent<CanvasGroup>();
            if (group == null) group = card.AddComponent<CanvasGroup>();
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                group.alpha = 1f - t / 0.5f;
                yield return null;
            }
            card.SetActive(false);
        }

        void Update()
        {
            if (!SceneFader.IsBusy && MenuInput.Back) SceneFader.LoadScene(menuScene);
        }
    }
}
