using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    [System.Serializable]
    public class IntroPanel
    {
        [Tooltip("Arte do quadro. Se vazio, carrega Resources/Iracema/Intro/<art>.")]
        public Sprite image;
        [Tooltip("Nome do arquivo em Resources/Iracema/Intro (ex.: quadro_1). Painéis seguidos com a mesma arte não trocam a imagem, só o texto.")]
        public string art;
        [TextArea(2, 4)] public string text;
        [Tooltip("Só com autoAdvance ligado: segundos que o texto fica na tela antes de avançar sozinho.")]
        public float hold = 3.5f;
    }

    /// <summary>
    /// Introdução no acervo da UNIFOR (quadros 1 a 6): imagem com zoom lento + narração com efeito de digitação.
    /// Confirmar avança, Voltar pula a introdução inteira.
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        const string ResourcesFolder = "Iracema/Intro/";

        public IntroPanel[] panels;
        public Image picture;
        public CanvasGroup content;
        public Text caption;
        public float charactersPerSecond = 35f;
        public string nextScene = SceneNames.Fase1;
        [Tooltip("Desligado: cada texto espera o jogador apertar Espaço. Ligado: avança sozinho após o hold.")]
        public bool autoAdvance = false;

        [Header("Movimento de câmera (Ken Burns)")]
        [Tooltip("Zoom extra ao longo de cada quadro (0.02 = 2%). Baixo para não cortar a moldura das artes.")]
        public float zoomAmount = 0.02f;
        [Tooltip("Deslocamento máximo, em pixels do palco. 0 mantém a moldura centralizada.")]
        public float panAmount = 0f;
        [Tooltip("Segundos para completar o movimento (o quadro pode durar menos ou mais).")]
        public float motionDuration = 14f;

        [Header("Som (arquivos em Resources/Iracema/Audio)")]
        [Tooltip("Ambiência do acervo desde o primeiro quadro: silêncio, passos, murmúrio.")]
        public string ambienceTrack = Music.Museu;
        [Tooltip("Quadro em que o murmúrio do salão some e entra a música de magia (a pintura começa a se mover).")]
        public string ambienceFadeOutArt = "quadro_5";
        [Tooltip("Música de magia da passagem pelo portal. Sem o arquivo, o quadro fica em silêncio.")]
        public string portalTrack = Music.Portal;
        [Tooltip("Quadro em que a pintura se abre e entra a percussão indígena.")]
        public string musicStartArt = "quadro_5b";
        public string musicTrack = Music.Intro;

        bool finished;
        CanvasGroup captionGroup;
        Coroutine motion;
        int artIndex;
        Vector2 pictureBase;

        void Start()
        {
            SceneFader.FadeIn();
            AudioManager.PlayMusic(ambienceTrack, 1.5f); // sem o arquivo, a música do menu some em fade

            pictureBase = picture.rectTransform.anchoredPosition;

            // O zoom não pode vazar da área 16:9 para as faixas pretas.
            if (content.GetComponent<RectMask2D>() == null) content.gameObject.AddComponent<RectMask2D>();

            // Permite trocar só o texto quando dois painéis seguidos usam a mesma arte.
            var box = caption.transform.parent;
            captionGroup = box.GetComponent<CanvasGroup>();
            if (captionGroup == null) captionGroup = box.gameObject.AddComponent<CanvasGroup>();

            StartCoroutine(Play());
        }

        void Update()
        {
            if (!finished && !SceneFader.IsBusy && MenuInput.Back) Finish();
        }

        static bool AdvancePressed() => MenuInput.Confirm || MenuInput.Click;

        IEnumerator Play()
        {
            Sprite current = null;
            bool first = true;

            for (int i = 0; i < panels.Length; i++)
            {
                var panel = panels[i];
                var sprite = Resolve(panel);
                bool newArt = first || sprite != current;

                caption.text = "";
                if (newArt)
                {
                    UpdateSound(panel.art);
                    current = sprite;
                    picture.sprite = sprite;
                    picture.enabled = sprite != null;
                    StartMotion();
                    // quadros com o texto já desenhado (conclusão) não mostram a caixa de legenda vazia
                    captionGroup.alpha = string.IsNullOrEmpty(panel.text) ? 0f : 1f;
                    yield return FadeGroup(content, 0f, 1f, 0.8f);
                }
                else
                {
                    yield return FadeGroup(captionGroup, 0f, 1f, 0.3f);
                }
                first = false;

                yield return Type(panel.text ?? "");

                // Espera o jogador: só avança com Espaço/Enter/clique
                // (ou sozinho depois de "hold" segundos, se autoAdvance estiver ligado).
                for (float wait = 0f; !autoAdvance || wait < panel.hold; wait += Time.deltaTime)
                {
                    if (AdvancePressed()) break;
                    yield return null;
                }
                AudioManager.Play(Sfx.Move);

                bool nextIsNewArt = i + 1 >= panels.Length || Resolve(panels[i + 1]) != current;
                if (nextIsNewArt) yield return FadeGroup(content, 1f, 0f, 0.6f);
                else yield return FadeGroup(captionGroup, 1f, 0f, 0.25f);
            }
            Finish();
        }

        void UpdateSound(string art)
        {
            if (art == musicStartArt) AudioManager.PlayMusic(musicTrack, 2.5f);
            else if (art == ambienceFadeOutArt) AudioManager.PlayMusic(portalTrack, 3f); // sem o arquivo, só some em fade
        }

        IEnumerator Type(string full)
        {
            // Digitação: o resto do texto fica transparente para as linhas não "pularem".
            float t = 0f;
            int shown = 0;
            while (shown < full.Length)
            {
                if (AdvancePressed()) break;
                t += Time.deltaTime;
                shown = Mathf.Min(full.Length, Mathf.FloorToInt(t * charactersPerSecond));
                caption.text = full.Substring(0, shown) + "<color=#00000000>" + full.Substring(shown) + "</color>";
                yield return null;
            }
            caption.text = full;
            yield return null; // não reaproveita o mesmo clique/tecla
        }

        Sprite Resolve(IntroPanel panel)
        {
            if (panel.image != null) return panel.image;
            if (string.IsNullOrEmpty(panel.art)) return null;

            var sprite = Resources.Load<Sprite>(ResourcesFolder + panel.art);
            if (sprite == null)
            {
                // Imagem importada como Texture comum: monta o sprite em tempo de execução.
                var tex = Resources.Load<Texture2D>(ResourcesFolder + panel.art);
                if (tex != null)
                    sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            panel.image = sprite; // cache: a comparação "mesma arte" usa a mesma instância
            return sprite;
        }

        void StartMotion()
        {
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(Motion(artIndex++));
        }

        IEnumerator Motion(int index)
        {
            // Alterna o sentido a cada quadro: aproxima indo para um lado, depois para o outro.
            var rt = picture.rectTransform;
            float dir = index % 2 == 0 ? 1f : -1f;
            Vector2 from = new Vector2(-panAmount * dir, panAmount * 0.3f);
            Vector2 to = new Vector2(panAmount * dir, -panAmount * 0.3f);

            for (float t = 0f; ; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / motionDuration));
                float slack = panAmount > 0f ? 2f * panAmount / 1024f : 0f; // folga para o deslocamento não mostrar a borda
                rt.localScale = Vector3.one * (1f + zoomAmount * k + slack);
                rt.anchoredPosition = pictureBase + Vector2.Lerp(from, to, k);
                yield return null;
            }
        }

        static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            group.alpha = to;
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            StopAllCoroutines();
            SceneFader.LoadScene(nextScene, 0.8f);
        }
    }
}
