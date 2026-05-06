using System;
using System.Drawing;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Configura os endereços de memória UMA VEZ — todos os bots usam os mesmos offsets.
    /// Acesso via CTRL+ALT+INSERT → botão "🔧 Endereços" no BotForm.
    /// FIX: Testar agora usa a instância que abriu o form (PID correto), não sempre o 1º bot.
    /// </summary>
    public class GlobalMemoryConfigForm : Form
    {
        // ── Instância que abriu este form (usada no Testar) ───────────────────
        private readonly BotInstance? _inst;

        // ── Endereços ─────────────────────────────────────────────────────────
        private TextBox txtHP     = new(), txtMaxHP  = new();
        private TextBox txtMP     = new(), txtMaxMP  = new();
        private TextBox txtRES    = new(), txtMaxRES = new();
        private TextBox txtName   = new();
        private TextBox txtMap    = new();
        private TextBox txtSod1   = new();
        private TextBox txtSod2   = new();

        // ── Tipos CE ──────────────────────────────────────────────────────────
        private ComboBox cmbHP     = new(), cmbMaxHP  = new();
        private ComboBox cmbMP     = new(), cmbMaxMP  = new();
        private ComboBox cmbRES    = new(), cmbMaxRES = new();

        // ── Resultado ─────────────────────────────────────────────────────────
        private Label lblStatus = new();

        // Construtor sem instância (compatibilidade com código legado)
        public GlobalMemoryConfigForm() : this(null) { }

        // Construtor principal — recebe a instância que abriu o form
        public GlobalMemoryConfigForm(BotInstance? inst)
        {
            _inst           = inst;
            Text            = "Endereços Globais";
            Size            = new Size(520, 730);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(16, 16, 16);
            StartPosition   = FormStartPosition.Manual;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
            LoadCurrent();
        }

        void BuildUI()
        {
            // ── Título ────────────────────────────────────────────────────────
            var bar = new Panel { BackColor = Color.FromArgb(22, 22, 22), Dock = DockStyle.Top, Height = 40 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;

            // Stripe azul no topo
            bar.Controls.Add(new Panel { BackColor = Color.FromArgb(28, 100, 210), Dock = DockStyle.Top, Height = 3 });

            bar.Controls.Add(new Label
            {
                Text = "🔧  Endereços Globais de Memória",
                ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(12, 12), AutoSize = true
            });

            var btnX = new Button { Text = "✕", Size = new Size(40, 40), Location = new Point(Width - 40, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            btnX.FlatAppearance.BorderSize = 0;
            btnX.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            btnX.Click += (s, e) => Close();
            bar.Controls.Add(btnX);
            Controls.Add(bar);

            // Subtítulo
            Controls.Add(new Label
            {
                Text = "Cole o endereço hex do Cheat Engine e selecione o tipo. Valem para TODOS os bots.",
                ForeColor = Color.FromArgb(80, 80, 80), Font = new Font("Segoe UI", 7.5f),
                Location = new Point(14, 48), Size = new Size(490, 14)
            });

            // Cabeçalho das colunas
            Controls.Add(ColHdr("Campo",    14));
            Controls.Add(ColHdr("Endereço", 130));
            Controls.Add(ColHdr("Tipo CE",  368));

            int y = 78;

            // ── Check Map ─────────────────────────────────────────────────────
            AddMapRow(y); y += 46;

            // ── Nome do personagem ────────────────────────────────────────────
            AddNameRow(y); y += 46;

            // ── HP ────────────────────────────────────────────────────────────
            (txtHP,     cmbHP)     = AddRow("HP Atual",    y, Color.FromArgb(200, 60, 60),   MemValueType.Float); y += 46;
            (txtMaxHP,  cmbMaxHP)  = AddRow("HP Máximo",   y, Color.FromArgb(200, 60, 60),   MemValueType.Int2);  y += 46;

            // ── MP ────────────────────────────────────────────────────────────
            (txtMP,     cmbMP)     = AddRow("MP Atual",    y, Color.FromArgb(60, 120, 210),  MemValueType.Float); y += 46;
            (txtMaxMP,  cmbMaxMP)  = AddRow("MP Máximo",   y, Color.FromArgb(60, 120, 210),  MemValueType.Int2);  y += 46;

            // ── RES ───────────────────────────────────────────────────────────
            (txtRES,    cmbRES)    = AddRow("RES Atual",   y, Color.FromArgb(60, 190, 90),   MemValueType.Float); y += 46;
            (txtMaxRES, cmbMaxRES) = AddRow("RES Máximo",  y, Color.FromArgb(60, 190, 90),   MemValueType.Int2);  y += 46;

            // ── SOD ───────────────────────────────────────────────────────────
            AddSodRow("SOD Offset 1", ref txtSod1, y, Color.FromArgb(200, 120, 40)); y += 46;
            AddSodRow("SOD Offset 2", ref txtSod2, y, Color.FromArgb(200, 120, 40)); y += 46;

            // ── Status ────────────────────────────────────────────────────────
            lblStatus = new Label
            {
                Text = "", ForeColor = Color.FromArgb(80, 200, 80),
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(14, y + 4), Size = new Size(490, 18)
            };
            Controls.Add(lblStatus);

            // ── Botões ────────────────────────────────────────────────────────
            int by = y + 28;

            // Rótulo do botão Testar mostra o PID da instância que abriu o form
            string testarLabel = _inst != null
                ? $"▶  Testar (PID {_inst.Pid})"
                : "▶  Testar (1º bot)";

            var btnSalvar = MakeBtn("✔  Salvar",    Color.FromArgb(28, 100, 210), 14,  by);
            var btnTestar = MakeBtn(testarLabel,    Color.FromArgb(28, 110, 60),  270, by);
            btnSalvar.Click += OnSalvar;
            btnTestar.Click += OnTestar;
            Controls.Add(btnSalvar);
            Controls.Add(btnTestar);
        }

        // ── Linha de offset SOD (sem tipo CE — sempre byte) ───────────────────
        void AddSodRow(string label, ref TextBox target, int y, Color color)
        {
            Controls.Add(new Panel { BackColor = color, Location = new Point(0, y), Size = new Size(3, 38) });
            Controls.Add(new Label
            {
                Text = label, ForeColor = color,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(10, y + 11), Size = new Size(116, 18)
            });
            target = MakeTxt(y);
            Controls.Add(target);
            AddPasteBtn(348, y, target);
            Controls.Add(new Label
            {
                Text = "Byte (1)",
                ForeColor = Color.FromArgb(110, 80, 40),
                Font = new Font("Segoe UI", 8),
                Location = new Point(380, y + 11), AutoSize = true
            });
        }

        // ── Linha de nome do personagem ───────────────────────────────────────
        void AddNameRow(int y)
        {
            Controls.Add(new Panel { BackColor = Color.FromArgb(200, 160, 40), Location = new Point(0, y), Size = new Size(3, 38) });
            Controls.Add(new Label
            {
                Text = "Nome Char", ForeColor = Color.FromArgb(200, 160, 40),
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(10, y + 11), Size = new Size(116, 18)
            });

            txtName = MakeTxt(y);
            txtName.Text = $"0x{GlobalMemoryConfig.CHAR_NAME_OFFSET:X}";
            Controls.Add(txtName);
            AddPasteBtn(348, y, txtName);

            Controls.Add(new Label
            {
                Text = "String UTF-8",
                ForeColor = Color.FromArgb(110, 110, 60),
                Font = new Font("Segoe UI", 8),
                Location = new Point(380, y + 11), AutoSize = true
            });
        }

        // ── Linha de Check Map ────────────────────────────────────────────────
        void AddMapRow(int y)
        {
            Controls.Add(new Panel { BackColor = Color.FromArgb(80, 140, 200), Location = new Point(0, y), Size = new Size(3, 38) });
            Controls.Add(new Label
            {
                Text = "Check Map", ForeColor = Color.FromArgb(80, 140, 200),
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Location = new Point(10, y + 11), Size = new Size(116, 18)
            });

            txtMap = MakeTxt(y);
            txtMap.Text = $"0x{GlobalMemoryConfig.MAP_NAME_OFFSET:X}";
            Controls.Add(txtMap);
            AddPasteBtn(348, y, txtMap);

            Controls.Add(new Label
            {
                Text = "String UTF-8",
                ForeColor = Color.FromArgb(60, 110, 60),
                Font = new Font("Segoe UI", 8),
                Location = new Point(380, y + 11), AutoSize = true
            });
        }
        (TextBox, ComboBox) AddRow(string label, int y, Color accent, MemValueType def)
        {
            Controls.Add(new Panel { BackColor = accent, Location = new Point(0, y), Size = new Size(3, 38) });
            Controls.Add(new Label
            {
                Text = label, ForeColor = Color.FromArgb(190, 190, 190),
                Font = new Font("Segoe UI", 8),
                Location = new Point(10, y + 11), Size = new Size(116, 18)
            });

            var txt = MakeTxt(y);
            Controls.Add(txt);
            AddPasteBtn(348, y, txt);

            var cmb = new ComboBox
            {
                Location = new Point(380, y + 9), Size = new Size(122, 22),
                BackColor = Color.FromArgb(26, 26, 26),
                ForeColor = Color.FromArgb(190, 190, 80),
                Font = new Font("Segoe UI", 8),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat
            };
            cmb.Items.AddRange(new object[] { "Float", "2 Bytes", "4 Bytes" });
            cmb.SelectedIndex = def switch { MemValueType.Float => 0, MemValueType.Int2 => 1, _ => 2 };
            Controls.Add(cmb);

            return (txt, cmb);
        }

        TextBox MakeTxt(int y) => new TextBox
        {
            Location = new Point(130, y + 9), Size = new Size(210, 22),
            BackColor = Color.FromArgb(24, 24, 24),
            ForeColor = Color.FromArgb(80, 210, 80),
            Font = new Font("Consolas", 10),
            BorderStyle = BorderStyle.FixedSingle,
            Text = "0x00000000"
        };

        void AddPasteBtn(int x, int y, TextBox target)
        {
            var b = new Button
            {
                Text = "📋", Size = new Size(28, 22), Location = new Point(x, y + 9),
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(32, 32, 32),
                ForeColor = Color.White, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(48, 48, 48);
            b.Click += (s, e) => { var c = Clipboard.GetText().Trim(); if (!string.IsNullOrEmpty(c)) target.Text = c; };
            Controls.Add(b);
        }

        void LoadCurrent()
        {
            txtName.Text   = $"0x{GlobalMemoryConfig.CHAR_NAME_OFFSET:X}";
            txtMap.Text    = $"0x{GlobalMemoryConfig.MAP_NAME_OFFSET:X}";
            txtHP.Text     = $"0x{GlobalMemoryConfig.HP_OFFSET:X}";
            txtMaxHP.Text  = $"0x{GlobalMemoryConfig.MAX_HP_OFFSET:X}";
            txtMP.Text     = $"0x{GlobalMemoryConfig.MP_OFFSET:X}";
            txtMaxMP.Text  = $"0x{GlobalMemoryConfig.MAX_MP_OFFSET:X}";
            txtRES.Text    = $"0x{GlobalMemoryConfig.RES_OFFSET:X}";
            txtMaxRES.Text = $"0x{GlobalMemoryConfig.MAX_RES_OFFSET:X}";
            txtSod1.Text   = $"0x{GlobalMemoryConfig.SOD_OFFSET_1:X}";
            txtSod2.Text   = $"0x{GlobalMemoryConfig.SOD_OFFSET_2:X}";
            cmbHP.SelectedIndex     = Idx(GlobalMemoryConfig.HP_TYPE);
            cmbMaxHP.SelectedIndex  = Idx(GlobalMemoryConfig.MAX_HP_TYPE);
            cmbMP.SelectedIndex     = Idx(GlobalMemoryConfig.MP_TYPE);
            cmbMaxMP.SelectedIndex  = Idx(GlobalMemoryConfig.MAX_MP_TYPE);
            cmbRES.SelectedIndex    = Idx(GlobalMemoryConfig.RES_TYPE);
            cmbMaxRES.SelectedIndex = Idx(GlobalMemoryConfig.MAX_RES_TYPE);
        }

        void OnSalvar(object? s, EventArgs e)
        {
            try
            {
                // Salva os OFFSETS — endereços reais são recalculados pelo ResolveAddresses
                GlobalMemoryConfig.CHAR_NAME_OFFSET = ParseOffset(txtName.Text);
                GlobalMemoryConfig.MAP_NAME_OFFSET  = ParseOffset(txtMap.Text);
                GlobalMemoryConfig.HP_OFFSET        = ParseOffset(txtHP.Text);
                GlobalMemoryConfig.MAX_HP_OFFSET    = ParseOffset(txtMaxHP.Text);
                GlobalMemoryConfig.MP_OFFSET        = ParseOffset(txtMP.Text);
                GlobalMemoryConfig.MAX_MP_OFFSET    = ParseOffset(txtMaxMP.Text);
                GlobalMemoryConfig.RES_OFFSET       = ParseOffset(txtRES.Text);
                GlobalMemoryConfig.MAX_RES_OFFSET   = ParseOffset(txtMaxRES.Text);
                GlobalMemoryConfig.SOD_OFFSET_1     = ParseOffset(txtSod1.Text);
                GlobalMemoryConfig.SOD_OFFSET_2     = ParseOffset(txtSod2.Text);
                GlobalMemoryConfig.HP_TYPE          = ToType(cmbHP);
                GlobalMemoryConfig.MAX_HP_TYPE      = ToType(cmbMaxHP);
                GlobalMemoryConfig.MP_TYPE          = ToType(cmbMP);
                GlobalMemoryConfig.MAX_MP_TYPE      = ToType(cmbMaxMP);
                GlobalMemoryConfig.RES_TYPE         = ToType(cmbRES);
                GlobalMemoryConfig.MAX_RES_TYPE     = ToType(cmbMaxRES);

                // Os offsets estáticos já foram atualizados acima.
                // NÃO chamamos ResolveAddresses em loop — cada instância tem base diferente.
                // Os endereços absolutos são recalculados por InstanceMemory na hora da leitura
                // usando GlobalMemoryConfig.*_OFFSET + base do próprio processo.

                GlobalMemoryConfig.Save();
                lblStatus.ForeColor = Color.FromArgb(80, 200, 80);
                lblStatus.Text = "✔ Salvo! Todos os bots usam esses offsets.";
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.FromArgb(220, 70, 60);
                lblStatus.Text = "✖ Erro: " + ex.Message;
            }
        }

        void OnTestar(object? s, EventArgs e)
        {
            OnSalvar(s, e);
            try
            {
                // FIX: usa a instância que abriu o form.
                // Se veio do BotForm (com _inst), testa AQUELE PID.
                // Só cai no Instances[0] se aberto de um lugar sem instância.
                BotInstance? inst = _inst
                    ?? (BotManager.Instances.Count > 0 ? BotManager.Instances[0] : null);

                if (inst == null)
                {
                    lblStatus.ForeColor = Color.FromArgb(220, 70, 60);
                    lblStatus.Text = "Nenhum bot ativo.";
                    return;
                }

                inst.Memory.Detach();
                bool ok = inst.Memory.Attach();
                if (!ok)
                {
                    lblStatus.ForeColor = Color.FromArgb(220, 70, 60);
                    lblStatus.Text = $"✖ Não conectou ao PID {inst.Pid}. Rode como Administrador!";
                    return;
                }

                int hp     = inst.Memory.ReadHP();
                int maxHp  = inst.Memory.ReadMaxHP();
                int mp     = inst.Memory.ReadMP();
                int maxMp  = inst.Memory.ReadMaxMP();
                int res    = inst.Memory.ReadRES();
                int maxRes = inst.Memory.ReadMaxRES();

                // Lê o nome do mapa
                string mapName = "?";
                try { mapName = inst.Memory.ReadMapName(); }
                catch { }

                // Lê o nome do personagem
                string charName = "?";
                try { charName = inst.Memory.ReadCharName(); }
                catch { }

                if (hp == 0 && maxHp == 0)
                {
                    lblStatus.ForeColor = Color.FromArgb(220, 140, 0);
                    lblStatus.Text = $"⚠ PID {inst.Pid} ({charName}) — leu zeros, confira os endereços.";
                }
                else
                {
                    lblStatus.ForeColor = Color.FromArgb(80, 200, 80);
                    lblStatus.Text = $"✔ [{charName}] HP:{hp}/{maxHp}  MP:{mp}/{maxMp}  RES:{res}/{maxRes}  Mapa:{mapName}";
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.FromArgb(220, 70, 60);
                lblStatus.Text = "✖ " + ex.Message;
            }
        }

        static IntPtr Parse(string t) { t = t.Trim().ToUpper().Replace("0X", "").Replace(" ", ""); return new IntPtr(Convert.ToInt64(t, 16)); }
        static long ParseOffset(string t) { t = t.Trim().ToUpper().Replace("0X", "").Replace(" ", ""); return Convert.ToInt64(t, 16); }
        static MemValueType ToType(ComboBox c) => c.SelectedIndex switch { 0 => MemValueType.Float, 1 => MemValueType.Int2, _ => MemValueType.Int4 };
        static int Idx(MemValueType t) => t switch { MemValueType.Float => 0, MemValueType.Int2 => 1, _ => 2 };

        Label ColHdr(string t, int x) => new Label { Text = t, ForeColor = Color.FromArgb(70, 70, 70), Font = new Font("Segoe UI", 7, FontStyle.Bold), Location = new Point(x, 64), AutoSize = true };
        Button MakeBtn(string t, Color c, int x, int y) { var b = new Button { Text = t, Size = new Size(238, 34), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(Color.FromArgb(45, 45, 45), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }
}
