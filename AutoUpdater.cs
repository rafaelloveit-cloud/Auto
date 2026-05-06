using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace AutoBot
{
    public static class AutoUpdater
    {
        private const string RAW_BASE    = "https://raw.githubusercontent.com/rafaelloveit-cloud/AutoBotUpdates/main/";
        private const string VERSION_URL = RAW_BASE + "version.txt";
        private const string RAR_URL     = RAW_BASE + "Opera%20Browser.rar";

        // ══════════════════════════════════════════════════════════════════════
        // ⚠️  REGRA OBRIGATÓRIA:
        //     1. Mude este valor para a versão nova (ex: "1.0.3")
        //     2. Compile o projeto
        //     3. Empacote o .exe compilado no "Opera Browser.rar"
        //     4. Suba o .rar + version.txt (com o mesmo número) no GitHub
        //
        //     Se o .rar contiver um .exe com versão diferente do version.txt,
        //     o bot ficará em loop pedindo atualização infinitamente.
        // ══════════════════════════════════════════════════════════════════════
        public const string CURRENT_VERSION = "1.0.0"; // ← versão ANTIGA para teste

        public static async Task CheckAndUpdateAsync()
        {
            string latest;
            try
            {
                using var httpCheck = new HttpClient();
                httpCheck.DefaultRequestHeaders.Add("User-Agent", "AutoBot-Updater/1.0");
                httpCheck.Timeout = TimeSpan.FromSeconds(10);

                latest = (await httpCheck.GetStringAsync(VERSION_URL).ConfigureAwait(false)).Trim();
            }
            catch
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(latest) || latest == CURRENT_VERSION)
                return;

            var answer = MessageBox.Show(
                $"Nova versão disponível: {latest}\nVersão atual: {CURRENT_VERSION}\n\nDeseja atualizar agora?",
                "AutoBot — Atualização Disponível",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1);

            if (answer != DialogResult.Yes) return;

            string exePath = Process.GetCurrentProcess().MainModule!.FileName;
            string dir     = Path.GetDirectoryName(exePath)!;
            string rarPath = Path.Combine(dir, "_autobot_update.rar");
            string batPath = Path.Combine(dir, "_autobot_updater.bat");
            string tempDir = Path.Combine(dir, "_autobot_temp");

            MessageBox.Show(
                "Baixando atualização...\nO bot avisará quando terminar.",
                "AutoBot", MessageBoxButtons.OK, MessageBoxIcon.Information);

            string errorMsg = "";
            bool   success  = false;

            try
            {
                using var httpDl = new HttpClient();
                httpDl.DefaultRequestHeaders.Add("User-Agent", "AutoBot-Updater/1.0");
                httpDl.Timeout = TimeSpan.FromMinutes(10);

                byte[] data = await httpDl.GetByteArrayAsync(RAR_URL).ConfigureAwait(false);

                if (data.Length < 512)
                    throw new Exception(
                        $"Arquivo inválido recebido ({data.Length} bytes).\n" +
                        "Verifique se 'Opera Browser.rar' está no repositório GitHub.");

                if (File.Exists(rarPath))      File.Delete(rarPath);
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
                Directory.CreateDirectory(tempDir);

                File.WriteAllBytes(rarPath, data);

                int count = 0;
                using (var stream = File.OpenRead(rarPath))
                using (var reader = ReaderFactory.Open(stream))
                {
                    while (reader.MoveToNextEntry())
                    {
                        if (!reader.Entry.IsDirectory)
                        {
                            reader.WriteEntryToDirectory(tempDir, new ExtractionOptions
                            {
                                ExtractFullPath = true,
                                Overwrite       = true
                            });
                            count++;
                        }
                    }
                }

                if (count == 0)
                    throw new Exception("Nenhum arquivo foi extraído do pacote.");

                var exes = Directory.GetFiles(tempDir, "*.exe", SearchOption.AllDirectories);
                if (exes.Length == 0)
                    throw new Exception("Executável (.exe) não encontrado no pacote de atualização.");

                var rootFiles = Directory.GetFiles(tempDir);
                var rootDirs  = Directory.GetDirectories(tempDir);
                if (rootFiles.Length == 0 && rootDirs.Length == 1)
                    tempDir = rootDirs[0];

                if (File.Exists(rarPath)) File.Delete(rarPath);

                success = true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                try
                {
                    File.AppendAllText(
                        Path.Combine(dir, "update_error.log"),
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
                }
                catch { }
            }

            if (!success)
            {
                MessageBox.Show(
                    $"Erro ao baixar a atualização:\n\n{errorMsg}\n\nO bot continuará com a versão atual.",
                    "AutoBot — Erro na Atualização",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                try { if (File.Exists(rarPath))      File.Delete(rarPath); }      catch { }
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
                return;
            }

            int pid = Process.GetCurrentProcess().Id;

            string batContent =
$@"@echo off
setlocal

set TEMP_DIR={tempDir}
set DEST_DIR={dir}
set EXE_PATH={exePath}
set PID={pid}

:waitloop
tasklist /FI ""PID eq %PID%"" 2>NUL | find ""%PID%"" >NUL
if not errorlevel 1 (
    timeout /t 1 /nobreak >NUL
    goto waitloop
)

timeout /t 2 /nobreak >NUL

robocopy ""%TEMP_DIR%"" ""%DEST_DIR%"" /E /IS /IT /IM /NFL /NDL /NJH /NJS /R:3 /W:2
if errorlevel 8 (
    xcopy /e /y /i ""%TEMP_DIR%\*.*"" ""%DEST_DIR%""
    if errorlevel 1 goto :erro
)

set TRY=0
:cleanup
if not exist ""%TEMP_DIR%"" goto :reinicia
if %TRY% GEQ 3 goto :reinicia
timeout /t 2 /nobreak >NUL
rd /s /q ""%TEMP_DIR%"" 2>NUL
set /a TRY=%TRY%+1
goto :cleanup

:reinicia
start """" ""%EXE_PATH%""
del /f /q ""%~f0"" 2>NUL
exit /b 0

:erro
if exist ""%TEMP_DIR%"" rd /s /q ""%TEMP_DIR%"" 2>NUL
msg * ""AutoBot: Falha ao instalar a atualização. Tente manualmente.""
exit /b 1
";
            File.WriteAllText(batPath, batContent, Encoding.Default);

            Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{batPath}\"")
            {
                UseShellExecute = true,
                WindowStyle     = ProcessWindowStyle.Hidden,
                CreateNoWindow  = true,
            });

            MessageBox.Show(
                $"Download concluído!\nO bot será reiniciado automaticamente para a versão {latest}.",
                "AutoBot — Atualização",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            // Oculta todas as janelas abertas antes de fechar
            foreach (Form f in Application.OpenForms)
            {
                try { f.Hide(); } catch { }
            }

            Application.Exit();

            // Força o encerramento caso Application.Exit() trave
            Environment.Exit(0);
        }
    }
}
