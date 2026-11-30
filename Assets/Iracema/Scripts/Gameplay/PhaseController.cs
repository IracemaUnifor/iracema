using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Início de uma fase jogável: prepara física e estado da jornada, posiciona a Iracema,
    /// toca a música e mostra a cartela de título.
    /// </summary>
    public class PhaseController : MonoBehaviour
    {
        public string sceneName = SceneNames.Fase1;
        public IracemaCombat player;
        public Transform spawnPoint;
        [Tooltip("Reserva: só toca se nenhuma faixa da tabela Music.ForScene existir para esta cena.")]
        public string musicName = Music.Fase1;
        public string title = "FASE 1 — A MATA";
        [TextArea] public string subtitle = "Da aldeia, Iracema parte em busca de seu destino.";

        [Header("Recompensas")]
        public Sprite seivaSprite;
        public Sprite conchaSprite;

        void Awake()
        {
            Layers.Setup();
            Time.timeScale = 1f;
            GameInput.Enabled = true;
            Pickup.SeivaSprite = seivaSprite;
            Pickup.ConchaSprite = conchaSprite;

            var spawn = spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)player.transform.position;
            RunState.BeginPhase(spawn);
            player.transform.position = spawn;
        }

        IEnumerator Start()
        {
            RunState.Save(sceneName);
            SceneFader.FadeIn();
            AudioManager.PlaySceneMusic(sceneName, musicName);
            yield return new WaitForSeconds(0.6f);
            Hud.ShowTitle(title, subtitle, 2.5f);
        }
    }
}
