using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Configuração dos horários do Auto SOD.
    /// Cada horário tem checkbox ON/OFF. Valor -1 = ignorado pelo engine.
    /// Ao entrar no "Ultimo estagio do SOD" o CheckMap ativa Attack+Camera+Rebuff automaticamente.
    /// Ao sair, desativa tudo. O AutoSOD (write nos endereços) dispara pelos horários abaixo.
    /// </summary>
    public class AutoSodConfigForm : Form
    {
        private static readonly Color TRANS_KEY   = Color.FromArgb(1, 2, 3);
        private static readonly Color PANEL_COLOR = Color.FromArgb(15, 15, 20);
        private const float PANEL_ALPHA = 0.95f;

        private readonly BotInstance _inst;

        private DarkNumericUpDown[] _nudMinutes = new DarkNumericUpDown[3];
        private CheckBox[]          _chkEnabled = new CheckBox[3];
        private CheckBox            _chkAutoEnter   = new();
        private CheckBox            _chkAutoSodExit = new();
        private CheckBox            _chkClickOk     = new();
        private DarkNumericUpDown   _nudClickX      = new();
        private DarkNumericUpDown   _nudClickY      = new();
        private RoundedButton _btnSave   = new();
        private RoundedButton _btnCancel = new();
        private Button        _btnClose  = new();

        private const int W = 320;
        private const int H = 410;  // aumentado para acomodar seção ClickOk

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x00080000; return cp; }
        }

        public AutoSodConfigForm(BotInstance inst)
        {
            _inst           = inst;
            // Sincroniza engine com config salva
            _inst.SodEngine.ClickOkEnabled = inst.Config.ClickOkEnabled;
            _inst.SodEngine.ClickOkX       = inst.Config.ClickOkX;
            _inst.SodEngine.ClickOkY       = inst.Config.ClickOkY;
            Text            = "Opera Browser";
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = TRANS_KEY;
            TransparencyKey = TRANS_KEY;
            TopMost         = true;
            StartPosition   = FormStartPosition.CenterScreen;
            ShowInTaskbar   = false;
            Size            = new Size(W, H);
            KeyPreview      = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BuildControls();
            UpdateFormRegion();
        }

        void UpdateFormRegion()
        {
            int r = 10, d = r * 2, w = Width, h = Height;
            var path = new GraphicsPath();
            path.AddArc(0,     0,     d, d, 180, 90);
            path.AddArc(w - d, 0,     d, d, 270, 90);
            path.AddArc(w - d, h - d, d, d,   0, 90);
            path.AddArc(0,     h - d, d, d,  90, 90);
            path.CloseFigure();
            Region = new Region(path);
        }

        void BuildControls()
        {
            // ── Botão fechar ──────────────────────────────────────────────────
            _btnClose = new Button
            {
                Text      = "✕",
                Size      = new Size(26, 22),
                Location  = new Point(W - 32, 6),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(140, 140, 140),
                Font      = new Font("Segoe UI", 8f),
                Cursor    = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderSize = 0;
            _btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(120, 180, 50, 50);
            _btnClose.Click += (s, e) => Close();
            Controls.Add(_btnClose);

            // ── 3 linhas de horário ───────────────────────────────────────────
            string[] labels   = { "Horário 1 (minuto)", "Horário 2 (minuto)", "Horário 3 (minuto)" };
            int[]    saved    = GetCurrentMinutes();
            int[]    defaults = { 56, 16, 35 };

            for (int i = 0; i < 3; i++)
            {
                int y = 44 + i * 58;

                Controls.Add(new Label
                {
                    Text      = labels[i],
                    Location  = new Point(16, y + 2),
                    Size      = new Size(140, 18),
                    ForeColor = Color.FromArgb(180, 200, 220),
                    Font      = new Font("Segoe UI", 8.5f),
                    BackColor = Color.Transparent
                });

                bool isOn = saved[i] >= 0;
                var chk = new CheckBox
                {
                    Text      = isOn ? "ON" : "OFF",
                    Location  = new Point(16, y + 24),
                    Size      = new Size(56, 20),
                    ForeColor = isOn ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130),
                    Font      = new Font("Segoe UI", 8f, FontStyle.Bold),
                    BackColor = Color.Transparent,
                    Checked   = isOn,
                    Cursor    = Cursors.Hand
                };
                _chkEnabled[i] = chk;

                var nud = new DarkNumericUpDown
                {
                    Minimum  = 0,
                    Maximum  = 59,
                    Value    = isOn ? saved[i] : defaults[i],
                    Location = new Point(200, y + 20),
                    Size     = new Size(72, 26),
                    Font     = new Font("Segoe UI", 10f, FontStyle.Bold),
                    Enabled  = isOn
                };
                _nudMinutes[i] = nud;

                chk.CheckedChanged += (s, e) =>
                {
                    bool on = chk.Checked;
                    chk.Text      = on ? "ON" : "OFF";
                    chk.ForeColor = on ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130);
                    nud.Enabled   = on;
                    Invalidate();
                };

                Controls.Add(chk);
                Controls.Add(nud);
            }

            // ── Toggle Auto Enter ─────────────────────────────────────────────
            bool enterOn = _inst.Config.AutoSodEnterEnabled;
            _chkAutoEnter = new CheckBox
            {
                Text      = enterOn ? "Auto Enter  ON" : "Auto Enter  OFF",
                Location  = new Point(16, H - 122),
                Size      = new Size(200, 22),
                ForeColor = enterOn ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130),
                Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Checked   = enterOn,
                Cursor    = Cursors.Hand
            };
            _chkAutoEnter.CheckedChanged += (s, e) =>
            {
                bool on = _chkAutoEnter.Checked;
                _chkAutoEnter.Text      = on ? "Auto Enter  ON" : "Auto Enter  OFF";
                _chkAutoEnter.ForeColor = on ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130);
                Invalidate();
            };
            Controls.Add(_chkAutoEnter);

            // ── Toggle Entra SOD Automático ───────────────────────────────────
            // Quando timers OFF e esse toggle ON: ao sair do mapa aguarda 40s e escreve value=1
            bool exitOn = _inst.Config.AutoSodExitEnabled;
            _chkAutoSodExit = new CheckBox
            {
                Text      = exitOn ? "Entra SOD Auto  ON" : "Entra SOD Auto  OFF",
                Location  = new Point(16, H - 96),
                Size      = new Size(230, 22),
                ForeColor = exitOn ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130),
                Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Checked   = exitOn,
                Cursor    = Cursors.Hand
            };
            _chkAutoSodExit.CheckedChanged += (s, e) =>
            {
                bool on = _chkAutoSodExit.Checked;
                _chkAutoSodExit.Text      = on ? "Entra SOD Auto  ON" : "Entra SOD Auto  OFF";
                _chkAutoSodExit.ForeColor = on ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130);
                Invalidate();
            };
            Controls.Add(_chkAutoSodExit);

            // ── Clique automático no O.K do ranking ───────────────────────────
            bool clickOkOn = _inst.Config.ClickOkEnabled;
            _chkClickOk = new CheckBox
            {
                Text      = clickOkOn ? "Clique no OK  ON" : "Clique no OK  OFF",
                Location  = new Point(16, H - 158),
                Size      = new Size(200, 22),
                ForeColor = clickOkOn ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130),
                Font      = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Checked   = clickOkOn,
                Cursor    = Cursors.Hand
            };
            _chkClickOk.CheckedChanged += (s, e) =>
            {
                bool on = _chkClickOk.Checked;
                _chkClickOk.Text      = on ? "Clique no OK  ON" : "Clique no OK  OFF";
                _chkClickOk.ForeColor = on ? Color.FromArgb(80, 210, 80) : Color.FromArgb(130, 130, 130);
                _nudClickX.Enabled = on;
                _nudClickY.Enabled = on;
                Invalidate();
            };
            Controls.Add(_chkClickOk);

            // Labels + Numerics para X e Y do clique
            Controls.Add(new Label
            {
                Text      = "X:",
                Location  = new Point(16, H - 134),
                Size      = new Size(20, 18),
                ForeColor = Color.FromArgb(160, 190, 220),
                Font      = new Font("Segoe UI", 8f),
                BackColor = Color.Transparent
            });
            _nudClickX = new DarkNumericUpDown
            {
                Minimum  = 0,
                Maximum  = 9999,
                Value    = _inst.Config.ClickOkX,
                Location = new Point(36, H - 138),
                Size     = new Size(82, 26),
                Font     = new Font("Segoe UI", 9f, FontStyle.Bold),
                Enabled  = clickOkOn
            };
            Controls.Add(_nudClickX);

            Controls.Add(new Label
            {
                Text      = "Y:",
                Location  = new Point(130, H - 134),
                Size      = new Size(20, 18),
                ForeColor = Color.FromArgb(160, 190, 220),
                Font      = new Font("Segoe UI", 8f),
                BackColor = Color.Transparent
            });
            _nudClickY = new DarkNumericUpDown
            {
                Minimum  = 0,
                Maximum  = 9999,
                Value    = _inst.Config.ClickOkY,
                Location = new Point(150, H - 138),
                Size     = new Size(82, 26),
                Font     = new Font("Segoe UI", 9f, FontStyle.Bold),
                Enabled  = clickOkOn
            };
            Controls.Add(_nudClickY);

            Controls.Add(new Label
            {
                Text      = "Posição absoluta na tela (pixels)",
                Location  = new Point(16, H - 110),
                Size      = new Size(250, 16),
                ForeColor = Color.FromArgb(70, 150, 170, 190),
                Font      = new Font("Segoe UI", 7f),
                BackColor = Color.Transparent
            });
            _btnSave = new RoundedButton
            {
                Text         = "Salvar",
                Size         = new Size(110, 30),
                Location     = new Point(16, H - 46),
                CornerRadius = 7,
                NormalColor  = Color.FromArgb(160, 20, 120, 40),
                HoverColor   = Color.FromArgb(200, 30, 160, 60),
                BorderColor  = Color.FromArgb(100, 40, 180, 80),
                BorderWidth  = 1,
                ForeColor    = Color.White,
                Font         = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _btnSave.Click += OnSave;
            Controls.Add(_btnSave);

            _btnCancel = new RoundedButton
            {
                Text         = "Cancelar",
                Size         = new Size(110, 30),
                Location     = new Point(W - 126, H - 46),
                CornerRadius = 7,
                NormalColor  = Color.FromArgb(100, 80, 20, 20),
                HoverColor   = Color.FromArgb(160, 120, 30, 30),
                BorderColor  = Color.FromArgb(80, 160, 60, 60),
                BorderWidth  = 1,
                ForeColor    = Color.FromArgb(220, 180, 180),
                Font         = new Font("Segoe UI", 9f)
            };
            _btnCancel.Click += (s, e) => Close();
            Controls.Add(_btnCancel);
        }

        int[] GetCurrentMinutes()
        {
            var m = _inst.Config.SodMinutes;
            if (m != null && m.Length == 3) return (int[])m.Clone();
            return new int[] { -1, -1, -1 };
        }

        void OnSave(object? s, EventArgs e)
        {
            var minutes = new int[3];
            for (int i = 0; i < 3; i++)
                minutes[i] = _chkEnabled[i].Checked ? (int)_nudMinutes[i].Value : -1;

            _inst.Config.SodMinutes          = minutes;
            _inst.Config.AutoSodEnterEnabled  = _chkAutoEnter.Checked;
            _inst.Config.AutoSodExitEnabled   = _chkAutoSodExit.Checked;
            _inst.Config.ClickOkEnabled       = _chkClickOk.Checked;
            _inst.Config.ClickOkX             = (int)_nudClickX.Value;
            _inst.Config.ClickOkY             = (int)_nudClickY.Value;
            // Sincronizar com o engine
            _inst.SodEngine.ClickOkEnabled    = _inst.Config.ClickOkEnabled;
            _inst.SodEngine.ClickOkX          = _inst.Config.ClickOkX;
            _inst.SodEngine.ClickOkY          = _inst.Config.ClickOkY;
            _inst.SodEngine.UpdateMinutes(minutes);
            _inst.Config.Save(_inst.CharName);
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode     = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(TRANS_KEY);

            int alpha = (int)(PANEL_ALPHA * 255);
            using var bg = new SolidBrush(Color.FromArgb(alpha, PANEL_COLOR));
            FillRoundRect(g, bg, new Rectangle(0, 0, W - 1, H - 1), 10);

            using var border = new Pen(Color.FromArgb(60, 100, 140, 200), 1f);
            DrawRoundRect(g, border, new Rectangle(0, 0, W - 1, H - 1), 10);

            using var titleBrush = new SolidBrush(Color.FromArgb(alpha, 20, 40, 80));
            FillRoundRectTop(g, titleBrush, new Rectangle(0, 0, W - 1, 34), 10);

            using var clipPath = RoundPath(new Rectangle(0, 0, W - 1, H - 1), 10);
            g.SetClip(clipPath);
            using var stripe = new LinearGradientBrush(
                new Rectangle(0, 0, W, 3),
                Color.FromArgb(180, 60, 140, 255),
                Color.FromArgb(80,  30,  80, 180),
                LinearGradientMode.Horizontal);
            g.FillRectangle(stripe, 0, 0, W, 3);
            g.ResetClip();

            using var fntTitle = new Font("Segoe UI", 9f, FontStyle.Bold);
            g.DrawString("Auto SOD  ·  Configuração", fntTitle, Brushes.White, new PointF(12, 9));

            using var sep = new Pen(Color.FromArgb(40, 100, 140, 200), 1);
            g.DrawLine(sep, 0, 34, W, 34);

            using var rowSep = new Pen(Color.FromArgb(20, 255, 255, 255), 1);
            for (int i = 1; i < 3; i++)
                g.DrawLine(rowSep, 8, 44 + i * 58 - 4, W - 8, 44 + i * 58 - 4);

            using var fntHint = new Font("Segoe UI", 7.5f);
            using var bHint   = new SolidBrush(Color.FromArgb(80, 160, 180, 200));
            g.DrawString("Minuto dentro da hora  (0–59)  ·  OFF = ignorado", fntHint, bHint, new PointF(14, H - 134));

            using var enterSep = new Pen(Color.FromArgb(30, 100, 140, 200), 1);
            g.DrawLine(enterSep, 8, H - 134, W - 8, H - 134);

            // Separador abaixo do "Entra SOD Auto"
            using var exitSep = new Pen(Color.FromArgb(30, 100, 140, 200), 1);
            g.DrawLine(exitSep, 8, H - 70, W - 8, H - 70);

            // Separador acima da seção Clique no OK
            using var clickSep = new Pen(Color.FromArgb(30, 100, 140, 200), 1);
            g.DrawLine(clickSep, 8, H - 168, W - 8, H - 168);
        }

        private Point _drag;
        private bool  _dragging;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < 34)
            { _dragging = true; _drag = e.Location; }
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging && e.Button == MouseButtons.Left)
                Location = new Point(Location.X + e.X - _drag.X, Location.Y + e.Y - _drag.Y);
            base.OnMouseMove(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)   { _dragging = false; base.OnMouseUp(e); }
        protected override void OnKeyDown(KeyEventArgs e)     { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }

        static void FillRoundRect(Graphics g, Brush b, Rectangle r, int radius)
        { using var p = RoundPath(r, radius); g.FillPath(b, p); }

        static void DrawRoundRect(Graphics g, Pen p, Rectangle r, int radius)
        { using var path = RoundPath(r, radius); g.DrawPath(p, path); }

        static void FillRoundRectTop(Graphics g, Brush b, Rectangle r, int radius)
        {
            int d = radius * 2;
            using var path = new GraphicsPath();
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
            path.AddArc(r.X,          r.Y,          d, d, 180, 90);
            path.AddArc(r.Right - d,  r.Y,          d, d, 270, 90);
            path.AddArc(r.Right - d,  r.Bottom - d, d, d,   0, 90);
            path.AddArc(r.X,          r.Bottom - d, d, d,  90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // ── NumericUpDown com tema escuro ─────────────────────────────────────────
    public class DarkNumericUpDown : NumericUpDown
    {
        public DarkNumericUpDown()
        {
            BackColor   = Color.FromArgb(28, 32, 48);
            ForeColor   = Color.FromArgb(200, 220, 255);
            BorderStyle = BorderStyle.FixedSingle;
        }
    }
}
