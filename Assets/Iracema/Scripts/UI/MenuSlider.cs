using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>Linha de opção com barra segmentada (ex.: volume). Esquerda/direita muda o valor.</summary>
    public class MenuSlider : MenuEntry
    {
        public Image[] segments;
        public Sprite segmentOn;
        public Sprite segmentOff;
        public int value = 8;
        public UnityEvent<int> onChanged = new UnityEvent<int>();

        public int Max => segments != null ? segments.Length : 0;

        public override bool PlaysConfirmSound => false;

        public void SetValueWithoutNotify(int v)
        {
            value = Mathf.Clamp(v, 0, Max);
            Refresh();
        }

        public void SetValue(int v)
        {
            int clamped = Mathf.Clamp(v, 0, Max);
            if (clamped == value) return;
            value = clamped;
            Refresh();
            onChanged.Invoke(value);
        }

        public override bool Left()
        {
            int before = value;
            SetValue(value - 1);
            return value != before;
        }

        public override bool Right()
        {
            int before = value;
            SetValue(value + 1);
            return value != before;
        }

        public override void Confirm() { }

        protected override void Refresh()
        {
            base.Refresh();
            if (segments == null) return;
            for (int i = 0; i < segments.Length; i++)
                if (segments[i] != null)
                    segments[i].sprite = i < value ? segmentOn : segmentOff;
        }
    }
}
