using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Fim da fase (quadro 16: saída da mata, visão do rio). Salva e segue para a próxima fase;
    /// enquanto ela não existir no build, volta ao menu principal.
    /// </summary>
    public class LevelExit : PlayerZone
    {
        public string nextScene = SceneNames.Fase2;
        public string currentScene = SceneNames.Fase1;
        public string title = "FIM DA FASE 1";
        [TextArea] public string subtitle = "Além da mata, o rio corre em direção ao mar. A jornada continua...";

        bool done;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (done) return;
            done = true;
            StartCoroutine(Finish(p));
        }

        IEnumerator Finish(IracemaCombat p)
        {
            GameInput.Enabled = false;
            p.Freeze();
            bool hasNext = Application.CanStreamedLevelBeLoaded(nextScene);
            RunState.Save(hasNext ? nextScene : currentScene);
            Hud.ShowTitle(title, subtitle, 4f);
            yield return new WaitForSeconds(4.5f);
            GameInput.Enabled = true;
            SceneFader.LoadScene(hasNext ? nextScene : SceneNames.MainMenu, 1f);
        }
    }
}
