using System.Collections.Generic;

namespace AutoBot
{
    public static class BotConfig
    {
        // Auto Attack
        public static bool AutoAttackEnabled { get; set; } = false;
        public static int AttackRangeMeters  { get; set; } = 26;

        // Auto Pot
        public static bool AutoPotEnabled { get; set; } = false;
        public static int PotHP  { get; set; } = 40;
        public static int PotMP  { get; set; } = 40;
        public static int PotRES { get; set; } = 40;

        // Auto Rebuff
        public static bool AutoRebuffEnabled { get; set; } = false;
        public static List<string> ActiveBuffs { get; set; } = new();

        // Personagem
        public static CharacterClass CurrentClass { get; set; } = CharacterClass.Desconhecido;
        public static string CharacterName { get; set; } = "";
    }

    // 11 classes oficiais do Priston Tale
    // Morions:    Cavaleiro, Atalanta, Sacerdotisa, Mago, Xama
    // Tempskrons: Mecanico, Lutador, Pike, Arqueira, Assassina, Guerreira
    public enum CharacterClass
    {
        Desconhecido = 0,
        Cavaleiro    = 1,
        Atalanta     = 2,
        Sacerdotisa  = 3,
        Mago         = 4,
        Xama         = 5,
        Mecanico     = 6,
        Lutador      = 7,
        Pike         = 8,
        Arqueira     = 9,
        Assassina    = 10,
        Guerreira    = 11,
    }
}
