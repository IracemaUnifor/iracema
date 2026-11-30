using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Toca música e efeitos de interface. Criado automaticamente na primeira vez em que é usado
    /// e persiste entre cenas. Os clipes são carregados de Resources/Iracema/Audio pelo nome.
    /// A música troca com crossfade (tempo sem escala) e respeita o volume de Música das Opções.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string ResourcePath = "Iracema/Audio/";

        static AudioManager instance;

        /// <summary>Segundos padrão do crossfade entre músicas.</summary>
        public const float DefaultFade = 1.5f;

        // Duas fontes de música para fazer crossfade: uma entra enquanto a outra sai.
        readonly AudioSource[] music = new AudioSource[2];
        readonly float[] level = new float[2];   // 0..1, multiplicado pelo volume das Opções
        readonly float[] target = new float[2];
        readonly float[] speed = new float[2];   // unidades de nível por segundo
        int current;                             // fonte da música "atual"
        string sceneTrack;                       // faixa da cena atual (para voltar depois do chefe)

        AudioSource sfxSource;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[AudioManager]");
                    DontDestroyOnLoad(go);
                    go.AddComponent<AudioManager>(); // Awake define a instância
                }
                return instance;
            }
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;

            for (int i = 0; i < music.Length; i++)
            {
                music[i] = gameObject.AddComponent<AudioSource>();
                music[i].loop = true;
                music[i].playOnAwake = false;
                music[i].ignoreListenerPause = true; // AudioListener.pause não corta a trilha
            }

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            GameSettings.Changed -= ApplyVolumes;
            instance = null;
        }

        void ApplyVolumes()
        {
            for (int i = 0; i < music.Length; i++) music[i].volume = level[i] * GameSettings.Music01;
            sfxSource.volume = GameSettings.Sfx01;
        }

        // Tempo sem escala: os fades continuam com o jogo pausado (Time.timeScale = 0).
        void Update()
        {
            bool changed = false;
            for (int i = 0; i < music.Length; i++)
            {
                if (Mathf.Approximately(level[i], target[i])) continue;
                level[i] = Mathf.MoveTowards(level[i], target[i], speed[i] * Time.unscaledDeltaTime);
                if (level[i] <= 0f && target[i] <= 0f)
                {
                    music[i].Stop();
                    music[i].clip = null;
                }
                changed = true;
            }
            if (changed) ApplyVolumes();
        }

        void FadeTo(int i, float to, float duration)
        {
            target[i] = to;
            speed[i] = duration > 0f ? 1f / duration : float.PositiveInfinity;
            if (duration <= 0f)
            {
                level[i] = to;
                if (to <= 0f) { music[i].Stop(); music[i].clip = null; }
                ApplyVolumes();
            }
        }

        AudioClip Get(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;
            if (!cache.TryGetValue(clipName, out var clip))
            {
                clip = Resources.Load<AudioClip>(ResourcePath + clipName);
                cache[clipName] = clip;
            }
            return clip;
        }

        /// <summary>Verdadeiro se existe o arquivo Resources/Iracema/Audio/&lt;clipName&gt;.</summary>
        public static bool Has(string clipName) => Instance.Get(clipName) != null;

        /// <summary>Toca um efeito sonoro (ex.: Sfx.Confirm). Ignora se o arquivo não existir.</summary>
        public static void Play(string clipName)
        {
            var clip = Instance.Get(clipName);
            if (clip != null) Instance.sfxSource.PlayOneShot(clip);
        }

        /// <summary>
        /// Troca a música com crossfade, em loop. Se a mesma faixa já estiver tocando, só garante o volume.
        /// Se o arquivo não existir: com keepCurrentIfMissing a música atual continua; sem, ela some em fade.
        /// </summary>
        public static void PlayMusic(string clipName, float fade = DefaultFade, bool keepCurrentIfMissing = false)
        {
            var self = Instance;
            var clip = self.Get(clipName);
            if (clip == null)
            {
                if (!keepCurrentIfMissing) StopMusic(fade);
                return;
            }

            int cur = self.current;
            if (self.music[cur].clip == clip && self.music[cur].isPlaying)
            {
                self.FadeTo(cur, 1f, fade);
                return;
            }

            // Se a faixa pedida ainda está saindo na outra fonte, só a traz de volta.
            int next = 1 - cur;
            bool resume = self.music[next].clip == clip && self.music[next].isPlaying;
            self.FadeTo(cur, 0f, fade);
            if (!resume)
            {
                self.music[next].Stop();
                self.music[next].clip = clip;
                self.level[next] = 0f;
                self.music[next].Play();
            }
            self.current = next;
            self.FadeTo(next, 1f, fade);
        }

        /// <summary>
        /// Toca a faixa da cena (tabela em Music.ForScene). Se nenhum arquivo da cena existir, usa fallback
        /// (o campo musicName da cena); se nem esse existir, a música anterior some em fade.
        /// </summary>
        public static void PlaySceneMusic(string sceneName, string fallback = null, float fade = DefaultFade)
        {
            string track = null;
            foreach (var name in Music.ForScene(sceneName))
                if (Has(name)) { track = name; break; }
            if (track == null) track = fallback;

            Instance.sceneTrack = track;
            PlayMusic(track, fade);
        }

        /// <summary>Volta à faixa da cena (ex.: depois da luta contra um chefe).</summary>
        public static void ResumeSceneMusic(string fallback = null, float fade = DefaultFade)
        {
            var track = instance != null && !string.IsNullOrEmpty(instance.sceneTrack) ? instance.sceneTrack : fallback;
            PlayMusic(track, fade, keepCurrentIfMissing: true);
        }

        /// <summary>Faz a música sumir em fade (0 = corta na hora).</summary>
        public static void StopMusic(float fade = 0f)
        {
            if (instance == null) return;
            for (int i = 0; i < instance.music.Length; i++) instance.FadeTo(i, 0f, fade);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
