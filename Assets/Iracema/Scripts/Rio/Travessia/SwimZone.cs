namespace Iracema
{
    /// <summary>Fundo do rio (quadro 22_1): dentro da zona a Iracema nada (<see cref="IracemaController.Swimming"/>).</summary>
    public class SwimZone : PlayerZone
    {
        protected override void OnPlayerEnter(IracemaCombat p) => Set(p, true);
        protected override void OnPlayerExit(IracemaCombat p) => Set(p, false);

        static void Set(IracemaCombat p, bool on)
        {
            var c = p.GetComponent<IracemaController>();
            if (c != null) c.Swimming = on;
        }
    }
}
