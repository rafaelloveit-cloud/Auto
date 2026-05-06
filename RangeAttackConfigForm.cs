using System;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    public class RangeAttackConfigForm : Form
    {
        private TrackBar? trkRange;
        private Label? lblVal;

        public RangeAttackConfigForm()
        {
            Text = "RangeAttackConfig";
            Size = new Size(400, 230);
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(20, 20, 20);
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
        }

        void BuildUI()
        {
            // Título
            var titleBar = new Panel { BackColor = Color.FromArgb(35, 35, 35), Dock = DockStyle.Top, Height = 36 };
            bool drag = false; Point dp = Point.Empty;
            titleBar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            titleBar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            titleBar.MouseUp   += (s, e) => drag = false;
            titleBar.Controls.Add(new Label
            {
                Text = "RangeAttackConfig",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(12, 9),
                AutoSize = true
            });
            Controls.Add(titleBar);

            Controls.Add(new Label
            {
                Text = "Configuracao de Distancia",
                ForeColor = Color.FromArgb(150, 150, 150),
                Font = new Font("Segoe UI", 9),
                Location = new Point(15, 46),
                AutoSize = true
            });

            Controls.Add(new Label
            {
                Text = "Alcance Maximo (metros)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9),
                Location = new Point(15, 72),
                AutoSize = true
            });

            trkRange = new TrackBar
            {
                Minimum = 5, Maximum = 250, Value = BotConfig.AttackRangeMeters,
                Size = new Size(300, 36), Location = new Point(15, 98),
                TickStyle = TickStyle.None, BackColor = Color.FromArgb(20, 20, 20)
            };

            lblVal = new Label
            {
                Text = BotConfig.AttackRangeMeters + " m",
                ForeColor = Color.FromArgb(100, 180, 255),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(325, 104),
                AutoSize = true
            };

            trkRange.ValueChanged += (s, e) => lblVal.Text = trkRange.Value + " m";

            Controls.Add(trkRange);
            Controls.Add(lblVal);

            var btnSalvar = MakeBtn("Salvar", Color.FromArgb(30, 100, 200));
            btnSalvar.Location = new Point(15, 150);
            btnSalvar.Click += (s, e) =>
            {
                BotConfig.AttackRangeMeters = trkRange!.Value;
                Close();
            };

            var btnCancelar = MakeBtn("Cancelar", Color.FromArgb(70, 70, 70));
            btnCancelar.Location = new Point(205, 150);
            btnCancelar.Click += (s, e) => Close();

            Controls.Add(btnSalvar);
            Controls.Add(btnCancelar);
        }

        Button MakeBtn(string text, Color color)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(170, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            ControlPaint.DrawBorder(e.Graphics, ClientRectangle, Color.FromArgb(55, 55, 55), ButtonBorderStyle.Solid);
        }
    }
}
