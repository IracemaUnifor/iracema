using UnityEngine.Events;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>Linha de opção SIM/NÃO. Esquerda, direita ou confirmar alternam o valor.</summary>
    public class MenuToggle : MenuEntry
    {
        public Text valueText;
        public string onText = "SIM";
        public string offText = "NÃO";
        public bool value = true;
        public UnityEvent<bool> onChanged = new UnityEvent<bool>();

        public void SetValueWithoutNotify(bool v)
        {
            value = v;
            Refresh();
        }

        void Toggle()
        {
            value = !value;
            Refresh();
            onChanged.Invoke(value);
        }

        public override bool Left() { Toggle(); return true; }
        public override bool Right() { Toggle(); return true; }
        public override void Confirm() => Toggle();

        protected override void Refresh()
        {
            base.Refresh();
            if (valueText == null) return;
            valueText.text = value ? onText : offText;
            if (label != null) valueText.color = label.color;
        }
    }
}
