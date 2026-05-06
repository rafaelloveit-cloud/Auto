using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AutoBot
{
    public enum MemValueType { Int4, Int2, Float }

    public static class MemoryReader
    {
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(IntPtr hProc, IntPtr addr, byte[] buf, int size, out int read);
        [DllImport("kernel32.dll")] private static extern bool WriteProcessMemory(IntPtr hProc, IntPtr addr, byte[] buf, int size, out int written);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);

        private const int PROCESS_ALL_ACCESS = 0x1F0FFF;
        private static IntPtr _handle = IntPtr.Zero;
        private static IntPtr _base   = IntPtr.Zero;

        public static int  TargetPid  { get; set; } = 0;
        public static bool IsAttached => _handle != IntPtr.Zero;
        public static IntPtr GetHandle() => _handle;

        public static IntPtr HP_ADDRESS      = IntPtr.Zero;
        public static IntPtr MAX_HP_ADDRESS  = IntPtr.Zero;
        public static IntPtr MP_ADDRESS      = IntPtr.Zero;
        public static IntPtr MAX_MP_ADDRESS  = IntPtr.Zero;
        public static IntPtr RES_ADDRESS     = IntPtr.Zero;
        public static IntPtr MAX_RES_ADDRESS = IntPtr.Zero;

        public static IntPtr PLAYER_X_ADDRESS = IntPtr.Zero;
        public static IntPtr PLAYER_Y_ADDRESS = IntPtr.Zero;

        public static MemValueType HP_TYPE      = MemValueType.Float;
        public static MemValueType MAX_HP_TYPE  = MemValueType.Int2;
        public static MemValueType MP_TYPE      = MemValueType.Float;
        public static MemValueType MAX_MP_TYPE  = MemValueType.Int2;
        public static MemValueType RES_TYPE     = MemValueType.Float;
        public static MemValueType MAX_RES_TYPE = MemValueType.Int2;

        public static bool AttachToGame()
        {
            Detach();
            if (TargetPid > 0) return AttachByPid(TargetPid);
            string[] names = { "Arkanum", "ArkClient", "PristonTale", "client", "game" };
            foreach (var name in names)
            {
                var procs = Process.GetProcessesByName(name);
                if (procs.Length > 0 && AttachByPid(procs[0].Id)) return true;
            }
            return false;
        }

        public static bool AttachByPid(int pid)
        {
            try
            {
                var p = Process.GetProcessById(pid);
                _handle = OpenProcess(PROCESS_ALL_ACCESS, false, p.Id);
                _base   = p.MainModule?.BaseAddress ?? IntPtr.Zero;
                if (_handle != IntPtr.Zero) { TargetPid = pid; return true; }
            }
            catch { }
            return false;
        }

        public static float ReadFloat(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0f;
            var buf = new byte[4]; ReadProcessMemory(_handle, address, buf, 4, out _);
            return BitConverter.ToSingle(buf, 0);
        }

        public static int ReadInt(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0;
            var buf = new byte[4]; ReadProcessMemory(_handle, address, buf, 4, out _);
            return BitConverter.ToInt32(buf, 0);
        }

        public static int ReadShort(IntPtr address)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return 0;
            var buf = new byte[2]; ReadProcessMemory(_handle, address, buf, 2, out _);
            return (int)BitConverter.ToUInt16(buf, 0);
        }

        public static int ReadByType(IntPtr address, MemValueType type) => type switch
        {
            MemValueType.Float => (int)ReadFloat(address),
            MemValueType.Int2  => ReadShort(address),
            _                  => ReadInt(address)
        };

        public static int ReadHP()     => ReadByType(HP_ADDRESS,      HP_TYPE);
        public static int ReadMaxHP()  => ReadByType(MAX_HP_ADDRESS,  MAX_HP_TYPE);
        public static int ReadMP()     => ReadByType(MP_ADDRESS,      MP_TYPE);
        public static int ReadMaxMP()  => ReadByType(MAX_MP_ADDRESS,  MAX_MP_TYPE);
        public static int ReadRES()    => ReadByType(RES_ADDRESS,     RES_TYPE);
        public static int ReadMaxRES() => ReadByType(MAX_RES_ADDRESS, MAX_RES_TYPE);

        public static float ReadPlayerX() => ReadFloat(PLAYER_X_ADDRESS);
        public static float ReadPlayerY() => ReadFloat(PLAYER_Y_ADDRESS);

        public static int ReadPointer(IntPtr baseAddr, int[] offsets)
        {
            if (_handle == IntPtr.Zero) return 0;
            try
            {
                IntPtr addr = baseAddr;
                for (int i = 0; i < offsets.Length - 1; i++)
                {
                    var buf = new byte[8];
                    ReadProcessMemory(_handle, IntPtr.Add(addr, offsets[i]), buf, 8, out int read);
                    addr = read == 8 ? new IntPtr(BitConverter.ToInt64(buf, 0)) : new IntPtr(BitConverter.ToInt32(buf, 0));
                }
                return ReadInt(IntPtr.Add(addr, offsets[^1]));
            }
            catch { return 0; }
        }

        public static void WriteInt(IntPtr address, int value)
        {
            if (_handle == IntPtr.Zero || address == IntPtr.Zero) return;
            WriteProcessMemory(_handle, address, BitConverter.GetBytes(value), 4, out _);
        }

        public static IntPtr BaseAddress => _base;

        public static void Detach()
        {
            if (_handle != IntPtr.Zero) { CloseHandle(_handle); _handle = IntPtr.Zero; }
        }
    }
}
