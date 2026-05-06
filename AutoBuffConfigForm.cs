using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Config de buffs por instância.
    /// FIX: Agora filtra skills pela classe do personagem desta instância (config.CharClass).
    /// Se a classe for Desconhecido, mostra todas — igual ao comportamento anterior.
    /// </summary>
    public class AutoBuffConfigForm : Form
    {
        private readonly BotInstance? _inst;
        private FlowLayoutPanel _panel = new();
        private readonly List<SkillCheckRow> _rows = new();
        private ComboBox _cmbClass = new();

        public AutoBuffConfigForm() : this(null) { }

        public AutoBuffConfigForm(BotInstance? inst)
        {
            _inst = inst;
            Text            = "AutoBuffConfig";
            Size            = new Size(400, 540);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(14, 14, 14);
            StartPosition   = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            if (SkillManager.Skills.Count == 0)
                SkillManager.LoadSkillTable();
            BuildUI();
        }

        void BuildUI()
        {
            // ── Barra de título ───────────────────────────────────────────────
            var bar = new Panel { BackColor = Color.FromArgb(20, 20, 20), Dock = DockStyle.Top, Height = 38 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            string title = _inst != null ? $"AutoBuffConfig — {_inst.DisplayName}" : "AutoBuffConfig";
            bar.Controls.Add(new Label { Text = title, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true });
            var btnX = new Button { Text = "✕", Size = new Size(38, 38), Location = new Point(Width - 38, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            btnX.FlatAppearance.BorderSize = 0;
            btnX.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            btnX.Click += (s, e) => Close();
            bar.Controls.Add(btnX);
            Controls.Add(bar);

            // ── Seletor de classe ─────────────────────────────────────────────
            Controls.Add(new Label { Text = "Classe:", ForeColor = Color.FromArgb(140, 140, 140), Font = new Font("Segoe UI", 8), Location = new Point(14, 46), AutoSize = true });

            _cmbClass = new ComboBox
            {
                Location = new Point(60, 43),
                Size = new Size(180, 22),
                BackColor = Color.FromArgb(26, 26, 26),
                ForeColor = Color.FromArgb(180, 220, 255),
                Font = new Font("Segoe UI", 8),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat
            };
            foreach (CharacterClass cls in Enum.GetValues(typeof(CharacterClass)))
                _cmbClass.Items.Add(cls);

            // Pré-seleciona a classe da instância
            var currentClass = _inst?.Config.CharClass ?? CharacterClass.Desconhecido;
            _cmbClass.SelectedItem = currentClass;
            _cmbClass.SelectedIndexChanged += (s, e) => PopulateSkills();
            Controls.Add(_cmbClass);

            // ── Lista de skills ───────────────────────────────────────────────
            _panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Location = new Point(14, 72),
                Size = new Size(370, 376),
                BackColor = Color.FromArgb(14, 14, 14),
                Padding = new Padding(0)
            };
            Controls.Add(_panel);
            PopulateSkills();

            // ── Botões ────────────────────────────────────────────────────────
            var btnSalvar   = MakeBtn("Salvar",   Color.FromArgb(28, 100, 210), 14,  494);
            var btnCancelar = MakeBtn("Cancelar", Color.FromArgb(55, 55, 55),   207, 494);
            btnSalvar.Click   += OnSalvar;
            btnCancelar.Click += (s, e) => Close();
            Controls.Add(btnSalvar);
            Controls.Add(btnCancelar);
        }

        void PopulateSkills()
        {
            _panel.Controls.Clear();
            _rows.Clear();

            var selectedClass = _cmbClass.SelectedItem is CharacterClass cls ? cls : CharacterClass.Desconhecido;
            var skillsToShow  = SkillManager.GetSkillsForClass(selectedClass);
            var activeBuffs   = _inst != null ? _inst.Config.ActiveBuffs : BotConfig.ActiveBuffs;

            foreach (var skill in skillsToShow)
            {
                if (skill.Category == SkillCategory.Grind || skill.Category == SkillCategory.Passive)
                    continue;
                bool isActive = activeBuffs.Contains(skill.Name);
                var row = new SkillCheckRow(skill, isActive);
                _panel.Controls.Add(row);
                _rows.Add(row);
            }
        }

        void OnSalvar(object? s, EventArgs e)
        {
            // Salva a classe selecionada na instância
            if (_inst != null && _cmbClass.SelectedItem is CharacterClass cls)
                _inst.Config.CharClass = cls;

            if (_inst != null)
            {
                _inst.Config.ActiveBuffs.Clear();
                foreach (var row in _rows)
                {
                    if (!row.IsChecked) continue;
                    var skill = SkillManager.GetSkillsForClass(CharacterClass.Desconhecido)
                                            .Find(x => x.Id == row.SkillId);
                    if (skill != null) _inst.Config.ActiveBuffs.Add(skill.Name);
                }
            }
            else
            {
                foreach (var row in _rows)
                {
                    var skill = SkillManager.Skills.Find(x => x.Id == row.SkillId);
                    if (skill != null) skill.AutoRebuff = row.IsChecked;
                }
                BotConfig.ActiveBuffs.Clear();
                foreach (var skill in SkillManager.Skills)
                    if (skill.AutoRebuff) BotConfig.ActiveBuffs.Add(skill.Name);
            }
            Close();
        }

        Button MakeBtn(string text, Color color, int x, int y)
        {
            var b = new Button { Text = text, Size = new Size(179, 36), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(48, 48, 48), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    // ── Linha de skill: ícone circular + checkbox + nome ─────────────────────
    public class SkillCheckRow : Panel
    {
        private readonly GameSkill _skill;
        private bool _checked;

        public int  SkillId   => _skill.Id;
        public bool IsChecked => _checked;

        private static readonly Color[] Palette =
        {
            Color.FromArgb(220,  80,  60), Color.FromArgb( 80, 160, 240),
            Color.FromArgb(200,  50, 200), Color.FromArgb( 60, 200, 180),
            Color.FromArgb( 80, 120, 220), Color.FromArgb(240, 200,  50),
            Color.FromArgb(200,  90,  40), Color.FromArgb( 60, 220, 100),
            Color.FromArgb(120,  80, 220), Color.FromArgb(220, 100, 160),
        };

        public SkillCheckRow(GameSkill skill, bool initialChecked)
        {
            _skill   = skill;
            _checked = initialChecked;
            Size      = new Size(368, 48);
            BackColor = Color.FromArgb(20, 20, 20);
            Margin    = new Padding(0, 0, 0, 2);
            Cursor    = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            Click += Toggle;
        }

        void Toggle(object? s, EventArgs e) { _checked = !_checked; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Color iconColor = Palette[(_skill.Id) % Palette.Length];
            var iconRect = new Rectangle(10, 8, 32, 32);

            using (var shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                g.FillEllipse(shadow, new Rectangle(12, 10, 32, 32));

            using (var grad = new LinearGradientBrush(iconRect, iconColor,
                Color.FromArgb(Math.Max(0, iconColor.R - 60), Math.Max(0, iconColor.G - 60), Math.Max(0, iconColor.B - 60)),
                LinearGradientMode.ForwardDiagonal))
                g.FillEllipse(grad, iconRect);

            using (var border = new Pen(Color.FromArgb(140, 255, 255, 255), 1.2f))
                g.DrawEllipse(border, iconRect);

            string letter = _skill.Name.Length > 0 ? _skill.Name[0].ToString().ToUpper() : "?";
            using var fnt   = new Font("Segoe UI", 11f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(letter, fnt, brush, new RectangleF(iconRect.X, iconRect.Y, iconRect.Width, iconRect.Height), sf);

            using (var gloss = new LinearGradientBrush(new Rectangle(iconRect.X, iconRect.Y, iconRect.Width, iconRect.Height / 2), Color.FromArgb(70, 255, 255, 255), Color.Transparent, LinearGradientMode.Vertical))
            {
                var clip = new GraphicsPath();
                clip.AddEllipse(iconRect);
                g.SetClip(clip);
                g.FillRectangle(gloss, iconRect.X, iconRect.Y, iconRect.Width, iconRect.Height / 2);
                g.ResetClip();
            }

            var cbRect = new Rectangle(52, 14, 20, 20);
            using (var cbBg = new SolidBrush(Color.FromArgb(30, 30, 30)))   g.FillRectangle(cbBg, cbRect);
            using (var cbBorder = new Pen(Color.FromArgb(80, 80, 80), 1))   g.DrawRectangle(cbBorder, cbRect);

            if (_checked)
            {
                using var ck = new Pen(Color.FromArgb(50, 150, 255), 2.5f);
                ck.LineJoin = LineJoin.Round;
                g.DrawLines(ck, new[] { new Point(56, 24), new Point(60, 28), new Point(68, 18) });
            }

            using var nameFnt   = new Font("Segoe UI", 10);
            using var nameBrush = new SolidBrush(Color.FromArgb(210, 210, 210));
            g.DrawString(_skill.Name, nameFnt, nameBrush, new PointF(82, 15));

            // Mostra duração do buff
            if (_skill.BuffDuration > 0)
            {
                using var durFnt   = new Font("Segoe UI", 7.5f);
                using var durBrush = new SolidBrush(Color.FromArgb(80, 180, 80));
                g.DrawString($"{_skill.BuffDuration}s", durFnt, durBrush, new PointF(82, 31));
            }

            // Mostra tecla F mapeada
            {
                string fKey = $"F{_skill.HotkeySlot}";
                using var fFnt   = new Font("Segoe UI", 7.5f, FontStyle.Bold);
                using var fBrush = new SolidBrush(Color.FromArgb(80, 160, 255));
                var sz = g.MeasureString(fKey, fFnt);
                g.DrawString(fKey, fFnt, fBrush, new PointF(Width - sz.Width - 10, 16));
            }

            using var sep = new Pen(Color.FromArgb(30, 30, 30), 1);
            g.DrawLine(sep, 0, Height - 1, Width, Height - 1);
        }
    }
}
