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

    /// <summary>Músicas em Resources/Iracema/Audio (coloque o arquivo com esse nome).</summary>
    public static class Music
    {
        public const string Menu = "musica_menu";
        public const string Fase1 = "musica_fase1";
        public const string Fase2 = "musica_fase2";
        public const string Fase3 = "musica_fase3";
        public const string Fase5 = "musica_fase5";
        public const string Boss = "musica_chefe";
    }
}
