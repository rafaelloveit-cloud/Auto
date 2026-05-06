using System;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    // ────────────────────────────────────────────────────────────────────────────
    // AutoPot Config — visual com BarSlider igual ao screenshot
    // ────────────────────────────────────────────────────────────────────────────
    public class InstancePotConfigForm : Form
    {
        private readonly BotInstance _inst;
        private BarSlider _barHP  = new();
        private BarSlider _barMP  = new();
        private BarSlider _barRES = new();

        public InstancePotConfigForm(BotInstance inst)
        {
            _inst = inst;
            Text            = $"AutoPotConfig — {inst.DisplayName} [{inst.Pid}]";
            Size            = new Size(360, 248);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(18, 18, 18);
            StartPosition   = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
        }

        void BuildUI()
        {
            // ── Barra de título ───────────────────────────────────────────────
            var bar = MakeTitleBar($"AutoPotConfig — {_inst.DisplayName} [{_inst.Pid}]");
            Controls.Add(bar);

            Controls.Add(new Label
            {
                Text = "Configuracao de uso de Potion",
                ForeColor = Color.FromArgb(130, 130, 130),
                Font = new Font("Segoe UI", 8),
                Location = new Point(14, 46), AutoSize = true
            });

            // ── Sliders ───────────────────────────────────────────────────────
            int y = 68;
            _barHP  = MakeBar(_inst.Config.PotHP,  y);      y += 40;
            _barMP  = MakeBar(_inst.Config.PotMP,  y);      y += 40;
            _barRES = MakeBar(_inst.Config.PotRES, y);

            AddSliderRow("HP (%)",  68,  _barHP);
            AddSliderRow("MP (%)",  108, _barMP);
            AddSliderRow("RES (%)", 148, _barRES);

            // ── Botões ────────────────────────────────────────────────────────
            int by = 196;
            var btnSalvar   = MakeBtn("Salvar",   Color.FromArgb(28, 100, 210), 14,  by);
            var btnCancelar = MakeBtn("Cancelar", Color.FromArgb(60, 60, 60),   186, by);
            btnSalvar.Click += (s, e) =>
            {
                _inst.Config.PotHP  = _barHP.Value;
                _inst.Config.PotMP  = _barMP.Value;
                _inst.Config.PotRES = _barRES.Value;
                Close();
            };
            btnCancelar.Click += (s, e) => Close();
            Controls.Add(btnSalvar);
            Controls.Add(btnCancelar);
        }

        void AddSliderRow(string label, int y, BarSlider bar)
        {
            Controls.Add(new Label
            {
                Text = label, ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 9), Location = new Point(14, y + 5), Size = new Size(58, 18)
            });
            bar.Location = new Point(76, y);
            Controls.Add(bar);
        }

        BarSlider MakeBar(int value, int y) => new BarSlider
        {
            Minimum = 1, Maximum = 100, Value = value,
            Size = new Size(270, 28), Location = new Point(76, y)
        };

        Panel MakeTitleBar(string title)
        {
            var bar = new Panel { BackColor = Color.FromArgb(24, 24, 24), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            bar.Controls.Add(new Label { Text = title, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true });
            var bx = MakeCloseBtn(); bx.Click += (s, e) => Close();
            bar.Controls.Add(bx);
            return bar;
        }

        Button MakeCloseBtn()
        {
            var b = new Button { Text = "✕", Size = new Size(38, 38), Location = new Point(Width - 38, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            return b;
        }

        Button MakeBtn(string text, Color color, int x, int y)
        {
            var b = new Button { Text = text, Size = new Size(160, 34), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(55, 55, 55), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    // ────────────────────────────────────────────────────────────────────────────
    // Range Attack Config — visual matching screenshot
    // ────────────────────────────────────────────────────────────────────────────
    public class InstanceRangeConfigForm : Form
    {
        private readonly BotInstance _inst;
        private BarSlider _bar = new();
        private ToggleSwitch _togRotate = new();
        private RadioButton _radioLeft = new(), _radioRight = new();

        public InstanceRangeConfigForm(BotInstance inst)
        {
            _inst = inst;
            Text            = $"RangeAttackConfig — {inst.DisplayName} [{inst.Pid}]";
            Size            = new Size(360, 250);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(18, 18, 18);
            StartPosition   = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
        }

        void BuildUI()
        {
            var bar = MakeTitleBar($"RangeAttackConfig — {_inst.DisplayName} [{_inst.Pid}]");
            Controls.Add(bar);

            Controls.Add(new Label
            {
                Text = "Configuracao de Distancia",
                ForeColor = Color.FromArgb(130, 130, 130),
                Font = new Font("Segoe UI", 8),
                Location = new Point(14, 46), AutoSize = true
            });

            Controls.Add(new Label
            {
                Text = "Alcance Maximo (metros)",
                ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 9),
                Location = new Point(14, 68), AutoSize = true
            });

            _bar = new BarSlider
            {
                Minimum = 5, Maximum = 250, Value = _inst.Config.AttackRangeMeters,
                Suffix = " m", Size = new Size(330, 28), Location = new Point(14, 90)
            };
            Controls.Add(_bar);

            var btnSalvar   = MakeBtn("Salvar",   Color.FromArgb(28, 100, 210), 14,  190);
            var btnCancelar = MakeBtn("Cancelar", Color.FromArgb(60, 60, 60),   186, 190);
            btnSalvar.Click += (s, e) =>
            {
                _inst.Config.AttackRangeMeters = _bar.Value;
                _inst.Config.AutoRotateCamera  = _togRotate.Checked;
                _inst.Config.CameraRotateLeft  = _radioLeft.Checked;
                Close();
            };
            btnCancelar.Click += (s, e) => Close();

            // ── Câmera automática ─────────────────────────────────────────────
            Controls.Add(new Label
            {
                Text = "Girar câmera automaticamente",
                ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 9),
                Location = new Point(14, 132), AutoSize = true
            });

            _togRotate = new ToggleSwitch
            {
                Location = new Point(250, 128),
                Checked = _inst.Config.AutoRotateCamera
            };
            Controls.Add(_togRotate);

            Controls.Add(new Label { Text = "Direção:", ForeColor = Color.FromArgb(130,130,130), Font = new Font("Segoe UI", 8), Location = new Point(14, 160), AutoSize = true });

            _radioLeft = new RadioButton
            {
                Text = "← Esquerda", ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 8), Location = new Point(68, 158),
                AutoSize = true, Checked = _inst.Config.CameraRotateLeft,
                BackColor = Color.Transparent
            };
            _radioRight = new RadioButton
            {
                Text = "→ Direita", ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 8), Location = new Point(180, 158),
                AutoSize = true, Checked = !_inst.Config.CameraRotateLeft,
                BackColor = Color.Transparent
            };
            Controls.Add(_radioLeft);
            Controls.Add(_radioRight);

            Controls.Add(btnSalvar);
            Controls.Add(btnCancelar);
        }

        Panel MakeTitleBar(string title)
        {
            var bar = new Panel { BackColor = Color.FromArgb(24, 24, 24), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            bar.Controls.Add(new Label { Text = title, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true });
            var bx = new Button { Text = "✕", Size = new Size(38, 38), Location = new Point(Width - 38, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            bx.FlatAppearance.BorderSize = 0;
            bx.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            bx.Click += (s, e) => Close();
            bar.Controls.Add(bx);
            return bar;
        }

        Button MakeBtn(string text, Color color, int x, int y)
        {
            var b = new Button { Text = text, Size = new Size(160, 34), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(55, 55, 55), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    // ────────────────────────────────────────────────────────────────────────────
    // Memory Config por instância (sem alterações visuais — não aparece nos screenshots)
    // ────────────────────────────────────────────────────────────────────────────
    public class InstanceMemoryConfigForm : Form
    {
        private readonly BotInstance _inst;
        private TextBox  txtHP = new(), txtMaxHP = new(), txtMP = new(), txtMaxMP = new(), txtRES = new(), txtMaxRES = new();
        private ComboBox cmbHP = new(), cmbMaxHP = new(), cmbMP = new(), cmbMaxMP = new(), cmbRES = new(), cmbMaxRES = new();
        private Label lblStatus = new();

        public InstanceMemoryConfigForm(BotInstance inst)
        {
            _inst = inst;
            Text = "MemoryConfig";
            Size = new Size(520, 540);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(18, 18, 18);
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
            LoadCurrent();
        }

        void BuildUI()
        {
            var bar = new Panel { BackColor = Color.FromArgb(28, 28, 28), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            bar.Controls.Add(new Label { Text = $"🔧 Endereços — {_inst.ProcessName} [{_inst.Pid}]", ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(12, 10), AutoSize = true });
            var bx = new Button { Text = "✕", Size = new Size(38, 38), Location = new Point(Width - 38, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            bx.FlatAppearance.BorderSize = 0; bx.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            bx.Click += (s, e) => Close();
            bar.Controls.Add(bx);
            Controls.Add(bar);

            Controls.Add(new Label { Text = "Cole o endereço (hex) e selecione o tipo igual ao Cheat Engine", ForeColor = Color.FromArgb(120, 120, 120), Font = new Font("Segoe UI", 8), Location = new Point(14, 46), Size = new Size(490, 18) });
            Controls.Add(MiniLabel("Endereço", 128)); Controls.Add(MiniLabel("Tipo CE", 356));

            int y = 70;
            (txtHP,     cmbHP)     = AddRow("HP Atual   :", y,      Color.FromArgb(220, 80, 60),  MemValueType.Float);
            (txtMaxHP,  cmbMaxHP)  = AddRow("HP Máximo :", y+46,   Color.FromArgb(220, 80, 60),  MemValueType.Int2);
            (txtMP,     cmbMP)     = AddRow("MP Atual   :", y+92,  Color.FromArgb(60, 130, 220), MemValueType.Float);
            (txtMaxMP,  cmbMaxMP)  = AddRow("MP Máximo :", y+138,  Color.FromArgb(60, 130, 220), MemValueType.Int2);
            (txtRES,    cmbRES)    = AddRow("RES Atual  :", y+184, Color.FromArgb(60, 200, 100), MemValueType.Float);
            (txtMaxRES, cmbMaxRES) = AddRow("RES Máximo:", y+230,  Color.FromArgb(60, 200, 100), MemValueType.Int2);

            lblStatus = new Label { Text = "", ForeColor = Color.FromArgb(80, 200, 80), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(14, y + 282), Size = new Size(490, 18) };
            Controls.Add(lblStatus);

            var btnSalvar = MakeBtn("✔  Salvar", Color.FromArgb(30, 110, 200));
            btnSalvar.Location = new Point(14, y + 308); btnSalvar.Click += OnSalvar;

            var btnTestar = MakeBtn("▶  Testar Leitura", Color.FromArgb(30, 130, 80));
            btnTestar.Location = new Point(260, y + 308); btnTestar.Click += OnTestar;

            Controls.Add(btnSalvar); Controls.Add(btnTestar);
        }

        (TextBox, ComboBox) AddRow(string label, int y, Color color, MemValueType defaultType)
        {
            Controls.Add(new Panel { BackColor = color, Location = new Point(0, y), Size = new Size(3, 38) });
            Controls.Add(new Label { Text = label, ForeColor = Color.FromArgb(200, 200, 200), Font = new Font("Segoe UI", 9), Location = new Point(12, y + 11), Size = new Size(112, 18) });
            var txt = new TextBox { Location = new Point(128, y + 9), Size = new Size(210, 22), BackColor = Color.FromArgb(32, 32, 32), ForeColor = Color.FromArgb(100, 220, 100), Font = new Font("Consolas", 10), BorderStyle = BorderStyle.FixedSingle, Text = "0x00000000" };
            Controls.Add(txt);
            var btn = new Button { Text = "📋", Size = new Size(28, 22), Location = new Point(346, y + 9), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => { string c = Clipboard.GetText().Trim(); if (!string.IsNullOrEmpty(c)) txt.Text = c; };
            Controls.Add(btn);
            var cmb = new ComboBox { Location = new Point(382, y + 9), Size = new Size(110, 22), BackColor = Color.FromArgb(32, 32, 32), ForeColor = Color.FromArgb(200, 200, 100), Font = new Font("Segoe UI", 8), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            cmb.Items.AddRange(new object[] { "Float", "2 Bytes", "4 Bytes" });
            cmb.SelectedIndex = defaultType switch { MemValueType.Float => 0, MemValueType.Int2 => 1, _ => 2 };
            Controls.Add(cmb);
            return (txt, cmb);
        }

        static MemValueType CmbToType(ComboBox c) => c.SelectedIndex switch { 0 => MemValueType.Float, 1 => MemValueType.Int2, _ => MemValueType.Int4 };
        static int CmbIndex(MemValueType t) => t switch { MemValueType.Float => 0, MemValueType.Int2 => 1, _ => 2 };

        void LoadCurrent()
        {
            txtHP.Text     = $"0x{GlobalMemoryConfig.HP_ADDRESS.ToInt64():X8}";
            txtMaxHP.Text  = $"0x{GlobalMemoryConfig.MAX_HP_ADDRESS.ToInt64():X8}";
            txtMP.Text     = $"0x{GlobalMemoryConfig.MP_ADDRESS.ToInt64():X8}";
            txtMaxMP.Text  = $"0x{GlobalMemoryConfig.MAX_MP_ADDRESS.ToInt64():X8}";
            txtRES.Text    = $"0x{GlobalMemoryConfig.RES_ADDRESS.ToInt64():X8}";
            txtMaxRES.Text = $"0x{GlobalMemoryConfig.MAX_RES_ADDRESS.ToInt64():X8}";
            cmbHP.SelectedIndex     = CmbIndex(GlobalMemoryConfig.HP_TYPE);
            cmbMaxHP.SelectedIndex  = CmbIndex(GlobalMemoryConfig.MAX_HP_TYPE);
            cmbMP.SelectedIndex     = CmbIndex(GlobalMemoryConfig.MP_TYPE);
            cmbMaxMP.SelectedIndex  = CmbIndex(GlobalMemoryConfig.MAX_MP_TYPE);
            cmbRES.SelectedIndex    = CmbIndex(GlobalMemoryConfig.RES_TYPE);
            cmbMaxRES.SelectedIndex = CmbIndex(GlobalMemoryConfig.MAX_RES_TYPE);
        }

        void OnSalvar(object? s, EventArgs e)
        {
            try
            {
                GlobalMemoryConfig.HP_ADDRESS      = ParseAddr(txtHP.Text);
                GlobalMemoryConfig.MAX_HP_ADDRESS  = ParseAddr(txtMaxHP.Text);
                GlobalMemoryConfig.MP_ADDRESS      = ParseAddr(txtMP.Text);
                GlobalMemoryConfig.MAX_MP_ADDRESS  = ParseAddr(txtMaxMP.Text);
                GlobalMemoryConfig.RES_ADDRESS     = ParseAddr(txtRES.Text);
                GlobalMemoryConfig.MAX_RES_ADDRESS = ParseAddr(txtMaxRES.Text);
                GlobalMemoryConfig.HP_TYPE         = CmbToType(cmbHP);
                GlobalMemoryConfig.MAX_HP_TYPE     = CmbToType(cmbMaxHP);
                GlobalMemoryConfig.MP_TYPE         = CmbToType(cmbMP);
                GlobalMemoryConfig.MAX_MP_TYPE     = CmbToType(cmbMaxMP);
                GlobalMemoryConfig.RES_TYPE        = CmbToType(cmbRES);
                GlobalMemoryConfig.MAX_RES_TYPE    = CmbToType(cmbMaxRES);
                lblStatus.ForeColor = Color.FromArgb(80, 200, 80);
                lblStatus.Text = "✔ Salvo! (global — todos os bots)";
            }
            catch (Exception ex) { lblStatus.ForeColor = Color.FromArgb(220, 80, 60); lblStatus.Text = "✖ Erro: " + ex.Message; }
        }

        void OnTestar(object? s, EventArgs e)
        {
            OnSalvar(s, e);
            try
            {
                var m = _inst.Memory;
                if (!m.IsAttached) m.Attach();
                lblStatus.ForeColor = Color.FromArgb(80, 200, 80);
                lblStatus.Text = $"HP: {m.ReadHP()}/{m.ReadMaxHP()}   MP: {m.ReadMP()}/{m.ReadMaxMP()}   RES: {m.ReadRES()}/{m.ReadMaxRES()}";
            }
            catch (Exception ex) { lblStatus.ForeColor = Color.FromArgb(220, 80, 60); lblStatus.Text = "✖ Erro: " + ex.Message; }
        }

        static IntPtr ParseAddr(string text) { text = text.Trim().ToUpper().Replace("0X", "").Replace(" ", ""); return new IntPtr(Convert.ToInt64(text, 16)); }
        static Label MiniLabel(string text, int x) => new Label { Text = text, ForeColor = Color.FromArgb(100, 100, 100), Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(x, 54), AutoSize = true };
        Button MakeBtn(string text, Color color) { var b = new Button { Text = text, Size = new Size(238, 34), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b; }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using var pen = new System.Drawing.Pen(Color.FromArgb(50, 50, 50), 1); e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1); }
    }
}
