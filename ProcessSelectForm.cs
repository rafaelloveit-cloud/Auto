using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    public class ProcessSelectForm : Form
    {
        private ListBox _listBox = new();
        private Label   _lblInfo = new();
        private Button  _btnOk   = new();
        private Button  _btnCancelar = new();

        // PID selecionado pelo usuário (0 = cancelado)
        public int SelectedPid { get; private set; } = 0;

        public ProcessSelectForm()
        {
            Text            = "Selecionar Processo";
            Size            = new Size(480, 380);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(18, 18, 18);
            StartPosition   = FormStartPosition.CenterScreen;
            TopMost         = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
            LoadProcesses();
        }

        void BuildUI()
        {
            // ── Barra de título ───────────────────────────────────────────────
            var bar = new Panel { BackColor = Color.FromArgb(28, 28, 28), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            bar.Controls.Add(new Label
            {
                Text      = "⚙  Selecionar Processo do Jogo",
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 10, FontStyle.Bold),
                Location  = new Point(12, 10),
                AutoSize  = true
            });
            Controls.Add(bar);

            // ── Instrução ─────────────────────────────────────────────────────
            _lblInfo = new Label
            {
                Text      = "Selecione o processo game.exe do personagem que deseja controlar:",
                ForeColor = Color.FromArgb(160, 160, 160),
                Font      = new Font("Segoe UI", 9),
                Location  = new Point(14, 48),
                Size      = new Size(448, 18)
            };
            Controls.Add(_lblInfo);

            // ── Cabeçalho da lista ────────────────────────────────────────────
            var hdr = new Panel { BackColor = Color.FromArgb(30, 30, 30), Location = new Point(14, 70), Size = new Size(448, 22) };
            hdr.Controls.Add(new Label { Text = "PID",         ForeColor = Color.FromArgb(100,180,255), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(4,   4), AutoSize = true });
            hdr.Controls.Add(new Label { Text = "Processo",    ForeColor = Color.FromArgb(100,180,255), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(80,  4), AutoSize = true });
            hdr.Controls.Add(new Label { Text = "Janela / Título", ForeColor = Color.FromArgb(100,180,255), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(200, 4), AutoSize = true });
            Controls.Add(hdr);

            // ── Lista de processos ────────────────────────────────────────────
            _listBox = new ListBox
            {
                Location          = new Point(14, 94),
                Size              = new Size(448, 210),
                BackColor         = Color.FromArgb(26, 26, 26),
                ForeColor         = Color.FromArgb(220, 220, 220),
                Font              = new Font("Consolas", 9),
                BorderStyle       = BorderStyle.FixedSingle,
                SelectionMode     = SelectionMode.One,
                ItemHeight        = 22,
                DrawMode          = DrawMode.OwnerDrawFixed
            };
            _listBox.DrawItem       += OnDrawItem;
            _listBox.DoubleClick    += (s, e) => Confirmar();
            Controls.Add(_listBox);

            // ── Botão Atualizar ───────────────────────────────────────────────
            var btnRefresh = new Button
            {
                Text      = "🔄 Atualizar",
                Size      = new Size(110, 28),
                Location  = new Point(14, 312),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 40, 40),
                ForeColor = Color.FromArgb(160, 160, 160),
                Font      = new Font("Segoe UI", 8),
                Cursor    = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 55, 55);
            btnRefresh.Click += (s, e) => LoadProcesses();
            Controls.Add(btnRefresh);

            // ── Botões OK / Cancelar ──────────────────────────────────────────
            _btnOk = new Button
            {
                Text      = "✔  Usar este processo",
                Size      = new Size(185, 32),
                Location  = new Point(136, 308),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 110, 200),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnOk.FlatAppearance.BorderSize = 0;
            _btnOk.FlatAppearance.MouseOverBackColor = Color.FromArgb(50, 140, 240);
            _btnOk.Click += (s, e) => Confirmar();
            Controls.Add(_btnOk);

            _btnCancelar = new Button
            {
                Text      = "✖ Cancelar",
                Size      = new Size(110, 32),
                Location  = new Point(328, 308),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(65, 65, 65),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnCancelar.FlatAppearance.BorderSize = 0;
            _btnCancelar.Click += (s, e) => { SelectedPid = 0; Close(); };
            Controls.Add(_btnCancelar);
        }

        void LoadProcesses()
        {
            _listBox.Items.Clear();

            // Nomes de processo do jogo (case-insensitive)
            var gameNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "game", "Arkanum", "ArkClient", "PristonTale", "client" };

            var found = new List<(int pid, string name, string title)>();

            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (!gameNames.Contains(p.ProcessName)) continue;
                    string title = "";
                    try { title = p.MainWindowTitle; } catch { }
                    found.Add((p.Id, p.ProcessName + ".exe", title));
                }
                catch { }
            }

            if (found.Count == 0)
            {
                _listBox.Items.Add(new ProcessEntry(0, "(nenhum processo de jogo encontrado)", ""));
                _lblInfo.ForeColor = Color.FromArgb(220, 80, 60);
                _lblInfo.Text = "⚠  Nenhum processo encontrado. Abra o jogo e clique Atualizar.";
            }
            else
            {
                _lblInfo.ForeColor = Color.FromArgb(160, 160, 160);
                _lblInfo.Text = $"Encontrado(s) {found.Count} processo(s). Selecione e clique OK:";
                foreach (var (pid, name, title) in found)
                    _listBox.Items.Add(new ProcessEntry(pid, name, title));
                if (_listBox.Items.Count > 0) _listBox.SelectedIndex = 0;
            }
        }

        void Confirmar()
        {
            if (_listBox.SelectedItem is ProcessEntry e && e.Pid > 0)
            {
                SelectedPid = e.Pid;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show("Selecione um processo válido.", "AutoBot",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void OnDrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _listBox.Items.Count) return;
            var entry = (ProcessEntry)_listBox.Items[e.Index]!;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            e.Graphics.FillRectangle(new SolidBrush(selected
                ? Color.FromArgb(30, 100, 200) : (e.Index % 2 == 0
                    ? Color.FromArgb(26, 26, 26) : Color.FromArgb(30, 30, 30))),
                e.Bounds);

            Color fg = entry.Pid == 0
                ? Color.FromArgb(100, 100, 100)
                : Color.FromArgb(220, 220, 220);

            // PID
            e.Graphics.DrawString($"{entry.Pid}", new Font("Consolas", 9),
                new SolidBrush(Color.FromArgb(100, 200, 100)),
                new RectangleF(e.Bounds.X + 4, e.Bounds.Y + 3, 72, 18));

            // Nome
            e.Graphics.DrawString(entry.Name, new Font("Consolas", 9),
                new SolidBrush(fg),
                new RectangleF(e.Bounds.X + 80, e.Bounds.Y + 3, 115, 18));

            // Título da janela
            e.Graphics.DrawString(entry.Title, new Font("Segoe UI", 8),
                new SolidBrush(Color.FromArgb(130, 160, 200)),
                new RectangleF(e.Bounds.X + 200, e.Bounds.Y + 4, 244, 16));

            e.DrawFocusRectangle();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(50, 50, 50), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private record ProcessEntry(int Pid, string Name, string Title)
        {
            public override string ToString() => $"{Pid,-8} {Name,-20} {Title}";
        }
    }
}
