using UnityEngine;

namespace Iracema
{
    /// <summary>Mostra uma dica no HUD enquanto a Iracema está na zona (tutorial dos quadros 8–15).</summary>
    public class HintZone : PlayerZone
    {
        [TextArea] public string text;
        public bool once = true;
        bool shown;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (once && shown) return;
            shown = true;
            Hud.ShowHint(text, 0f);
        }

        protected override void OnPlayerExit(IracemaCombat p) => Hud.HideHint(text);
    }
}
