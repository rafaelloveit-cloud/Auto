using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    public class MainBotForm : Form
    {
        private ToggleSwitch toggleAttack = new();
        private ToggleSwitch togglePot    = new();
        private ToggleSwitch toggleRebuff = new();
        private Label lblStatus    = new();
        private Label lblGameStatus = new();
        private Label lblPid        = new();   // ← mostra PID ativo

        public MainBotForm()
        {
            Text            = "Auto Bot";
            Size            = new Size(345, 295);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(20, 20, 20);
            TopMost         = true;
            StartPosition   = FormStartPosition.Manual;
            Location        = new Point(10, 85);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            // Pede ao usuário que escolha o processo antes de iniciar
            if (!AskProcess()) { Load += (s, e) => { BotEngine.Stop(); Application.Exit(); }; return; }

            BuildUI();
            BotEngine.Start();

            var gameCheckTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            gameCheckTimer.Tick += (s, e) => CheckGameStatus();
            gameCheckTimer.Start();
        }

        // ── Selecionar processo na inicialização ──────────────────────────────
        bool AskProcess()
        {
            using var sel = new ProcessSelectForm();
            if (sel.ShowDialog() != DialogResult.OK || sel.SelectedPid == 0)
                return false;

            MemoryReader.TargetPid = sel.SelectedPid;
            return true;
        }

        void BuildUI()
        {
            // ── Barra de título ───────────────────────────────────────────────
            var titleBar = new Panel { BackColor = Color.FromArgb(30, 30, 30), Dock = DockStyle.Top, Height = 32 };
            bool drag = false; Point dp = Point.Empty;
            titleBar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            titleBar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            titleBar.MouseUp   += (s, e) => drag = false;
            titleBar.Controls.Add(new Label
            {
                Text = "⚙  Auto Bot", ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(10, 7), AutoSize = true
            });
            var btnClose = new Button
            {
                Text = "✕", Size = new Size(32, 32), Location = new Point(Width - 32, 0),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.Transparent, Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            btnClose.Click += (s, e) => { BotEngine.Stop(); Application.Exit(); };
            titleBar.Controls.Add(btnClose);
            Controls.Add(titleBar);

            // ── Linha do jogo detectado + PID ─────────────────────────────────
            lblGameStatus = new Label
            {
                Text = "⬤ Jogo não detectado",
                ForeColor = Color.FromArgb(180, 60, 60),
                Font = new Font("Segoe UI", 8),
                Location = new Point(15, 37), AutoSize = true
            };
            Controls.Add(lblGameStatus);

            // PID ativo — canto direito
            lblPid = new Label
            {
                Text = MemoryReader.TargetPid > 0 ? $"PID: {MemoryReader.TargetPid}" : "PID: --",
                ForeColor = Color.FromArgb(80, 140, 220),
                Font = new Font("Consolas", 8),
                Location = new Point(235, 37), AutoSize = true
            };
            Controls.Add(lblPid);

            // Separador
            Controls.Add(new Panel { BackColor = Color.FromArgb(40, 40, 40), Location = new Point(0, 53), Size = new Size(345, 1) });

            // ── Linhas de bot ─────────────────────────────────────────────────
            AddRow("Auto Attack", 62,  toggleAttack, OnToggleAttack,  OnConfigAttack,  Color.FromArgb(220, 80,  60));
            AddRow("Auto Pot",    112, togglePot,    OnTogglePot,     OnConfigPot,     Color.FromArgb(60,  180, 100));
            AddRow("Auto Rebuff", 162, toggleRebuff, OnToggleRebuff,  OnConfigRebuff,  Color.FromArgb(80,  140, 220));

            // Separador
            Controls.Add(new Panel { BackColor = Color.FromArgb(40, 40, 40), Location = new Point(0, 208), Size = new Size(345, 1) });

            // ── Rodapé: Status + botões ───────────────────────────────────────
            lblStatus = new Label
            {
                Text = "● Pronto", ForeColor = Color.FromArgb(80, 200, 80),
                Font = new Font("Segoe UI", 8),
                Location = new Point(15, 217), AutoSize = true,
                Cursor = Cursors.Default
            };
            Controls.Add(lblStatus);

            // ── Botões ocultos — revelados com duplo clique no rodapé ─────────
            var btnMem = MakeSmallBtn("🔧 Endereços", 14, 244);
            btnMem.Click += (s, e) => OpenConfig(new MemoryConfigForm());
            btnMem.Visible = false;

            var btnProc = MakeSmallBtn("🔄 Processo", 122, 244);
            btnProc.Click += OnTrocarProcesso;
            btnProc.Visible = false;

            var btnExplorer = MakeSmallBtn("🔍 Explorer", 230, 244);
            btnExplorer.ForeColor = Color.FromArgb(100, 200, 255);
            btnExplorer.Click += (s, e) => OpenConfig(new MemoryExplorerForm());
            btnExplorer.Visible = false;

            Controls.Add(btnMem);
            Controls.Add(btnProc);
            Controls.Add(btnExplorer);

            // Área secreta: duplo clique no label de status revela/oculta os botões
            lblStatus.DoubleClick += (s, e) =>
            {
                bool show = !btnMem.Visible;
                btnMem.Visible      = show;
                btnProc.Visible     = show;
                btnExplorer.Visible = show;
                // Aumenta/reduz a janela para acomodar os botões
                Height = show ? 295 : 260;
            };
        }

        // ── Trocar processo sem fechar o bot ──────────────────────────────────
        void OnTrocarProcesso(object? s, EventArgs e)
        {
            bool wasRunning = BotEngine.Running;
            if (wasRunning) BotEngine.Stop();

            using var sel = new ProcessSelectForm();
            if (sel.ShowDialog() == DialogResult.OK && sel.SelectedPid > 0)
            {
                MemoryReader.Detach();
                MemoryReader.TargetPid = sel.SelectedPid;
                MemoryReader.AttachToGame();
                lblPid.Text = $"PID: {MemoryReader.TargetPid}";
            }

            if (wasRunning) BotEngine.Start();
        }

        void AddRow(string label, int y, ToggleSwitch toggle, EventHandler onToggle, EventHandler onConfig, Color accent)
        {
            Controls.Add(new Panel { BackColor = accent, Location = new Point(0, y), Size = new Size(3, 40) });
            Controls.Add(new Label { Text = label, ForeColor = Color.FromArgb(220, 220, 220), Font = new Font("Segoe UI", 10), Location = new Point(14, y + 11), AutoSize = true });
            toggle.Location = new Point(175, y + 9);
            toggle.CheckedChanged += onToggle;
            var btnCfg = new Button { Text = "Configurar", Size = new Size(88, 28), Location = new Point(242, y + 7), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 100, 210), ForeColor = Color.White, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand };
            btnCfg.FlatAppearance.BorderSize = 0;
            btnCfg.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 130, 240);
            btnCfg.Click += onConfig;
            Controls.Add(toggle);
            Controls.Add(btnCfg);
        }

        Button MakeSmallBtn(string text, int x, int y)
        {
            var b = new Button { Text = text, Size = new Size(100, 22), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.FromArgb(160, 160, 160), Font = new Font("Segoe UI", 7), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 60, 60);
            return b;
        }

        void OnToggleAttack(object? s, EventArgs e) { BotConfig.AutoAttackEnabled = toggleAttack.Checked; UpdateStatus(); }
        void OnTogglePot(object? s, EventArgs e)    { BotConfig.AutoPotEnabled    = togglePot.Checked;    UpdateStatus(); }
        void OnToggleRebuff(object? s, EventArgs e) { BotConfig.AutoRebuffEnabled = toggleRebuff.Checked; UpdateStatus(); }

        void OpenConfig(Form form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Load += (s, e) => form.Location = new Point(Right + 6, Top);
            form.ShowDialog(this);
        }

        void OnConfigAttack(object? s, EventArgs e)  => OpenConfig(new RangeAttackConfigForm());
        void OnConfigPot(object? s, EventArgs e)      => OpenConfig(new AutoPotConfigForm());
        void OnConfigRebuff(object? s, EventArgs e)   => OpenConfig(new AutoBuffConfigForm());

        void UpdateStatus()
        {
            bool any = toggleAttack.Checked || togglePot.Checked || toggleRebuff.Checked;
            lblStatus.ForeColor = any ? Color.FromArgb(255, 190, 50) : Color.FromArgb(80, 200, 80);
            lblStatus.Text = any ? "● Bot Ativo" : "● Pronto";
        }

        void CheckGameStatus()
        {
            bool found = BotEngine.GetGameWindow() != IntPtr.Zero;
            if (InvokeRequired) { Invoke(new Action(() => SetGameStatus(found))); return; }
            SetGameStatus(found);
        }

        void SetGameStatus(bool found)
        {
            lblGameStatus.ForeColor = found ? Color.FromArgb(60, 200, 60) : Color.FromArgb(180, 60, 60);
            lblGameStatus.Text = found ? "⬤ Jogo detectado" : "⬤ Jogo não detectado";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(50, 50, 50), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            BotEngine.Stop();
            MemoryReader.Detach();
            base.OnFormClosed(e);
        }
    }
}
