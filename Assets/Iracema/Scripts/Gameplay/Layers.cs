using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Camadas de física da fase e quem colide com quem. Os nomes aparecem em
    /// Project Settings > Tags and Layers (o menu "Iracema > Gerar Fase 1" os preenche).
    /// </summary>
    public static class Layers
    {
        public const int Ground = 8;       // chão, plataformas, paredes
        public const int Player = 9;       // corpo da Iracema
        public const int Enemy = 10;       // corpo dos inimigos e objetos quebráveis
        public const int PlayerAttack = 11;// flechas
        public const int EnemyAttack = 12; // contato com inimigos, veneno, espinhos
        public const int Pickup = 13;      // Seiva, frutos, conchas, subarmas
        public const int Trigger = 14;     // zonas de dica, checkpoint, arena, saída

        public static readonly string[] Names =
        {
            "Chao", "Jogadora", "Inimigo", "AtaqueJogadora", "AtaqueInimigo", "Coletavel", "Gatilho"
        };

        public static int GroundMask => 1 << Ground;
        public static int EnemyMask => 1 << Enemy;

        static bool configured;

        /// <summary>Monta a matriz de colisão 2D (chamado pela fase no início).</summary>
        public static void Setup()
        {
            if (configured) return;
            configured = true;

            for (int a = Ground; a <= Trigger; a++)
            for (int b = 0; b < 32; b++)
                Physics2D.IgnoreLayerCollision(a, b, true);

            void Allow(int a, int b) => Physics2D.IgnoreLayerCollision(a, b, false);
            Allow(Ground, Ground);
            Allow(Ground, 0);
            Allow(Ground, Player);
            Allow(Ground, Enemy);
            Allow(Ground, PlayerAttack);
            Allow(Ground, EnemyAttack);
            Allow(Ground, Pickup);
            Allow(Player, EnemyAttack);
            Allow(Player, Pickup);
            Allow(Player, Trigger);
            Allow(PlayerAttack, Enemy);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => configured = false;
    }
}
