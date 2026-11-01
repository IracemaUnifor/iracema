using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Toca música e efeitos de interface. Criado automaticamente na primeira vez em que é usado
    /// e persiste entre cenas. Os clipes são carregados de Resources/Iracema/Audio pelo nome.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string ResourcePath = "Iracema/Audio/";

        static AudioManager instance;

        AudioSource musicSource;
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

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;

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
            musicSource.volume = GameSettings.Music01;
            sfxSource.volume = GameSettings.Sfx01;
        }

        AudioClip Get(string clipName)
        {
            if (!cache.TryGetValue(clipName, out var clip))
            {
                clip = Resources.Load<AudioClip>(ResourcePath + clipName);
                cache[clipName] = clip;
            }
            return clip;
        }

        /// <summary>Toca um efeito sonoro (ex.: Sfx.Confirm). Ignora se o arquivo não existir.</summary>
        public static void Play(string clipName)
        {
            var clip = Instance.Get(clipName);
            if (clip != null) Instance.sfxSource.PlayOneShot(clip);
        }

        /// <summary>Toca uma música em loop. Se já estiver tocando a mesma, não reinicia.</summary>
        public static void PlayMusic(string clipName)
        {
            var self = Instance;
            var clip = self.Get(clipName);
            if (clip == null) return;
            if (self.musicSource.clip == clip && self.musicSource.isPlaying) return;
            self.musicSource.clip = clip;
            self.musicSource.Play();
        }

        public static void StopMusic()
        {
            if (instance != null) instance.musicSource.Stop();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
