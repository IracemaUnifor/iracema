using UnityEngine;

namespace Iracema
{
    /// <summary>Ao passar, troca o fundo pintado (<see cref="Cenario"/>) e, se quiser, mostra a cartela do trecho.</summary>
    public class TrechoZone : PlayerZone
    {
        public Sprite cenario;
        public Color tint = Color.white;
        public string title;
        [TextArea] public string subtitle;

        bool shown;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (cenario != null) Cenario.Show(cenario, tint);
            if (shown || string.IsNullOrEmpty(title)) return;
            shown = true;
            Hud.ShowTitle(title, subtitle, 2.5f);
        }
    }
}
