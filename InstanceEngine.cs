using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoBot
{
    public class InstanceEngine
    {
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern void   mouse_event(uint flags, int dx, int dy, uint data, int extra);
        [DllImport("user32.dll")] static extern bool   GetCursorPos(out POINT pt);
        [DllImport("user32.dll")] static extern bool   SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern bool   GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool   SetForegroundWindow(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct RECT  { public int Left, Top, Right, Bottom; }

        private const uint WM_KEYDOWN             = 0x0100;
        private const uint WM_KEYUP               = 0x0101;
        private const uint MOUSEEVENTF_LEFTDOWN   = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP     = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN  = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP    = 0x0010;

        private readonly BotInstance _inst;
        private Thread?  _mainThread;
        private Thread?  _attackThread;
        private Thread?  _cameraThread;
        private volatile bool _running = false;

        public bool Running => _running;

        private DateTime _lastPotUse   = DateTime.MinValue;
        private DateTime _lastAttack   = DateTime.MinValue;
        private DateTime _lastRebuff   = DateTime.MinValue;
        private DateTime _lastMapCheck = DateTime.MinValue;

        // ── Estado do CheckMap ────────────────────────────────────────────────
        private string _lastMapName = ""; // último mapa detectado

        private static readonly TimeSpan PotCooldown  = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan AttackCooldown = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan RebuffDelay  = TimeSpan.FromSeconds(1);

        public InstanceEngine(BotInstance inst) => _inst = inst;

        public void Start()
        {
            _running = true;

            // Thread principal — pot + rebuff + mapa
            _mainThread = new Thread(() =>
            {
                while (_running)
                {
                    try
                    {
                        // Check mapa a cada 1s
                        if ((DateTime.Now - _lastMapCheck).TotalSeconds >= 1)
                        {
                            CheckMapChange();
                            _lastMapCheck = DateTime.Now;
                        }

                        // Auto Pot
                        if (_inst.Config.AutoPotEnabled &&
                            (DateTime.Now - _lastPotUse) >= PotCooldown)
                            CheckPot();

                        // Auto Rebuff — 1s entre cada skill
                        if (_inst.Config.AutoRebuffEnabled &&
                            (DateTime.Now - _lastRebuff) >= RebuffDelay)
                        {
                            if (SkillManager.ProcessAutoRebuff(this, _inst.Memory, _inst.Config))
                                _lastRebuff = DateTime.Now;
                        }
                    }
                    catch { }

                    Thread.Sleep(100);
                }
            })
            { IsBackground = true, Name = $"BotMain_{_inst.Pid}" };
            _mainThread.Start();

            // Thread de ataque
            _attackThread = new Thread(() =>
            {
                while (_running)
                {
                    try
                    {
                        if (_inst.Config.AutoAttackEnabled &&
                            (DateTime.Now - _lastAttack) >= AttackCooldown)
                        {
                            OnAttackTick();
                            _lastAttack = DateTime.Now;
                        }
                    }
                    catch { }
                    Thread.Sleep(300);
                }
            })
            { IsBackground = true, Name = $"BotAttack_{_inst.Pid}" };
            _attackThread.Start();

            // Thread dedicada para câmera
            _cameraThread = new Thread(() =>
            {
                while (_running)
                {
                    try
                    {
                        if (_inst.Config.AutoRotateCamera)
                            RotateCamera();
                    }
                    catch { }
                    Thread.Sleep(1);
                }
            })
            { IsBackground = true, Name = $"BotCamera_{_inst.Pid}" };
            _cameraThread.Start();
        }

        public void Stop()
        {
            _running = false;
        }

        // ── Check de mudança de mapa ──────────────────────────────────────────
        /// <summary>
        /// Mudou de mapa (qualquer) → desativa AutoAttack + AutoCamera + AutoRebuff
        /// Entrou no Navisko        → ativa AutoAttack + AutoCamera + AutoRebuff
        /// </summary>
        private void CheckMapChange()
        {
            if (GlobalMemoryConfig.MAP_NAME_ADDRESS == IntPtr.Zero) return;

            string currentMap = _inst.Memory.ReadMapName();
            if (string.IsNullOrWhiteSpace(currentMap)) return;

            if (_lastMapName == "")
            {
                _lastMapName = currentMap;
                return;
            }

            if (string.Equals(currentMap, _lastMapName, StringComparison.OrdinalIgnoreCase))
                return;

            _lastMapName = currentMap;

            bool isNavisko = currentMap.IndexOf("Ultimo estagio do SOD", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isNavisko)
            {
                // Saiu do Navisko: desativa AutoAttack + AutoCamera + AutoRebuff
                _inst.Config.AutoAttackEnabled = false;
                _inst.Config.AutoRotateCamera  = false;
                _inst.Config.AutoRebuffEnabled = false;
                _inst.Form?.SafeInvoke(() => _inst.Form?.UpdateToggles());

                // ── AutoSodExit: se habilitado e todos os timers OFF → aguarda 40s e dispara SOD
                if (_inst.Config.AutoSodExitEnabled)
                {
                    bool allTimersOff = _inst.Config.SodMinutes == null
                        || _inst.Config.SodMinutes.All(m => m < 0);

                    if (allTimersOff)
                    {
                        Task.Run(() =>
                        {
                            try
                            {
                                System.IO.File.AppendAllText("autosod.log",
                                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [PID {_inst.Pid}] AutoSodExit: saiu do SOD — aguardando 40s para disparar...\n");
                                Thread.Sleep(40_000);
                                System.IO.File.AppendAllText("autosod.log",
                                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [PID {_inst.Pid}] AutoSodExit: disparando TriggerSodSequence após 40s.\n");
                                _inst.SodEngine.TriggerSodSequence("exit-40s");
                            }
                            catch (Exception ex)
                            {
                                System.IO.File.AppendAllText("autosod.log",
                                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [PID {_inst.Pid}] AutoSodExit ERRO: {ex.Message}\n");
                            }
                        });
                    }
                }
            }
            else
            {
                // Entrou no Navisko: ativa AutoAttack + AutoCamera + AutoRebuff automaticamente
                _inst.Config.AutoAttackEnabled = true;
                _inst.Config.AutoRotateCamera  = true;
                _inst.Config.AutoRebuffEnabled = true;
                _inst.Form?.SafeInvoke(() => _inst.Form?.UpdateToggles());
            }
        }

        // ── Clica no botão O.K da janela do jogo ─────────────────────────────
        private static readonly object _clickLock = new();

        private void ClickOkOnGameWindow()
        {
            IntPtr wnd = GetGameWindow();
            if (wnd == IntPtr.Zero) return;
            if (!GetWindowRect(wnd, out RECT r)) return;

            int winW = r.Right  - r.Left;
            int winH = r.Bottom - r.Top;

            int clickX = r.Left + winW / 2;
            int clickY = r.Top  + (int)(winH * 0.54);

            lock (_clickLock)
            {
                GetCursorPos(out POINT saved);
                SetForegroundWindow(wnd);
                Thread.Sleep(150);

                // 1º clique
                SetCursorPos(clickX, clickY);
                Thread.Sleep(100);
                mouse_event(MOUSEEVENTF_LEFTDOWN, clickX, clickY, 0, 0);
                Thread.Sleep(100);
                mouse_event(MOUSEEVENTF_LEFTUP,   clickX, clickY, 0, 0);

                // 2º clique após 500ms como segurança
                Thread.Sleep(500);
                mouse_event(MOUSEEVENTF_LEFTDOWN, clickX, clickY, 0, 0);
                Thread.Sleep(100);
                mouse_event(MOUSEEVENTF_LEFTUP,   clickX, clickY, 0, 0);

                Thread.Sleep(150);
                SetCursorPos(saved.X, saved.Y);
            }
        }

        // ── Auto Pot ──────────────────────────────────────────────────────────
        private bool CheckPot()
        {
            try
            {
                var m = _inst.Memory;
                int hp = m.ReadHP(), maxHp = m.ReadMaxHP();
                int mp = m.ReadMP(), maxMp = m.ReadMaxMP();
                int res = m.ReadRES(), maxRes = m.ReadMaxRES();

                if (maxHp > 0 && hp > 0 && (int)((float)hp / maxHp * 100f) <= _inst.Config.PotHP)
                    { SendGameKey(Keys.D1); _lastPotUse = DateTime.Now; return true; }
                if (maxMp > 0 && mp > 0 && (int)((float)mp / maxMp * 100f) <= _inst.Config.PotMP)
                    { SendGameKey(Keys.D2); _lastPotUse = DateTime.Now; return true; }
                if (maxRes > 0 && res > 0 && (int)((float)res / maxRes * 100f) <= _inst.Config.PotRES)
                    { SendGameKey(Keys.D3); _lastPotUse = DateTime.Now; return true; }
            }
            catch { }
            return false;
        }

        // ── Auto Attack ───────────────────────────────────────────────────────
        private void OnAttackTick()
        {
            IntPtr wnd = GetGameWindow();
            if (wnd == IntPtr.Zero) return;

            GetWindowRect(wnd, out RECT r);
            int cx = (r.Right - r.Left) / 2;
            int cy = (r.Bottom - r.Top) / 2;
            IntPtr lParam = (IntPtr)((cy << 16) | (cx & 0xFFFF));

            PostMessage(wnd, 0x0204, (IntPtr)2, lParam); // WM_RBUTTONDOWN
            Thread.Sleep(30);
            PostMessage(wnd, 0x0205, (IntPtr)0, lParam); // WM_RBUTTONUP
        }

        // ── Auto Câmera ───────────────────────────────────────────────────────
        private void RotateCamera()
        {
            IntPtr wnd = GetGameWindow();
            if (wnd == IntPtr.Zero) return;
            uint vk = _inst.Config.CameraRotateLeft ? 0x25u : 0x27u;
            PostMessage(wnd, WM_KEYDOWN, (IntPtr)vk, IntPtr.Zero);
            Thread.Sleep(1);
            PostMessage(wnd, WM_KEYUP, (IntPtr)vk, IntPtr.Zero);
        }

        // ── Envio de teclas ───────────────────────────────────────────────────
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint uCode, uint uMapType);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hWnd, out RECT r);

        private const uint WM_RBUTTONDOWN = 0x0204;
        private const uint WM_RBUTTONUP   = 0x0205;

        public void SendGameKey(Keys key)
        {
            IntPtr wnd = GetGameWindow();
            if (wnd == IntPtr.Zero) return;

            uint scanCode   = MapVirtualKey((uint)key, 0);
            uint lParamDown = 1u | (scanCode << 16);
            uint lParamUp   = lParamDown | 0xC0000000u;

            PostMessage(wnd, WM_KEYDOWN, (IntPtr)key, (IntPtr)lParamDown);
            Thread.Sleep(50);
            PostMessage(wnd, WM_KEYUP,   (IntPtr)key, (IntPtr)lParamUp);
        }

        public void SendSkillWithRightClick(Keys key)
        {
            IntPtr wnd = GetGameWindow();
            if (wnd == IntPtr.Zero) return;

            uint scanCode   = MapVirtualKey((uint)key, 0);
            uint lParamDown = 1u | (scanCode << 16);
            uint lParamUp   = lParamDown | 0xC0000000u;

            PostMessage(wnd, WM_KEYDOWN, (IntPtr)key, (IntPtr)lParamDown);
            Thread.Sleep(60);
            PostMessage(wnd, WM_KEYUP,   (IntPtr)key, (IntPtr)lParamUp);
            Thread.Sleep(80);

            GetClientRect(wnd, out RECT cr);
            int cx = (cr.Right  - cr.Left) / 2;
            int cy = (cr.Bottom - cr.Top)  / 2;
            IntPtr lParamClick = (IntPtr)((cy << 16) | (cx & 0xFFFF));

            PostMessage(wnd, WM_RBUTTONDOWN, (IntPtr)2, lParamClick);
            Thread.Sleep(50);
            PostMessage(wnd, WM_RBUTTONUP,   (IntPtr)0, lParamClick);
        }

        public IntPtr GetGameWindow()        => EnumWindowsHelper.FindByPid(_inst.Pid);
        public IntPtr GetGameWindowVisible() => EnumWindowsHelper.FindVisibleByPid(_inst.Pid);
    }

    // ── EnumWindowsHelper ─────────────────────────────────────────────────────
    public static class EnumWindowsHelper
    {
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int  GetWindowTextLength(IntPtr hWnd);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        public static IntPtr FindByPid(int pid)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((hWnd, _) =>
            {
                GetWindowThreadProcessId(hWnd, out uint wPid);
                if ((int)wPid == pid && GetWindowTextLength(hWnd) > 0)
                { found = hWnd; return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static IntPtr FindVisibleByPid(int pid)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((hWnd, _) =>
            {
                GetWindowThreadProcessId(hWnd, out uint wPid);
                if ((int)wPid == pid && IsWindowVisible(hWnd))
                { found = hWnd; return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }
    }
}
