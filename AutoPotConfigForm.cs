using System;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    public class AutoPotConfigForm : Form
    {
        private TrackBar trkHP  = new TrackBar();
        private TrackBar trkMP  = new TrackBar();
        private TrackBar trkRES = new TrackBar();
        private Label lblHP  = new Label();
        private Label lblMP  = new Label();
        private Label lblRES = new Label();

        public AutoPotConfigForm()
        {
            Text = "AutoPotConfig";
            Size = new Size(420, 290);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(20, 20, 20);
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
        }

        void BuildUI()
        {
            // Titulo
            var titleBar = new Panel { BackColor = Color.FromArgb(35, 35, 35), Dock = DockStyle.Top, Height = 36 };
            bool drag = false; Point dp = Point.Empty;
            titleBar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            titleBar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            titleBar.MouseUp   += (s, e) => drag = false;
            titleBar.Controls.Add(new Label { Text = "AutoPotConfig", ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(12, 9), AutoSize = true });
            Controls.Add(titleBar);

            Controls.Add(new Label { Text = "Configuracao de uso de Potion  [HP=Num1 · MP=Num2 · RES=Num3]", ForeColor = Color.FromArgb(150, 150, 150), Font = new Font("Segoe UI", 9), Location = new Point(15, 46), AutoSize = true });

            // HP
            Controls.Add(new Label { Text = "HP (%)", ForeColor = Color.White, Font = new Font("Segoe UI", 9), Location = new Point(15, 81), Size = new Size(60, 18) });
            trkHP = new TrackBar { Minimum = 1, Maximum = 100, Value = BotConfig.PotHP, Size = new Size(270, 30), Location = new Point(78, 75), TickStyle = TickStyle.None, BackColor = Color.FromArgb(20, 20, 20) };
            lblHP = new Label { Text = BotConfig.PotHP + "%", ForeColor = Color.FromArgb(200, 50, 50), Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(355, 81), AutoSize = true };
            trkHP.ValueChanged += (s, e) => lblHP.Text = trkHP.Value + "%";
            Controls.Add(trkHP);
            Controls.Add(lblHP);

            // MP
            Controls.Add(new Label { Text = "MP (%)", ForeColor = Color.White, Font = new Font("Segoe UI", 9), Location = new Point(15, 121), Size = new Size(60, 18) });
            trkMP = new TrackBar { Minimum = 1, Maximum = 100, Value = BotConfig.PotMP, Size = new Size(270, 30), Location = new Point(78, 115), TickStyle = TickStyle.None, BackColor = Color.FromArgb(20, 20, 20) };
            lblMP = new Label { Text = BotConfig.PotMP + "%", ForeColor = Color.FromArgb(50, 100, 210), Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(355, 121), AutoSize = true };
            trkMP.ValueChanged += (s, e) => lblMP.Text = trkMP.Value + "%";
            Controls.Add(trkMP);
            Controls.Add(lblMP);

            // RES
            Controls.Add(new Label { Text = "RES (%)", ForeColor = Color.White, Font = new Font("Segoe UI", 9), Location = new Point(15, 161), Size = new Size(60, 18) });
            trkRES = new TrackBar { Minimum = 1, Maximum = 100, Value = BotConfig.PotRES, Size = new Size(270, 30), Location = new Point(78, 155), TickStyle = TickStyle.None, BackColor = Color.FromArgb(20, 20, 20) };
            lblRES = new Label { Text = BotConfig.PotRES + "%", ForeColor = Color.FromArgb(50, 180, 100), Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(355, 161), AutoSize = true };
            trkRES.ValueChanged += (s, e) => lblRES.Text = trkRES.Value + "%";
            Controls.Add(trkRES);
            Controls.Add(lblRES);

            // Botoes
            var btnSalvar = MakeBtn("Salvar", Color.FromArgb(30, 100, 200));
            btnSalvar.Location = new Point(15, 210);
            btnSalvar.Click += (s, e) =>
            {
                BotConfig.PotHP  = trkHP.Value;
                BotConfig.PotMP  = trkMP.Value;
                BotConfig.PotRES = trkRES.Value;
                Close();
            };

            var btnCancelar = MakeBtn("Cancelar", Color.FromArgb(70, 70, 70));
            btnCancelar.Location = new Point(210, 210);
            btnCancelar.Click += (s, e) => Close();

            Controls.Add(btnSalvar);
            Controls.Add(btnCancelar);
        }

        Button MakeBtn(string text, Color color)
        {
            var b = new Button { Text = text, Size = new Size(170, 36), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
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
}
