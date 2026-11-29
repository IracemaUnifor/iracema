using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iracema
{
    /// <summary>
    /// "Ao anoitecer, um redemoinho de poeira e brasas ganha forma" (quadro 32): ao passar, a luz da fase
    /// esfria aos poucos até a noite. Mexe na luz global, na cor de fundo da câmera e no fundo pintado.
    /// </summary>
    public class Anoitecer : PlayerZone
    {
        public Light2D globalLight;
        public Color lightColor = new Color(0.55f, 0.55f, 0.85f);
        public float lightIntensity = 0.7f;
        public Color skyColor = new Color(0.08f, 0.06f, 0.16f);
        [Tooltip("Fundo pintado da noite (vazio = mantém o atual, só escurece a cor).")]
        public Sprite cenario;
        public Color cenarioTint = new Color(0.45f, 0.4f, 0.7f);
        public float duration = 3f;

        bool done;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (done) return;
            done = true;
            if (cenario != null) Cenario.Show(cenario, cenarioTint, duration);
            StartCoroutine(Fade());
        }

        IEnumerator Fade()
        {
            var cam = Camera.main;
            Color l0 = globalLight != null ? globalLight.color : Color.white;
            float i0 = globalLight != null ? globalLight.intensity : 1f;
            Color s0 = cam != null ? cam.backgroundColor : Color.black;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float u = t / duration;
                if (globalLight != null)
                {
                    globalLight.color = Color.Lerp(l0, lightColor, u);
                    globalLight.intensity = Mathf.Lerp(i0, lightIntensity, u);
                }
                if (cam != null) cam.backgroundColor = Color.Lerp(s0, skyColor, u);
                yield return null;
            }
            if (globalLight != null) { globalLight.color = lightColor; globalLight.intensity = lightIntensity; }
            if (cam != null) cam.backgroundColor = skyColor;
        }
    }
}
