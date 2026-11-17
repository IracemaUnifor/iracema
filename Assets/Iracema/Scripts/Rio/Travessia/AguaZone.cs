namespace Iracema
{
    /// <summary>A correnteza: cair na água espirra, tira vida e devolve a Iracema ao último ponto seguro.</summary>
    public class AguaZone : PlayerZone
    {
        public int damage = 2;

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            Efeitos.Respingo(p.transform.position + UnityEngine.Vector3.up * 0.6f, 3f);
            AudioManager.Play(Sfx.Break);
            p.FellIntoPit(damage);
        }
    }
}
