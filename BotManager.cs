using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoBot
{
    public static class BotManager
    {
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        // ── Estado ────────────────────────────────────────────────────────────
        public static List<BotInstance> Instances { get; } = new();

        private static int _lastFocusedPid = 0;
        public static void UpdateLastFocused(int pid) => _lastFocusedPid = pid;
        public static int LastFocusedPid => _lastFocusedPid;

        // ── Auto-connect: monitora novos game.exe ─────────────────────────────
        private static System.Windows.Forms.Timer? _watchTimer;
        private static bool _autoConnect = false; // SEMPRE FALSE — abertura manual
        private static readonly HashSet<int> _knownPids = new();
        private static readonly object _launchLock = new(); // evita race condition no tick

        public static bool AutoConnect
        {
            get => _autoConnect;
            set
            {
                _autoConnect = value;
                if (value)
                    StartWatcher();
                else
                    StopWatcher();
            }
        }

        /// <summary>
        /// Evento disparado quando o auto-connect encontra e abre um novo bot.
        /// Usado pelo LauncherForm para atualizar o contador.
        /// </summary>
        public static event Action? OnAutoConnected;

        // ── Visibilidade global (INSERT) ───────────────────────────────────────
        private static bool _allHidden = false;

        public static void ToggleAllVisibility()
        {
            _allHidden = !_allHidden;
            foreach (var inst in Instances.ToList())
            {
                var form = inst.Form;
                if (form == null || form.IsDisposed) continue;
                if (form.InvokeRequired)
                    form.Invoke(() => form.SetGlobalHidden(_allHidden));
                else
                    form.SetGlobalHidden(_allHidden);
            }
        }

        // ── Watcher ───────────────────────────────────────────────────────────
        private static void StartWatcher()
        {
            if (_watchTimer != null) return;
            _watchTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _watchTimer.Tick += OnWatchTick;
            _watchTimer.Start();
        }

        private static void StopWatcher()
        {
            _watchTimer?.Stop();
            _watchTimer?.Dispose();
            _watchTimer = null;
            _knownPids.Clear();
        }

        private static void OnWatchTick(object? s, EventArgs e)
        {
            // AUTO-CONNECT DESATIVADO — abertura manual apenas
        }

        private static void OnWatchTickOld(object? s, EventArgs e)
        {
            if (!_autoConnect) return;

            // Coleta todos os game.exe com janela visível
            var found = new List<Process>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.ProcessName.IndexOf("game", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string title = "";
                    try { title = p.MainWindowTitle; } catch { }
                    if (string.IsNullOrEmpty(title)) continue;
                    found.Add(p);
                }
                catch { }
            }

            foreach (var proc in found)
            {
                lock (_launchLock)
                {
                    if (Instances.Any(i => i.Pid == proc.Id)) continue;
                    if (_knownPids.Contains(proc.Id)) continue;
                    IntPtr wnd = EnumWindowsHelper.FindByPid(proc.Id);
                    if (wnd == IntPtr.Zero) continue;
                    _knownPids.Add(proc.Id);
                }
                bool ok = LaunchSingleCore(proc.Id, proc.ProcessName, proc.MainWindowTitle);
                if (ok) OnAutoConnected?.Invoke();
            }

            _knownPids.RemoveWhere(pid =>
                !found.Any(p => p.Id == pid) &&
                !Instances.Any(i => i.Pid == pid));
        }

        // ── API pública ───────────────────────────────────────────────────────
        public static void LaunchSingle(int pid, string processName, string windowTitle)
        {
            lock (_launchLock)
            {
                if (Instances.Any(i => i.Pid == pid))
                {
                    MessageBox.Show($"Já existe um bot ativo para o PID {pid}.",
                        "AutoBot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (_knownPids.Contains(pid)) return; // já em andamento
                _knownPids.Add(pid);
            }
            LaunchSingleCore(pid, processName, windowTitle, showErrors: true);
        }

        public static void LaunchSingleSilent(int pid, string processName, string windowTitle)
        {
            lock (_launchLock)
            {
                if (Instances.Any(i => i.Pid == pid)) return;
                if (_knownPids.Contains(pid)) return;
                _knownPids.Add(pid);
            }
            LaunchSingleCore(pid, processName, windowTitle, showErrors: false);
        }

        private static bool LaunchSingleCore(int pid, string processName, string windowTitle,
                                              bool showErrors = false)
        {
            try { Process.GetProcessById(pid); }
            catch
            {
                if (showErrors)
                    MessageBox.Show($"Processo PID {pid} não encontrado.",
                        "AutoBot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            var inst = new BotInstance(pid, processName, windowTitle);

            if (!inst.Memory.IsAttached)
            {
                if (showErrors)
                    MessageBox.Show(
                        $"Não foi possível conectar ao processo PID {pid}.\n" +
                        "Execute o AutoBot como Administrador.",
                        "AutoBot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            Instances.Add(inst);
            Point startPos = GetGameTopLeft(pid);
            var form = new BotForm(inst, startPos);
            inst.Form = form;
            form.Show();
            inst.Start();
            return true;
        }

        private static Point GetGameTopLeft(int pid)
        {
            IntPtr wnd = EnumWindowsHelper.FindByPid(pid);
            if (wnd != IntPtr.Zero && GetWindowRect(wnd, out RECT r))
                return new Point(r.Left + 8, r.Top + 8);
            return new Point(10, 10);
        }

        public static void Remove(BotInstance inst)
        {
            Instances.Remove(inst);
            // FIX: remove do _knownPids para que o auto-connect possa relançar
            // se o jogo for reiniciado com o mesmo PID (improvável mas correto)
            _knownPids.Remove(inst.Pid);
        }
    }
}
