using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Hook de teclado global — funciona mesmo quando a janela não tem foco (WS_EX_NOACTIVATE).
    ///
    /// Mapeamento de teclas:
    ///   INSERT            → OnInsert       (mostrar/ocultar TODOS os bots de uma vez)
    ///   CTRL+INSERT       → OnCtrlInsert   (mostrar/esconder painel Endereços+Explorer do bot em foco)
    ///   CTRL+ALT+INSERT   → OnCtrlAltInsert (reservado)
    /// </summary>
    public static class GlobalHotkey
    {
        [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")] private static extern bool   UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")] private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")] private static extern short  GetAsyncKeyState(int vKey);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN     = 0x0100;
        private const int WM_KEYUP       = 0x0101;
        private const int VK_INSERT      = 0x2D;
        private const int VK_CONTROL     = 0x11;
        private const int VK_MENU        = 0x12;
        private const int VK_O           = 0x4F;

        private static IntPtr _hook = IntPtr.Zero;
        private static readonly LowLevelKeyboardProc _proc = HookCallback;

        /// <summary>
        /// INSERT puro → mostrar/ocultar TODOS os overlays de bot simultaneamente.
        /// Gerenciado pelo BotManager.ToggleAllVisibility().
        /// </summary>
        public static event Action? OnInsert;
        public static event Action? OnCtrlInsert;
        public static event Action? OnCtrlAltInsert;

        /// <summary>Tecla O → desativa câmera. CTRL+O → ativa câmera.</summary>
        public static event Action? OnKeyO;
        public static event Action? OnCtrlKeyO;

        public static void Install()
        {
            if (_hook != IntPtr.Zero) return;
            using var cur = System.Diagnostics.Process.GetCurrentProcess();
            using var mod = cur.MainModule!;
            _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(mod.ModuleName!), 0);
        }

        public static void Uninstall()
        {
            if (_hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                int vk = Marshal.ReadInt32(lParam);
                bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
                bool alt  = (GetAsyncKeyState(VK_MENU)    & 0x8000) != 0;

                if (vk == VK_INSERT)
                {
                    if (ctrl && alt)  OnCtrlAltInsert?.Invoke();
                    else if (ctrl)    OnCtrlInsert?.Invoke();
                    else              OnInsert?.Invoke();
                }
                else if (vk == VK_O)
                {
                    if (ctrl) OnCtrlKeyO?.Invoke();
                    else      OnKeyO?.Invoke();
                }
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }
    }
}
