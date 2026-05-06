using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

namespace AutoBot
{
    /// <summary>
    /// Memory Explorer completo — equivalente ao Cheat Engine.
    /// Funcionalidades: Scan/Refine, Write, Freeze, Hex View,
    /// Pointer Scan, Histórico, Exportar/Importar endereços.
    /// Abre via CTRL+ALT+INSERT → botão "🔍 Explorer" no BotForm.
    /// </summary>
    public class MemoryExplorerForm : Form
    {
        // ── Win32 ─────────────────────────────────────────────────────────────
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory (IntPtr h, IntPtr addr, byte[] buf, int sz, out int r);
        [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int sz, out int r);

        // ── Fonte de memória ──────────────────────────────────────────────────
        private InstanceMemory? _instMem;
        private IntPtr ActiveHandle => _instMem?.GetHandle() ?? MemoryReader.GetHandle();
        private bool   IsConnected  => _instMem?.IsAttached  ?? MemoryReader.IsAttached;

        private IntPtr KnownHP     => GlobalMemoryConfig.HP_ADDRESS      != IntPtr.Zero ? GlobalMemoryConfig.HP_ADDRESS      : MemoryReader.HP_ADDRESS;
        private IntPtr KnownMaxHP  => GlobalMemoryConfig.MAX_HP_ADDRESS  != IntPtr.Zero ? GlobalMemoryConfig.MAX_HP_ADDRESS  : MemoryReader.MAX_HP_ADDRESS;
        private IntPtr KnownMP     => GlobalMemoryConfig.MP_ADDRESS      != IntPtr.Zero ? GlobalMemoryConfig.MP_ADDRESS      : MemoryReader.MP_ADDRESS;
        private IntPtr KnownMaxMP  => GlobalMemoryConfig.MAX_MP_ADDRESS  != IntPtr.Zero ? GlobalMemoryConfig.MAX_MP_ADDRESS  : MemoryReader.MAX_MP_ADDRESS;
        private IntPtr KnownRES    => GlobalMemoryConfig.RES_ADDRESS     != IntPtr.Zero ? GlobalMemoryConfig.RES_ADDRESS     : MemoryReader.RES_ADDRESS;
        private IntPtr KnownMaxRES => GlobalMemoryConfig.MAX_RES_ADDRESS != IntPtr.Zero ? GlobalMemoryConfig.MAX_RES_ADDRESS : MemoryReader.MAX_RES_ADDRESS;

        // ── Estado interno ────────────────────────────────────────────────────
        private IntPtr _markedX  = IntPtr.Zero;
        private IntPtr _markedY  = IntPtr.Zero;
        private Dictionary<IntPtr, byte[]> _snapshot     = new();
        private HashSet<IntPtr>            _changed      = new();
        private List<IntPtr>               _lastResults  = new();   // resultados do scan anterior (para Refine)
        private bool                       _hasFirstScan = false;

        // Freeze: endereço → (tipo, valor raw bytes)
        private Dictionary<IntPtr, (int typeIdx, byte[] value)> _frozen = new();
        private System.Windows.Forms.Timer _freezeTimer   = new() { Interval = 200 };
        private System.Windows.Forms.Timer _refreshTimer  = new() { Interval = 600  };

        // Histórico de scans salvos
        private List<ScanSession> _history = new();

        // Controles ──────────────────────────────────────────────────────────
        private TextBox       txtBase    = new();
        private TextBox       txtVal     = new();
        private TextBox       txtVal2    = new();
        private ComboBox      cmbType    = new();
        private ComboBox      cmbMode    = new();
        private NumericUpDown nudRange   = new();
        private DataGridView  grid       = new();
        private DataGridView  gridFreeze = new();
        private Label         lblStatus  = new();
        private Label         lblXY      = new();
        private Label         lblFound   = new();
        private Button        btnAutoRef = new();
        private Button        btnRefine  = new();
        private Button        btnReset   = new();
        private TabControl    tabs       = new();

        // ── Construtores ──────────────────────────────────────────────────────
        public MemoryExplorerForm(InstanceMemory instanceMemory) { _instMem = instanceMemory; InitForm(); }
        public MemoryExplorerForm()                              { _instMem = null;            InitForm(); }

        // ═════════════════════════════════════════════════════════════════════
        // INIT
        // ═════════════════════════════════════════════════════════════════════
        private void InitForm()
        {
            Text            = "Memory Explorer";
            Size            = new Size(960, 780);
            FormBorderStyle = FormBorderStyle.None;
            BackColor       = Color.FromArgb(12, 12, 18);
            StartPosition   = FormStartPosition.Manual;
            TopMost         = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUI();
            if (KnownHP != IntPtr.Zero)
                txtBase.Text = $"0x{KnownHP.ToInt64():X8}";

            _freezeTimer.Tick  += FreezeTick;
            _freezeTimer.Start();
            _refreshTimer.Tick += (s, e) => DoScan();
        }

        // ═════════════════════════════════════════════════════════════════════
        // BUILD UI
        // ═════════════════════════════════════════════════════════════════════
        void BuildUI()
        {
            // ── Barra de título (drag) ────────────────────────────────────────
            var bar = new Panel { BackColor = Color.FromArgb(18, 18, 26), Dock = DockStyle.Top, Height = 40 };
            bool drag = false; Point dp = Point.Empty;
            bar.MouseDown += (s, e) => { drag = true; dp = e.Location; };
            bar.MouseMove += (s, e) => { if (drag) Location = new Point(Location.X + e.X - dp.X, Location.Y + e.Y - dp.Y); };
            bar.MouseUp   += (s, e) => drag = false;
            bar.Controls.Add(new Panel { BackColor = Color.FromArgb(28, 100, 210), Dock = DockStyle.Top, Height = 3 });
            bar.Controls.Add(new Label
            {
                Text = "🔍  Memory Explorer  —  Full Edition",
                ForeColor = Color.FromArgb(90, 190, 255), Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(12, 12), AutoSize = true
            });
            var bx = new Button { Text = "✕", Size = new Size(40, 40), Location = new Point(Width - 40, 0), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            bx.FlatAppearance.BorderSize = 0;
            bx.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            bx.Click += (s, e) => { _refreshTimer.Stop(); _freezeTimer.Stop(); Close(); };
            bar.Controls.Add(bx);
            Controls.Add(bar);

            // ── Painel de controles (topo) ───────────────────────────────────
            var top = new Panel { BackColor = Color.FromArgb(15, 15, 22), Location = new Point(0, 40), Size = new Size(960, 100) };
            Controls.Add(top);

            // Linha 1
            int y = 6;
            AddLblTo(top, "Base:", 10, y);
            txtBase = MakeTxt(52, y, 170, Color.FromArgb(80, 210, 80), "0x00000000");
            top.Controls.Add(txtBase);
            var bpaste = SmBtn("📋", 228, y);
            bpaste.Click += (s, e) => { var c = Clipboard.GetText().Trim(); if (!string.IsNullOrEmpty(c)) txtBase.Text = c; };
            top.Controls.Add(bpaste);

            AddLblTo(top, "Range:", 266, y);
            nudRange = new NumericUpDown
            {
                Location = new Point(314, y), Size = new Size(80, 22),
                BackColor = Color.FromArgb(22, 22, 32), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9), Minimum = 64, Maximum = 65536, Value = 512,
                BorderStyle = BorderStyle.FixedSingle
            };
            top.Controls.Add(nudRange);
            AddLblTo(top, "bytes", 400, y);

            AddLblTo(top, "Tipo:", 460, y);
            cmbType = MakeCmb(500, y, 120);
            cmbType.Items.AddRange(new object[] { "Byte", "2 Bytes", "4 Bytes", "8 Bytes", "Float", "Double", "Todos" });
            cmbType.SelectedIndex = 4;
            cmbType.SelectedIndexChanged += (s, e) => UpdateVisibility();
            top.Controls.Add(cmbType);

            AddLblTo(top, "Modo:", 630, y);
            cmbMode = MakeCmb(672, y, 180);
            cmbMode.Items.AddRange(new object[]
            {
                "Valor exato", "Maior que...", "Menor que...", "Entre valores...",
                "Valor desconhecido", "Aumentou", "Diminuiu",
                "Mudou", "Não mudou", "Ignorar"
            });
            cmbMode.SelectedIndex = 0;
            cmbMode.SelectedIndexChanged += (s, e) => UpdateVisibility();
            top.Controls.Add(cmbMode);

            // Linha 2
            y = 34;
            AddLblTo(top, "Valor:", 10, y);
            txtVal = MakeTxt(52, y, 120, Color.White, "");
            top.Controls.Add(txtVal);
            AddLblTo(top, "até:", 180, y);
            txtVal2 = MakeTxt(208, y, 90, Color.White, "");
            txtVal2.Visible = false;
            top.Controls.Add(txtVal2);

            // Linha 3: Botões
            y = 62;
            var btnScan = ActBtn("▶ Escanear",         Color.FromArgb(28, 100, 210), 10,  y, 120);
            btnRefine   = ActBtn("🔎 Refinar",          Color.FromArgb(70,  90,  30), 136, y, 110);
            btnReset    = ActBtn("✖ Resetar Scan",      Color.FromArgb(90,  28,  28), 252, y, 120);
            btnAutoRef  = ActBtn("🔄 Auto: OFF",         Color.FromArgb(38,  38,  58), 378, y, 110);
            var btnSnap = ActBtn("📸 Snapshot",          Color.FromArgb(70,  50, 130), 494, y, 110);
            var btnExp  = ActBtn("💾 Exportar X/Y",      Color.FromArgb(26, 100,  50), 610, y, 130);
            var btnFill = ActBtn("🔧 Glob. Config",      Color.FromArgb(28,  60, 120), 746, y, 130);

            btnRefine.Enabled = false;

            btnScan.Click   += (s, e) => DoScan();
            btnRefine.Click += (s, e) => DoRefine();
            btnReset.Click  += (s, e) => ResetScan();
            btnAutoRef.Click += (s, e) =>
            {
                _refreshTimer.Enabled = !_refreshTimer.Enabled;
                btnAutoRef.Text       = _refreshTimer.Enabled ? "⏹ Auto: ON"  : "🔄 Auto: OFF";
                btnAutoRef.BackColor  = _refreshTimer.Enabled ? Color.FromArgb(28, 100, 55) : Color.FromArgb(38, 38, 58);
            };
            btnSnap.Click += (s, e) => TakeSnapshot();
            btnExp.Click  += OnExport;
            btnFill.Click += OnFillGlobal;

            top.Controls.AddRange(new Control[] { btnScan, btnRefine, btnReset, btnAutoRef, btnSnap, btnExp, btnFill });

            lblFound  = new Label { Text = "Found: 0", ForeColor = Color.FromArgb(80, 210, 80), Font = new Font("Consolas", 9, FontStyle.Bold), Location = new Point(880, y + 6), AutoSize = true };
            lblStatus = new Label { Text = "",          ForeColor = Color.FromArgb(210, 170, 50), Font = new Font("Segoe UI", 8), Location = new Point(880, y + 22), Size = new Size(70, 16) };
            top.Controls.Add(lblFound);
            top.Controls.Add(lblStatus);

            // ── Tabs ──────────────────────────────────────────────────────────
            tabs = new TabControl
            {
                Location = new Point(0, 140), Size = new Size(960, 590),
                BackColor = Color.FromArgb(14, 14, 22), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9)
            };
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.DrawItem += DrawTab;
            Controls.Add(tabs);

            tabs.TabPages.Add(BuildScanTab());
            tabs.TabPages.Add(BuildFreezeTab());
            tabs.TabPages.Add(BuildHexTab());
            tabs.TabPages.Add(BuildPointerTab());
            tabs.TabPages.Add(BuildHistoryTab());

            // ── Rodapé ────────────────────────────────────────────────────────
            var foot = new Panel { BackColor = Color.FromArgb(14, 22, 14), Location = new Point(0, 730), Size = new Size(960, 50) };
            lblXY = new Label
            {
                Text = "Marque POS X e POS Y → clique Exportar para habilitar distância real no Auto Attack.",
                ForeColor = Color.FromArgb(80, 190, 80), Font = new Font("Segoe UI", 7.5f),
                Location = new Point(8, 16), Size = new Size(940, 15)
            };
            foot.Controls.Add(lblXY);
            Controls.Add(foot);

            UpdateVisibility();
        }

        void DrawTab(object? s, DrawItemEventArgs e)
        {
            string[] names = { "🔍 Scan", "❄ Freeze", "🔢 Hex View", "🔗 Pointer", "📋 Histórico" };
            e.Graphics.FillRectangle(new SolidBrush(e.Index == tabs.SelectedIndex ? Color.FromArgb(22, 80, 160) : Color.FromArgb(18, 18, 28)), e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Index < names.Length ? names[e.Index] : "", new Font("Segoe UI", 9), e.Bounds, Color.White);
        }

        // ── TAB: SCAN ─────────────────────────────────────────────────────────
        TabPage BuildScanTab()
        {
            var tp = new TabPage { BackColor = Color.FromArgb(14, 14, 22), Text = "Scan" };

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(14, 14, 22),
                GridColor       = Color.FromArgb(28, 28, 42),
                BorderStyle     = BorderStyle.None,
                RowHeadersVisible     = false,
                AllowUserToAddRows    = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Consolas", 8),
                ColumnHeadersHeight = 24,
                RowTemplate = { Height = 20 }
            };
            StyleGrid(grid);

            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cOff",  HeaderText = "Offset",   Width = 60,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cAddr", HeaderText = "Endereço", Width = 110, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cBy",   HeaderText = "Byte",     Width = 46,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c2B",   HeaderText = "2 Bytes",  Width = 62,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c4B",   HeaderText = "4 Bytes",  Width = 74,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "c8B",   HeaderText = "8 Bytes",  Width = 84,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cFl",   HeaderText = "Float",    Width = 80,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cDb",   HeaderText = "Double",   Width = 80,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cHex",  HeaderText = "Hex",      Width = 70,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "cTag",  HeaderText = "Tag",      Width = 76,  ReadOnly = true });
            grid.Columns.Add(new DataGridViewButtonColumn  { Name = "cMk",   HeaderText = "Marcar",   Width = 68  });
            grid.Columns.Add(new DataGridViewButtonColumn  { Name = "cWr",   HeaderText = "Escrever", Width = 68  });
            grid.Columns.Add(new DataGridViewButtonColumn  { Name = "cFr",   HeaderText = "Freeze",   Width = 68  });

            grid.CellClick      += OnCellClick;
            grid.CellFormatting += OnCellFormat;
            tp.Controls.Add(grid);
            return tp;
        }

        // ── TAB: FREEZE ───────────────────────────────────────────────────────
        TabPage BuildFreezeTab()
        {
            var tp = new TabPage { BackColor = Color.FromArgb(14, 14, 22), Text = "Freeze" };

            gridFreeze = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(14, 14, 22),
                GridColor       = Color.FromArgb(28, 28, 42),
                BorderStyle     = BorderStyle.None,
                RowHeadersVisible     = false,
                AllowUserToAddRows    = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Consolas", 8),
                ColumnHeadersHeight = 24,
                RowTemplate = { Height = 22 }
            };
            StyleGrid(gridFreeze);

            gridFreeze.Columns.Add(new DataGridViewTextBoxColumn { Name = "fAddr",  HeaderText = "Endereço", Width = 110, ReadOnly = true });
            gridFreeze.Columns.Add(new DataGridViewTextBoxColumn { Name = "fType",  HeaderText = "Tipo",     Width = 70,  ReadOnly = true });
            gridFreeze.Columns.Add(new DataGridViewTextBoxColumn { Name = "fVal",   HeaderText = "Valor",    Width = 120, ReadOnly = true });
            gridFreeze.Columns.Add(new DataGridViewTextBoxColumn { Name = "fTag",   HeaderText = "Tag",      Width = 90,  ReadOnly = true });
            gridFreeze.Columns.Add(new DataGridViewButtonColumn  { Name = "fDel",   HeaderText = "Remover",  Width = 80  });

            gridFreeze.CellClick += OnFreezeCellClick;

            var btnClearAll = ActBtn("❌ Remover Todos", Color.FromArgb(90, 28, 28), 10, 10, 140);
            btnClearAll.Click += (s, e) => { _frozen.Clear(); RefreshFreezeGrid(); lblStatus.Text = "Freeze limpo."; };

            var pnl = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Color.FromArgb(18, 18, 28) };
            pnl.Controls.Add(btnClearAll);
            tp.Controls.Add(gridFreeze);
            tp.Controls.Add(pnl);
            return tp;
        }

        // ── TAB: HEX VIEW ─────────────────────────────────────────────────────
        TabPage BuildHexTab()
        {
            var tp = new TabPage { BackColor = Color.FromArgb(14, 14, 22), Text = "Hex" };

            var txtAddr = MakeTxt(8, 8, 170, Color.FromArgb(80, 210, 80), "0x00000000");
            var nudHexRange = new NumericUpDown { Location = new Point(188, 8), Size = new Size(80, 22), Minimum = 64, Maximum = 4096, Value = 256, BackColor = Color.FromArgb(22, 22, 32), ForeColor = Color.White, Font = new Font("Segoe UI", 9), BorderStyle = BorderStyle.FixedSingle };
            var btnRead = ActBtn("🔍 Ler", Color.FromArgb(28, 60, 120), 278, 6, 80);

            var rtb = new RichTextBox
            {
                Location = new Point(8, 36), Size = new Size(940, 520),
                BackColor = Color.FromArgb(12, 12, 20), ForeColor = Color.FromArgb(180, 210, 180),
                Font = new Font("Consolas", 9), ReadOnly = true, BorderStyle = BorderStyle.None,
                ScrollBars = RichTextBoxScrollBars.Both
            };

            btnRead.Click += (s, e) =>
            {
                if (!IsConnected) return;
                try
                {
                    IntPtr ba = ParseAddr(txtAddr.Text);
                    int range = (int)nudHexRange.Value;
                    var buf = new byte[range];
                    ReadProcessMemory(ActiveHandle, ba, buf, range, out int read);
                    rtb.Text = BuildHexDump(ba, buf, read);
                }
                catch { rtb.Text = "Endereço inválido."; }
            };

            tp.Controls.Add(txtAddr);
            tp.Controls.Add(nudHexRange);
            tp.Controls.Add(btnRead);
            tp.Controls.Add(rtb);
            return tp;
        }

        // ── TAB: POINTER SCAN ─────────────────────────────────────────────────
        TabPage BuildPointerTab()
        {
            var tp = new TabPage { BackColor = Color.FromArgb(14, 14, 22), Text = "Pointer" };

            var lblInfo = new Label
            {
                Text = "Pointer Scan: encontra ponteiros que apontam para o endereço alvo.",
                ForeColor = Color.FromArgb(130, 130, 130), Font = new Font("Segoe UI", 8),
                Location = new Point(8, 8), Size = new Size(700, 16)
            };
            var txtTarget   = MakeTxt(8, 30, 170, Color.FromArgb(80, 210, 80), "0x00000000");
            var nudMaxLevel = new NumericUpDown { Location = new Point(190, 30), Size = new Size(60, 22), Minimum = 1, Maximum = 4, Value = 2, BackColor = Color.FromArgb(22, 22, 32), ForeColor = Color.White, Font = new Font("Segoe UI", 9), BorderStyle = BorderStyle.FixedSingle };
            AddLblTo(tp, "Níveis:", 258, 30);
            var nudOffset   = new NumericUpDown { Location = new Point(310, 30), Size = new Size(80, 22), Minimum = 0, Maximum = 512, Value = 0, Increment = 4, BackColor = Color.FromArgb(22, 22, 32), ForeColor = Color.White, Font = new Font("Segoe UI", 9), BorderStyle = BorderStyle.FixedSingle };
            AddLblTo(tp, "Offset max:", 398, 30);

            var btnPS   = ActBtn("🔗 Scan Ponteiros", Color.FromArgb(28, 80, 160), 500, 28, 150);
            var lblProg = new Label { Text = "", ForeColor = Color.FromArgb(210, 170, 50), Font = new Font("Segoe UI", 8), Location = new Point(660, 34), AutoSize = true };

            var gridPtr = new DataGridView
            {
                Location = new Point(8, 60), Size = new Size(940, 460),
                BackgroundColor = Color.FromArgb(14, 14, 22), GridColor = Color.FromArgb(28, 28, 42),
                BorderStyle = BorderStyle.None, RowHeadersVisible = false,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Consolas", 8), ColumnHeadersHeight = 24,
                RowTemplate = { Height = 20 }
            };
            StyleGrid(gridPtr);
            gridPtr.Columns.Add(new DataGridViewTextBoxColumn { Name = "pBase", HeaderText = "Base",     Width = 110, ReadOnly = true });
            gridPtr.Columns.Add(new DataGridViewTextBoxColumn { Name = "pOff",  HeaderText = "Offsets",  Width = 300, ReadOnly = true });
            gridPtr.Columns.Add(new DataGridViewTextBoxColumn { Name = "pFVal", HeaderText = "Float",    Width = 100, ReadOnly = true });
            gridPtr.Columns.Add(new DataGridViewTextBoxColumn { Name = "pFinal",HeaderText = "Endereço", Width = 110, ReadOnly = true });

            btnPS.Click += (s, e) =>
            {
                if (!IsConnected) { lblProg.Text = "Não conectado"; return; }
                try
                {
                    IntPtr target = ParseAddr(txtTarget.Text);
                    int maxOff    = (int)nudOffset.Value;
                    int levels    = (int)nudMaxLevel.Value;
                    lblProg.Text = "Escaneando...";
                    gridPtr.Rows.Clear();

                    // Scan rápido de 1 nível
                    IntPtr ba; try { ba = IntPtr.Subtract(ParseAddr(txtBase.Text), 128); } catch { lblProg.Text = "Base inválida"; return; }
                    int range = (int)nudRange.Value;
                    var buf = new byte[range];
                    ReadProcessMemory(ActiveHandle, ba, buf, range, out int read);

                    int found = 0;
                    for (int i = 0; i <= read - 4; i += 4)
                    {
                        IntPtr ptr = IntPtr.Add(ba, i);
                        long pval = BitConverter.ToInt32(buf, i); // 32-bit pointer
                        for (int off = 0; off <= maxOff; off += 4)
                        {
                            if (pval + off == target.ToInt64())
                            {
                                float fv = ReadFloat(ptr);
                                gridPtr.Rows.Add($"0x{ptr.ToInt64():X8}", $"+{off}", badFloat(fv) ? "---" : $"{fv:F3}", $"0x{target.ToInt64():X8}");
                                found++;
                                if (found >= 200) goto done;
                                break;
                            }
                        }
                    }
                    done:
                    lblProg.Text = $"Encontrado: {found}";
                }
                catch { lblProg.Text = "Erro no scan."; }
            };

            tp.Controls.AddRange(new Control[] { lblInfo, txtTarget, nudMaxLevel, nudOffset, btnPS, lblProg, gridPtr });
            AddLblTo(tp, "Alvo:", 192, 30);
            return tp;
        }

        // ── TAB: HISTÓRICO ───────────────────────────────────────────────────
        TabPage BuildHistoryTab()
        {
            var tp = new TabPage { BackColor = Color.FromArgb(14, 14, 22), Text = "Histórico" };

            var lstHist = new ListBox
            {
                Location = new Point(8, 8), Size = new Size(280, 480),
                BackColor = Color.FromArgb(18, 18, 28), ForeColor = Color.White,
                Font = new Font("Consolas", 8), BorderStyle = BorderStyle.FixedSingle
            };

            var rtbDetail = new RichTextBox
            {
                Location = new Point(296, 8), Size = new Size(650, 480),
                BackColor = Color.FromArgb(12, 12, 20), ForeColor = Color.FromArgb(190, 210, 190),
                Font = new Font("Consolas", 8), ReadOnly = true, BorderStyle = BorderStyle.None
            };

            var btnSave = ActBtn("💾 Salvar Scan Atual", Color.FromArgb(28, 80, 40), 8, 500, 150);
            var btnLoad = ActBtn("📂 Restaurar Seleção", Color.FromArgb(28, 60, 120), 164, 500, 150);
            var btnExp2 = ActBtn("📤 Exportar JSON", Color.FromArgb(60, 60, 28), 320, 500, 130);
            var btnImp  = ActBtn("📥 Importar JSON", Color.FromArgb(60, 40, 80),  456, 500, 130);
            var btnDel  = ActBtn("🗑 Excluir",       Color.FromArgb(90, 28, 28),   592, 500, 80);

            btnSave.Click += (s, e) =>
            {
                if (_lastResults.Count == 0) { lblStatus.Text = "Nenhum resultado para salvar."; return; }
                var name = $"Scan {DateTime.Now:HH:mm:ss}  [{_lastResults.Count} endereços]";
                _history.Add(new ScanSession { Name = name, Addresses = new List<IntPtr>(_lastResults) });
                lstHist.Items.Add(name);
                lblStatus.Text = "Sessão salva.";
            };

            lstHist.SelectedIndexChanged += (s, e) =>
            {
                int i = lstHist.SelectedIndex;
                if (i < 0 || i >= _history.Count) return;
                var sb = new StringBuilder();
                sb.AppendLine(_history[i].Name);
                sb.AppendLine(new string('─', 50));
                foreach (var a in _history[i].Addresses)
                {
                    float f = ReadFloat(a);
                    sb.AppendLine($"0x{a.ToInt64():X8}  float={( badFloat(f) ? "---" : $"{f:F3}" )}  tag={GetTag(a)}");
                }
                rtbDetail.Text = sb.ToString();
            };

            btnLoad.Click += (s, e) =>
            {
                int i = lstHist.SelectedIndex;
                if (i < 0 || i >= _history.Count) return;
                _lastResults = new List<IntPtr>(_history[i].Addresses);
                _hasFirstScan = true;
                btnRefine.Enabled = true;
                DoScanFromList(_lastResults);
                lblStatus.Text = "Sessão restaurada.";
            };

            btnDel.Click += (s, e) =>
            {
                int i = lstHist.SelectedIndex;
                if (i < 0 || i >= _history.Count) return;
                _history.RemoveAt(i);
                lstHist.Items.RemoveAt(i);
            };

            btnExp2.Click += (s, e) =>
            {
                var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "memory_addresses.json" };
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var data = _lastResults.Select(a => $"0x{a.ToInt64():X8}").ToList();
                File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
                lblStatus.Text = "Exportado.";
            };

            btnImp.Click += (s, e) =>
            {
                var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var list = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(dlg.FileName))!;
                    _lastResults = list.Select(x => ParseAddr(x)).ToList();
                    _hasFirstScan = true;
                    btnRefine.Enabled = true;
                    DoScanFromList(_lastResults);
                    lblStatus.Text = $"Importado: {_lastResults.Count} endereços.";
                }
                catch { lblStatus.Text = "Erro ao importar."; }
            };

            tp.Controls.AddRange(new Control[] { lstHist, rtbDetail, btnSave, btnLoad, btnExp2, btnImp, btnDel });
            return tp;
        }

        // ═════════════════════════════════════════════════════════════════════
        // SCAN
        // ═════════════════════════════════════════════════════════════════════
        void DoScan()
        {
            if (!IsConnected) { TryAttach(); return; }

            IntPtr ba;
            try { ba = IntPtr.Subtract(ParseAddr(txtBase.Text), 128); }
            catch { lblStatus.Text = "✖ Endereço inválido"; return; }

            int range = (int)nudRange.Value;
            var buf = new byte[range];
            ReadProcessMemory(ActiveHandle, ba, buf, range, out int read);
            if (read < 4) { lblStatus.Text = "✖ Falha na leitura"; return; }

            int typeIdx = cmbType.SelectedIndex;
            int modeIdx = cmbMode.SelectedIndex;
            ParseValues(out double dv1, out double dv2);

            _changed.Clear();
            var matched = new List<IntPtr>();

            for (int i = 0; i <= read - 4; i += 4)
            {
                IntPtr addr = IntPtr.Add(ba, i);
                bool chg = CheckChanged(addr, buf, i);
                if (Matches(modeIdx, typeIdx, dv1, dv2, buf, i, addr, chg))
                    matched.Add(addr);
            }

            _lastResults  = matched;
            _hasFirstScan = true;
            btnRefine.Enabled = true;

            PopulateGrid(matched, buf, ba, read);
        }

        void DoRefine()
        {
            if (!_hasFirstScan || _lastResults.Count == 0) return;
            if (!IsConnected) { TryAttach(); return; }

            int typeIdx = cmbType.SelectedIndex;
            int modeIdx = cmbMode.SelectedIndex;
            ParseValues(out double dv1, out double dv2);

            // Lê blocos menores em volta dos candidatos
            var refined = new List<IntPtr>();
            foreach (var addr in _lastResults)
            {
                var buf4 = new byte[8];
                ReadProcessMemory(ActiveHandle, addr, buf4, 8, out int r);
                if (r < 4) continue;
                bool chg = CheckChanged(addr, buf4, 0);
                if (Matches(modeIdx, typeIdx, dv1, dv2, buf4, 0, addr, chg))
                    refined.Add(addr);
            }

            _lastResults = refined;

            // Lê buffer para exibição
            IntPtr ba; try { ba = IntPtr.Subtract(ParseAddr(txtBase.Text), 128); } catch { return; }
            int range = (int)nudRange.Value;
            var mainBuf = new byte[range];
            ReadProcessMemory(ActiveHandle, ba, mainBuf, range, out int read);
            PopulateGrid(refined, mainBuf, ba, read);
            lblStatus.Text = $"✔ Refine → {refined.Count} restantes";
        }

        void ResetScan()
        {
            _lastResults.Clear();
            _snapshot.Clear();
            _changed.Clear();
            _hasFirstScan = false;
            btnRefine.Enabled = false;
            grid.Rows.Clear();
            lblFound.Text  = "Found: 0";
            lblStatus.Text = "Scan resetado.";
        }

        void DoScanFromList(List<IntPtr> addrs)
        {
            IntPtr ba; try { ba = IntPtr.Subtract(ParseAddr(txtBase.Text), 128); } catch { return; }
            int range = (int)nudRange.Value;
            var buf = new byte[range];
            ReadProcessMemory(ActiveHandle, ba, buf, range, out int read);
            PopulateGrid(addrs, buf, ba, read);
        }

        void PopulateGrid(List<IntPtr> matched, byte[] buf, IntPtr ba, int read)
        {
            lblFound.Text = $"Found: {matched.Count}";
            int show = Math.Min(matched.Count, 500);

            grid.SuspendLayout();
            while (grid.Rows.Count < show) grid.Rows.Add();
            while (grid.Rows.Count > show && grid.Rows.Count > 0) grid.Rows.RemoveAt(grid.Rows.Count - 1);

            for (int ri = 0; ri < show; ri++)
            {
                IntPtr addr = matched[ri];
                long diff   = addr.ToInt64() - ba.ToInt64();
                int  bidx   = (int)Math.Max(0, Math.Min(diff, read - 4));

                byte   bv  = buf[bidx];
                short  s2  = BitConverter.ToInt16(buf, bidx);
                int    i4  = BitConverter.ToInt32(buf, bidx);
                long   i8  = bidx + 4 <= read - 4 ? BitConverter.ToInt64(buf, bidx) : 0;
                float  fv  = BitConverter.ToSingle(buf, bidx);
                double ddv = bidx + 4 <= read - 4 ? BitConverter.ToDouble(buf, bidx) : 0;
                bool   bF  = badFloat(fv);
                bool   bD  = double.IsNaN(ddv) || double.IsInfinity(ddv) || Math.Abs(ddv) > 9_999_999;

                bool isFrozen = _frozen.ContainsKey(addr);

                var row = grid.Rows[ri];
                row.Cells["cOff"].Value  = diff >= 0 ? $"+{diff - 128}" : $"{diff - 128}";
                row.Cells["cAddr"].Value = $"0x{addr.ToInt64():X8}";
                row.Cells["cBy"].Value   = bv.ToString();
                row.Cells["c2B"].Value   = s2.ToString();
                row.Cells["c4B"].Value   = i4.ToString();
                row.Cells["c8B"].Value   = i8.ToString();
                row.Cells["cFl"].Value   = bF ? "---" : $"{fv:F3}";
                row.Cells["cDb"].Value   = bD ? "---" : $"{ddv:F3}";
                row.Cells["cHex"].Value  = $"{i4:X8}";
                row.Cells["cTag"].Value  = GetTag(addr);
                row.Cells["cMk"].Value   = addr == _markedX ? "✅ X" : addr == _markedY ? "✅ Y" : "Marcar";
                row.Cells["cWr"].Value   = "✏ Editar";
                row.Cells["cFr"].Value   = isFrozen ? "❄ ON" : "Freeze";
                row.Tag = addr;
            }
            grid.ResumeLayout();
        }

        // ═════════════════════════════════════════════════════════════════════
        // SNAPSHOT / AUTO-REFRESH
        // ═════════════════════════════════════════════════════════════════════
        void TakeSnapshot()
        {
            if (!IsConnected) return;
            IntPtr ba; try { ba = IntPtr.Subtract(ParseAddr(txtBase.Text), 128); } catch { return; }
            int range = (int)nudRange.Value;
            var buf = new byte[range];
            ReadProcessMemory(ActiveHandle, ba, buf, range, out int read);
            _snapshot.Clear();
            for (int i = 0; i <= read - 4; i += 4)
            {
                var cell = new byte[8];
                Array.Copy(buf, i, cell, 0, Math.Min(8, read - i));
                _snapshot[IntPtr.Add(ba, i)] = cell;
            }
            lblStatus.Text = $"✔ Snapshot: {read} bytes";
        }

        bool CheckChanged(IntPtr addr, byte[] buf, int i)
        {
            if (!_snapshot.TryGetValue(addr, out byte[]? prev) || prev == null) return false;
            bool chg = prev[0] != buf[i] || prev[1] != buf[i + 1] || prev[2] != buf[i + 2] || prev[3] != buf[i + 3];
            if (chg) _changed.Add(addr);
            return chg;
        }

        // ═════════════════════════════════════════════════════════════════════
        // WRITE TO MEMORY
        // ═════════════════════════════════════════════════════════════════════
        void WriteToMemory(IntPtr addr, int typeIdx)
        {
            string? input = Microsoft.VisualBasic.Interaction.InputBox(
                $"Novo valor para 0x{addr.ToInt64():X8}:", "Escrever na Memória", "");
            if (string.IsNullOrEmpty(input)) return;
            if (!double.TryParse(input.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out double v)) return;

            byte[] data = typeIdx switch
            {
                0 => new[] { (byte)v },
                1 => BitConverter.GetBytes((short)v),
                2 => BitConverter.GetBytes((int)v),
                3 => BitConverter.GetBytes((long)v),
                4 => BitConverter.GetBytes((float)v),
                5 => BitConverter.GetBytes(v),
                _ => BitConverter.GetBytes((float)v)
            };

            WriteProcessMemory(ActiveHandle, addr, data, data.Length, out _);
            lblStatus.Text = $"✔ Escrito em 0x{addr.ToInt64():X8}";
        }

        // ═════════════════════════════════════════════════════════════════════
        // FREEZE
        // ═════════════════════════════════════════════════════════════════════
        void FreezeTick(object? s, EventArgs e)
        {
            if (!IsConnected || _frozen.Count == 0) return;
            foreach (var kv in _frozen)
            {
                WriteProcessMemory(ActiveHandle, kv.Key, kv.Value.value, kv.Value.value.Length, out _);
            }
        }

        void ToggleFreeze(IntPtr addr, int typeIdx)
        {
            if (_frozen.ContainsKey(addr))
            {
                _frozen.Remove(addr);
                lblStatus.Text = $"❌ Freeze removido: 0x{addr.ToInt64():X8}";
            }
            else
            {
                var buf = new byte[8];
                ReadProcessMemory(ActiveHandle, addr, buf, 8, out _);
                int sz = typeIdx switch { 0 => 1, 1 => 2, 2 => 4, 3 => 8, 4 => 4, 5 => 8, _ => 4 };
                var val = new byte[sz];
                Array.Copy(buf, val, sz);
                _frozen[addr] = (typeIdx, val);
                lblStatus.Text = $"❄ Freeze ativo: 0x{addr.ToInt64():X8}";
            }
            RefreshFreezeGrid();
        }

        void RefreshFreezeGrid()
        {
            gridFreeze.Rows.Clear();
            foreach (var kv in _frozen)
            {
                string typeStr = kv.Value.typeIdx switch { 0 => "Byte", 1 => "2B", 2 => "4B", 3 => "8B", 4 => "Float", 5 => "Double", _ => "?" };
                float fv = ReadFloat(kv.Key);
                gridFreeze.Rows.Add($"0x{kv.Key.ToInt64():X8}", typeStr, badFloat(fv) ? "---" : $"{fv:F3}", GetTag(kv.Key), "❌ Remover");
                gridFreeze.Rows[gridFreeze.Rows.Count - 1].Tag = kv.Key;
            }
        }

        void OnFreezeCellClick(object? s, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || gridFreeze.Rows[e.RowIndex].Tag is not IntPtr addr) return;
            if (gridFreeze.Columns[e.ColumnIndex].Name == "fDel")
            {
                _frozen.Remove(addr);
                RefreshFreezeGrid();
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // HEX DUMP
        // ═════════════════════════════════════════════════════════════════════
        static string BuildHexDump(IntPtr baseAddr, byte[] buf, int count)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{"Endereço",-12}  {"Hex (16 bytes)",-48}  ASCII");
            sb.AppendLine(new string('─', 74));
            for (int i = 0; i < count; i += 16)
            {
                sb.Append($"0x{(baseAddr.ToInt64() + i):X8}  ");
                var ascii = new StringBuilder();
                for (int j = 0; j < 16; j++)
                {
                    if (i + j < count) { sb.Append($"{buf[i + j]:X2} "); ascii.Append(buf[i + j] >= 32 && buf[i + j] < 127 ? (char)buf[i + j] : '.'); }
                    else sb.Append("   ");
                }
                sb.AppendLine($" {ascii}");
            }
            return sb.ToString();
        }

        // ═════════════════════════════════════════════════════════════════════
        // CELL EVENTS
        // ═════════════════════════════════════════════════════════════════════
        void OnCellClick(object? s, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || grid.Rows[e.RowIndex].Tag is not IntPtr addr) return;
            string col = grid.Columns[e.ColumnIndex].Name;

            if (col == "cWr") { WriteToMemory(addr, cmbType.SelectedIndex); return; }
            if (col == "cFr") { ToggleFreeze(addr, cmbType.SelectedIndex); tabs.SelectedIndex = 1; return; }
            if (col != "cMk") return;

            var menu = new ContextMenuStrip { BackColor = Color.FromArgb(24, 24, 36), ForeColor = Color.White, Font = new Font("Segoe UI", 9) };
            menu.Items.Add("🔴 Marcar como HP Atual",   null, (_, _) => { GlobalMemoryConfig.HP_ADDRESS      = addr; lblStatus.Text = $"HP = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("🔴 Marcar como HP Máximo",  null, (_, _) => { GlobalMemoryConfig.MAX_HP_ADDRESS  = addr; lblStatus.Text = $"HP Max = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("🔵 Marcar como MP Atual",   null, (_, _) => { GlobalMemoryConfig.MP_ADDRESS      = addr; lblStatus.Text = $"MP = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("🔵 Marcar como MP Máximo",  null, (_, _) => { GlobalMemoryConfig.MAX_MP_ADDRESS  = addr; lblStatus.Text = $"MP Max = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("🟢 Marcar como RES Atual",  null, (_, _) => { GlobalMemoryConfig.RES_ADDRESS     = addr; lblStatus.Text = $"RES = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("🟢 Marcar como RES Máximo", null, (_, _) => { GlobalMemoryConfig.MAX_RES_ADDRESS = addr; lblStatus.Text = $"RES Max = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("📍 Marcar como POS X", null, (_, _) => { _markedX = addr; MemoryReader.PLAYER_X_ADDRESS = addr; lblStatus.Text = $"X = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add("📍 Marcar como POS Y", null, (_, _) => { _markedY = addr; MemoryReader.PLAYER_Y_ADDRESS = addr; lblStatus.Text = $"Y = 0x{addr.ToInt64():X8}"; DoScan(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("📋 Copiar endereço", null, (_, _) => Clipboard.SetText($"0x{addr.ToInt64():X8}"));
            menu.Items.Add("📋 Copiar Float",    null, (_, _) => Clipboard.SetText($"{ReadFloat(addr):F4}"));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("❌ Limpar marcação", null, (_, _) =>
            {
                if (_markedX == addr) { _markedX = IntPtr.Zero; MemoryReader.PLAYER_X_ADDRESS = IntPtr.Zero; }
                if (_markedY == addr) { _markedY = IntPtr.Zero; MemoryReader.PLAYER_Y_ADDRESS = IntPtr.Zero; }
                DoScan();
            });
            menu.Show(grid, grid.PointToClient(Cursor.Position));
        }

        void OnCellFormat(object? s, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            if (grid.Rows[e.RowIndex].Tag is not IntPtr addr) return;

            Color bg;
            if      (addr == _markedX || addr == _markedY)                                                              bg = Color.FromArgb(10, 60, 10);
            else if (addr == KnownHP || addr == KnownMP || addr == KnownRES ||
                     addr == KnownMaxHP || addr == KnownMaxMP || addr == KnownMaxRES)                                   bg = Color.FromArgb(50, 28, 6);
            else if (_frozen.ContainsKey(addr))                                                                          bg = Color.FromArgb(6, 36, 58);
            else if (_changed.Contains(addr))                                                                            bg = Color.FromArgb(48, 42, 4);
            else    bg = e.RowIndex % 2 == 0 ? Color.FromArgb(14, 14, 22) : Color.FromArgb(18, 18, 28);

            if (e.CellStyle != null)
            {
                e.CellStyle.BackColor = bg;
                string col = grid.Columns[e.ColumnIndex].Name;
                if (_changed.Contains(addr) && (col == "cFl" || col == "c4B"))
                    e.CellStyle.ForeColor = Color.FromArgb(255, 210, 40);
                if (_frozen.ContainsKey(addr) && col == "cFr")
                    e.CellStyle.ForeColor = Color.FromArgb(80, 180, 255);
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // EXPORT
        // ═════════════════════════════════════════════════════════════════════
        void OnExport(object? s, EventArgs e)
        {
            if (_markedX == IntPtr.Zero || _markedY == IntPtr.Zero)
            { MessageBox.Show("Marque POS X e POS Y primeiro.", "Memory Explorer", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            MemoryReader.PLAYER_X_ADDRESS = _markedX;
            MemoryReader.PLAYER_Y_ADDRESS = _markedY;
            float px = ReadFloat(_markedX), py = ReadFloat(_markedY);
            lblStatus.Text = $"✔ X={px:F1}  Y={py:F1}";
            MessageBox.Show($"Exportado!\nX: 0x{_markedX.ToInt64():X8} ({px:F1})\nY: 0x{_markedY.ToInt64():X8} ({py:F1})", "Memory Explorer", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void OnFillGlobal(object? s, EventArgs e)
        {
            var f = new GlobalMemoryConfigForm { StartPosition = FormStartPosition.Manual, Location = new Point(Right + 8, Top) };
            f.ShowDialog(this);
            lblStatus.Text = "✔ Endereços globais atualizados.";
        }

        // ═════════════════════════════════════════════════════════════════════
        // HELPERS
        // ═════════════════════════════════════════════════════════════════════
        bool Matches(int mode, int type, double v1, double v2, byte[] buf, int i, IntPtr addr, bool changed)
        {
            if (mode == 4 || mode == 9) return true;
            if (mode == 7) return changed;
            if (mode == 8) return !changed && _snapshot.ContainsKey(addr);
            if (mode == 5 || mode == 6) return changed && _snapshot.ContainsKey(addr);
            if (string.IsNullOrEmpty(txtVal.Text)) return true;

            double val = type switch
            {
                0 => buf[i],
                1 => BitConverter.ToInt16(buf, i),
                2 => BitConverter.ToInt32(buf, i),
                3 => BitConverter.ToInt64(buf, i),
                4 => BitConverter.ToSingle(buf, i),
                5 => BitConverter.ToDouble(buf, i),
                _ => BitConverter.ToInt32(buf, i)
            };
            return mode switch
            {
                0 => Math.Abs(val - v1) < 0.6,
                1 => val > v1,
                2 => val < v1,
                3 => val >= v1 && val <= v2,
                _ => true
            };
        }

        string GetTag(IntPtr a)
        {
            if (a == KnownHP)     return "⚡ HP";
            if (a == KnownMaxHP)  return "HP Max";
            if (a == KnownMP)     return "⚡ MP";
            if (a == KnownMaxMP)  return "MP Max";
            if (a == KnownRES)    return "⚡ RES";
            if (a == KnownMaxRES) return "RES Max";
            if (a == _markedX)    return "📍 POS X";
            if (a == _markedY)    return "📍 POS Y";
            return "";
        }

        void UpdateVisibility()
        {
            int m = cmbMode.SelectedIndex;
            txtVal.Visible  = m <= 3;
            txtVal2.Visible = m == 3;
        }

        void ParseValues(out double dv1, out double dv2)
        {
            double.TryParse(txtVal.Text.Trim().Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out dv1);
            double.TryParse(txtVal2.Text.Trim().Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out dv2);
        }

        void TryAttach()
        {
            if (_instMem != null) _instMem.Attach();
            else MemoryReader.AttachToGame();
            lblStatus.Text = "⚠ Reconectando...";
        }

        float ReadFloat(IntPtr addr) => _instMem != null ? _instMem.ReadFloat(addr) : MemoryReader.ReadFloat(addr);
        static bool badFloat(float f) => float.IsNaN(f) || float.IsInfinity(f) || Math.Abs(f) > 9_999_999;
        static IntPtr ParseAddr(string t) { t = t.Trim().ToUpper().Replace("0X", "").Replace(" ", ""); return new IntPtr(Convert.ToInt64(t, 16)); }

        // ── UI helpers ────────────────────────────────────────────────────────
        void AddLbl(string t, int x, int y)    => Controls.Add(MkLbl(t, x, y));
        void AddLblTo(Control c, string t, int x, int y) => c.Controls.Add(MkLbl(t, x, y));
        Label MkLbl(string t, int x, int y)    => new Label { Text = t, ForeColor = Color.FromArgb(130, 130, 130), Font = new Font("Segoe UI", 8), Location = new Point(x, y + 4), AutoSize = true };
        TextBox MakeTxt(int x, int y, int w, Color fg, string def) => new TextBox { Location = new Point(x, y), Size = new Size(w, 22), BackColor = Color.FromArgb(22, 22, 32), ForeColor = fg, Font = new Font("Consolas", 9), BorderStyle = BorderStyle.FixedSingle, Text = def };
        ComboBox MakeCmb(int x, int y, int w)  => new ComboBox { Location = new Point(x, y), Size = new Size(w, 22), BackColor = Color.FromArgb(22, 22, 32), ForeColor = Color.FromArgb(190, 190, 80), Font = new Font("Segoe UI", 9), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        Button SmBtn(string t, int x, int y)   { var b = new Button { Text = t, Size = new Size(26, 22), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(34, 34, 48), ForeColor = Color.White, Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b; }
        Button ActBtn(string t, Color c, int x, int y, int w) { var b = new Button { Text = t, Size = new Size(w, 26), Location = new Point(x, y), FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b; }

        static void StyleGrid(DataGridView g)
        {
            var hS = g.ColumnHeadersDefaultCellStyle;
            hS.BackColor = hS.SelectionBackColor = Color.FromArgb(18, 18, 30);
            hS.ForeColor = Color.FromArgb(90, 160, 255);
            hS.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            g.EnableHeadersVisualStyles = false;
            var dS = g.DefaultCellStyle;
            dS.BackColor = Color.FromArgb(14, 14, 22);
            dS.ForeColor = Color.FromArgb(200, 200, 200);
            dS.SelectionBackColor = Color.FromArgb(28, 80, 160);
            dS.SelectionForeColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)    { base.OnPaint(e); using var p = new Pen(Color.FromArgb(36, 55, 80), 1); e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
        protected override void OnFormClosed(FormClosedEventArgs e) { _refreshTimer.Stop(); _freezeTimer.Stop(); base.OnFormClosed(e); }

        // ── Modelo de sessão ──────────────────────────────────────────────────
        private class ScanSession
        {
            public string Name { get; set; } = "";
            public List<IntPtr> Addresses { get; set; } = new();
        }
    }
}
