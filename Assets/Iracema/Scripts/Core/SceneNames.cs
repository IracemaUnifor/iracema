namespace Iracema
{
    /// <summary>Nomes das cenas (precisam estar em File > Build Profiles / Build Settings).</summary>
    public static class SceneNames
    {
        public const string Title = "Titulo";
        public const string MainMenu = "MenuPrincipal";
        public const string Intro = "Introducao";
        public const string Fase1 = "Fase1_Mata";
        public const string Fase2 = "Fase2_Rio";
        public const string Fase2b = "Fase2_Travessia";
        public const string Fase3 = "Fase3_Sertao";
        /// <summary>Dunas e litoral (ainda não existe: enquanto isso, o fim da Fase 3 volta ao menu).</summary>
        public const string Fase4 = "Fase4_Litoral";
        public const string Fase5 = "Fase5_Lagoa";
        /// <summary>Cena final da história (enquanto não existir, o fim da Fase 5 volta ao menu).</summary>
        public const string Conclusao = "Conclusao";
    }

    /// <summary>Nomes dos sons em Resources/Iracema/Audio.</summary>
    public static class Sfx
    {
        public const string Move = "ui_mover";
        public const string Confirm = "ui_confirmar";
        public const string Back = "ui_voltar";
        public const string Start = "ui_start";

        // Fase jogável
        public const string Spear = "sfx_lanca";
        public const string Arrow = "sfx_flecha";
        public const string Jump = "sfx_pulo";
        public const string Hurt = "sfx_dano";
        public const string Hit = "sfx_acerto";
        public const string Pickup = "sfx_coleta";
        public const string Roar = "sfx_rugido";
        public const string Break = "sfx_quebra";
    }

    /// <summary>
    /// Músicas em Resources/Iracema/Audio (coloque o arquivo com esse nome, .ogg/.mp3/.wav).
    /// Sem o arquivo o jogo só fica em silêncio naquele trecho; nada quebra.
    /// </summary>
    public static class Music
    {
        public const string Menu = "musica_menu";
        /// <summary>Introdução: ambiência do acervo (silêncio, passos, murmúrio) antes da pintura se abrir.</summary>
        public const string Museu = "ambiente_museu";
        /// <summary>Introdução: música de magia quando o murmúrio some e a pintura vira portal.</summary>
        public const string Portal = "musica_portal";
        /// <summary>Introdução: percussão indígena a partir do quadro em que a mata sai da moldura.</summary>
        public const string Intro = "musica_intro";
        public const string Fase1 = "musica_fase1";
        public const string Fase2 = "musica_fase2";
        /// <summary>Opcional: Fase2_Travessia com faixa própria. Sem ela, a travessia continua a do rio.</summary>
        public const string Travessia = "musica_travessia";
        public const string Fase3 = "musica_fase3";
        public const string Fase4 = "musica_fase4";
        public const string Fase5 = "musica_fase5";
        public const string Boss = "musica_chefe";
        public const string Conclusao = "musica_conclusao";

        static readonly string[] None = new string[0];

        /// <summary>Faixas de cada cena, em ordem de preferência (a primeira que existir toca).</summary>
        public static string[] ForScene(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.Title:
                case SceneNames.MainMenu: return new[] { Menu };
                case SceneNames.Fase1: return new[] { Fase1 };
                case SceneNames.Fase2: return new[] { Fase2, Fase1 };
                case SceneNames.Fase2b: return new[] { Travessia, Fase2, Fase1 };
                case SceneNames.Fase3: return new[] { Fase3 };
                case SceneNames.Fase4: return new[] { Fase4 };
                case SceneNames.Fase5: return new[] { Fase5 };
                case SceneNames.Conclusao: return new[] { Conclusao, Museu };
                default: return None;
            }
        }
    }
}
