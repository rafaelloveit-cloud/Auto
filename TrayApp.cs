using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Aplicação de bandeja (system tray) — janela invisível que mantém o loop de mensagens
    /// do Windows Forms vivo enquanto o auto-connect monitora os processos do jogo.
    /// </summary>
    public class TrayApp : Form
    {
        private NotifyIcon  _tray    = new();
        private ContextMenuStrip _menu = new();

        // Labels dinâmicos do menu
        private ToolStripMenuItem _itemStatus  = new();
        private ToolStripMenuItem _itemInsert  = new();
        private ToolStripMenuItem _itemLauncher = new();

        private readonly System.Windows.Forms.Timer _statusTimer = new();

        public TrayApp()
        {
            // Janela completamente invisível — só o tray icon aparece
            Text            = "AutoBot";
            Size            = new Size(1, 1);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar   = false;
            Opacity         = 0;
            WindowState     = FormWindowState.Minimized;

            BuildTray();
            BuildMenu();

            _statusTimer.Interval = 2000;
            _statusTimer.Tick += (s, e) => UpdateMenu();
            _statusTimer.Start();

            BotManager.OnAutoConnected += () =>
            {
                if (InvokeRequired) { Invoke(new Action(UpdateMenu)); return; }
                UpdateMenu();
                // Notificação discreta quando um bot novo conecta
                int n = BotManager.Instances.Count;
                _tray.BalloonTipTitle = "AutoBot";
                _tray.BalloonTipText  = $"Bot conectado! {n} ativo(s).";
                _tray.ShowBalloonTip(2500);
            };
        }

        void BuildTray()
        {
            _tray.Icon    = BuildIcon();
            _tray.Text    = "AutoBot — Auto-Connect ativo";
            _tray.Visible = true;

            _tray.DoubleClick += (s, e) => OpenLauncher();
        }

        void BuildMenu()
        {
            _menu.BackColor = Color.FromArgb(22, 22, 22);
            _menu.ForeColor = Color.White;
            _menu.Font      = new Font("Segoe UI", 9);
            _menu.RenderMode = ToolStripRenderMode.System;

            // ── Cabeçalho ──────────────────────────────────────────────────
            var header = new ToolStripMenuItem("🤖  AutoBot")
            {
                Enabled   = false,
                ForeColor = Color.FromArgb(80, 160, 255),
                Font      = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            _menu.Items.Add(header);
            _menu.Items.Add(new ToolStripSeparator());

            // ── Status (bots ativos) ────────────────────────────────────────
            _itemStatus = new ToolStripMenuItem("● Aguardando game.exe...")
            {
                Enabled   = false,
                ForeColor = Color.FromArgb(100, 100, 100)
            };
            _menu.Items.Add(_itemStatus);
            _menu.Items.Add(new ToolStripSeparator());

            // ── INSERT hint ─────────────────────────────────────────────────
            _itemInsert = new ToolStripMenuItem("INSERT — ocultar/mostrar bots")
            {
                Enabled   = false,
                ForeColor = Color.FromArgb(70, 70, 70),
                Font      = new Font("Segoe UI", 8)
            };
            _menu.Items.Add(_itemInsert);
            _menu.Items.Add(new ToolStripSeparator());

            // ── Abrir Launcher manual ───────────────────────────────────────
            _itemLauncher = new ToolStripMenuItem("⚙  Abrir Launcher manual...");
            _itemLauncher.Click += (s, e) => OpenLauncher();
            _menu.Items.Add(_itemLauncher);

            // ── Fechar todos os bots ────────────────────────────────────────
            var itemCloseAll = new ToolStripMenuItem("✕  Fechar todos os bots");
            itemCloseAll.Click += (s, e) => CloseAllBots();
            _menu.Items.Add(itemCloseAll);

            _menu.Items.Add(new ToolStripSeparator());

            // ── Sair ────────────────────────────────────────────────────────
            var itemExit = new ToolStripMenuItem("⏻  Sair do AutoBot");
            itemExit.ForeColor = Color.FromArgb(200, 80, 60);
            itemExit.Click += (s, e) => ExitApp();
            _menu.Items.Add(itemExit);

            _tray.ContextMenuStrip = _menu;
        }

        void UpdateMenu()
        {
            int n = BotManager.Instances.Count;
            if (n == 0)
            {
                _itemStatus.Text      = "● Aguardando game.exe...";
                _itemStatus.ForeColor = Color.FromArgb(100, 100, 100);
                _tray.Text            = "AutoBot — Aguardando jogo...";
            }
            else
            {
                _itemStatus.Text      = $"● {n} bot(s) ativo(s)";
                _itemStatus.ForeColor = Color.FromArgb(80, 200, 80);
                _tray.Text            = $"AutoBot — {n} bot(s) ativo(s)";
            }

            _itemInsert.Text = n > 0
                ? "INSERT — ocultar/mostrar todos os bots"
                : "INSERT — (nenhum bot ativo)";
        }

        void OpenLauncher()
        {
            // Abre o launcher legado para conexão manual se precisar
            var launcher = new LauncherForm();
            launcher.Show();
        }

        void CloseAllBots()
        {
            foreach (var inst in BotManager.Instances.ToArray())
                inst.Form?.Close();
        }

        void ExitApp()
        {
            _statusTimer.Stop();
            _tray.Visible = false;
            BotManager.AutoConnect = false;
            CloseAllBots();
            Application.Exit();
        }

        // Cria um ícone simples em runtime (sem precisar de arquivo .ico)
        static Icon BuildIcon()
        {
            using var bmp = new Bitmap(32, 32);
            using var g   = Graphics.FromImage(bmp);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Fundo circular azul
            using (var bg = new SolidBrush(Color.FromArgb(30, 110, 200)))
                g.FillEllipse(bg, 1, 1, 30, 30);

            // Letra "A" branca
            using var fnt = new Font("Segoe UI", 14, FontStyle.Bold);
            var sf = new StringFormat
            {
                Alignment     = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString("A", fnt, Brushes.White, new RectangleF(0, 2, 32, 30), sf);

            return Icon.FromHandle(bmp.GetHicon());
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Esconde completamente a janela auxiliar
            BeginInvoke(new Action(() => { Hide(); }));
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _tray.Visible = false;
            _tray.Dispose();
            base.OnFormClosed(e);
        }
    }
}
