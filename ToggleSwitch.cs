using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoBot
{
    public class ToggleSwitch : Control
    {
        private bool _checked = false;
        public event EventHandler? CheckedChanged;

        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return; // ← guard: não dispara evento sem mudança real
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            Size = new Size(52, 26);
            Cursor = Cursors.Hand;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
                Checked = !Checked;
        }

        // Cor de fundo do painel — deve ser igual ao PANEL_COLOR do BotForm
        private static readonly Color PANEL_BG = Color.FromArgb(15, 15, 20);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Preenche todo o retângulo do controle com a cor escura do painel
            // para que os cantos fora do pill fiquem com fundo preto (não transparente)
            g.Clear(PANEL_BG);

            Color bgColor = _checked ? Color.FromArgb(0, 120, 215) : Color.FromArgb(70, 70, 70);
            int r = Height / 2;

            using (var path = new GraphicsPath())
            {
                path.AddArc(0, 0, Height, Height, 90, 180);
                path.AddArc(Width - Height, 0, Height, Height, 270, 180);
                path.CloseFigure();
                using var brush = new SolidBrush(bgColor);
                g.FillPath(brush, path);
            }

            int ballX = _checked ? Width - Height + 3 : 3;
            using var ballBrush = new SolidBrush(Color.White);
            g.FillEllipse(ballBrush, ballX, 3, Height - 6, Height - 6);
        }
    }
}
