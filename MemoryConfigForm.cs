using System;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    public class MemoryConfigForm : Form
    {
        private TextBox  txtHP     = new();
        private TextBox  txtMaxHP  = new();
        private TextBox  txtMP     = new();
        private TextBox  txtMaxMP  = new();
        private TextBox  txtRES    = new();
        private TextBox  txtMaxRES = new();
        private ComboBox cmbHP     = new();
        private ComboBox cmbMaxHP  = new();
        private ComboBox cmbMP     = new();
        private ComboBox cmbMaxMP  = new();
        private ComboBox cmbRES    = new();
        private ComboBox cmbMaxRES = new();
        private Label lblStatus    = new();

        public MemoryConfigForm()
        {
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
            // Título
            var bar = new Panel { BackColor = Color.FromArgb(28,28,28), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s,e) => { drag=true; dp=e.Location; };
            bar.MouseMove += (s,e) => { if(drag) Location = new Point(Location.X+e.X-dp.X, Location.Y+e.Y-dp.Y); };
            bar.MouseUp   += (s,e) => drag=false;
            bar.Controls.Add(new Label { Text="🔧  Endereços de Memória", ForeColor=Color.White,
                Font=new Font("Segoe UI",10,FontStyle.Bold), Location=new Point(12,10), AutoSize=true });
            var bx = new Button { Text="✕", Size=new Size(38,38), Location=new Point(Width-38,0),
                FlatStyle=FlatStyle.Flat, ForeColor=Color.White, BackColor=Color.Transparent, Cursor=Cursors.Hand };
            bx.FlatAppearance.BorderSize=0;
            bx.FlatAppearance.MouseOverBackColor=Color.FromArgb(180,50,50);
            bx.Click+=(s,e)=>Close();
            bar.Controls.Add(bx);
            Controls.Add(bar);

            Controls.Add(new Label
            {
                Text = "Cole o endereço e selecione o tipo igual ao Cheat Engine (Float / 2 Bytes / 4 Bytes)",
                ForeColor = Color.FromArgb(120,120,120), Font = new Font("Segoe UI", 8),
                Location = new Point(14, 46), Size = new Size(490, 18)
            });

            // Cabeçalhos
            Controls.Add(MiniLabel("Endereço",  128));
            Controls.Add(MiniLabel("Tipo CE",   356));

            int y = 70;
            (txtHP,     cmbHP)     = AddRow("HP Atual      :", y,      Color.FromArgb(220,80,60),   MemValueType.Float);
            (txtMaxHP,  cmbMaxHP)  = AddRow("HP Máximo  :",   y+46,  Color.FromArgb(220,80,60),   MemValueType.Int2);
            (txtMP,     cmbMP)     = AddRow("MP Atual      :", y+92,  Color.FromArgb(60,130,220),  MemValueType.Float);
            (txtMaxMP,  cmbMaxMP)  = AddRow("MP Máximo  :",   y+138, Color.FromArgb(60,130,220),  MemValueType.Int2);
            (txtRES,    cmbRES)    = AddRow("RES Atual     :", y+184, Color.FromArgb(60,200,100),  MemValueType.Float);
            (txtMaxRES, cmbMaxRES) = AddRow("RES Máximo :",   y+230, Color.FromArgb(60,200,100),  MemValueType.Int2);

            lblStatus = new Label
            {
                Text = "", ForeColor = Color.FromArgb(80,200,80),
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(14, y+282), Size = new Size(490, 18)
            };
            Controls.Add(lblStatus);

            var btnSalvar = MakeBtn("✔  Salvar", Color.FromArgb(30,110,200));
            btnSalvar.Location = new Point(14, y+308);
            btnSalvar.Click += OnSalvar;

            var btnTestar = MakeBtn("▶  Testar Leitura", Color.FromArgb(30,130,80));
            btnTestar.Location = new Point(260, y+308);
            btnTestar.Click += OnTestar;

            Controls.Add(btnSalvar);
            Controls.Add(btnTestar);
        }

        (TextBox, ComboBox) AddRow(string label, int y, Color color, MemValueType defaultType)
        {
            Controls.Add(new Panel { BackColor=color, Location=new Point(0,y), Size=new Size(3,38) });
            Controls.Add(new Label
            {
                Text=label, ForeColor=Color.FromArgb(200,200,200), Font=new Font("Segoe UI",9),
                Location=new Point(12,y+11), Size=new Size(112,18)
            });

            var txt = new TextBox
            {
                Location=new Point(128,y+9), Size=new Size(210,22),
                BackColor=Color.FromArgb(32,32,32), ForeColor=Color.FromArgb(100,220,100),
                Font=new Font("Consolas",10), BorderStyle=BorderStyle.FixedSingle,
                Text="0x00000000"
            };
            Controls.Add(txt);

            // Botão colar
            var btn = new Button
            {
                Text="📋", Size=new Size(28,22), Location=new Point(346,y+9),
                FlatStyle=FlatStyle.Flat, BackColor=Color.FromArgb(40,40,40),
                ForeColor=Color.White, Cursor=Cursors.Hand
            };
            btn.FlatAppearance.BorderSize=0;
            btn.Click+=(s,e)=>{ string c=Clipboard.GetText().Trim(); if(!string.IsNullOrEmpty(c)) txt.Text=c; };
            Controls.Add(btn);

            // Dropdown tipo
            var cmb = new ComboBox
            {
                Location=new Point(382,y+9), Size=new Size(110,22),
                BackColor=Color.FromArgb(32,32,32), ForeColor=Color.FromArgb(200,200,100),
                Font=new Font("Segoe UI",8), DropDownStyle=ComboBoxStyle.DropDownList,
                FlatStyle=FlatStyle.Flat
            };
            cmb.Items.AddRange(new object[]{"Float","2 Bytes","4 Bytes"});
            cmb.SelectedIndex = defaultType switch
            {
                MemValueType.Float => 0,
                MemValueType.Int2  => 1,
                _                  => 2
            };
            Controls.Add(cmb);

            return (txt, cmb);
        }

        static MemValueType CmbToType(ComboBox c) => c.SelectedIndex switch
        {
            0 => MemValueType.Float,
            1 => MemValueType.Int2,
            _ => MemValueType.Int4
        };

        static int CmbIndex(MemValueType t) => t switch
        {
            MemValueType.Float => 0,
            MemValueType.Int2  => 1,
            _                  => 2
        };

        void LoadCurrent()
        {
            txtHP.Text     = $"0x{MemoryReader.HP_ADDRESS.ToInt64():X8}";
            txtMaxHP.Text  = $"0x{MemoryReader.MAX_HP_ADDRESS.ToInt64():X8}";
            txtMP.Text     = $"0x{MemoryReader.MP_ADDRESS.ToInt64():X8}";
            txtMaxMP.Text  = $"0x{MemoryReader.MAX_MP_ADDRESS.ToInt64():X8}";
            txtRES.Text    = $"0x{MemoryReader.RES_ADDRESS.ToInt64():X8}";
            txtMaxRES.Text = $"0x{MemoryReader.MAX_RES_ADDRESS.ToInt64():X8}";
            cmbHP.SelectedIndex     = CmbIndex(MemoryReader.HP_TYPE);
            cmbMaxHP.SelectedIndex  = CmbIndex(MemoryReader.MAX_HP_TYPE);
            cmbMP.SelectedIndex     = CmbIndex(MemoryReader.MP_TYPE);
            cmbMaxMP.SelectedIndex  = CmbIndex(MemoryReader.MAX_MP_TYPE);
            cmbRES.SelectedIndex    = CmbIndex(MemoryReader.RES_TYPE);
            cmbMaxRES.SelectedIndex = CmbIndex(MemoryReader.MAX_RES_TYPE);
        }

        void OnSalvar(object? s, EventArgs e)
        {
            try
            {
                MemoryReader.HP_ADDRESS      = ParseAddr(txtHP.Text);
                MemoryReader.MAX_HP_ADDRESS  = ParseAddr(txtMaxHP.Text);
                MemoryReader.MP_ADDRESS      = ParseAddr(txtMP.Text);
                MemoryReader.MAX_MP_ADDRESS  = ParseAddr(txtMaxMP.Text);
                MemoryReader.RES_ADDRESS     = ParseAddr(txtRES.Text);
                MemoryReader.MAX_RES_ADDRESS = ParseAddr(txtMaxRES.Text);

                MemoryReader.HP_TYPE      = CmbToType(cmbHP);
                MemoryReader.MAX_HP_TYPE  = CmbToType(cmbMaxHP);
                MemoryReader.MP_TYPE      = CmbToType(cmbMP);
                MemoryReader.MAX_MP_TYPE  = CmbToType(cmbMaxMP);
                MemoryReader.RES_TYPE     = CmbToType(cmbRES);
                MemoryReader.MAX_RES_TYPE = CmbToType(cmbMaxRES);

                lblStatus.ForeColor = Color.FromArgb(80,200,80);
                lblStatus.Text = "✔ Salvo!";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.FromArgb(220,80,60);
                lblStatus.Text = "✖ Erro: " + ex.Message;
            }
        }

        void OnTestar(object? s, EventArgs e)
        {
            try
            {
                OnSalvar(s, e);
                if (!MemoryReader.IsAttached) MemoryReader.AttachToGame();

                int hp     = MemoryReader.ReadHP();
                int maxHp  = MemoryReader.ReadMaxHP();
                int mp     = MemoryReader.ReadMP();
                int maxMp  = MemoryReader.ReadMaxMP();
                int res    = MemoryReader.ReadRES();
                int maxRes = MemoryReader.ReadMaxRES();

                lblStatus.ForeColor = Color.FromArgb(80,200,80);
                lblStatus.Text = $"HP: {hp}/{maxHp}   MP: {mp}/{maxMp}   RES: {res}/{maxRes}";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.FromArgb(220,80,60);
                lblStatus.Text = "✖ Erro: " + ex.Message;
            }
        }

        static IntPtr ParseAddr(string text)
        {
            text = text.Trim().ToUpper().Replace("0X","").Replace(" ","");
            return new IntPtr(Convert.ToInt64(text, 16));
        }

        static Label MiniLabel(string text, int x) =>
            new Label { Text=text, ForeColor=Color.FromArgb(100,100,100),
                Font=new Font("Segoe UI",8,FontStyle.Bold), Location=new Point(x,54), AutoSize=true };

        Button MakeBtn(string text, Color color)
        {
            var b = new Button { Text=text, Size=new Size(238,34), FlatStyle=FlatStyle.Flat,
                BackColor=color, ForeColor=Color.White, Font=new Font("Segoe UI",9,FontStyle.Bold), Cursor=Cursors.Hand };
            b.FlatAppearance.BorderSize=0; return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new System.Drawing.Pen(Color.FromArgb(50,50,50), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width-1, Height-1);
        }
    }
}
