using System;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Tela de opções: volume da música, volume dos efeitos, tela cheia e legendas.
    /// Pode ser aberta pelo menu principal e, no futuro, pelo menu de pausa.
    /// </summary>
    public class OptionsScreen : MonoBehaviour
    {
        public MenuList list;
        public MenuSlider musicVolume;
        public MenuSlider sfxVolume;
        public MenuToggle fullscreen;
        public MenuToggle subtitles;

        Action onClosed;

        public void Open(Action closed = null)
        {
            onClosed = closed;
            musicVolume.SetValueWithoutNotify(GameSettings.MusicVolume);
            sfxVolume.SetValueWithoutNotify(GameSettings.SfxVolume);
            fullscreen.SetValueWithoutNotify(GameSettings.Fullscreen);
            subtitles.SetValueWithoutNotify(GameSettings.Subtitles);
            gameObject.SetActive(true);
            list.ResetSelection();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            var callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        // ---- ligados aos eventos onChanged das linhas
        public void SetMusicVolume(int value) => GameSettings.MusicVolume = value;
        public void SetSfxVolume(int value) => GameSettings.SfxVolume = value;
        public void SetFullscreen(bool value) => GameSettings.Fullscreen = value;
        public void SetSubtitles(bool value) => GameSettings.Subtitles = value;
    }
}
