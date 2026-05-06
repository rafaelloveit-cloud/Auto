using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AutoBot
{
    public static class BotEngine
    {
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr FindWindow(string? cls, string title);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT pt);
        [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, uint data, int extra);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);

        [StructLayout(LayoutKind.Sequential)]
        struct POINT { public int X, Y; }

        private const uint WM_KEYDOWN           = 0x0100;
        private const uint WM_KEYUP             = 0x0101;
        private const uint MOUSEEVENTF_LEFTDOWN  = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP    = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP   = 0x0010;

        private static System.Windows.Forms.Timer? _timer;
        private static System.Windows.Forms.Timer? _attackTimer;
        public  static bool Running { get; private set; } = false;

        private static DateTime _lastPotUse = DateTime.MinValue;
        private static DateTime _lastAttack = DateTime.MinValue;
        private static readonly TimeSpan PotCooldown    = TimeSpan.FromMilliseconds(800);
        private static readonly TimeSpan AttackCooldown = TimeSpan.FromMilliseconds(500);

        public static void Start()
        {
            SkillManager.LoadSkillTable();
            MemoryReader.AttachToGame();

            _timer = new System.Windows.Forms.Timer { Interval = 400 };
            _timer.Tick += OnTick;
            _timer.Start();

            _attackTimer = new System.Windows.Forms.Timer { Interval = 300 };
            _attackTimer.Tick += OnAttackTick;
            _attackTimer.Start();

            Running = true;
        }

        public static void Stop()
        {
            _timer?.Stop();       _timer       = null;
            _attackTimer?.Stop(); _attackTimer = null;
            Running = false;
        }

        private static void OnTick(object? s, EventArgs e)
        {
            if (BotConfig.AutoPotEnabled)    CheckPot();
            if (BotConfig.AutoRebuffEnabled) SkillManager.ProcessAutoRebuff();
        }

        private static void OnAttackTick(object? s, EventArgs e)
        {
            if (!BotConfig.AutoAttackEnabled) return;
            if ((DateTime.Now - _lastAttack) < AttackCooldown) return;
            IntPtr gameWnd = GetGameWindow();
            if (gameWnd == IntPtr.Zero) return;

            // ✅ CORRIGIDO: Thread.Sleep movido para Task.Run — não trava mais a UI
            _lastAttack = DateTime.Now;
            Task.Run(() =>
            {
                PostMessage(gameWnd, WM_KEYDOWN, (IntPtr)Keys.ControlKey, IntPtr.Zero);
                System.Threading.Thread.Sleep(40);
                PostMessage(gameWnd, WM_KEYUP,   (IntPtr)Keys.ControlKey, IntPtr.Zero);
            });
        }

        private static void CheckPot()
        {
            if ((DateTime.Now - _lastPotUse) < PotCooldown) return;
            try
            {
                int hp     = MemoryReader.ReadHP();
                int maxHp  = MemoryReader.ReadMaxHP();
                int mp     = MemoryReader.ReadMP();
                int maxMp  = MemoryReader.ReadMaxMP();
                int res    = MemoryReader.ReadRES();
                int maxRes = MemoryReader.ReadMaxRES();

                if (maxHp > 0 && hp > 0)
                {
                    int pct = (int)((float)hp / maxHp * 100f);
                    if (pct <= BotConfig.PotHP) { SendGameKey(Keys.NumPad1); _lastPotUse = DateTime.Now; return; }
                }
                if (maxMp > 0 && mp > 0)
                {
                    int pct = (int)((float)mp / maxMp * 100f);
                    if (pct <= BotConfig.PotMP) { SendGameKey(Keys.NumPad2); _lastPotUse = DateTime.Now; return; }
                }
                if (maxRes > 0 && res > 0)
                {
                    int pct = (int)((float)res / maxRes * 100f);
                    if (pct <= BotConfig.PotRES) { SendGameKey(Keys.NumPad3); _lastPotUse = DateTime.Now; }
                }
            }
            catch { }
        }

        public static void SendGameKey(Keys key)
        {
            IntPtr gameWnd = GetGameWindow();
            if (gameWnd != IntPtr.Zero)
            {
                // ✅ CORRIGIDO: Thread.Sleep movido para Task.Run — não trava mais a UI
                Task.Run(() =>
                {
                    PostMessage(gameWnd, WM_KEYDOWN, (IntPtr)key, IntPtr.Zero);
                    System.Threading.Thread.Sleep(50);
                    PostMessage(gameWnd, WM_KEYUP,   (IntPtr)key, IntPtr.Zero);
                });
            }
            else SendKeys.Send("{" + key.ToString() + "}");
        }

        public static void ClickInGame(int x, int y, bool rightClick = false)
        {
            GetCursorPos(out POINT saved);
            SetCursorPos(x, y);
            System.Threading.Thread.Sleep(20);
            if (rightClick) { mouse_event(MOUSEEVENTF_RIGHTDOWN,0,0,0,0); System.Threading.Thread.Sleep(50); mouse_event(MOUSEEVENTF_RIGHTUP,0,0,0,0); }
            else            { mouse_event(MOUSEEVENTF_LEFTDOWN,0,0,0,0);  System.Threading.Thread.Sleep(50); mouse_event(MOUSEEVENTF_LEFTUP,0,0,0,0); }
            System.Threading.Thread.Sleep(20);
            SetCursorPos(saved.X, saved.Y);
        }

        public static IntPtr GetGameWindow()
        {
            IntPtr wnd = FindWindow(null, "Arkanum Priston Tale 2026");
            if (wnd == IntPtr.Zero) wnd = FindWindow(null, "Priston Tale");
            if (wnd == IntPtr.Zero) wnd = FindWindow(null, "client");
            return wnd;
        }
    }
}
