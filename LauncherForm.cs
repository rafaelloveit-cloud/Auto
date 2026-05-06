using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AutoBot
{
    public class LauncherForm : Form
    {
        private TextBox _txtSearch = new();
        private ListBox _listBox   = new();
        private Label   _lblInfo   = new();
        private Label   _lblCount  = new();
        private Button  _btnOpen   = new();
        private Button  _btnAll    = new();
        private Button  _btnRefresh = new();
        private System.Windows.Forms.Timer _autoRefreshTimer = new();

        private readonly List<ProcessEntry> _allProcesses = new();
        private readonly List<ProcessEntry> _filtered     = new();

        public LauncherForm()
        {
            Text            = "Opera Browser";
            Size            = new Size(700, 420);
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor       = Color.FromArgb(18, 18, 18);
            StartPosition   = FormStartPosition.CenterScreen;
            MinimumSize     = new Size(500, 340);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            BuildUI();
            LoadProcesses();

            _autoRefreshTimer.Interval = 3000;
            _autoRefreshTimer.Tick    += (s, e) => LoadProcesses();
            _autoRefreshTimer.Start();

            // AUTO-CONNECT DESLIGADO — abertura manual pelo botão Abrir Bot
            BotManager.AutoConnect = false;
            BotManager.OnAutoConnected += () =>
            {
                if (InvokeRequired) Invoke(new Action(UpdateActiveCount));
                else UpdateActiveCount();
            };
        }

        void BuildUI()
        {
            // ── Título ────────────────────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = "Opera Browser extension — Selecione o processo do jogo",
                ForeColor = Color.FromArgb(80, 160, 255),
                Font      = new Font("Segoe UI", 13, FontStyle.Bold),
                Location  = new Point(14, 14),
                AutoSize  = true
            };
            Controls.Add(lblTitle);

            _lblInfo = new Label
            {
                Text      = "Mostrando 0 processos.",
                ForeColor = Color.FromArgb(80, 200, 80),
                Font      = new Font("Segoe UI", 9),
                Location  = new Point(14, 44),
                AutoSize  = true
            };
            Controls.Add(_lblInfo);

            // ── Filtro ────────────────────────────────────────────────────────
            var lblFiltrar = new Label
            {
                Text      = "Filtrar:",
                ForeColor = Color.FromArgb(160, 160, 160),
                Font      = new Font("Segoe UI", 9),
                Location  = new Point(14, 72),
                AutoSize  = true
            };
            Controls.Add(lblFiltrar);

            _txtSearch = new TextBox
            {
                Location  = new Point(62, 69),
                Size      = new Size(500, 22),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                Font      = new Font("Consolas", 9),
                BorderStyle = BorderStyle.FixedSingle,
                Text      = "game"
            };
            _txtSearch.TextChanged += (s, e) => FilterList(_txtSearch.Text);
            Controls.Add(_txtSearch);

            _btnRefresh = new Button
            {
                Text      = "Atualizar",
                Size      = new Size(90, 24),
                Location  = new Point(570, 68),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 100, 180),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 8, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnRefresh.FlatAppearance.BorderSize = 0;
            _btnRefresh.Click += (s, e) => LoadProcesses();
            Controls.Add(_btnRefresh);

            // ── Lista ─────────────────────────────────────────────────────────
            _listBox = new ListBox
            {
                Location      = new Point(14, 100),
                Size          = new Size(660, 230),
                BackColor     = Color.FromArgb(22, 22, 22),
                ForeColor     = Color.FromArgb(220, 220, 220),
                Font          = new Font("Consolas", 9),
                BorderStyle   = BorderStyle.FixedSingle,
                SelectionMode = SelectionMode.One,
                ItemHeight    = 22,
                DrawMode      = DrawMode.OwnerDrawFixed
            };
            _listBox.DrawItem    += OnDrawItem;
            _listBox.DoubleClick += (s, e) => AbrirSelecionado();
            Controls.Add(_listBox);

            // ── Rodapé ────────────────────────────────────────────────────────
            _lblCount = new Label
            {
                Text      = "Nenhum bot ativo",
                ForeColor = Color.FromArgb(100, 100, 100),
                Font      = new Font("Segoe UI", 8),
                Location  = new Point(14, 342),
                AutoSize  = true
            };
            Controls.Add(_lblCount);

            _btnAll = new Button
            {
                Text      = "▶▶ Todos",
                Size      = new Size(110, 34),
                Location  = new Point(450, 335),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 120, 60),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnAll.FlatAppearance.BorderSize = 0;
            _btnAll.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, 160, 80);
            _btnAll.Click += (s, e) => AbrirTodos();
            Controls.Add(_btnAll);

            _btnOpen = new Button
            {
                Text      = "▶ Abrir Bot",
                Size      = new Size(150, 34),
                Location  = new Point(524, 335),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 110, 200),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnOpen.FlatAppearance.BorderSize = 0;
            _btnOpen.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 140, 240);
            _btnOpen.Click += (s, e) => AbrirSelecionado();
            Controls.Add(_btnOpen);
        }

        void LoadProcesses()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(LoadProcesses));
                return;
            }

            _allProcesses.Clear();

            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    string title = "";
                    try { title = p.MainWindowTitle; } catch { }

                    bool hasWindow = !string.IsNullOrEmpty(title);

                    if (hasWindow)
                    {
                        bool alreadyOpen = BotManager.Instances.Any(i => i.Pid == p.Id);
                        _allProcesses.Add(new ProcessEntry(p.Id, p.ProcessName + ".exe", title, alreadyOpen));
                    }
                }
                catch { }
            }

            // Ordena: game.exe primeiro, depois os outros
            _allProcesses.Sort((a, b) =>
            {
                bool ag = a.Name.IndexOf("game", StringComparison.OrdinalIgnoreCase) >= 0;
                bool bg = b.Name.IndexOf("game", StringComparison.OrdinalIgnoreCase) >= 0;
                if (ag && !bg) return -1;
                if (!ag && bg) return 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            FilterList(_txtSearch.Text);
            UpdateActiveCount();
        }

        void FilterList(string filter)
        {
            _filtered.Clear();
            foreach (var e in _allProcesses)
            {
                if (string.IsNullOrWhiteSpace(filter) ||
                    e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                    e.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                    e.Pid.ToString().Contains(filter))
                {
                    _filtered.Add(e);
                }
            }

            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            foreach (var e in _filtered) _listBox.Items.Add(e);
            if (_listBox.Items.Count > 0) _listBox.SelectedIndex = 0;
            _listBox.EndUpdate();

            _lblInfo.Text = $"Mostrando {_filtered.Count} processos.";
        }

        void UpdateActiveCount()
        {
            int n = BotManager.Instances.Count;
            _lblCount.Text      = n == 0 ? "Nenhum bot ativo" : $"● {n} bot(s) ativo(s)";
            _lblCount.ForeColor = n == 0 ? Color.FromArgb(100, 100, 100) : Color.FromArgb(80, 200, 80);
        }

        void AbrirSelecionado()
        {
            if (_listBox.SelectedItem is not ProcessEntry entry || entry.Pid == 0) return;
            if (entry.AlreadyOpen)
            {
                MessageBox.Show($"Já existe um bot ativo para o PID {entry.Pid}.",
                    "AutoBot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            BotManager.LaunchSingle(entry.Pid, entry.Name.Replace(".exe", ""), entry.Title);
            LoadProcesses();
        }

        void AbrirTodos()
        {
            foreach (var entry in _filtered)
            {
                if (entry.AlreadyOpen) continue;
                if (entry.Name.IndexOf("game", StringComparison.OrdinalIgnoreCase) < 0) continue;
                BotManager.LaunchSingleSilent(entry.Pid, entry.Name.Replace(".exe", ""), entry.Title);
            }
            LoadProcesses();
        }

        void OnDrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _listBox.Items.Count) return;
            var entry = (ProcessEntry)_listBox.Items[e.Index]!;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color bg = selected
                ? Color.FromArgb(30, 100, 200)
                : (e.Index % 2 == 0 ? Color.FromArgb(22, 22, 22) : Color.FromArgb(27, 27, 27));

            e.Graphics.FillRectangle(new SolidBrush(bg), e.Bounds);

            // Indicador "já aberto"
            if (entry.AlreadyOpen)
                e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb(30, 80, 200, 80)),
                    new Rectangle(e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height));

            // PID
            e.Graphics.DrawString($"{entry.Pid}", new Font("Consolas", 9),
                new SolidBrush(Color.FromArgb(100, 200, 100)),
                new RectangleF(e.Bounds.X + 8, e.Bounds.Y + 3, 70, 18));

            // Nome
            e.Graphics.DrawString(entry.Name, new Font("Consolas", 9),
                new SolidBrush(entry.AlreadyOpen ? Color.FromArgb(80, 200, 80) : Color.FromArgb(220, 220, 220)),
                new RectangleF(e.Bounds.X + 85, e.Bounds.Y + 3, 160, 18));

            // Título
            e.Graphics.DrawString(entry.Title, new Font("Segoe UI", 8),
                new SolidBrush(Color.FromArgb(130, 160, 200)),
                new RectangleF(e.Bounds.X + 260, e.Bounds.Y + 4, 390, 16));

            e.DrawFocusRectangle();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _autoRefreshTimer.Stop();
            base.OnFormClosed(e);
        }

        private record ProcessEntry(int Pid, string Name, string Title, bool AlreadyOpen)
        {
            public override string ToString() => $"{Pid,-8} {Name,-22} {Title}";
        }
    }
}
