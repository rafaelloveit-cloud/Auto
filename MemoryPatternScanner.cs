using System;
using System.Collections.Generic;

namespace AutoBot
{
    public static class MemoryPatternScanner
    {
        public static Dictionary<string, IntPtr> ScanAll(InstanceMemory memory)
        {
            var results = new Dictionary<string, IntPtr>();
            
            try
            {
                for (long addr = 0x02A80000; addr <= 0x02B00000; addr += 4)
                {
                    float val1 = memory.ReadFloat(new IntPtr(addr));
                    float val2 = memory.ReadFloat(new IntPtr(addr + 4));
                    
                    if (val1 > 0 && val1 < 50000 && val2 > 0 && val2 < 50000)
                    {
                        if (!results.ContainsKey("HP") && val1 <= val2)
                        {
                            results["HP"] = new IntPtr(addr);
                            results["MaxHP"] = new IntPtr(addr + 4);
                            break;
                        }
                    }
                }

                for (long addr = 0x02A80000; addr <= 0x02B00000; addr += 4)
                {
                    float val1 = memory.ReadFloat(new IntPtr(addr));
                    float val2 = memory.ReadFloat(new IntPtr(addr + 4));
                    
                    if (val1 >= 0 && val1 < 50000 && val2 > 0 && val2 < 50000)
                    {
                        if (!results.ContainsKey("MP") && val1 <= val2)
                        {
                            results["MP"] = new IntPtr(addr);
                            results["MaxMP"] = new IntPtr(addr + 4);
                            break;
                        }
                    }
                }

                for (long addr = 0x02A80000; addr <= 0x02B00000; addr += 4)
                {
                    float val1 = memory.ReadFloat(new IntPtr(addr));
                    float val2 = memory.ReadFloat(new IntPtr(addr + 4));
                    
                    if (val1 >= 0 && val1 < 5000 && val2 > 0 && val2 < 5000)
                    {
                        if (!results.ContainsKey("RES") && val1 <= val2)
                        {
                            results["RES"] = new IntPtr(addr);
                            results["MaxRES"] = new IntPtr(addr + 4);
                            break;
                        }
                    }
                }

                for (long addr = 0x02A00000; addr <= 0x02B00000; addr += 0x100)
                {
                    string name = memory.ReadString(new IntPtr(addr), 20);
                    if (!string.IsNullOrEmpty(name) && name.Length >= 3 && name.Length <= 15)
                    {
                        bool valid = true;
                        foreach (char c in name)
                        {
                            if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
                            {
                                valid = false;
                                break;
                            }
                        }
                        if (valid && !results.ContainsKey("CharName"))
                        {
                            results["CharName"] = new IntPtr(addr);
                            break;
                        }
                    }
                }
            }
            catch { }

            return results;
        }

        public static void AutoConfigureMemory(InstanceMemory memory)
        {
            try
            {
                var addresses = ScanAll(memory);
                
                foreach (var kvp in addresses)
                {
                    switch (kvp.Key)
                    {
                        case "HP":
                            GlobalMemoryConfig.HP_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.HP_TYPE = MemValueType.Float;
                            break;
                        case "MaxHP":
                            GlobalMemoryConfig.MAX_HP_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.MAX_HP_TYPE = MemValueType.Float;
                            break;
                        case "MP":
                            GlobalMemoryConfig.MP_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.MP_TYPE = MemValueType.Float;
                            break;
                        case "MaxMP":
                            GlobalMemoryConfig.MAX_MP_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.MAX_MP_TYPE = MemValueType.Float;
                            break;
                        case "RES":
                            GlobalMemoryConfig.RES_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.RES_TYPE = MemValueType.Float;
                            break;
                        case "MaxRES":
                            GlobalMemoryConfig.MAX_RES_ADDRESS = kvp.Value;
                            GlobalMemoryConfig.MAX_RES_TYPE = MemValueType.Float;
                            break;
                        case "CharName":
                            GlobalMemoryConfig.CHAR_NAME_ADDRESS = kvp.Value;
                            break;
                    }
                }
            }
            catch { }
        }
    }
}