namespace Iracema
{
    /// <summary>Nomes das cenas (precisam estar em File > Build Profiles / Build Settings).</summary>
    public static class SceneNames
    {
        public const string Title = "Titulo";
        public const string MainMenu = "MenuPrincipal";
        public const string Intro = "Introducao";
        public const string Fase1 = "Fase1_Mata";
    }

    /// <summary>Nomes dos sons em Resources/Iracema/Audio.</summary>
    public static class Sfx
    {
        public const string Move = "ui_mover";
        public const string Confirm = "ui_confirmar";
        public const string Back = "ui_voltar";
        public const string Start = "ui_start";
    }

    /// <summary>Músicas em Resources/Iracema/Audio (coloque o arquivo com esse nome).</summary>
    public static class Music
    {
        public const string Menu = "musica_menu";
    }
}
