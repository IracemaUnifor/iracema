using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Iracema
{
    /// <summary>
    /// Lista vertical de MenuEntries navegável por teclado/controle.
    /// Cima/baixo escolhe, esquerda/direita ajusta, confirmar ativa, voltar dispara onBack.
    /// </summary>
    public class MenuList : MonoBehaviour
    {
        public List<MenuEntry> items = new List<MenuEntry>();
        public int startIndex;
        public bool wrap = true;
        [Tooltip("Desligue para bloquear a entrada (ex.: durante uma transição).")]
        public bool acceptInput = true;
        public UnityEvent onBack = new UnityEvent();

        int index = -1;
        int enabledFrame = -1;

        public MenuEntry Current => index >= 0 && index < items.Count ? items[index] : null;

        void Awake()
        {
            foreach (var item in items)
                if (item != null) item.owner = this;
        }

        void OnEnable()
        {
            // Evita que a mesma tecla que abriu este menu seja lida de novo neste frame.
            enabledFrame = Time.frameCount;
            if (!IsUsable(index)) index = NextUsable(startIndex - 1, 1);
            SelectIndex(index);
        }

        /// <summary>Volta a seleção para o primeiro item.</summary>
        public void ResetSelection()
        {
            index = NextUsable(startIndex - 1, 1);
            SelectIndex(index);
        }

        void Update()
        {
            if (!acceptInput || SceneFader.IsBusy || Time.frameCount == enabledFrame || items.Count == 0) return;

            if (MenuInput.Up) Move(-1);
            else if (MenuInput.Down) Move(1);
            else if (MenuInput.Left) Step(-1);
            else if (MenuInput.Right) Step(1);
            else if (MenuInput.Confirm) ConfirmCurrent();
            else if (MenuInput.Back)
            {
                AudioManager.Play(Sfx.Back);
                onBack.Invoke();
            }
        }

        bool IsUsable(int i) =>
            i >= 0 && i < items.Count && items[i] != null && items[i].interactable && items[i].gameObject.activeInHierarchy;

        int NextUsable(int from, int dir)
        {
            int n = items.Count;
            int i = from;
            for (int k = 0; k < n; k++)
            {
                i += dir;
                if (wrap) i = (i % n + n) % n;
                else if (i < 0 || i >= n) return from;
                if (IsUsable(i)) return i;
            }
            return from;
        }

        public void Move(int dir)
        {
            int next = NextUsable(index, dir);
            if (next == index || next < 0) return;
            SelectIndex(next);
            AudioManager.Play(Sfx.Move);
        }

        public void Step(int dir)
        {
            var current = Current;
            if (current == null || !current.interactable) return;
            bool changed = dir < 0 ? current.Left() : current.Right();
            if (changed) AudioManager.Play(Sfx.Move);
        }

        public void ConfirmCurrent()
        {
            if (!acceptInput || SceneFader.IsBusy) return;
            var current = Current;
            if (current == null || !current.interactable) return;
            if (current.PlaysConfirmSound) AudioManager.Play(Sfx.Confirm);
            current.Confirm();
        }

        /// <summary>Seleciona um item (usado pelo mouse).</summary>
        public void Select(MenuEntry item)
        {
            int i = items.IndexOf(item);
            if (i < 0 || i == index || !IsUsable(i)) return;
            SelectIndex(i);
            AudioManager.Play(Sfx.Move);
        }

        void SelectIndex(int i)
        {
            index = i;
            for (int k = 0; k < items.Count; k++)
                if (items[k] != null) items[k].SetSelected(k == i);
        }
    }
}
