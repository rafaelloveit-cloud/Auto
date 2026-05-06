using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoBot
{
    public static class GlobalMemoryConfig
    {
        private static readonly string SavePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoBot", "memory_config.json");

        // ══════════════════════════════════════════════════════════════════════
        // OFFSETS DO game.exe — atualize aqui quando o servidor recompilar
        //
        // REGRA: sempre que mudar os offsets abaixo, incremente CODE_VERSION
        // O JSON antigo será ignorado automaticamente — sem precisar deletar nada
        //
        // Para atualizar SEM recompilar o bot: edite o memory_config.json em
        // C:\Users\SeuUsuario\AppData\Local\AutoBot\memory_config.json
        // coloque os valores em hex (ex: "0x1849CF0") e atualize "Version"
        // para o mesmo número que CODE_VERSION abaixo
        // ══════════════════════════════════════════════════════════════════════
        // Incrementar CODE_VERSION não é mais necessário.
        // O JSON sempre tem prioridade se os offsets forem válidos.
        // Para forçar reset: basta deletar o memory_config.json do AppData.
        private const int CODE_VERSION = 4;

        public static long HP_OFFSET        = 0x1A7FF00;
        public static long MAX_HP_OFFSET    = 0x1ADAF78;
        public static long MP_OFFSET        = 0x1A7FF04;
        public static long MAX_MP_OFFSET    = 0x1ADAF7E;
        public static long RES_OFFSET       = 0x1A7FF08;
        public static long MAX_RES_OFFSET   = 0x1ADAF82;
        public static long CHAR_NAME_OFFSET = 0x3876870; // CharName (ex: "Cracudo - Level: 103")
        public static long MAP_NAME_OFFSET  = 0x39C53A9; // CheckMap (ex: "Ricarten")
        public static long SOD_OFFSET_1     = 0x920590;  // AutoSod — byte 1
        public static long SOD_OFFSET_2     = 0x1ADB5EC; // AutoSod — byte 2

        // ── Endereços calculados (base + offset) ──────────────────────────────
        public static IntPtr HP_ADDRESS        = IntPtr.Zero;
        public static IntPtr MAX_HP_ADDRESS    = IntPtr.Zero;
        public static IntPtr MP_ADDRESS        = IntPtr.Zero;
        public static IntPtr MAX_MP_ADDRESS    = IntPtr.Zero;
        public static IntPtr RES_ADDRESS       = IntPtr.Zero;
        public static IntPtr MAX_RES_ADDRESS   = IntPtr.Zero;
        public static IntPtr CHAR_NAME_ADDRESS = IntPtr.Zero;
        public static IntPtr MAP_NAME_ADDRESS  = IntPtr.Zero;
        public static IntPtr CLASS_ADDRESS     = IntPtr.Zero;
        public static IntPtr PLAYER_X_ADDRESS  = IntPtr.Zero;
        public static IntPtr PLAYER_Y_ADDRESS  = IntPtr.Zero;

        public static MemValueType HP_TYPE      = MemValueType.Float;
        public static MemValueType MAX_HP_TYPE  = MemValueType.Int2;
        public static MemValueType MP_TYPE      = MemValueType.Float;
        public static MemValueType MAX_MP_TYPE  = MemValueType.Int2;
        public static MemValueType RES_TYPE     = MemValueType.Float;
        public static MemValueType MAX_RES_TYPE = MemValueType.Int2;
        public static MemValueType CLASS_TYPE   = MemValueType.Int4;

        // ── Calcula endereços reais a partir da base do processo ───────────────
        public static void ResolveAddresses(int pid)
        {
            try
            {
                var proc = Process.GetProcessById(pid);
                long baseAddr = proc.MainModule?.BaseAddress.ToInt64() ?? 0;
                if (baseAddr == 0) return;

                HP_ADDRESS        = new IntPtr(baseAddr + HP_OFFSET);
                MAX_HP_ADDRESS    = new IntPtr(baseAddr + MAX_HP_OFFSET);
                MP_ADDRESS        = new IntPtr(baseAddr + MP_OFFSET);
                MAX_MP_ADDRESS    = new IntPtr(baseAddr + MAX_MP_OFFSET);
                RES_ADDRESS       = new IntPtr(baseAddr + RES_OFFSET);
                MAX_RES_ADDRESS   = new IntPtr(baseAddr + MAX_RES_OFFSET);
                CHAR_NAME_ADDRESS = new IntPtr(baseAddr + CHAR_NAME_OFFSET);
                MAP_NAME_ADDRESS  = new IntPtr(baseAddr + MAP_NAME_OFFSET);
            }
            catch { }
        }

        // ── Salva offsets no JSON em hex — igual formato do Cheat Engine ──────
        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
                var data = new MemoryConfigData
                {
                    Version  = CODE_VERSION,
                    HP       = $"0x{HP_OFFSET:X}",
                    MaxHP    = $"0x{MAX_HP_OFFSET:X}",
                    MP       = $"0x{MP_OFFSET:X}",
                    MaxMP    = $"0x{MAX_MP_OFFSET:X}",
                    RES      = $"0x{RES_OFFSET:X}",
                    MaxRES   = $"0x{MAX_RES_OFFSET:X}",
                    CharName  = $"0x{CHAR_NAME_OFFSET:X}",
                    MapName   = $"0x{MAP_NAME_OFFSET:X}",
                    SodOff1   = $"0x{SOD_OFFSET_1:X}",
                    SodOff2   = $"0x{SOD_OFFSET_2:X}",
                    HPType     = (int)HP_TYPE,
                    MaxHPType  = (int)MAX_HP_TYPE,
                    MPType     = (int)MP_TYPE,
                    MaxMPType  = (int)MAX_MP_TYPE,
                    RESType    = (int)RES_TYPE,
                    MaxRESType = (int)MAX_RES_TYPE,
                };
                File.WriteAllText(SavePath, JsonSerializer.Serialize(data,
                    new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        // ── Carrega offsets do JSON ────────────────────────────────────────────
        // REGRA SIMPLES:
        //   • JSON existe e offsets são válidos → usa o JSON (independente de versão)
        //   • JSON não existe ou inválido       → usa os offsets do código e salva
        // Para atualizar os offsets: edite só o JSON no AppData OU recompile o .cs
        // e delete o JSON para forçar regeneração.
        public static void Load()
        {
            try
            {
                if (!File.Exists(SavePath)) { Save(); return; }

                var data = JsonSerializer.Deserialize<MemoryConfigData>(File.ReadAllText(SavePath));
                if (data == null) { Save(); return; }

                long hp       = ParseHex(data.HP);
                long maxHp    = ParseHex(data.MaxHP);
                long mp       = ParseHex(data.MP);
                long maxMp    = ParseHex(data.MaxMP);
                long res      = ParseHex(data.RES);
                long maxRes   = ParseHex(data.MaxRES);
                long charName = ParseHex(data.CharName);
                long mapName  = ParseHex(data.MapName);
                long sodOff1  = ParseHex(data.SodOff1);
                long sodOff2  = ParseHex(data.SodOff2);

                // Offsets inválidos → usa os do código e salva
                if (hp == 0 || hp > 0x80000000 || mp == 0 || mp > 0x80000000)
                { Save(); return; }

                HP_OFFSET        = hp;
                MAX_HP_OFFSET    = maxHp;
                MP_OFFSET        = mp;
                MAX_MP_OFFSET    = maxMp;
                RES_OFFSET       = res;
                MAX_RES_OFFSET   = maxRes;
                CHAR_NAME_OFFSET = charName;
                MAP_NAME_OFFSET  = mapName;
                if (sodOff1 > 0) SOD_OFFSET_1 = sodOff1;
                if (sodOff2 > 0) SOD_OFFSET_2 = sodOff2;
                HP_TYPE          = (MemValueType)data.HPType;
                MAX_HP_TYPE      = (MemValueType)data.MaxHPType;
                MP_TYPE          = (MemValueType)data.MPType;
                MAX_MP_TYPE      = (MemValueType)data.MaxMPType;
                RES_TYPE         = (MemValueType)data.RESType;
                MAX_RES_TYPE     = (MemValueType)data.MaxRESType;
            }
            catch { try { Save(); } catch { } }
        }

        // Converte "0x1849CF0" ou "26909424" para long
        private static long ParseHex(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            value = value.Trim();
            if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return Convert.ToInt64(value[2..], 16);
            return long.TryParse(value, out long n) ? n : 0;
        }

        // ── Modelo do JSON ────────────────────────────────────────────────────
        private class MemoryConfigData
        {
            public int    Version  { get; set; } = 0;

            // Valores em hex — igual ao Cheat Engine (ex: "0x1849CF0")
            public string HP       { get; set; } = "0x0";
            public string MaxHP    { get; set; } = "0x0";
            public string MP       { get; set; } = "0x0";
            public string MaxMP    { get; set; } = "0x0";
            public string RES      { get; set; } = "0x0";
            public string MaxRES   { get; set; } = "0x0";
            public string CharName  { get; set; } = "0x0";
            public string MapName   { get; set; } = "0x0";
            public string SodOff1   { get; set; } = "0x0";
            public string SodOff2   { get; set; } = "0x0";

            public int HPType     { get; set; }
            public int MaxHPType  { get; set; }
            public int MPType     { get; set; }
            public int MaxMPType  { get; set; }
            public int RESType    { get; set; }
            public int MaxRESType { get; set; }
        }
    }
}
