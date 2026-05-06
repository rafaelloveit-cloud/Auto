using System;
using System.Collections.Generic;

namespace AutoBot
{
    public enum SkillCategory
    {
        Buff,    // Buff de combate/status
        Grind,   // Skill usada para farmar (ataque, aoe)
        Heal,    // Cura
        Passive  // Passiva / não precisa recastar
    }

    public class GameSkill
    {
        public int    Id           { get; set; }
        public string Name         { get; set; } = "";
        public string Icon         { get; set; } = "✦";
        public int    HotkeySlot   { get; set; }
        public bool   IsAvailable  { get; set; }
        public bool   IsActive     { get; set; }
        public int    BuffDuration { get; set; }   // segundos (0 = não buff)
        public DateTime LastCast   { get; set; } = DateTime.MinValue;
        public bool   AutoRebuff   { get; set; }

        // Categoria da skill
        public SkillCategory Category { get; set; } = SkillCategory.Buff;

        // Classes que possuem esta skill
        public List<CharacterClass> Classes { get; set; } = new();

        // Endereços de memória (preencher via Cheat Engine)
        public IntPtr AddressIsActive   { get; set; } = IntPtr.Zero;
        public IntPtr AddressTimeLeft   { get; set; } = IntPtr.Zero;
        public IntPtr AddressHotkeySlot { get; set; } = IntPtr.Zero;
    }
}
