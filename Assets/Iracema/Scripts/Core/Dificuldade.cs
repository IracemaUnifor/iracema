using UnityEngine;

namespace Iracema
{
    public enum Nivel { Estudante, Lutadora, GuerreiraLendaria }

    /// <summary>
    /// Dificuldade escolhida no Novo Jogo (salva em PlayerPrefs). A "Guerreira Lendária" é o jogo
    /// como foi balanceado; as outras dão mais vida à Iracema, tiram vida dos inimigos, deixam
    /// parte dos bichos comuns de fora e espaçam os perigos (pedras caindo, jatos d'água).
    /// </summary>
    public static class Dificuldade
    {
        const string Key = "iracema.dificuldade";

        public static Nivel Atual
        {
            get => (Nivel)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Nivel.Lutadora), 0, 2);
            set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }

        public static string Nome(Nivel n) => n switch
        {
            Nivel.Estudante => "ESTUDANTE",
            Nivel.Lutadora => "LUTADORA",
            _ => "GUERREIRA LENDÁRIA",
        };

        public static string Descricao(Nivel n) => n switch
        {
            Nivel.Estudante => "Para conhecer a história: mais corações, menos bichos e vilões mais fracos.",
            Nivel.Lutadora => "Uma travessia equilibrada: desafio de verdade, sem castigar demais.",
            _ => "A jornada como foi pensada: poucos corações, todos os bichos e vilões implacáveis.",
        };

        /// <summary>Corações com que cada fase começa.</summary>
        public static int CoracoesIniciais => Atual switch
        {
            Nivel.Estudante => 8,
            Nivel.Lutadora => 6,
            _ => 5,
        };

        /// <summary>Multiplicador da vida dos inimigos e chefes.</summary>
        public static float VidaInimigos => Atual switch
        {
            Nivel.Estudante => 0.5f,
            Nivel.Lutadora => 0.75f,
            _ => 1f,
        };

        /// <summary>Fração dos bichos comuns (não chefes) que aparecem na fase.</summary>
        public static float FracaoInimigos => Atual switch
        {
            Nivel.Estudante => 0.5f,
            Nivel.Lutadora => 0.75f,
            _ => 1f,
        };

        /// <summary>Multiplicador do intervalo entre perigos (pedras caindo, jatos): maior = mais folga.</summary>
        public static float IntervaloPerigos => Atual switch
        {
            Nivel.Estudante => 2.2f,
            Nivel.Lutadora => 1.4f,
            _ => 1f,
        };

        /// <summary>Multiplicador do tempo de aviso antes de um perigo (bolhas do jato, sombra da pedra).</summary>
        public static float AvisoPerigos => Atual switch
        {
            Nivel.Estudante => 1.9f,
            Nivel.Lutadora => 1.35f,
            _ => 1f,
        };

        /// <summary>Multiplicador da velocidade dos bichos (saltos das piranhas, nado, mergulho dos morcegos).</summary>
        public static float VelocidadeBichos => Atual switch
        {
            Nivel.Estudante => 0.7f,
            Nivel.Lutadora => 0.85f,
            _ => 1f,
        };

        /// <summary>Fração dos projéteis e lacaios que os chefes soltam (leques e espirais mais vazios).</summary>
        public static float ProjeteisChefes => Atual switch
        {
            Nivel.Estudante => 0.5f,
            Nivel.Lutadora => 0.75f,
            _ => 1f,
        };

        public static int AjustarVida(int vida) => Mathf.Max(1, Mathf.RoundToInt(vida * VidaInimigos));

        /// <summary>
        /// Decide se um bicho comum colocado na fase fica de fora nesta dificuldade. O sorteio usa a
        /// posição dele, então é sempre o mesmo bicho que some (a fase não muda a cada tentativa).
        /// </summary>
        public static bool Removido(Vector2 posicao)
        {
            float f = FracaoInimigos;
            if (f >= 1f) return false;
            int h = Mathf.RoundToInt(posicao.x * 7.31f) * 73856093 ^ Mathf.RoundToInt(posicao.y * 3.17f) * 19349663;
            float r = (h & 0x7fffffff) % 1000 / 1000f;
            return r >= f;
        }
    }
}
