using System;
using System.Windows.Forms;

namespace AutoBot
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // ── Verifica atualização ───────────────────────────────────────────
            // CORRETO: chama direto no thread STA principal com GetAwaiter().GetResult().
            // Funciona sem deadlock porque AutoUpdater usa ConfigureAwait(false)
            // em todos os awaits de IO — os continuations rodam em thread pool,
            // não tentam voltar para o thread STA bloqueado.
            try
            {
                AutoUpdater.CheckAndUpdateAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                // Falha inesperada no updater não impede o bot de abrir
                System.IO.File.AppendAllText("update_error.log",
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Updater fatal: {ex}\n\n");
            }

            // ── Carrega configurações ──────────────────────────────────────────
            var config = ConfigManager.Instance;
            config.Global.AutoConnectEnabled = false;
            BotManager.AutoConnect = false;

            // ── Carrega endereços de memória salvos e recalcula endereços absolutos ──
            GlobalMemoryConfig.Load();
            GlobalMemoryConfig.Save(); // garante que o JSON sempre fica atualizado

            // ── Instala hotkeys globais ────────────────────────────────────────
            GlobalHotkey.Install();

            Application.ApplicationExit += (s, e) =>
            {
                GlobalHotkey.Uninstall();
                BotManager.AutoConnect = false;
            };

            var launcher = new LauncherForm();
            launcher.Load += (s, e) =>
            {
                GlobalHotkey.Uninstall();
                GlobalHotkey.Install();
            };

            Application.Run(launcher);
        }
    }
}
