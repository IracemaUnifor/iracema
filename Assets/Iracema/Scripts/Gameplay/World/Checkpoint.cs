using UnityEngine;

namespace Iracema
{
    /// <summary>Ponto de retorno. Também salva o progresso.</summary>
    public class Checkpoint : PlayerZone
    {
        public Transform respawnPoint;
        public string sceneToSave = SceneNames.Fase1;
        bool reached;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            RunState.Checkpoint = respawnPoint != null ? respawnPoint.position : transform.position;
            if (reached) return;
            reached = true;
            RunState.Save(sceneToSave);
        }
    }
}
