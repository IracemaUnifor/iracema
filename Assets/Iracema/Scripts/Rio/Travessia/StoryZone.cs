using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Quadros de história no caminho da travessia (storyboard da Fase 2). Ao entrar, a Iracema para,
    /// os quadros passam e, se houver, ela é levada a outra parte da fase (o redemoinho a leva ao fundo
    /// do rio; ao emergir ela chega à caverna), troca o fundo e recebe a subarma do quadro.
    /// </summary>
    public class StoryZone : PlayerZone
    {
        public Sprite[] quadros;
        [Tooltip("Para onde a Iracema vai depois dos quadros (vazio = fica onde está).")]
        public Transform teleportTo;
        public Sprite cenario;
        public Color cenarioTint = Color.white;
        public Subweapon give = Subweapon.Nenhuma;
        public int heal;
        [TextArea] public string hint;
        public DialogueLine[] lines;
        public string saveScene = SceneNames.Fase2b;

        bool done;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (done) return;
            done = true;
            StartCoroutine(Run(p));
        }

        IEnumerator Run(IracemaCombat p)
        {
            GameInput.Enabled = false;
            p.Freeze();
            yield return new WaitForSeconds(0.25f);
            yield return HistoriaRio.Play(quadros);

            if (teleportTo != null)
            {
                p.transform.position = teleportTo.position;
                var rb = p.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                RunState.Checkpoint = teleportTo.position;
                CameraFollow.ResetBounds();
                CameraFollow.SnapToTarget();
                SceneFader.FadeIn(0.6f);
            }
            if (cenario != null) Cenario.Show(cenario, cenarioTint, 0.1f);
            if (give != Subweapon.Nenhuma)
            {
                // já tem essa arma (pegou numa fase anterior): vira Seiva, para o quadro não repetir item
                if (RunState.Has(give)) { RunState.AddSeiva(4); hint = "+4 SEIVA"; }
                else RunState.Collect(give);
            }
            if (heal > 0) RunState.Heal(heal);
            if (lines != null && lines.Length > 0)
            {
                yield return new WaitForSeconds(0.4f);
                yield return DialogueBox.Play(lines);
            }
            RunState.Save(saveScene);
            GameInput.Enabled = true;
            if (!string.IsNullOrEmpty(hint)) Hud.ShowHint(hint, 5f);
        }
    }
}
