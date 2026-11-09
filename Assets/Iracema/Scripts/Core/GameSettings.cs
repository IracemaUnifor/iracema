using System;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Configurações do jogador (volumes, tela cheia, legendas), salvas em PlayerPrefs.
    /// </summary>
    public static class GameSettings
    {
        public const int VolumeSteps = 10;

        const string KeyMusic = "iracema.volumeMusica";
        const string KeySfx = "iracema.volumeEfeitos";
        const string KeyFullscreen = "iracema.telaCheia";
        const string KeySubtitles = "iracema.legendas";

        static bool loaded;
        static int musicVolume, sfxVolume;
        static bool fullscreen, subtitles;

        /// <summary>Disparado sempre que qualquer configuração muda.</summary>
        public static event Action Changed;

        public static int MusicVolume
        {
            get { Load(); return musicVolume; }
            set { Load(); musicVolume = Mathf.Clamp(value, 0, VolumeSteps); Save(); }
        }

        public static int SfxVolume
        {
            get { Load(); return sfxVolume; }
            set { Load(); sfxVolume = Mathf.Clamp(value, 0, VolumeSteps); Save(); }
        }

        public static bool Fullscreen
        {
            get { Load(); return fullscreen; }
            set { Load(); fullscreen = value; Save(); ApplyDisplay(); }
        }

        public static bool Subtitles
        {
            get { Load(); return subtitles; }
            set { Load(); subtitles = value; Save(); }
        }

        /// <summary>Acessibilidade (GDD): desliga o tremor de tela. Ainda sem item no menu de Opções.</summary>
        public static bool ReduceShake
        {
            get => PlayerPrefs.GetInt("iracema.reduzirTremor", 0) == 1;
            set { PlayerPrefs.SetInt("iracema.reduzirTremor", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static float Music01 => MusicVolume / (float)VolumeSteps;
        public static float Sfx01 => SfxVolume / (float)VolumeSteps;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            musicVolume = PlayerPrefs.GetInt(KeyMusic, 8);
            sfxVolume = PlayerPrefs.GetInt(KeySfx, VolumeSteps);
            fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 1) == 1;
            subtitles = PlayerPrefs.GetInt(KeySubtitles, 1) == 1;
        }

        static void Save()
        {
            PlayerPrefs.SetInt(KeyMusic, musicVolume);
            PlayerPrefs.SetInt(KeySfx, sfxVolume);
            PlayerPrefs.SetInt(KeyFullscreen, fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(KeySubtitles, subtitles ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ApplyDisplay()
        {
#if !UNITY_EDITOR
            if (Fullscreen)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyOnBoot()
        {
            Load();
            ApplyDisplay();
        }
    }
}
