using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoBot
{
    public class BotForm : Form
    {
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndAfter, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private static readonly IntPtr HWND_TOPMOST = new(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private const int SW_SHOW = 5;
        private const int SW_RESTORE = 9;

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        private static readonly Color TRANS_KEY = Color.FromArgb(1, 2, 3);
        private const float PANEL_ALPHA = 0.85f; // Aumentei um pouco
        private static readonly Color PANEL_COLOR = Color.FromArgb(15, 15, 20);
        private static readonly int _ourPid = Process.GetCurrentProcess().Id;

        private readonly BotInstance _inst;
        private ToggleSwitch _togAtk = new();
        private ToggleSwitch _togPot = new();
        private ToggleSwitch _togRebuff = new();
        private ToggleSwitch _togSod = new();
        private RoundedButton _btnCfgAtk = new();
        private RoundedButton _btnCfgPot = new();
        private RoundedButton _btnCfgRebuff = new();
        private RoundedButton _btnCfgSod = new();
        private Button _btnClose = new();
        private Panel _panelTools = new();

        private bool _globalHidden = false;
        private bool _userDragged  = false;
        private bool _toolsVisible = false;
        private bool _hiddenByOther = false;
        private Point _lastGamePos = Point.Empty;
        private Point _dragOffset  = Point.Empty;

        private string _charName = "";
        private string _tempo = "00:00:00";

        private const int TITLE_H = 34;
        private const int ROW_H = 46;
        private const int FOOTER_H = 28;
        private const int WIDTH = 320;

        private int NormalHeight => TITLE_H + ROW_H * 4 + FOOTER_H + 4;
        private int ToolsHeight => NormalHeight + 46;

        private readonly System.Windows.Forms.Timer _followTimer = new();
        private readonly System.Windows.Forms.Timer _nameTimer   = new();
        private readonly System.Windows.Forms.Timer _tempoTimer  = new();
        private DateTime _startTime;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return cp;
            }
        }

        public BotForm(BotInstance inst, Point startLocation)
        {
            _inst = inst;
            _charName = inst.DisplayName;
            _startTime = DateTime.Now;

            Text = $"Opera Browser";
            FormBorderStyle = FormBorderStyle.None;
            BackColor = TRANS_KEY;
            TransparencyKey = TRANS_KEY;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Location = startLocation;
            ShowInTaskbar = false;
            Size = new Size(WIDTH, NormalHeight);

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer, true);

            BuildControls();
            SetupTimers();
        }

        // ✅ MÉTODO SAFEINVOKE
        public void SafeInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { Invoke(action); }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
            }
            else
            {
                action();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            GlobalHotkey.OnInsert += OnGlobalInsert;
            GlobalHotkey.OnCtrlInsert += OnCtrlInsert;
            GlobalHotkey.OnKeyO += OnKeyO;
            GlobalHotkey.OnCtrlKeyO += OnCtrlKeyO;
            UpdateFormRegion();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateFormRegion();
        }

        void UpdateFormRegion()
        {
            int radius = 10, d = radius * 2;
            int w = Width, h = Height;
            var path = new GraphicsPath();
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(w - d, 0, d, d, 270, 90);
            path.AddArc(w - d, h - d, d, d, 0, 90);
            path.AddArc(0, h - d, d, d, 90, 90);
            path.CloseFigure();
            Region = new Region(path);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            GlobalHotkey.OnInsert -= OnGlobalInsert;
            GlobalHotkey.OnCtrlInsert -= OnCtrlInsert;
            GlobalHotkey.OnKeyO -= OnKeyO;
            GlobalHotkey.OnCtrlKeyO -= OnCtrlKeyO;
            _followTimer.Stop(); _nameTimer.Stop(); _tempoTimer.Stop();
            // Salva config antes de fechar
            _inst.Config.Save(_inst.CharName);
            _inst.Stop();
            _inst.Memory.Detach();
            BotManager.Remove(_inst);
            base.OnFormClosed(e);
        }

        void OnGlobalInsert()
        {
            // INSERT só age quando o jogo deste bot está em foco — comportamento intencional.
            if (IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                IntPtr fg = GetForegroundWindow();
                GetWindowThreadProcessId(fg, out uint fgPid);
                if ((int)fgPid != _inst.Pid) return;
                _globalHidden = !_globalHidden;
                this.Opacity = _globalHidden ? 0.0 : (double)PANEL_ALPHA;
                if (!_globalHidden) { this.BringToFront(); this.TopMost = true; }
            }));
        }

        void OnKeyO()
        {
            if (IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                IntPtr fg = GetForegroundWindow();
                GetWindowThreadProcessId(fg, out uint fgPid);
                if ((int)fgPid != _inst.Pid) return;
                _inst.Config.AutoAttackEnabled = !_inst.Config.AutoAttackEnabled;
                UpdateToggles();
            }));
        }

        void OnCtrlKeyO()
        {
            if (IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                IntPtr fg = GetForegroundWindow();
                GetWindowThreadProcessId(fg, out uint fgPid);
                if ((int)fgPid != _inst.Pid) return;
                _inst.Config.AutoRotateCamera = !_inst.Config.AutoRotateCamera;
            }));
        }

        public void ToggleVisibility()
        {
            _globalHidden = !_globalHidden;
            this.Opacity = _globalHidden ? 0.0 : PANEL_ALPHA;
            if (!_globalHidden) { this.BringToFront(); this.TopMost = true; }
        }

        public void SetGlobalHidden(bool hidden)
        {
            SafeInvoke(() =>
            {
                _globalHidden = hidden;
                this.Opacity = hidden ? 0.0 : PANEL_ALPHA;
                if (!hidden) { this.BringToFront(); this.TopMost = true; }
            });
        }

        void OnCtrlInsert()
        {
            SafeInvoke(() =>
            {
                _toolsVisible = !_toolsVisible;
                _panelTools.Visible = _toolsVisible;
                Height = _toolsVisible ? ToolsHeight : NormalHeight;
                Invalidate();
            });
        }

        void SetupTimers()
        {
            _followTimer.Interval = 250;
            _followTimer.Tick += OnFollowTick;
            _followTimer.Start();

            _nameTimer.Interval = 4000;
            _nameTimer.Tick += (s, e) => SafeInvoke(() =>
            {
                _inst.RefreshCharName();
                _charName = _inst.DisplayName;
                Invalidate();
            });
            _nameTimer.Start();

            _tempoTimer.Interval = 1000;
            _tempoTimer.Tick += (s, e) =>
            {
                var el = DateTime.Now - _startTime;
                _tempo = $"{(int)el.TotalHours:D2}:{el.Minutes:D2}:{el.Seconds:D2}";
                SafeInvoke(Invalidate);
            };
            _tempoTimer.Start();
        }

        void OnFollowTick(object? s, EventArgs e)
        {
            if (_globalHidden || _hiddenByOther) return;

            IntPtr gameWnd = _inst.Engine.GetGameWindowVisible();
            if (gameWnd == IntPtr.Zero || IsIconic(gameWnd))
            {
                SafeInvoke(() => { this.Opacity = 0.0; });
                _lastGamePos = Point.Empty;
                return;
            }

            IntPtr fg = GetForegroundWindow();
            GetWindowThreadProcessId(fg, out uint fgPid);
            bool myGameIsFg = (int)fgPid == _inst.Pid;
            bool myBotIsFg  = fg == Handle;

            if (!myGameIsFg && !myBotIsFg)
            {
                SafeInvoke(() => { this.Opacity = 0.0; });
                return;
            }

            // Registra este PID como último em foco
            BotManager.UpdateLastFocused(_inst.Pid);

            GetWindowRect(gameWnd, out RECT r);
            var gamePt = new Point(r.Left, r.Top);

            SafeInvoke(() =>
            {
                // Mostra se não estiver escondido pelo INSERT
                if (!_globalHidden && this.Opacity < 0.5)
                    this.Opacity = (double)PANEL_ALPHA;

                if (_lastGamePos == Point.Empty) { _lastGamePos = gamePt; return; }

                int dx = gamePt.X - _lastGamePos.X;
                int dy = gamePt.Y - _lastGamePos.Y;
                if (!_userDragged && (Math.Abs(dx) > 2 || Math.Abs(dy) > 2))
                {
                    SetWindowPos(Handle, HWND_TOPMOST,
                        Location.X + dx, Location.Y + dy,
                        0, 0, SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
                }
                if (Math.Abs(dx) > 2 || Math.Abs(dy) > 2) _lastGamePos = gamePt;
            });
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < TITLE_H)
            {
                _userDragged = true;
                _dragOffset = e.Location;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_userDragged && e.Button == MouseButtons.Left)
                Location = new Point(Location.X + e.X - _dragOffset.X,
                                     Location.Y + e.Y - _dragOffset.Y);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _userDragged = false;
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            g.Clear(TRANS_KEY);

            int panelAlpha = (int)(PANEL_ALPHA * 255);
            var panelBrush = new SolidBrush(
                Color.FromArgb(panelAlpha, PANEL_COLOR.R, PANEL_COLOR.G, PANEL_COLOR.B));

            var mainRect = new Rectangle(0, 0, Width - 1, NormalHeight - 1);
            FillRoundRect(g, panelBrush, mainRect, 10);

            using var border = new Pen(Color.FromArgb(60, 100, 140, 200), 1f);
            DrawRoundRect(g, border, mainRect, 10);

            var titleRect = new Rectangle(0, 0, Width - 1, TITLE_H);
            using var titleBrush = new SolidBrush(Color.FromArgb(panelAlpha, 20, 40, 80));
            FillRoundRectTop(g, titleBrush, titleRect, 10);

            using (var clipPath = RoundPath(new Rectangle(0, 0, Width - 1, NormalHeight - 1), 10))
            {
                g.SetClip(clipPath);
                using var stripe = new LinearGradientBrush(
                    new Rectangle(0, 0, Width, 3),
                    Color.FromArgb(180, 60, 140, 255),
                    Color.FromArgb(80, 30, 80, 180),
                    LinearGradientMode.Horizontal);
                g.FillRectangle(stripe, 0, 0, Width, 3);
                g.ResetClip();
            }

            using var fntTitle = new Font("Segoe UI", 9f, FontStyle.Bold);
            g.DrawString("AutoBot", fntTitle, Brushes.White, new PointF(12, 9));

            using var fntChar = new Font("Segoe UI", 8f);
            using var brushChar = new SolidBrush(Color.FromArgb(180, 160, 200, 255));
            g.DrawString(_charName, fntChar, brushChar, new PointF(76, 11));

            using var sep = new Pen(Color.FromArgb(40, 100, 140, 200), 1);
            g.DrawLine(sep, 0, TITLE_H, Width, TITLE_H);

            string[] labels = { "Auto Attack", "Auto Pot", "Auto Rebuff", "Auto SOD" };
            for (int i = 0; i < 4; i++)
            {
                int rowY = TITLE_H + i * ROW_H;
                if (i > 0)
                {
                    using var rowSep = new Pen(Color.FromArgb(25, 255, 255, 255), 1);
                    g.DrawLine(rowSep, 8, rowY, Width - 8, rowY);
                }
                using var fntLabel = new Font("Segoe UI", 9.5f);
                using var bLabel = new SolidBrush(Color.FromArgb(220, 220, 225));
                g.DrawString(labels[i], fntLabel, bLabel, new PointF(14, rowY + 14));
            }

            int footY = TITLE_H + ROW_H * 4;
            using var footSep = new Pen(Color.FromArgb(30, 255, 255, 255), 1);
            g.DrawLine(footSep, 8, footY, Width - 8, footY);

            using var fntTempo = new Font("Segoe UI", 8f);
            using var bTempo = new SolidBrush(Color.FromArgb(120, 140, 160, 190));
            g.DrawString($"Tempo  {_tempo}", fntTempo, bTempo, new PointF(14, footY + 7));

            using var fntHint = new Font("Segoe UI", 6.5f);
            using var bHint = new SolidBrush(Color.FromArgb(55, 180, 180, 180));
            string hint = "INSERT ocultar  ·  CTRL+INSERT ferramentas";
            var szHint = g.MeasureString(hint, fntHint);
            g.DrawString(hint, fntHint, bHint,
                new PointF(Width - szHint.Width - 8, footY + 9));

            panelBrush.Dispose();
        }

        void BuildControls()
        {
            _btnClose = MakeIconBtn("✕", new Point(Width - 32, 6), 26, 22);
            _btnClose.ForeColor = Color.FromArgb(140, 140, 140);
            _btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(120, 180, 50, 50);
            _btnClose.Click += (s, e) => CloseBot();
            Controls.Add(_btnClose);

            BuildRow(0, ref _togAtk, ref _btnCfgAtk, OnToggleAtk, OnCfgAtk);
            BuildRow(1, ref _togPot, ref _btnCfgPot, OnTogglePot, OnCfgPot);
            BuildRow(2, ref _togRebuff, ref _btnCfgRebuff, OnToggleRebuff, OnCfgRebuff);
            BuildRow(3, ref _togSod, ref _btnCfgSod, OnToggleSod, OnCfgSod);

            int toolY = NormalHeight;
            _panelTools = new Panel
            {
                Location = new Point(0, toolY),
                Size = new Size(WIDTH, 46),
                BackColor = Color.Transparent,
                Visible = false
            };

            var btnMem = MakeToolBtn("⚙ Endereços", new Point(8, 8), 140);
            btnMem.Click += (s, e) => OpenDialog(new GlobalMemoryConfigForm(_inst));
            _panelTools.Controls.Add(btnMem);

            var btnExp = MakeToolBtn("🔍 Explorer", new Point(156, 8), 140);
            btnExp.Click += (s, e) => OpenDialog(new MemoryExplorerForm(_inst.Memory));
            _panelTools.Controls.Add(btnExp);

            Controls.Add(_panelTools);
        }

        void BuildRow(int index, ref ToggleSwitch tog, ref RoundedButton btnCfg,
                      EventHandler onToggle, EventHandler onConfig)
        {
            int rowY = TITLE_H + index * ROW_H;

            tog = new ToggleSwitch
            {
                Location = new Point(160, rowY + 12),
                BackColor = Color.Transparent
            };
            tog.CheckedChanged += onToggle;
            Controls.Add(tog);

            btnCfg = MakeConfigBtn(new Point(232, rowY + 9));
            btnCfg.Click += onConfig;
            Controls.Add(btnCfg);
        }

        RoundedButton MakeConfigBtn(Point loc) => new RoundedButton
        {
            Text = "Config",
            Size = new Size(76, 26),
            Location = loc,
            CornerRadius = 7,
            NormalColor = Color.FromArgb(100, 28, 100, 210),
            HoverColor = Color.FromArgb(160, 40, 120, 240),
            BorderColor = Color.FromArgb(80, 60, 140, 255),
            BorderWidth = 1
        };

        Button MakeIconBtn(string text, Point loc, int w, int h)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(w, h),
                Location = loc,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(140, 140, 140),
                Font = new Font("Segoe UI", 8f),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 200, 60, 60);
            return b;
        }

        Button MakeToolBtn(string text, Point loc, int w)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(w, 30),
                Location = loc,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(100, 20, 40, 80),
                ForeColor = Color.FromArgb(180, 180, 220),
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(80, 60, 100, 200);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(140, 30, 70, 160);
            return b;
        }

        void OnToggleAtk(object? s, EventArgs e) => _inst.Config.AutoAttackEnabled = _togAtk.Checked;

        // Atualiza os toggles da UI com o estado atual da config (usado pelo engine)
        public void UpdateToggles()
        {
            _togAtk.Checked    = _inst.Config.AutoAttackEnabled;
            _togPot.Checked    = _inst.Config.AutoPotEnabled;
            _togRebuff.Checked = _inst.Config.AutoRebuffEnabled;
            _togSod.Checked    = _inst.Config.AutoSodEnabled;
        }
        void OnTogglePot(object? s, EventArgs e) => _inst.Config.AutoPotEnabled = _togPot.Checked;
        void OnToggleRebuff(object? s, EventArgs e)
        {
            _inst.Config.AutoRebuffEnabled = _togRebuff.Checked;
            // Ao religar, reseta timers para recastar todos os buffs imediatamente
            if (_togRebuff.Checked)
                SkillManager.ResetAllCastTimers(_inst.Config);
        }

        void OnToggleSod(object? s, EventArgs e)
        {
            _inst.Config.AutoSodEnabled = _togSod.Checked;
            _inst.SodEngine.Enabled     = _togSod.Checked;
            _inst.Config.Save(_inst.CharName);
        }

        void OnCfgSod(object? s, EventArgs e)
        {
            OpenDialog(new AutoSodConfigForm(_inst));
        }

        void OpenDialog(Form form)
        {
            form.StartPosition = FormStartPosition.CenterScreen;
            form.TopMost = true;
            form.ShowDialog(this);
        }

        void OnCfgAtk(object? s, EventArgs e) => OpenDialog(new InstanceRangeConfigForm(_inst));
        void OnCfgPot(object? s, EventArgs e) => OpenDialog(new InstancePotConfigForm(_inst));
        void OnCfgRebuff(object? s, EventArgs e) => OpenDialog(new AutoBuffConfigForm(_inst));
        void CloseBot()
        {
            _followTimer.Stop();
            _nameTimer.Stop();
            _tempoTimer.Stop();
            Close();
        }

        public void SafeHide(bool hide)
        {
            _hiddenByOther = hide;
            SafeInvoke(() => Visible = !hide);
        }

        static void FillRoundRect(Graphics g, Brush b, Rectangle r, int radius)
        {
            using var path = RoundPath(r, radius);
            g.FillPath(b, path);
        }

        static void DrawRoundRect(Graphics g, Pen p, Rectangle r, int radius)
        {
            using var path = RoundPath(r, radius);
            g.DrawPath(p, path);
        }

        static void FillRoundRectTop(Graphics g, Brush b, Rectangle r, int radius)
        {
            using var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Y + radius, r.Right, r.Bottom);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.AddLine(r.X, r.Bottom, r.X, r.Y + radius);
            path.CloseFigure();
            g.FillPath(b, path);
        }

        static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}