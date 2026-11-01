using UnityEngine;
using UnityEngine.EventSystems;

namespace Iracema
{
    /// <summary>Seta ◀ ▶ clicável com o mouse em uma linha de opção.</summary>
    public class MenuArrow : MonoBehaviour, IPointerClickHandler
    {
        public MenuEntry item;
        [Tooltip("-1 = esquerda, +1 = direita")]
        public int direction = 1;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (item == null || item.owner == null || !item.interactable) return;
            item.owner.Select(item);
            item.owner.Step(direction);
        }
    }
}
