using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Botão com cantos arredondados pintado via GDI+.
    /// Os cantos fora do arredondamento ficam com a cor escura do painel.
    /// </summary>
    public class RoundedButton : Control
    {
        // Deve ser igual ao PANEL_COLOR do BotForm
        private static readonly Color PANEL_BG = Color.FromArgb(15, 15, 20);

        public int   CornerRadius { get; set; } = 7;
        public Color NormalColor  { get; set; } = Color.FromArgb(100, 28, 100, 210);
        public Color HoverColor   { get; set; } = Color.FromArgb(160, 40, 120, 240);
        public Color BorderColor  { get; set; } = Color.FromArgb(80, 60, 140, 255);
        public int   BorderWidth  { get; set; } = 1;

        private bool _hovered = false;

        public RoundedButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            ForeColor = Color.White;
            Font      = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            Cursor    = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true;  Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode     = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Preenche todo o retângulo com a cor do painel
            // para que os cantos fora do arredondamento fiquem pretos
            g.Clear(PANEL_BG);

            var rect = new Rectangle(BorderWidth, BorderWidth,
                                     Width  - BorderWidth * 2 - 1,
                                     Height - BorderWidth * 2 - 1);

            using var path = RoundPath(rect, CornerRadius);

            // Fundo arredondado
            using var bg = new SolidBrush(_hovered ? HoverColor : NormalColor);
            g.FillPath(bg, path);

            // Borda arredondada
            if (BorderWidth > 0)
            {
                using var pen = new Pen(BorderColor, BorderWidth);
                g.DrawPath(pen, path);
            }

            // Texto centralizado
            var sf = new StringFormat
            {
                Alignment     = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            using var tb = new SolidBrush(ForeColor);
            g.DrawString(Text, Font, tb, new RectangleF(0, 0, Width, Height), sf);
        }

        static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            int d    = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X,          r.Y,          d, d, 180, 90);
            path.AddArc(r.Right - d,  r.Y,          d, d, 270, 90);
            path.AddArc(r.Right - d,  r.Bottom - d, d, d,   0, 90);
            path.AddArc(r.X,          r.Bottom - d, d, d,  90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
