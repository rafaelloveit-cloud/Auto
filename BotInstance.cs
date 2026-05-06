using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace AutoBot
{
    public class InstanceConfig
    {
        public bool AutoAttackEnabled { get; set; } = false;
        public int  AttackRangeMeters { get; set; } = 26;
        public bool AutoPotEnabled    { get; set; } = false;
        public int  PotHP             { get; set; } = 40;
        public int  PotMP             { get; set; } = 40;
        public int  PotRES            { get; set; } = 40;
        public bool AutoRebuffEnabled { get; set; } = false;

        // ── AutoSod: SEMPRE false ao iniciar — nunca liga sozinho ─────────────
        public bool AutoSodEnabled      { get; set; } = false;

        // ── AutoSodEnter: após escrever nos endereços, aguarda 3s e dá Enter ──
        public bool AutoSodEnterEnabled { get; set; } = false;

        // ── SodByMap: quando true, ativa o AutoSod automaticamente ao entrar no Navisko
        //             quando false, o AutoSod funciona apenas pelo horário configurado
        public bool SodByMap          { get; set; } = false;

        // ── AutoSodExitEnabled: quando true E todos os timers estiverem OFF,
        //   ao SAIR do "Ultimo estagio do SOD" aguarda 40s e grava value=1 nos dois endereços
        public bool AutoSodExitEnabled { get; set; } = false;

        // -1 = horário OFF (ignorado pelo engine) — padrão: todos desativados
        public int[] SodMinutes       { get; set; } = { -1, -1, -1 };

        // ── Clique automático no botão "O.K" do ranking após entrar no SOD ───
        // X e Y são coordenadas absolutas na tela (não relativas à janela do jogo)
        public bool ClickOkEnabled { get; set; } = false;
        public int  ClickOkX       { get; set; } = 390;
        public int  ClickOkY       { get; set; } = 397;
        public List<string> ActiveBuffs { get; set; } = new();
        public CharacterClass CharClass { get; set; } = CharacterClass.Desconhecido;

        // ── Câmera automática ─────────────────────────────────────────────────
        public bool AutoRotateCamera  { get; set; } = false;
        public bool CameraRotateLeft  { get; set; } = true;
        public int  RotateDirection   { get; set; } = 0x25; // 0x25=esquerda 0x27=direita

        [System.Text.Json.Serialization.JsonIgnore]
        public Dictionary<int, DateTime> LastBuffCast { get; } = new();

        public DateTime GetLastCast(int skillId)
            => LastBuffCast.TryGetValue(skillId, out var dt) ? dt : DateTime.MinValue;

        public void SetLastCast(int skillId, DateTime dt)
            => LastBuffCast[skillId] = dt;

        // ── Save/Load por nome de personagem ──────────────────────────────────
        private static readonly string SaveDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AutoBot", "chars");

        public void Save(string charName)
        {
            try
            {
                Directory.CreateDirectory(SaveDir);
                string safe = string.Concat(charName.Split(Path.GetInvalidFileNameChars()));
                string path = Path.Combine(SaveDir, $"{safe}.json");
                File.WriteAllText(path, JsonSerializer.Serialize(this,
                    new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public static InstanceConfig Load(string charName)
        {
            try
            {
                Directory.CreateDirectory(SaveDir);
                string safe = string.Concat(charName.Split(Path.GetInvalidFileNameChars()));
                string path = Path.Combine(SaveDir, $"{safe}.json");
                if (File.Exists(path))
                {
                    var cfg = JsonSerializer.Deserialize<InstanceConfig>(File.ReadAllText(path));
                    if (cfg != null) return cfg;
                }
            }
            catch { }
            return new InstanceConfig();
        }
    }

    public class InstanceMemory
    {
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int size, out int read);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        private const int PROCESS_ALL_ACCESS = 0x1F0FFF;
        private IntPtr _handle = IntPtr.Zero;

        public int  TargetPid  { get; }
        public bool IsAttached => _handle != IntPtr.Zero;

        public IntPtr GetHandle() => _handle;

        public InstanceMemory(int pid) { TargetPid = pid; Attach(); }

        public bool Attach()
        {
            Detach();
            _cachedBase = 0;
            try { _handle = OpenProcess(PROCESS_ALL_ACCESS, false, TargetPid); return _handle != IntPtr.Zero; }
            catch { return false; }
        }

        public void Detach()
        {
            if (_handle != IntPtr.Zero) { CloseHandle(_handle); _handle = IntPtr.Zero; }
        }

        public IntPtr GetModuleBase(string moduleName)
        {
            try
            {
                var proc = System.Diagnostics.Process.GetProcessById(TargetPid);
                foreach (System.Diagnostics.ProcessModule mod in proc.Modules)
                    if (mod.ModuleName.Equals(moduleName, StringComparison.OrdinalIgnoreCase))
                        return mod.BaseAddress;
            }
            catch { }
            return IntPtr.Zero;
        }

        public float ReadFloat(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0f;
            var buf = new byte[4]; ReadProcessMemory(_handle, address, buf, 4, out _);
            return BitConverter.ToSingle(buf, 0);
        }

        public int ReadInt(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0;
            var buf = new byte[4]; ReadProcessMemory(_handle, address, buf, 4, out _);
            return BitConverter.ToInt32(buf, 0);
        }

        public int ReadShort(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0;
            var buf = new byte[2]; ReadProcessMemory(_handle, address, buf, 2, out _);
            return (int)BitConverter.ToUInt16(buf, 0);
        }

        public string ReadString(IntPtr address, int maxBytes = 24)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return "";
            var buf = new byte[maxBytes];
            ReadProcessMemory(_handle, address, buf, maxBytes, out _);
            int len = Array.IndexOf(buf, (byte)0);
            if (len < 0) len = maxBytes;
            return Encoding.UTF8.GetString(buf, 0, len).Trim();
        }

        public int ReadByType(IntPtr address, MemValueType type) => type switch
        {
            MemValueType.Float => (int)ReadFloat(address),
            MemValueType.Int2  => ReadShort(address),
            _                  => ReadInt(address)
        };

        private long _cachedBase = 0;

        private long GetCachedBase()
        {
            if (_cachedBase != 0) return _cachedBase;
            try
            {
                var proc = System.Diagnostics.Process.GetProcessById(TargetPid);
                _cachedBase = proc.MainModule?.BaseAddress.ToInt64() ?? 0;
            }
            catch { }
            return _cachedBase;
        }

        private IntPtr Addr(long offset)
        {
            long b = GetCachedBase();
            if (b == 0) return IntPtr.Zero;
            return new IntPtr(b + offset);
        }

        public int    ReadHP()      => ReadByType(Addr(GlobalMemoryConfig.HP_OFFSET),        GlobalMemoryConfig.HP_TYPE);
        public int    ReadMaxHP()   => ReadByType(Addr(GlobalMemoryConfig.MAX_HP_OFFSET),    GlobalMemoryConfig.MAX_HP_TYPE);
        public int    ReadMP()      => ReadByType(Addr(GlobalMemoryConfig.MP_OFFSET),        GlobalMemoryConfig.MP_TYPE);
        public int    ReadMaxMP()   => ReadByType(Addr(GlobalMemoryConfig.MAX_MP_OFFSET),    GlobalMemoryConfig.MAX_MP_TYPE);
        public int    ReadRES()     => ReadByType(Addr(GlobalMemoryConfig.RES_OFFSET),       GlobalMemoryConfig.RES_TYPE);
        public int    ReadMaxRES()  => ReadByType(Addr(GlobalMemoryConfig.MAX_RES_OFFSET),   GlobalMemoryConfig.MAX_RES_TYPE);

        public string ReadCharName()
        {
            string raw = ReadString(Addr(GlobalMemoryConfig.CHAR_NAME_OFFSET), 48).Trim();
            if (string.IsNullOrEmpty(raw)) return "";
            if (raw.StartsWith("\"")) raw = raw.Substring(1);
            int q = raw.IndexOf('"');
            if (q > 0) raw = raw.Substring(0, q);
            return raw.Trim();
        }

        public string ReadMapName()
        {
            string raw = ReadString(Addr(GlobalMemoryConfig.MAP_NAME_OFFSET), 64).Trim();
            if (string.IsNullOrEmpty(raw)) return "";
            if (raw.StartsWith("\"")) raw = raw.Substring(1);
            int q = raw.IndexOf('"');
            if (q > 0) raw = raw.Substring(0, q);
            return raw.Trim();
        }
    }

    public class BotInstance
    {
        public int    Pid         { get; }
        public string ProcessName { get; }
        public string WindowTitle { get; }

        private string _charName = "";
        public  string CharName
        {
            get => string.IsNullOrWhiteSpace(_charName) ? $"PID {Pid}" : _charName;
            set => _charName = value;
        }
        public string DisplayName => CharName;

        public InstanceConfig Config    { get; } = new();
        public InstanceMemory Memory    { get; }
        public InstanceEngine Engine    { get; }
        public AutoSodEngine  SodEngine { get; }
        public BotForm?       Form      { get; set; }

        public BotInstance(int pid, string procName, string windowTitle)
        {
            Pid         = pid;
            ProcessName = procName;
            WindowTitle = windowTitle;
            Memory      = new InstanceMemory(pid);
            Engine      = new InstanceEngine(this);
            SodEngine   = new AutoSodEngine(this);

            GlobalMemoryConfig.ResolveAddresses(pid);
            RefreshCharName();

            // Carrega config salva pelo nome do personagem
            var saved = InstanceConfig.Load(CharName);

            // ── Segurança: AutoAttack e AutoSod NUNCA iniciam ligados ─────────
            saved.AutoAttackEnabled = false;
            saved.AutoSodEnabled    = false;

            foreach (var prop in typeof(InstanceConfig).GetProperties())
            {
                if (prop.Name == "LastBuffCast") continue;
                if (prop.CanWrite) prop.SetValue(Config, prop.GetValue(saved));
            }
            Config.ActiveBuffs.Clear();
            Config.ActiveBuffs.AddRange(saved.ActiveBuffs);
        }

        public void RefreshCharName()
        {
            try
            {
                var n = Memory.ReadCharName();
                if (!string.IsNullOrWhiteSpace(n) && n.Length >= 2) CharName = n;
            }
            catch { }
        }

        public void Start()
        {
            Engine.Start();

            // SodEngine.Enabled já é false por padrão — não lê da Config aqui
            // para garantir que nunca inicia ligado (mesmo que Config diga true)
            SodEngine.Enabled = false;
            SodEngine.Start();
        }

        public void Stop()
        {
            Engine.Stop();
            SodEngine.Stop();
        }
    }
}
