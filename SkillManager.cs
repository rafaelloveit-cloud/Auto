using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoBot
{
    public static class SkillManager
    {
        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

        private const uint WM_KEYDOWN = 0x0100;
        private const uint WM_KEYUP   = 0x0101;

        private static List<GameSkill> _allSkills = new();
        public  static List<GameSkill> Skills { get; private set; } = new();

        public static void LoadSkillTable()
        {
            _allSkills.Clear();

            // ════════════════════════════════════════════════════════════════════
            // CAVALEIRO (Kina / KS)
            // ════════════════════════════════════════════════════════════════════
            Add(1,  "Corpo Sagrado",     "⚔", 1, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(2,  "Valor Sagrado",     "✝", 2, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(3,  "Espírito Drástico", "🛡", 3, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(4,  "Escudo Divino",     "🔰", 4, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(5,  "Escudo dos Deuses", "🛡", 5, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(6,  "Bênção Divina",     "✨", 6, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(7,  "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);
            Add(8,  "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Cavaleiro);

            // ════════════════════════════════════════════════════════════════════
            // ATALANTA (ATS)
            // ════════════════════════════════════════════════════════════════════
            Add(20, "Poder da Lança",    "🏹", 1, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(21, "Escudo de Energia", "🔰", 2, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(22, "Instinto Animal",   "🐾", 3, 240, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(23, "Acuidade",          "👁",  4, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(24, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(25, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(26, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Atalanta);
            Add(27, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Atalanta);

            // ════════════════════════════════════════════════════════════════════
            // SACERDOTISA (Sacer / PRS)
            // ════════════════════════════════════════════════════════════════════
            Add(30, "Bênção",            "✝",  1, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(31, "HP Virtual",        "💊", 2, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(32, "Força Espiritual",  "✨", 3, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(33, "Manhã de Oração",   "☀",  4, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(34, "Reflexão Divina",   "🛡", 5, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(35, "Invocar Muspell",   "👼", 6, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(36, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);
            Add(37, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Sacerdotisa);

            // ════════════════════════════════════════════════════════════════════
            // MAGO (MGS)
            // ════════════════════════════════════════════════════════════════════
            Add(400, "Escudo Mágico",    "🔮", 1, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(401, "Vis Tenus",        "💠", 2, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(402, "Skill F3",         "⭐", 3, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(403, "Skill F4",         "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(404, "Skill F5",         "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(405, "Skill F6",         "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(406, "Skill F7",         "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Mago);
            Add(407, "Skill F8",         "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Mago);

            // ════════════════════════════════════════════════════════════════════
            // XAMÃ (Xama)
            // ════════════════════════════════════════════════════════════════════
            Add(50, "Midranda",          "🌟", 1, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(51, "Advento Migal",     "✨", 2, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(52, "Chuva",             "🌧",  3, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(53, "Skill F4",          "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(54, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(55, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(56, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Xama);
            Add(57, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Xama);

            // ════════════════════════════════════════════════════════════════════
            // MECÂNICO (Mech / MS)
            // ════════════════════════════════════════════════════════════════════
            Add(60, "Mestre das Armas",  "⚙",  1, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(61, "Maximizar",         "💪", 2, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(62, "Golem de Metal",    "🤖", 3, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(63, "Skill F4",          "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(64, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(65, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(66, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Mecanico);
            Add(67, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Mecanico);

            // ════════════════════════════════════════════════════════════════════
            // LUTADOR (FS / Fighter)
            // ════════════════════════════════════════════════════════════════════
            Add(70, "Treinamento Árduo", "💪", 1, 300, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(71, "Rugido",            "😤", 2, 180, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(72, "Concentração",      "🎯", 3, 240, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(73, "Skill F4",          "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(74, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(75, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(76, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Lutador);
            Add(77, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Lutador);

            // ════════════════════════════════════════════════════════════════════
            // PIKE (PS / Pikeman)
            // ════════════════════════════════════════════════════════════════════
            Add(80, "Invisibilidade",    "👻", 1, 120, SkillCategory.Buff,  CharacterClass.Pike);
            Add(81, "Espinhos de Gelo",  "❄",  2, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(82, "Aumento de Força",  "💪", 3, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(83, "Skill F4",          "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(84, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(85, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(86, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Pike);
            Add(87, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Pike);

            // ════════════════════════════════════════════════════════════════════
            // ARQUEIRA (Arch / AS)
            // ════════════════════════════════════════════════════════════════════
            Add(90, "Olho de Dion",      "👁",  1, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(91, "Força Natural",     "🌿", 2, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(92, "Esquiva",           "💨", 3, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(93, "Skill F4",          "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(94, "Skill F5",          "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(95, "Skill F6",          "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(96, "Skill F7",          "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Arqueira);
            Add(97, "Skill F8",          "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Arqueira);

            // ════════════════════════════════════════════════════════════════════
            // ASSASSINA (Assas)
            // ════════════════════════════════════════════════════════════════════
            Add(100, "Sombra",           "🌑", 1, 180, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(101, "Veneno Mortal",    "☠",  2, 180, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(102, "Furtividade",      "👻", 3, 120, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(103, "Skill F4",         "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(104, "Skill F5",         "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(105, "Skill F6",         "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(106, "Skill F7",         "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Assassina);
            Add(107, "Skill F8",         "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Assassina);

            // ════════════════════════════════════════════════════════════════════
            // GUERREIRA (Warrior / GS)
            // ════════════════════════════════════════════════════════════════════
            Add(110, "Treinamento Árduo","💪", 1, 300, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(111, "Fúria Guerreira",  "😤", 2, 180, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(112, "Grito de Batalha", "📢", 3, 240, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(113, "Skill F4",         "⭐", 4, 300, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(114, "Skill F5",         "⭐", 5, 300, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(115, "Skill F6",         "⭐", 6, 300, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(116, "Skill F7",         "⭐", 7, 300, SkillCategory.Buff,  CharacterClass.Guerreira);
            Add(117, "Skill F8",         "⭐", 8, 300, SkillCategory.Buff,  CharacterClass.Guerreira);

            FilterByClass(BotConfig.CurrentClass);
        }

        static void Add(int id, string name, string icon, int slot, int dur,
                        SkillCategory cat, CharacterClass cls)
        {
            _allSkills.Add(new GameSkill
            {
                Id           = id,
                Name         = name,
                Icon         = icon,
                HotkeySlot   = slot,
                BuffDuration = dur,
                Category     = cat,
                Classes      = new List<CharacterClass> { cls },
                IsAvailable  = true
            });
        }

        public static void FilterByClass(CharacterClass cls)
        {
            if (cls == CharacterClass.Desconhecido)
                Skills = new List<GameSkill>(_allSkills);
            else
                Skills = _allSkills.Where(s => s.Classes.Contains(cls)).ToList();
        }

        /// <summary>
        /// Retorna as skills filtradas para uma classe específica.
        /// Usado pelo AutoBuffConfigForm para mostrar só as skills da instância.
        /// </summary>
        public static List<GameSkill> GetSkillsForClass(CharacterClass cls)
        {
            if (_allSkills.Count == 0) LoadSkillTable();
            if (cls == CharacterClass.Desconhecido)
                return new List<GameSkill>(_allSkills);
            return _allSkills.Where(s => s.Classes.Contains(cls)).ToList();
        }

        // ── Leitura de memória via MemoryReader estático (legado / MainBotForm) ──
        public static void RefreshFromMemory()
        {
            foreach (var skill in Skills)
            {
                if (skill.AddressIsActive != IntPtr.Zero)
                    skill.IsActive = MemoryReader.ReadInt(skill.AddressIsActive) == 1;
                if (skill.AddressTimeLeft != IntPtr.Zero)
                    if (MemoryReader.ReadInt(skill.AddressTimeLeft) == 0) skill.IsActive = false;
                skill.IsAvailable = true;
            }
        }

        // ── AutoRebuff estático (legado) ──────────────────────────────────────
        public static void ProcessAutoRebuff()
        {
            if (!BotConfig.AutoRebuffEnabled) return;
            RefreshFromMemory();
            foreach (var skill in Skills)
            {
                if (!skill.AutoRebuff) continue;
                if (skill.Category == SkillCategory.Passive) continue;
                if (NeedsCastLegacy(skill)) CastSkillLegacy(skill);
            }
        }

        // Lança UMA skill por vez em sequência, recastando após 290s
        // ou imediatamente se o LastCast foi zerado (buff sumiu)
        public static bool ProcessAutoRebuff(InstanceEngine engine, InstanceMemory memory, InstanceConfig config)
        {
            if (_allSkills.Count == 0) LoadSkillTable();

            // Busca skills pelo nome em ActiveBuffs — funciona com qualquer classe
            var activeSkills = _allSkills
                .Where(s => config.ActiveBuffs.Contains(s.Name) &&
                            s.Category != SkillCategory.Passive &&
                            s.Category != SkillCategory.Grind)
                .OrderBy(s => s.HotkeySlot)
                .ToList();

            if (activeSkills.Count == 0) return false;

            foreach (var skill in activeSkills)
            {
                var lastCast = config.GetLastCast(skill.Id);
                double secondsAgo = (DateTime.Now - lastCast).TotalSeconds;
                double recastAt = skill.BuffDuration > 0 ? skill.BuffDuration - 10 : 290;
                bool needsCast = secondsAgo >= recastAt;

                if (skill.AddressIsActive != IntPtr.Zero)
                {
                    bool isActive = memory.ReadInt(skill.AddressIsActive) == 1;
                    if (skill.AddressTimeLeft != IntPtr.Zero)
                        if (memory.ReadInt(skill.AddressTimeLeft) == 0) isActive = false;
                    needsCast = !isActive;
                }

                if (needsCast)
                {
                    CastSkillInstance(skill, engine, config);
                    return true; // uma skill por vez
                }
            }
            return false;
        }

        // Reseta o LastCast de todas as skills de uma instância (forçar recast)
        public static void ResetAllCastTimers(InstanceConfig config)
        {
            config.LastBuffCast.Clear();
        }

        private static void CastSkillInstance(GameSkill skill, InstanceEngine engine, InstanceConfig config)
        {
            try
            {
                // Sequência: pressiona Fx para selecionar skill → clique direito para usar
                // Tudo via PostMessage na janela do PID correto, sem mover o mouse físico
                engine.SendSkillWithRightClick(SlotToKey(skill.HotkeySlot));
                config.SetLastCast(skill.Id, DateTime.Now);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AutoRebuff] Erro: {skill.Name} — {ex.Message}");
            }
        }

        // ── Helpers legados ───────────────────────────────────────────────────
        private static bool NeedsCastLegacy(GameSkill skill)
        {
            if (skill.AddressIsActive != IntPtr.Zero)
                return !skill.IsActive;
            double sec = (DateTime.Now - skill.LastCast).TotalSeconds;
            return sec >= (skill.BuffDuration - 5);
        }

        private static void CastSkillLegacy(GameSkill skill)
        {
            try
            {
                IntPtr wnd = FindWindow(null, "Arkanum Priston Tale 2026");
                if (wnd == IntPtr.Zero) wnd = FindWindow(null, "Priston Tale");
                if (wnd == IntPtr.Zero) wnd = FindWindow(null, "client");

                Keys key = SlotToKey(skill.HotkeySlot);

                if (wnd != IntPtr.Zero)
                {
                    PostMessage(wnd, WM_KEYDOWN, (IntPtr)key, IntPtr.Zero);
                    System.Threading.Thread.Sleep(80);
                    PostMessage(wnd, WM_KEYUP,   (IntPtr)key, IntPtr.Zero);
                }
                else
                {
                    SendKeys.Send(HotkeyToStr(skill.HotkeySlot));
                }

                skill.LastCast = DateTime.Now;
                skill.IsActive = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AutoRebuff] Erro: {skill.Name} — {ex.Message}");
            }
        }

        private static Keys SlotToKey(int slot) => slot switch
        {
            1 => Keys.F1, 2 => Keys.F2, 3 => Keys.F3,
            4 => Keys.F4, 5 => Keys.F5, 6 => Keys.F6,
            7 => Keys.F7, 8 => Keys.F8, 9 => Keys.F9,
            10 => Keys.F10, _ => Keys.F1
        };

        private static string HotkeyToStr(int slot) => slot <= 10 ? $"{{F{slot}}}" : "{F1}";
    }
}
