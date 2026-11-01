using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// Item de menu (botão). Troca o sprite e a cor do texto quando selecionado e mostra o
    /// marcador ◆. Funciona com teclado/controle (via MenuList) e com mouse (hover + clique).
    /// </summary>
    public class MenuEntry : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [Header("Visual")]
        public Image background;
        public Sprite normalSprite;
        public Sprite selectedSprite;
        public Text label;
        [Tooltip("Objeto mostrado só quando o item está selecionado (ex.: losango ao lado).")]
        public GameObject marker;

        public Color textNormal = new Color32(235, 217, 180, 255);
        public Color textSelected = new Color32(255, 211, 107, 255);
        public Color textDisabled = new Color32(120, 104, 85, 255);

        [Header("Comportamento")]
        public bool interactable = true;
        public UnityEvent onConfirm = new UnityEvent();

        [HideInInspector] public MenuList owner;

        protected bool selected;
        public bool IsSelected => selected;

        /// <summary>Se falso, a lista não toca o som de confirmar (ex.: sliders).</summary>
        public virtual bool PlaysConfirmSound => true;

        public void SetSelected(bool value)
        {
            selected = value;
            Refresh();
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
            Refresh();
        }

        protected virtual void OnEnable() => Refresh();

        protected virtual void Refresh()
        {
            bool highlight = selected && interactable;
            if (background != null && normalSprite != null)
                background.sprite = highlight && selectedSprite != null ? selectedSprite : normalSprite;
            if (label != null)
                label.color = !interactable ? textDisabled : highlight ? textSelected : textNormal;
            if (marker != null)
                marker.SetActive(highlight);
        }

        public virtual void Confirm() => onConfirm.Invoke();

        /// <summary>Seta para a esquerda. Retorna true se o valor mudou.</summary>
        public virtual bool Left() => false;

        /// <summary>Seta para a direita. Retorna true se o valor mudou.</summary>
        public virtual bool Right() => false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null && interactable) owner.Select(this);
        }

        public virtual void OnPointerClick(PointerEventData eventData)
        {
            if (owner == null || !interactable || eventData.button != PointerEventData.InputButton.Left) return;
            owner.Select(this);
            owner.ConfirmCurrent();
        }
    }
}
