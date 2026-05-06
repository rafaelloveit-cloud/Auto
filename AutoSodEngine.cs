using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace AutoBot
{
    public class AutoSodEngine
    {
        [DllImport("kernel32.dll")] static extern bool  WriteProcessMemory(IntPtr hProc, IntPtr addr, byte[] buf, int size, out int written);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool  CloseHandle(IntPtr h);

        // ── Win32: clique do mouse via PostMessage (funciona sem foco) ─────────
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT pt);
        [DllImport("user32.dll")] static extern IntPtr ChildWindowFromPointEx(IntPtr hWnd, POINT pt, uint uFlags);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr hWnd, ref POINT pt);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        const uint WM_LBUTTONDOWN = 0x0201;
        const uint WM_LBUTTONUP   = 0x0202;
        const IntPtr MK_LBUTTON   = (IntPtr)0x0001;

        private const int PROCESS_ALL_ACCESS = 0x1F0FFF;

        // Offsets lidos de GlobalMemoryConfig — editáveis na janela de endereços
        private static long SodOffset1 => GlobalMemoryConfig.SOD_OFFSET_1;
        private static long SodOffset2 => GlobalMemoryConfig.SOD_OFFSET_2;

        private readonly BotInstance _inst;
        private System.Windows.Forms.Timer? _timer;
        private int  _lastFiredSlot   = -1;
        private bool _sequenceRunning = false;

        // ── Enabled começa SEMPRE false — nunca liga sozinho ao iniciar ───────
        public bool Enabled { get; set; } = false;

        // ── Macro de clique no botão OK do ranking ────────────────────────────
        // Posição padrão baseada na imagem: botão "O.K" fica ~(370, 397) na janela
        // O usuário pode ajustar via configuração
        public bool ClickOkEnabled { get; set; } = false;
        public int  ClickOkX       { get; set; } = 390;
        public int  ClickOkY       { get; set; } = 397;

        /// <summary>
        /// Clica com botão esquerdo na posição (x, y) da tela.
        /// Usa PostMessage direto na janela do jogo — funciona mesmo sem foco.
        /// </summary>
        private void ClickAt(int x, int y)
        {
            // Move o cursor visualmente (opcional, mas ajuda a confirmar posição)
            SetCursorPos(x, y);
            Thread.Sleep(80);

            // Acha a janela do jogo pelo PID
            IntPtr hWnd = IntPtr.Zero;
            try
            {
                var proc = System.Diagnostics.Process.GetProcessById(_inst.Pid);
                hWnd = proc.MainWindowHandle;
            }
            catch { }

            if (hWnd == IntPtr.Zero)
            {
                Log($"[PID {_inst.Pid}] AutoSod: ClickAt — janela não encontrada.");
                return;
            }

            // Converte coordenada de tela para coordenada dentro da janela do jogo
            var pt = new POINT { X = x, Y = y };
            ScreenToClient(hWnd, ref pt);

            // Monta o lParam com X e Y em coordenadas da janela
            IntPtr lParam = (IntPtr)((pt.Y << 16) | (pt.X & 0xFFFF));

            // Envia clique diretamente na janela sem precisar de foco
            PostMessage(hWnd, WM_LBUTTONDOWN, MK_LBUTTON, lParam);
            Thread.Sleep(50);
            PostMessage(hWnd, WM_LBUTTONUP,   IntPtr.Zero, lParam);

            Log($"[PID {_inst.Pid}] AutoSod: ClickAt({x},{y}) → janela({pt.X},{pt.Y}) PostMessage enviado.");
        }



        private int[] _sodMinutes = { 56, 16, 35 };
        private const int WINDOW_SECONDS = 30;

        public AutoSodEngine(BotInstance inst)
        {
            _inst = inst;
            // Carrega horários salvos na config (se houver)
            if (inst.Config.SodMinutes != null && inst.Config.SodMinutes.Length == 3)
                _sodMinutes = (int[])inst.Config.SodMinutes.Clone();
        }

        public void UpdateMinutes(int[] minutes)
        {
            if (minutes == null || minutes.Length != 3) return;
            _sodMinutes    = (int[])minutes.Clone();
            _lastFiredSlot = -1;
            Log($"[PID {_inst.Pid}] AutoSod: horários → XX:{minutes[0]:D2} / XX:{minutes[1]:D2} / XX:{minutes[2]:D2}");
        }

        public void Start()
        {
            _timer = new System.Windows.Forms.Timer { Interval = 3000 };
            _timer.Tick += OnTick;
            _timer.Start();
        }

        public void Stop()
        {
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        /// <summary>
        /// Chamado pelo CheckMap quando o personagem ENTRA no Navisko.
        /// Apenas liga o AutoSod para que o timer passe a disparar nos horários configurados.
        /// Não executa a sequência imediatamente.
        /// </summary>
        public void EnableByCheckMap()
        {
            Enabled = true;
            _inst.Config.AutoSodEnabled = true;
            _lastFiredSlot = GetCurrentSodSlot(DateTime.Now); // evita disparo imediato
            _inst.Form?.SafeInvoke(() => _inst.Form?.UpdateToggles());
            Log($"[PID {_inst.Pid}] AutoSod: habilitado pelo CheckMap.");
        }

        /// <summary>
        /// Desliga o AutoSod e reseta o estado interno.
        /// Chamado pelo CheckMapChange ao sair do Navisko.
        /// </summary>
        public void DisableAndReset()
        {
            Enabled = false;
            _lastFiredSlot = -1;
            // NÃO altera _sequenceRunning — se uma sequência está rodando, deixa terminar
        }

        private void OnTick(object? s, EventArgs e)
        {
            if (!Enabled)          return;
            if (_sequenceRunning)  return;

            int slotIndex = GetCurrentSodSlot(DateTime.Now);
            if (slotIndex < 0)               return;
            if (slotIndex == _lastFiredSlot) return;  // ← anti-duplo disparo ✅

            _lastFiredSlot   = slotIndex;
            _sequenceRunning = true;
            Task.Run(() =>
            {
                try   { TriggerSodSequence("timer"); }
                finally { _sequenceRunning = false; }
            });
        }

        private int GetCurrentSodSlot(DateTime now)
        {
            int totalSeconds = now.Minute * 60 + now.Second;
            for (int i = 0; i < _sodMinutes.Length; i++)
            {
                // -1 = horário desativado (OFF) — ignora
                if (_sodMinutes[i] < 0) continue;

                int slotStart = _sodMinutes[i] * 60;
                int slotEnd   = slotStart + WINDOW_SECONDS;
                if (slotEnd > 3600)
                {
                    if (totalSeconds >= slotStart || totalSeconds < (slotEnd - 3600)) return i;
                }
                else
                {
                    if (totalSeconds >= slotStart && totalSeconds < slotEnd) return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Executa o SOD: escreve valor 1 nos dois endereços de memória.
        /// Se AutoSodEnterEnabled estiver ligado, aguarda 3s e dá Enter no jogo.
        /// </summary>
        public void TriggerSodSequence(string origem)
        {
            Log($"[PID {_inst.Pid}] AutoSod: {DateTime.Now:HH:mm:ss} — iniciando ({origem})...");

            bool w1 = WriteSodByte(SodOffset1);
            bool w2 = WriteSodByte(SodOffset2);
            Log($"[PID {_inst.Pid}] AutoSod: write offset1={w1}  offset2={w2}  ({origem})");

            if (_inst.Config.AutoSodEnterEnabled)
            {
                Log($"[PID {_inst.Pid}] AutoSod: aguardando 3s para dar Enter...");
                System.Threading.Thread.Sleep(3000);
                _inst.Engine.SendGameKey(System.Windows.Forms.Keys.Return);
                Log($"[PID {_inst.Pid}] AutoSod: Enter enviado.");
            }

            // ── Clique automático no botão "O.K" do ranking ──────────────────
            if (_inst.Config.ClickOkEnabled)
            {
                Log($"[PID {_inst.Pid}] AutoSod: aguardando 2s para clicar no O.K...");
                System.Threading.Thread.Sleep(2000);
                ClickAt(_inst.Config.ClickOkX, _inst.Config.ClickOkY);

                // Move mouse ao lado do personagem — centro Y, deslocado 150px para direita no X
                Thread.Sleep(150);

                // ✅ CORRIGIDO: Screen.PrimaryScreen é nullable no .NET 6+
                var screen = System.Windows.Forms.Screen.PrimaryScreen
                             ?? System.Windows.Forms.Screen.AllScreens[0];
                int cx = screen.Bounds.Width  / 2 + 150;
                int cy = screen.Bounds.Height / 2;

                SetCursorPos(cx, cy);
                Log($"[PID {_inst.Pid}] AutoSod: mouse movido para ({cx},{cy}) — ao lado do personagem.");
            }
        }

        private bool WriteSodByte(long offset)
        {
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_ALL_ACCESS, false, _inst.Pid);
                if (hProc == IntPtr.Zero) return false;

                var proc = System.Diagnostics.Process.GetProcessById(_inst.Pid);
                long baseAddr = proc.MainModule?.BaseAddress.ToInt64() ?? 0;
                if (baseAddr == 0) return false;

                IntPtr addr = new IntPtr(baseAddr + offset);
                bool   res  = WriteProcessMemory(hProc, addr, new byte[] { 1 }, 1, out _);
                Log($"[PID {_inst.Pid}] AutoSod: WriteByte(0x{addr.ToInt64():X}) = {res}");
                return res;
            }
            catch (Exception ex)
            {
                Log($"[PID {_inst.Pid}] AutoSod WriteSodByte ERRO: {ex.Message}");
                return false;
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
        }

        private static void Log(string msg)
        {
            try { System.IO.File.AppendAllText("autosod.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}\n"); }
            catch { }
        }
    }
}
