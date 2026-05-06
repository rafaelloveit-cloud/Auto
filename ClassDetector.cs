using System;
using System.Collections.Generic;

namespace AutoBot
{
    public static class ClassDetector
    {
        private static readonly Dictionary<CharacterClass, string[]> ClassPrefixes = new()
        {
            [CharacterClass.Cavaleiro] = new[] { "[K]", "Kina", "Knight" },
            [CharacterClass.Atalanta] = new[] { "[A]", "Atal", "Atalanta" },
            [CharacterClass.Sacerdotisa] = new[] { "[P]", "Priest", "Sacer" },
            [CharacterClass.Mago] = new[] { "[M]", "Mage", "Mago" },
            [CharacterClass.Xama] = new[] { "[S]", "Shaman", "Xama" },
            [CharacterClass.Mecanico] = new[] { "[E]", "Mech", "Mecanico" },
            [CharacterClass.Lutador] = new[] { "[F]", "Fight", "Lutador" },
            [CharacterClass.Pike] = new[] { "[R]", "Pike" },
            [CharacterClass.Arqueira] = new[] { "[H]", "Arch", "Archer" },
            [CharacterClass.Assassina] = new[] { "[N]", "Assa", "Assassin" },
            [CharacterClass.Guerreira] = new[] { "[W]", "War", "Guerreira" }
        };

        public static CharacterClass DetectFromMemory(InstanceMemory memory)
        {
            try
            {
                if (GlobalMemoryConfig.CLASS_ADDRESS != IntPtr.Zero)
                {
                    int classValue = memory.ReadByType(GlobalMemoryConfig.CLASS_ADDRESS, 
                        GlobalMemoryConfig.CLASS_TYPE);
                    
                    if (Enum.IsDefined(typeof(CharacterClass), classValue))
                        return (CharacterClass)classValue;
                }

                string charName = memory.ReadCharName();
                if (!string.IsNullOrEmpty(charName))
                {
                    foreach (var kvp in ClassPrefixes)
                    {
                        foreach (string prefix in kvp.Value)
                        {
                            if (charName.Contains(prefix, StringComparison.OrdinalIgnoreCase))
                                return kvp.Key;
                        }
                    }
                }

                return CharacterClass.Desconhecido;
            }
            catch
            {
                return CharacterClass.Desconhecido;
            }
        }
    }
}