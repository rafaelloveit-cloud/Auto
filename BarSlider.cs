using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Slider visual estilo barra preenchida com texto centralizado.
    /// Substitui o TrackBar padrão para combinar com o visual dos screenshots.
    /// </summary>
    public class BarSlider : Control
    {
        private int _value   = 50;
        private int _minimum = 1;
        private int _maximum = 100;
        private string _suffix = "%";

        public event EventHandler? ValueChanged;

        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Clamp(value, _minimum, _maximum);
                if (_value == clamped) return;
                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public int Minimum
        {
            get => _minimum;
            set { _minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get => _maximum;
            set { _maximum = value; Invalidate(); }
        }

        public string Suffix
        {
            get => _suffix;
            set { _suffix = value; Invalidate(); }
        }

        // Cor do preenchimento (azul padrão)
        public Color FillColor { get; set; } = Color.FromArgb(30, 110, 200);

        public BarSlider()
        {
            Size    = new Size(260, 26);
            Cursor  = Cursors.Hand;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Color.FromArgb(20, 20, 20));

            int r = 4; // raio dos cantos
            var rect = new RectangleF(0, 0, Width - 1, Height - 1);

            float pct   = (_maximum > _minimum)
                ? (float)(_value - _minimum) / (_maximum - _minimum)
                : 0f;
            int fillW = (int)(Width * pct);

            // Fundo da barra
            using (var bg = new SolidBrush(Color.FromArgb(45, 45, 45)))
                FillRoundRect(g, bg, rect, r);

            // Preenchimento proporcional
            if (fillW > 1)
            {
                var fillRect = new RectangleF(0, 0, fillW, Height - 1);
                using (var fill = new SolidBrush(FillColor))
                    FillRoundRect(g, fill, fillRect, r);
            }

            // Borda
            using (var pen = new Pen(Color.FromArgb(60, 60, 80), 1f))
                DrawRoundRect(g, pen, rect, r);

            // Texto centralizado
            string text = _value + _suffix;
            using var font  = new Font("Segoe UI", 9f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            var sf = new StringFormat
            {
                Alignment     = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(text, font, brush, rect, sf);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
        }

        private void SetFromMouse(int x)
        {
            float pct = Math.Clamp((float)x / Width, 0f, 1f);
            Value = (int)(_minimum + pct * (_maximum - _minimum));
        }

        // ── helpers GDI+ ─────────────────────────────────────────────────────
        private static void FillRoundRect(Graphics g, Brush b, RectangleF r, int radius)
        {
            using var path = RoundRectPath(r, radius);
            g.FillPath(b, path);
        }

        private static void DrawRoundRect(Graphics g, Pen p, RectangleF r, int radius)
        {
            using var path = RoundRectPath(r, radius);
            g.DrawPath(p, path);
        }

        private static GraphicsPath RoundRectPath(RectangleF r, int radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
