using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("GPT Multi-Account UI/UX Specialist & High-Performance Launcher")]
[assembly: AssemblyDescription("Instancia isolada UI/UX com +30% janela de leitura/compactacao, V8 prewarm, SQLite WAL, NODE_COMPILE_CACHE e cota 1x")]
[assembly: AssemblyCompany("Local Tools")]
[assembly: AssemblyProduct("ChatGPT Isolated UI/UX High-Performance Instance (gpt.exe)")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]

namespace GptMultiLauncher
{
    internal static class Program
    {
        private const string CurrentVersionNumber = "1.7.0.0";
        private const string LauncherVersionStamp = "gpt-launcher-version: 1.7.0.0";
        private const int SQLITE_OK = 0;
        private const int SQLITE_OPEN_READWRITE = 0x00000002;

        private const string PackagesRegistrySubKey =
            @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";

        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint FILE_SHARE_DELETE = 0x00000004;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_FLAG_BACKUP_SEMANTICS = 0x02000000;
        private const uint FILE_FLAG_OPEN_REPARSE_POINT = 0x00200000;
        private const uint FSCTL_GET_REPARSE_POINT = 0x000900A8;
        private const uint IO_REPARSE_TAG_APPEXECLINK = 0x8000001B;
        private const int ATTACH_PARENT_PROCESS = -1;

        private static readonly string[] DisabledPluginsCatalog = new string[]
        {
            "documents@openai-primary-runtime",
            "pdf@openai-primary-runtime",
            "spreadsheets@openai-primary-runtime",
            "presentations@openai-primary-runtime",
            "template-creator@openai-primary-runtime",
            "codex-app-tools@openai-bundled",
            "browser@openai-bundled",
            "chrome@openai-bundled",
            "unified-computer-use@openai-bundled",
            "computer-use@openai-bundled",
            "plan@openai-bundled",
            "visualize@openai-bundled",
            "pages@openai-curated-remote",
            "sites@openai-curated-remote",
            "work-pets@openai-curated-remote",
            "plugin-management@openai-curated-remote",
            "visualize@openai-curated-remote",
            "openai-templates@openai-curated-remote",
            "video-tool@openai-curated-remote"
        };

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(
            IntPtr hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            int nInBufferSize,
            byte[] lpOutBuffer,
            int nOutBufferSize,
            out int lpBytesReturned,
            IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] filenameUtf8, out IntPtr db, int flags, IntPtr zVfs);

        [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_busy_timeout", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_busy_timeout(IntPtr db, int ms);

        [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_exec", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sqlUtf8, IntPtr callback, IntPtr arg, out IntPtr errMsg);

        [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_free", CallingConvention = CallingConvention.Cdecl)]
        private static extern void sqlite3_free(IntPtr ptr);

        [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_close", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close(IntPtr db);

        [STAThread]
        private static int Main(string[] args)
        {
            bool dryRun = false;
            bool showHelp = false;
            bool keepApiKey = false;
            bool enableUiPlugins = false;
            bool allowPriority2x = false;
            bool noSentinel = false;
            bool forceRestart = false;
            bool mediumEffort = false;
            string modelOverride = null;
            string explicitProfile = null;
            var forwardArgs = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? string.Empty;
                if (string.Equals(arg, "--dry-run", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--info", StringComparison.OrdinalIgnoreCase))
                {
                    dryRun = true;
                }
                else if (string.Equals(arg, "--keep-api-key", StringComparison.OrdinalIgnoreCase))
                {
                    keepApiKey = true;
                }
                else if (string.Equals(arg, "--fast-priority", StringComparison.OrdinalIgnoreCase))
                {
                    allowPriority2x = true;
                }
                else if (string.Equals(arg, "--no-sentinel", StringComparison.OrdinalIgnoreCase))
                {
                    noSentinel = true;
                }
                else if (string.Equals(arg, "--restart", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--recycle", StringComparison.OrdinalIgnoreCase))
                {
                    forceRestart = true;
                }
                else if (string.Equals(arg, "--lite", StringComparison.OrdinalIgnoreCase))
                {
                    modelOverride = "gpt-5.6-sol";
                }
                else if (string.Equals(arg, "--mid", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--medium", StringComparison.OrdinalIgnoreCase))
                {
                    mediumEffort = true;
                }
                else if (string.Equals(arg, "--effort", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    string ef = (args[++i] ?? "").Trim().ToLowerInvariant();
                    mediumEffort = (ef == "medium" || ef == "mid");
                }
                else if (arg.StartsWith("--effort=", StringComparison.OrdinalIgnoreCase))
                {
                    string ef = arg.Substring("--effort=".Length).Trim().ToLowerInvariant();
                    mediumEffort = (ef == "medium" || ef == "mid");
                }
                else if (string.Equals(arg, "--model", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    modelOverride = args[++i];
                }
                else if (arg.StartsWith("--model=", StringComparison.OrdinalIgnoreCase))
                {
                    modelOverride = arg.Substring("--model=".Length);
                }
                else if (string.Equals(arg, "--cua", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--deep", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--enable-ui-plugins", StringComparison.OrdinalIgnoreCase))
                {
                    enableUiPlugins = true;
                }
                else if (string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "/?", StringComparison.OrdinalIgnoreCase))
                {
                    showHelp = true;
                }
                else if ((string.Equals(arg, "--profile", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(arg, "-p", StringComparison.OrdinalIgnoreCase)) &&
                         i + 1 < args.Length)
                {
                    explicitProfile = args[++i];
                }
                else if (arg.StartsWith("--profile=", StringComparison.OrdinalIgnoreCase))
                {
                    explicitProfile = arg.Substring("--profile=".Length);
                }
                else if (i == 0 && Regex.IsMatch(arg, @"^[0-9]+$"))
                {
                    explicitProfile = "conta" + arg;
                }
                else
                {
                    forwardArgs.Add(arg);
                }
            }

            if (dryRun || showHelp)
            {
                try { AttachConsole(ATTACH_PARENT_PROCESS); } catch { }
            }

            if (showHelp)
            {
                string helpText =
                    "Uso: gpt.exe [opcoes] [argumentos extras]\r\n\r\n" +
                    "Opcoes:\r\n" +
                    "  (sem argumentos)       Abre instancia isolada ultraeconomica v1.7 (perfil: conta2, cota 1x, effort low)\r\n" +
                    "  <numero>               Atalho rapido de perfil (ex.: 'gpt 3' -> conta3)\r\n" +
                    "  -p, --profile <nome>   Define o nome do perfil isolado (ex.: trabalho, conta3)\r\n" +
                    "  --restart              Recicla processos em bandeja SOMENTE deste perfil para aplicar economia 100%\r\n" +
                    "  --mid                  Ativa reasoning_effort=\"medium\" (ideal p/ bugs densos de estado/hooks) mantendo 0 plugins e cota 1x\r\n" +
                    "  --lite                 Define modelo padrao ultra-leve gpt-5.6-sol (-520 toks de tools/turno)\r\n" +
                    "  --model <slug>         Define o modelo padrao (ex.: gpt-6.3-astra, gpt-6.1-sol, gpt-5.6-sol)\r\n" +
                    "  --cua, --deep          Mantem plugins CUA/Browser ativos na sessao UI\r\n" +
                    "  --fast-priority        Permite service_tier=\"priority\" (atencao: queima 2x a cota Plus!)\r\n" +
                    "  --no-sentinel          Desativa sentinela pos-boot de 15s contra re-inflacao do config/SQLite\r\n" +
                    "  --dry-run, --info      Reconcilia o perfil (incluindo SQLite WAL) e exibe diagnostico sem abrir UI\r\n\r\n" +
                    "Dica: copiar e renomear gpt.exe (ex.: gpt3.exe) cria automaticamente um novo perfil isolado.";
                EmitMessage(helpText, "GPT Multi-Account Launcher v1.7", MessageBoxIcon.Information, dryRun);
                return 0;
            }

            try
            {
                string profileSlug = ResolveProfileSlug(explicitProfile);
                string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string profilesRoot = Path.Combine(userHome, ".codex-profiles", profileSlug);
                string codexHome = Path.Combine(profilesRoot, "codex-home");
                string sqliteHome = Path.Combine(profilesRoot, "sqlite");
                string userDataDir = Path.Combine(profilesRoot, "user-data");
                string appliedStampFile = Path.Combine(codexHome, ".gpt-applied-runtime-version");

                string targetExe = ResolveChatGptExecutable();
                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    string msg = "Nao foi possivel localizar o executavel do ChatGPT Desktop (OpenAI.Codex).\r\n" +
                                 "Verifique se o aplicativo ChatGPT da Microsoft Store esta instalado.";
                    EmitMessage(msg, "Erro - gpt.exe", MessageBoxIcon.Error, dryRun);
                    return 2;
                }

                string codexCliExe = ResolveCodexCliExecutable(targetExe);
                bool profileRunning = IsProfileUserDataLocked(userDataDir);
                bool runtimeNeedsUpgrade = !File.Exists(appliedStampFile) ||
                    !string.Equals((File.ReadAllText(appliedStampFile, Encoding.UTF8) ?? "").Trim(), CurrentVersionNumber, StringComparison.Ordinal);

                // Se este perfil isolado estava em bandeja com runtime pre-v1.4 (com priority 2x / codex_app / web__run na memoria)
                // ou se --restart foi pedido, reciclamos SOMENTE os processos deste perfil isolado (nunca toca na Conta 1!).
                bool recycledStaleRuntime = false;
                if (!dryRun && profileRunning && (forceRestart || runtimeNeedsUpgrade))
                {
                    recycledStaleRuntime = RecycleIsolatedProfileProcesses(profilesRoot, userDataDir);
                    profileRunning = IsProfileUserDataLocked(userDataDir);
                }

                // Sanitiza .codex-global-state.json E .codex-global-state.sqlite (via winsqlite3.dll WAL + synchronous=NORMAL):
                // remove serviceTier="priority" (2x cota Plus!), reduz effort alto/medio da UI para low/min, zera otraces e desliga codex_app MCP.
                int sqliteChanges = OptimizeGlobalStateSqliteAndJson(codexHome, enableUiPlugins, allowPriority2x, mediumEffort);
                int sqliteHomeMaintained = 0;
                if (!profileRunning)
                {
                    sqliteHomeMaintained = OptimizeSqliteHomeDatabasesOffline(sqliteHome);
                }

                string nodeCacheDir = Path.Combine(codexHome, ".node-compile-cache");
                try { Directory.CreateDirectory(nodeCacheDir); } catch { }

                EnsureIsolatedDirectoriesAndConfig(
                    codexHome,
                    sqliteHome,
                    userDataDir,
                    codexCliExe,
                    targetExe,
                    enableUiPlugins,
                    allowPriority2x,
                    mediumEffort,
                    modelOverride);

                if (!profileRunning)
                {
                    try { File.WriteAllText(appliedStampFile, CurrentVersionNumber + "\r\n", new UTF8Encoding(false)); } catch { }
                }

                string fullArgs = BuildArguments(userDataDir, forwardArgs);

                if (dryRun)
                {
                    Console.WriteLine("VERSION=" + CurrentVersionNumber);
                    Console.WriteLine("PROFILE=" + profileSlug);
                    Console.WriteLine("REASONING_EFFORT=" + (mediumEffort ? "medium" : "low"));
                    Console.WriteLine("PROFILE_RUNNING=" + (profileRunning ? "1" : "0"));
                    Console.WriteLine("RUNTIME_NEEDS_RESTART_ON_NEXT_LAUNCH=" + ((profileRunning && runtimeNeedsUpgrade) ? "1" : "0"));
                    Console.WriteLine("SQLITE_GLOBAL_STATE_OPTIMIZED=" + sqliteChanges);
                    Console.WriteLine("SQLITE_HOME_MAINTAINED=" + sqliteHomeMaintained);
                    Console.WriteLine("NODE_COMPILE_CACHE=" + nodeCacheDir);
                    Console.WriteLine("TARGET_EXE=" + targetExe);
                    Console.WriteLine("CODEX_CLI_EXE=" + (codexCliExe ?? ""));
                    Console.WriteLine("CODEX_HOME=" + codexHome);
                    Console.WriteLine("CODEX_SQLITE_HOME=" + sqliteHome);
                    Console.WriteLine("CODEX_ELECTRON_USER_DATA_PATH=" + userDataDir);
                    Console.WriteLine("MODEL_INSTRUCTIONS_FILE=" + Path.Combine(codexHome, "model_instructions.md"));
                    Console.WriteLine("ECONOMY_DISABLE_BUNDLED_UI_PLUGINS=" + (!enableUiPlugins ? "1" : "0"));
                    Console.WriteLine("BLOCK_PRIORITY_2X_TIER=" + (!allowPriority2x ? "1" : "0"));
                    Console.WriteLine("SENTINEL_ENABLED=" + (!noSentinel ? "1" : "0"));
                    Console.WriteLine("ARGS=" + fullArgs);
                    return 0;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = targetExe,
                    Arguments = fullArgs,
                    WorkingDirectory = userHome,
                    UseShellExecute = false
                };

                psi.EnvironmentVariables.Remove("ELECTRON_RUN_AS_NODE");
                psi.EnvironmentVariables.Remove("CODEX_ACCESS_TOKEN");
                psi.EnvironmentVariables.Remove("CODEX_WINDOWS_REGISTERED_CORE");
                psi.EnvironmentVariables.Remove("CODEX_WINDOWS_SANDBOX_PACKAGE_FAMILY");
                psi.EnvironmentVariables.Remove("CODEX_MCP_PARENT_BINDING");
                if (!keepApiKey)
                {
                    psi.EnvironmentVariables.Remove("OPENAI_API_KEY");
                }

                psi.EnvironmentVariables["CODEX_HOME"] = codexHome;
                psi.EnvironmentVariables["CODEX_SQLITE_HOME"] = sqliteHome;
                psi.EnvironmentVariables["CODEX_ELECTRON_USER_DATA_PATH"] = userDataDir;
                psi.EnvironmentVariables["NODE_COMPILE_CACHE"] = nodeCacheDir;
                psi.EnvironmentVariables["RUST_LOG"] = "error";
                psi.EnvironmentVariables["ELECTRON_NO_UPDATER"] = "1";
                psi.EnvironmentVariables["PAGER"] = "cat";
                psi.EnvironmentVariables["GIT_PAGER"] = "cat";
                psi.EnvironmentVariables["GIT_OPTIONAL_LOCKS"] = "0";

                if (!enableUiPlugins)
                {
                    psi.EnvironmentVariables["BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED"] = "1";
                    psi.EnvironmentVariables["COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED"] = "1";
                }

                Process started = Process.Start(psi);
                if (started == null)
                {
                    return 1;
                }

                if (recycledStaleRuntime || !profileRunning)
                {
                    try { File.WriteAllText(appliedStampFile, CurrentVersionNumber + "\r\n", new UTF8Encoding(false)); } catch { }
                }

                // Sentinela pos-boot (15s, 0 janela): reverte qualquer tentativa do Electron de regravar service_tier="priority",
                // plugins=true, web_search ou MCPs em config.toml e em .codex-global-state.sqlite logo apos o boot.
                if (!noSentinel && !enableUiPlugins)
                {
                    RunPostBootEconomySentinel(codexHome, sqliteHome, codexCliExe, allowPriority2x, mediumEffort, modelOverride);
                }

                return 0;
            }
            catch (Exception ex)
            {
                EmitMessage("Falha ao iniciar instancia isolada do ChatGPT:\r\n" + ex.Message,
                    "Erro - gpt.exe", MessageBoxIcon.Error, dryRun);
                return 1;
            }
        }

        private static bool IsProfileUserDataLocked(string userDataDir)
        {
            string lockFile = Path.Combine(userDataDir, "lockfile");
            if (!File.Exists(lockFile))
            {
                return false;
            }

            try
            {
                using (File.Open(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    return false;
                }
            }
            catch (IOException)
            {
                return true;
            }
            catch
            {
                return true;
            }
        }

        private static bool RecycleIsolatedProfileProcesses(string isolatedProfileRoot, string userDataDir)
        {
            try
            {
                if (string.IsNullOrEmpty(isolatedProfileRoot) ||
                    isolatedProfileRoot.IndexOf(".codex-profiles", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }

                string escapedRoot = isolatedProfileRoot.Replace("'", "''");
                string psScript =
                    "$root = '" + escapedRoot + "'; " +
                    "Get-CimInstance Win32_Process | Where-Object { " +
                    "  ($_.Name -eq 'ChatGPT.exe' -or $_.Name -like 'codex*.exe') -and " +
                    "  $_.CommandLine -and $_.CommandLine.IndexOf($root, [System.StringComparison]::OrdinalIgnoreCase) -ge 0 " +
                    "} | ForEach-Object { try { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue } catch {} }";

                string b64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + b64,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        p.WaitForExit(4500);
                    }
                }

                DateTime waitUntil = DateTime.UtcNow.AddMilliseconds(3500);
                while (DateTime.UtcNow < waitUntil)
                {
                    if (!IsProfileUserDataLocked(userDataDir))
                    {
                        return true;
                    }
                    Thread.Sleep(200);
                }
            }
            catch
            {
            }
            return !IsProfileUserDataLocked(userDataDir);
        }

        private static byte[] ToUtf8NullTerminated(string s)
        {
            int byteCount = Encoding.UTF8.GetByteCount(s);
            byte[] buf = new byte[byteCount + 1];
            Encoding.UTF8.GetBytes(s, 0, s.Length, buf, 0);
            buf[byteCount] = 0;
            return buf;
        }

        private static int OptimizeGlobalStateSqliteAndJson(string codexHome, bool enableUiPlugins, bool allowPriority2x, bool mediumEffort)
        {
            int status = 0;

            // 1. JSON (.codex-global-state.json)
            string gsJsonPath = Path.Combine(codexHome, ".codex-global-state.json");
            if (!enableUiPlugins && File.Exists(gsJsonPath))
            {
                try
                {
                    string raw = File.ReadAllText(gsJsonPath, Encoding.UTF8);
                    string updated = raw;
                    updated = Regex.Replace(updated, "\"electron-direct-app-tools-mcp-enabled\"\\s*:\\s*true", "\"electron-direct-app-tools-mcp-enabled\":false");
                    updated = Regex.Replace(updated, "\"electron-harness-statsig-enabled\"\\s*:\\s*true", "\"electron-harness-statsig-enabled\":false");
                    updated = Regex.Replace(updated, "\"computer-use-bundled-plugin-auto-install-disabled\"\\s*:\\s*false", "\"computer-use-bundled-plugin-auto-install-disabled\":true");
                    updated = Regex.Replace(updated, "\"browser-use-bundled-plugin-auto-install-disabled\"\\s*:\\s*false", "\"browser-use-bundled-plugin-auto-install-disabled\":true");
                    updated = Regex.Replace(updated, "\"electron-desktop-otraces-sample-rate\"\\s*:\\s*[0-9.]+", "\"electron-desktop-otraces-sample-rate\":0");
                    if (!string.Equals(raw, updated, StringComparison.Ordinal))
                    {
                        File.WriteAllText(gsJsonPath, updated, new UTF8Encoding(false));
                        status += 1;
                    }
                }
                catch
                {
                }
            }

            // 2. SQLite (.codex-global-state.sqlite) via winsqlite3.dll nativo do Windows 10/11
            // Esta tabela 'settings' e a verdadeira fonte onde o Electron UI memoriza serviceTier="priority" (2x cota Plus!),
            // reasoningEffort="high"/"xhigh"/"ultra" e electron-direct-app-tools-mcp-enabled=true!
            string gsSqlPath = Path.Combine(codexHome, ".codex-global-state.sqlite");
            if (!File.Exists(gsSqlPath))
            {
                return status;
            }

            try
            {
                string backupOnce = gsSqlPath + ".bak-v1.4";
                if (!File.Exists(backupOnce))
                {
                    try { File.Copy(gsSqlPath, backupOnce, false); } catch { }
                }

                IntPtr db = IntPtr.Zero;
                int rcOpen = sqlite3_open_v2(ToUtf8NullTerminated(gsSqlPath), out db, SQLITE_OPEN_READWRITE, IntPtr.Zero);
                if (rcOpen == SQLITE_OK && db != IntPtr.Zero)
                {
                    try
                    {
                        sqlite3_busy_timeout(db, 2000);
                        IntPtr pragmaErr = IntPtr.Zero;
                        sqlite3_exec(db, ToUtf8NullTerminated("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;"), IntPtr.Zero, IntPtr.Zero, out pragmaErr);
                        if (pragmaErr != IntPtr.Zero) { sqlite3_free(pragmaErr); }

                        var sql = new StringBuilder();
                        sql.AppendLine("BEGIN IMMEDIATE;");

                        if (!allowPriority2x)
                        {
                            // Remove modo Fast/Priority (2x queima de cota Plus!) memorizado por modelo no composer da UI
                            sql.AppendLine("UPDATE settings SET value = '{}' WHERE key = 'composer-speed-by-model-v1' AND value <> '{}';");
                            sql.AppendLine("UPDATE settings SET value = REPLACE(value, '\"serviceTier\":\"priority\"', '\"serviceTier\":null') WHERE key = 'composer-recent-model-configurations-v1' AND value LIKE '%\"priority\"%';");
                        }

                        if (!enableUiPlugins)
                        {
                            string targetReason = mediumEffort ? "medium" : "low";
                            string targetThink = mediumEffort ? "standard" : "min";
                            // Ajusta reasoningEffort/thinkingEffort memorizado no composer para low/min (ou medium/standard em --mid), mantendo 0 plugins e cota 1x
                            sql.AppendLine("UPDATE settings SET value = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(value, '\"reasoningEffort\":\"ultra\"', '\"reasoningEffort\":\"" + targetReason + "\"'), '\"reasoningEffort\":\"xhigh\"', '\"reasoningEffort\":\"" + targetReason + "\"'), '\"reasoningEffort\":\"high\"', '\"reasoningEffort\":\"" + targetReason + "\"'), '\"reasoningEffort\":\"medium\"', '\"reasoningEffort\":\"" + targetReason + "\"'), '\"reasoningEffort\":\"low\"', '\"reasoningEffort\":\"" + targetReason + "\"') WHERE key = 'composer-recent-model-configurations-v1';");
                            sql.AppendLine("UPDATE settings SET value = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(value, '\"thinkingEffort\":\"max\"', '\"thinkingEffort\":\"" + targetThink + "\"'), '\"thinkingEffort\":\"xhigh\"', '\"thinkingEffort\":\"" + targetThink + "\"'), '\"thinkingEffort\":\"extended\"', '\"thinkingEffort\":\"" + targetThink + "\"'), '\"thinkingEffort\":\"standard\"', '\"thinkingEffort\":\"" + targetThink + "\"'), '\"thinkingEffort\":\"min\"', '\"thinkingEffort\":\"" + targetThink + "\"') WHERE key IN ('chatgpt-last-selected-home-model-v1', 'chatgpt-work-model-settings-v1');");
                            sql.AppendLine("UPDATE settings SET value = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(value, '\"syncedEffort\":\"max\"', '\"syncedEffort\":\"" + targetThink + "\"'), '\"syncedEffort\":\"xhigh\"', '\"syncedEffort\":\"" + targetThink + "\"'), '\"syncedEffort\":\"extended\"', '\"syncedEffort\":\"" + targetThink + "\"'), '\"syncedEffort\":\"standard\"', '\"syncedEffort\":\"" + targetThink + "\"'), '\"syncedEffort\":\"min\"', '\"syncedEffort\":\"" + targetThink + "\"') WHERE key = 'chatgpt-work-model-settings-v1';");

                            // Desativa MCP codex_app, statsig_gates, otraces e auto-instalacao de plugins CUA/browser no boot do Electron
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-direct-app-tools-mcp-enabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-harness-statsig-enabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-desktop-otraces-sample-rate', '0');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'computer-use-bundled-plugin-auto-install-disabled', 'true');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'browser-use-bundled-plugin-auto-install-disabled', 'true');");
                        }

                        sql.AppendLine("COMMIT;");
                        sql.AppendLine("PRAGMA optimize;");

                        IntPtr errMsg = IntPtr.Zero;
                        int rcExec = sqlite3_exec(db, ToUtf8NullTerminated(sql.ToString()), IntPtr.Zero, IntPtr.Zero, out errMsg);
                        if (errMsg != IntPtr.Zero)
                        {
                            sqlite3_free(errMsg);
                        }
                        if (rcExec == SQLITE_OK)
                        {
                            status += 2;
                        }
                    }
                    finally
                    {
                        sqlite3_close(db);
                    }
                }
            }
            catch
            {
            }

            return status;
        }

        private static int OptimizeSqliteHomeDatabasesOffline(string sqliteHome)
        {
            if (string.IsNullOrEmpty(sqliteHome) || !Directory.Exists(sqliteHome))
            {
                return 0;
            }

            int optimized = 0;
            try
            {
                foreach (string dbPath in Directory.GetFiles(sqliteHome, "*.sqlite"))
                {
                    try
                    {
                        var fi = new FileInfo(dbPath);
                        bool isBloatedLogs = fi.Name.StartsWith("logs_", StringComparison.OrdinalIgnoreCase) && fi.Length > (2 * 1024 * 1024);
                        IntPtr db = IntPtr.Zero;
                        if (sqlite3_open_v2(ToUtf8NullTerminated(dbPath), out db, SQLITE_OPEN_READWRITE, IntPtr.Zero) == SQLITE_OK && db != IntPtr.Zero)
                        {
                            try
                            {
                                sqlite3_busy_timeout(db, 1500);
                                string maintSql = isBloatedLogs
                                    ? "PRAGMA synchronous=NORMAL; DELETE FROM logs WHERE id < (SELECT COALESCE(MAX(id), 0) - 500 FROM logs); PRAGMA wal_checkpoint(TRUNCATE); VACUUM; PRAGMA optimize;"
                                    : "PRAGMA synchronous=NORMAL; PRAGMA wal_checkpoint(TRUNCATE); PRAGMA optimize;";
                                IntPtr err = IntPtr.Zero;
                                if (sqlite3_exec(db, ToUtf8NullTerminated(maintSql), IntPtr.Zero, IntPtr.Zero, out err) == SQLITE_OK)
                                {
                                    optimized++;
                                }
                                if (err != IntPtr.Zero) { sqlite3_free(err); }
                            }
                            finally
                            {
                                sqlite3_close(db);
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }

            return optimized;
        }

        private static void RunPostBootEconomySentinel(string codexHome, string sqliteHome, string codexCliExe, bool allowPriority2x, bool mediumEffort, string modelOverride)
        {
            string configPath = Path.Combine(codexHome, "config.toml");
            DateTime deadline = DateTime.UtcNow.AddSeconds(15);
            DateTime lastSeenWrite = File.Exists(configPath) ? File.GetLastWriteTimeUtc(configPath) : DateTime.MinValue;
            bool sanitizedPostBootSqlite = false;

            while (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(1500);
                try
                {
                    if (File.Exists(configPath))
                    {
                        DateTime curWrite = File.GetLastWriteTimeUtc(configPath);
                        if (curWrite != lastSeenWrite)
                        {
                            Thread.Sleep(250);
                            ReconcileExistingConfigToml(codexHome, sqliteHome, codexCliExe, false, allowPriority2x, mediumEffort, false, modelOverride);
                            OptimizeGlobalStateSqliteAndJson(codexHome, false, allowPriority2x, mediumEffort);
                            sanitizedPostBootSqlite = true;
                            lastSeenWrite = File.GetLastWriteTimeUtc(configPath);
                        }
                    }
                }
                catch
                {
                }
            }

            if (!sanitizedPostBootSqlite)
            {
                try { OptimizeGlobalStateSqliteAndJson(codexHome, false, allowPriority2x, mediumEffort); } catch { }
            }
        }

        private static string ResolveProfileSlug(string explicitProfile)
        {
            string candidate = explicitProfile;

            if (string.IsNullOrWhiteSpace(candidate))
            {
                string exeName = "gpt";
                try
                {
                    exeName = Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location) ?? "gpt";
                }
                catch
                {
                }

                string normalized = exeName.Trim().ToLowerInvariant();
                if (normalized == "gpt" || normalized == "gpt2" || normalized == "gpt-2" || normalized == "gpt_2")
                {
                    candidate = "conta2";
                }
                else if (normalized.StartsWith("gpt-") && normalized.Length > 4)
                {
                    candidate = normalized.Substring(4);
                }
                else if (normalized.StartsWith("gpt_") && normalized.Length > 4)
                {
                    candidate = normalized.Substring(4);
                }
                else
                {
                    candidate = normalized;
                }
            }

            string slug = Regex.Replace(candidate.Trim().ToLowerInvariant(), @"[^a-z0-9._-]+", "-").Trim('-', '.', '_');
            if (string.IsNullOrEmpty(slug) || slug == "default" || slug == "main" || slug == "primary")
            {
                slug = "conta2";
            }

            return slug;
        }

        private static void EnsureIsolatedDirectoriesAndConfig(
            string codexHome,
            string sqliteHome,
            string userDataDir,
            string codexCliExe,
            string chatGptExe,
            bool enableUiPlugins,
            bool allowPriority2x,
            bool mediumEffort,
            string modelOverride)
        {
            Directory.CreateDirectory(codexHome);
            Directory.CreateDirectory(sqliteHome);
            Directory.CreateDirectory(userDataDir);
            Directory.CreateDirectory(Path.Combine(codexHome, "tools"));

            bool hooksChanged = ProvisionInstructionsToolsAndHooks(codexHome, chatGptExe);

            string configPath = Path.Combine(codexHome, "config.toml");
            if (!File.Exists(configPath))
            {
                string escapedSqlite = sqliteHome.Replace("'", "''");
                string escapedInstr = Path.Combine(codexHome, "model_instructions.md").Replace("'", "''");
                File.WriteAllText(
                    configPath,
                    BuildAutonomousEconomicConfigToml(codexHome, escapedSqlite, escapedInstr, null, null, mediumEffort, modelOverride),
                    new UTF8Encoding(false));
            }

            ReconcileExistingConfigToml(codexHome, sqliteHome, codexCliExe, enableUiPlugins, allowPriority2x, mediumEffort, hooksChanged, modelOverride);
        }

        private static string StripTomlSectionTree(string toml, string serverName)
        {
            // Remove [mcp_servers.<name>] E qualquer sub-tabela [mcp_servers.<name>.*] (ex.: .env) para nao deixar tabela orfa sem 'command'
            string headerPattern = @"(?m)^[ \t]*\[mcp_servers\." + Regex.Escape(serverName) + @"(?:\.[^\]]+)?\][^\r\n]*\r?\n?";
            while (true)
            {
                Match m = Regex.Match(toml, headerPattern);
                if (!m.Success)
                {
                    break;
                }
                int idx = m.Index;
                int bodyStart = m.Index + m.Length;
                Match nextSec = Regex.Match(toml.Substring(bodyStart), @"(?m)^[ \t]*\[");
                int removeEnd = nextSec.Success ? (bodyStart + nextSec.Index) : toml.Length;
                toml = toml.Substring(0, idx).TrimEnd() + "\r\n\r\n" + toml.Substring(removeEnd).TrimStart();
            }
            return toml;
        }

        private static void ReconcileExistingConfigToml(
            string codexHome,
            string sqliteHome,
            string codexCliExe,
            bool enableUiPlugins,
            bool allowPriority2x,
            bool mediumEffort,
            bool forceRefreshHookTrust,
            string modelOverride)
        {
            string configPath = Path.Combine(codexHome, "config.toml");
            if (!File.Exists(configPath))
            {
                return;
            }

            string existing = File.ReadAllText(configPath, Encoding.UTF8);
            string original = existing;

            string escapedSqlite = sqliteHome.Replace("'", "''");
            string instrPath = Path.Combine(codexHome, "model_instructions.md");
            string escapedInstr = instrPath.Replace("'", "''");

            // 1. Garante chaves top-level de isolamento, autonomia, web_search="disabled" (-1.800 toks/turno no Desktop!) e anti-peephole
            if (!string.IsNullOrWhiteSpace(modelOverride))
            {
                UpsertTopLevelTomlKey(ref existing, "model", "\"" + modelOverride.Trim() + "\"", true);
            }
            else
            {
                UpsertTopLevelTomlKey(ref existing, "model", "\"gpt-6.3-astra\"", false);
            }
            UpsertTopLevelTomlKey(ref existing, "cli_auth_credentials_store", "\"file\"", true);
            UpsertTopLevelTomlKey(ref existing, "mcp_oauth_credentials_store", "\"file\"", true);
            UpsertTopLevelTomlKey(ref existing, "sqlite_home", "'" + escapedSqlite + "'", true);
            UpsertTopLevelTomlKey(ref existing, "approval_policy", "\"never\"", true);
            UpsertTopLevelTomlKey(ref existing, "default_permissions", "\":danger-full-access\"", true);
            UpsertTopLevelTomlKey(ref existing, "forced_login_method", "\"chatgpt\"", true);
            UpsertTopLevelTomlKey(ref existing, "model_reasoning_effort", mediumEffort ? "\"medium\"" : "\"low\"", true);
            UpsertTopLevelTomlKey(ref existing, "model_verbosity", "\"low\"", true);
            UpsertTopLevelTomlKey(ref existing, "model_reasoning_summary", "\"none\"", true);
            UpsertTopLevelTomlKey(ref existing, "personality", "\"none\"", true);
            UpsertTopLevelTomlKey(ref existing, "web_search", "\"disabled\"", true);
            UpsertTopLevelTomlKey(ref existing, "model_instructions_file", "'" + escapedInstr + "'", true);
            UpsertTopLevelTomlKey(ref existing, "include_permissions_instructions", "false", true);
            UpsertTopLevelTomlKey(ref existing, "include_apps_instructions", "false", true);
            UpsertTopLevelTomlKey(ref existing, "include_collaboration_mode_instructions", "false", true);
            UpsertTopLevelTomlKey(ref existing, "include_environment_context", "false", true);
            UpsertTopLevelTomlKey(ref existing, "include_environment_context_time", "false", true);
            UpsertTopLevelTomlKey(ref existing, "allow_login_shell", "false", true);
            UpsertTopLevelTomlKey(ref existing, "check_for_update_on_startup", "false", true);
            UpsertTopLevelTomlKey(ref existing, "suppress_unstable_features_warning", "true", true);
            UpsertTopLevelTomlKey(ref existing, "disable_paste_burst", "true", true);
            UpsertTopLevelTomlKey(ref existing, "tool_output_token_limit", "4940", true);
            UpsertTopLevelTomlKey(ref existing, "model_auto_compact_token_limit", "58000", true);
            UpsertTopLevelTomlKey(ref existing, "project_doc_max_bytes", "8000", true);

            // 2. Remove service_tier = "priority" reinjetado pelo Electron (queima 2x a cota Plus!)
            if (!allowPriority2x)
            {
                existing = Regex.Replace(existing, @"(?m)^\s*service_tier\s*=\s*""priority""\s*\r?\n?", "");
            }

            // 3. No modo economico + alta performance padrao: zera notify CUA pos-turno, pre-aquece V8 isolate, compactacao async e desliga telemetria/login-profile
            if (!enableUiPlugins)
            {
                UpsertTopLevelTomlKey(ref existing, "notify", "[]", true);
                existing = EnsureAndForceSectionBooleanKey(existing, "[analytics]", "enabled", "false");
                existing = EnsureAndForceSectionBooleanKey(existing, "[feedback]", "enabled", "false");
                existing = EnsureAndForceSectionBooleanKey(existing, "[shell_environment_policy]", "experimental_use_profile", "false");
                existing = ForceSectionBooleanKey(existing, "[agents]", "enabled", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "fast_mode", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "ultrafast_mode", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "code_mode_prewarm", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "restored_history_prewarm", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "async_compaction", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "local_thread_store_compression", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "shell_snapshot", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "tool_call_mcp_elicitation", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "plugins", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "image_generation", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "view_image", "true");
                existing = ForceSectionBooleanKey(existing, "[features]", "tool_suggest", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "sleep_tool", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "send_message_to_user_async", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "default_mode_request_user_input", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "guardian_approval", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "pets", "false");
                existing = ForceSectionBooleanKey(existing, "[features]", "pets_creation", "false");
                existing = Regex.Replace(existing, @"(?m)^[ \t]*omit_tool_namespace_descriptions[ \t]*=[^\r\n]+\r?\n?", "");
                existing = Regex.Replace(existing, @"(?m)^[ \t]*defer_async_user_messaging[ \t]*=[^\r\n]+\r?\n?", "");

                existing = StripTomlSectionTree(existing, "node_repl");
                existing = StripTomlSectionTree(existing, "cua_repl");

                foreach (string plug in DisabledPluginsCatalog)
                {
                    string header = "[plugins.\"" + plug + "\"]";
                    if (existing.IndexOf(header, StringComparison.Ordinal) >= 0)
                    {
                        existing = ForceSectionBooleanKey(existing, header, "enabled", "false");
                    }
                    else
                    {
                        existing = existing.TrimEnd() + "\r\n\r\n" + header + "\r\nenabled = false\r\n";
                    }
                }

                // 4. Desativa skills globais (.agents/skills e skills/.system) para zerar <skills_instructions> (-335 toks/turno)
                foreach (string skPath in DiscoverGlobalSkillPaths(codexHome))
                {
                    string norm = skPath.Replace("\\", "/");
                    if (existing.IndexOf(norm, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        existing = existing.TrimEnd() + "\r\n\r\n[[skills.config]]\r\npath = \"" + norm + "\"\r\nenabled = false\r\n";
                    }
                }
            }

            // 5. Atualiza/garante Hook Trust [hooks.state.'...'] se ausente ou se hooks/guardrail mudaram
            bool hasHookTrust = existing.IndexOf("[hooks.state.", StringComparison.Ordinal) >= 0;
            if ((!hasHookTrust || forceRefreshHookTrust) && File.Exists(Path.Combine(codexHome, "hooks.json")))
            {
                // Salva config parcial antes de chamar app-server hooks/list para que o parser carregue estado limpo
                if (!string.Equals(original, existing, StringComparison.Ordinal))
                {
                    File.WriteAllText(configPath, existing, new UTF8Encoding(false));
                    original = existing;
                }

                string hookKey;
                string hookHash;
                if (TryQueryHookTrustHash(codexCliExe, codexHome, out hookKey, out hookHash) &&
                    !string.IsNullOrEmpty(hookKey) && !string.IsNullOrEmpty(hookHash))
                {
                    string escapedHookKey = hookKey.Replace("'", "''");
                    string sectionHeader = "[hooks.state.'" + escapedHookKey + "']";
                    if (existing.IndexOf(sectionHeader, StringComparison.Ordinal) >= 0)
                    {
                        existing = ForceSectionStringKey(existing, sectionHeader, "trusted_hash", "\"" + hookHash + "\"");
                        existing = ForceSectionBooleanKey(existing, sectionHeader, "enabled", "true");
                    }
                    else
                    {
                        existing = existing.TrimEnd() + "\r\n\r\n" + sectionHeader + "\r\n" +
                                   "enabled = true\r\n" +
                                   "trusted_hash = \"" + hookHash + "\"\r\n";
                    }
                }
            }

            if (!string.Equals(original, existing, StringComparison.Ordinal))
            {
                File.WriteAllText(configPath, existing, new UTF8Encoding(false));
            }
        }

        private static List<string> DiscoverGlobalSkillPaths(string codexHome)
        {
            var result = new List<string>();
            var roots = new List<string>();

            try
            {
                string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                roots.Add(Path.Combine(userHome, ".agents", "skills"));
                roots.Add(Path.Combine(codexHome, "skills", ".system"));

                foreach (string r in roots)
                {
                    if (!Directory.Exists(r))
                    {
                        continue;
                    }
                    foreach (string dir in Directory.GetDirectories(r))
                    {
                        string sk = Path.Combine(dir, "SKILL.md");
                        if (File.Exists(sk))
                        {
                            result.Add(sk);
                        }
                    }
                }
            }
            catch
            {
            }

            return result;
        }

        private static void UpsertTopLevelTomlKey(ref string toml, string key, string valueLiteral, bool overwriteExisting)
        {
            int firstSection = FindFirstSectionIndex(toml);
            string topPart = firstSection >= 0 ? toml.Substring(0, firstSection) : toml;
            string restPart = firstSection >= 0 ? toml.Substring(firstSection) : string.Empty;

            string pattern = @"(?m)^([ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)([^\r\n]+)\r?$";
            if (Regex.IsMatch(topPart, pattern))
            {
                if (overwriteExisting)
                {
                    string safeRepl = (key + " = " + valueLiteral).Replace("$", "$$");
                    topPart = Regex.Replace(topPart, @"(?m)^[ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*[^\r\n]+", safeRepl);
                    toml = topPart + restPart;
                }
                return;
            }

            topPart = topPart.TrimEnd() + "\r\n" + key + " = " + valueLiteral + "\r\n\r\n";
            toml = topPart + restPart;
        }

        private static int FindFirstSectionIndex(string toml)
        {
            Match m = Regex.Match(toml, @"(?m)^[ \t]*\[");
            return m.Success ? m.Index : -1;
        }

        private static string EnsureAndForceSectionBooleanKey(string toml, string exactSectionHeader, string key, string boolLiteral)
        {
            if (toml.IndexOf(exactSectionHeader, StringComparison.Ordinal) < 0)
            {
                toml = toml.TrimEnd() + "\r\n\r\n" + exactSectionHeader + "\r\n" + key + " = " + boolLiteral + "\r\n";
                return toml;
            }
            return ForceSectionRawKey(toml, exactSectionHeader, key, boolLiteral);
        }

        private static string ForceSectionBooleanKey(string toml, string exactSectionHeader, string key, string boolLiteral)
        {
            return ForceSectionRawKey(toml, exactSectionHeader, key, boolLiteral);
        }

        private static string ForceSectionStringKey(string toml, string exactSectionHeader, string key, string quotedLiteral)
        {
            return ForceSectionRawKey(toml, exactSectionHeader, key, quotedLiteral);
        }

        private static string ForceSectionRawKey(string toml, string exactSectionHeader, string key, string rawLiteral)
        {
            int idx = toml.IndexOf(exactSectionHeader, StringComparison.Ordinal);
            if (idx < 0)
            {
                return toml;
            }

            int afterHeader = toml.IndexOf('\n', idx);
            if (afterHeader < 0)
            {
                return toml + "\r\n" + key + " = " + rawLiteral + "\r\n";
            }
            int bodyStart = afterHeader + 1;

            Match nextSec = Regex.Match(toml.Substring(bodyStart), @"(?m)^[ \t]*\[");
            int bodyLen = nextSec.Success ? nextSec.Index : (toml.Length - bodyStart);
            string body = toml.Substring(bodyStart, bodyLen);

            string keyPat = @"(?m)^[ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*[^\r\n]+";
            if (Regex.IsMatch(body, keyPat))
            {
                string safeRepl = (key + " = " + rawLiteral).Replace("$", "$$");
                body = Regex.Replace(body, keyPat, safeRepl);
            }
            else
            {
                body = key + " = " + rawLiteral + "\r\n" + body;
            }

            return toml.Substring(0, bodyStart) + body + toml.Substring(bodyStart + bodyLen);
        }

        private static string BuildAutonomousEconomicConfigToml(
            string codexHome,
            string escapedSqlite,
            string escapedInstr,
            string hookKey,
            string hookTrustedHash,
            bool mediumEffort,
            string modelOverride)
        {
            string chosenModel = string.IsNullOrWhiteSpace(modelOverride) ? "gpt-6.3-astra" : modelOverride.Trim();
            var sb = new StringBuilder();
            sb.AppendLine("# Configuracao isolada gerada por gpt.exe v1.7.0.0 (" + LauncherVersionStamp + ")");
            sb.AppendLine("model = \"" + chosenModel + "\"");
            sb.AppendLine("model_reasoning_effort = \"" + (mediumEffort ? "medium" : "low") + "\"");
            sb.AppendLine("model_verbosity = \"low\"");
            sb.AppendLine("model_reasoning_summary = \"none\"");
            sb.AppendLine("personality = \"none\"");
            sb.AppendLine("web_search = \"disabled\"");
            sb.AppendLine("approval_policy = \"never\"");
            sb.AppendLine("default_permissions = \":danger-full-access\"");
            sb.AppendLine("forced_login_method = \"chatgpt\"");
            sb.AppendLine("cli_auth_credentials_store = \"file\"");
            sb.AppendLine("mcp_oauth_credentials_store = \"file\"");
            sb.AppendLine("sqlite_home = '" + escapedSqlite + "'");
            sb.AppendLine("model_instructions_file = '" + escapedInstr + "'");
            sb.AppendLine("include_permissions_instructions = false");
            sb.AppendLine("include_apps_instructions = false");
            sb.AppendLine("include_collaboration_mode_instructions = false");
            sb.AppendLine("include_environment_context = false");
            sb.AppendLine("include_environment_context_time = false");
            sb.AppendLine("allow_login_shell = false");
            sb.AppendLine("check_for_update_on_startup = false");
            sb.AppendLine("suppress_unstable_features_warning = true");
            sb.AppendLine("disable_paste_burst = true");
            sb.AppendLine("notify = []");
            sb.AppendLine("tool_output_token_limit = 4940");
            sb.AppendLine("model_auto_compact_token_limit = 58000");
            sb.AppendLine("compact_prompt = \"Preserve apenas: objetivo UI/UX, tokens/componentes/CSS editados, problemas visuais resolvidos, falhas pendentes e proximo passo. Omita logs.\"");
            sb.AppendLine("project_doc_max_bytes = 8000");
            sb.AppendLine("project_doc_fallback_filenames = [\"GEMINI.md\"]");
            sb.AppendLine();
            sb.AppendLine("[analytics]");
            sb.AppendLine("enabled = false");
            sb.AppendLine();
            sb.AppendLine("[feedback]");
            sb.AppendLine("enabled = false");
            sb.AppendLine();
            sb.AppendLine("[shell_environment_policy]");
            sb.AppendLine("experimental_use_profile = false");
            sb.AppendLine();
            sb.AppendLine("[windows]");
            sb.AppendLine("sandbox = \"unelevated\"");
            sb.AppendLine();
            sb.AppendLine("[agents]");
            sb.AppendLine("enabled = false");
            sb.AppendLine("max_concurrent_threads_per_session = 2");
            sb.AppendLine();
            sb.AppendLine("[memories]");
            sb.AppendLine("generate_memories = false");
            sb.AppendLine("use_memories = false");
            sb.AppendLine();
            sb.AppendLine("[features]");
            sb.AppendLine("hooks = true");
            sb.AppendLine("enable_request_compression = true");
            sb.AppendLine("app_server_websocket_compression = true");
            sb.AppendLine("local_thread_store_compression = true");
            sb.AppendLine("code_mode_prewarm = true");
            sb.AppendLine("restored_history_prewarm = true");
            sb.AppendLine("async_compaction = true");
            sb.AppendLine("shell_snapshot = true");
            sb.AppendLine("fast_mode = false");
            sb.AppendLine("ultrafast_mode = false");
            sb.AppendLine("code_mode_host = true");
            sb.AppendLine("code_mode_host_output_truncation = true");
            sb.AppendLine("code_mode_mcp_result_dedup = true");
            sb.AppendLine("defer_environment_context = true");
            sb.AppendLine("defer_current_time_tool = true");
            sb.AppendLine("send_message_to_user_async = false");
            sb.AppendLine("default_mode_request_user_input = false");
            sb.AppendLine("sleep_tool = false");
            sb.AppendLine("omit_skill_descriptions = true");
            sb.AppendLine("compress_skill_paths = true");
            sb.AppendLine("skip_host_skill_discovery = true");
            sb.AppendLine("compact_filesystem_context = true");
            sb.AppendLine("cwd_relative_turn_diffs = true");
            sb.AppendLine("hide_model_catalog_in_context = true");
            sb.AppendLine("compaction_image_budget = true");
            sb.AppendLine("unified_image_budget = true");
            sb.AppendLine("mcp_lazy_stdio_startup = true");
            sb.AppendLine("tool_call_mcp_elicitation = false");
            sb.AppendLine("plugins = false");
            sb.AppendLine("image_generation = false");
            sb.AppendLine("view_image = true");
            sb.AppendLine("tool_suggest = false");
            sb.AppendLine("apps = false");
            sb.AppendLine("memories = false");
            sb.AppendLine("chronicle = false");
            sb.AppendLine("pets = false");
            sb.AppendLine("pets_creation = false");
            sb.AppendLine("guardian_approval = false");
            sb.AppendLine();

            if (!string.IsNullOrEmpty(hookKey) && !string.IsNullOrEmpty(hookTrustedHash))
            {
                sb.AppendLine("[hooks.state.'" + hookKey.Replace("'", "''") + "']");
                sb.AppendLine("enabled = true");
                sb.AppendLine("trusted_hash = \"" + hookTrustedHash + "\"");
                sb.AppendLine();
            }

            foreach (string plug in DisabledPluginsCatalog)
            {
                sb.AppendLine("[plugins.\"" + plug + "\"]");
                sb.AppendLine("enabled = false");
            }

            foreach (string skPath in DiscoverGlobalSkillPaths(codexHome))
            {
                sb.AppendLine("[[skills.config]]");
                sb.AppendLine("path = \"" + skPath.Replace("\\", "/") + "\"");
                sb.AppendLine("enabled = false");
            }

            sb.AppendLine();
            sb.AppendLine("[desktop]");
            sb.AppendLine("followUpQueueMode = \"steer\"");
            sb.AppendLine("integratedTerminalShell = \"powershell\"");
            sb.AppendLine("preventSleepWhileRunning = true");
            sb.AppendLine("conversationDetailMode = \"STEPS_COMMANDS\"");
            sb.AppendLine("ambient-suggestions-enabled = false");
            sb.AppendLine("worktree-auto-cleanup-enabled = true");
            sb.AppendLine("worktree-keep-count = 6");
            return sb.ToString();
        }

        private static bool NeedsManagedUpdate(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return true;
            }
            try
            {
                string txt = File.ReadAllText(filePath, Encoding.UTF8);
                return txt.IndexOf(LauncherVersionStamp, StringComparison.Ordinal) < 0;
            }
            catch
            {
                return true;
            }
        }

        private static bool ProvisionInstructionsToolsAndHooks(string codexHome, string chatGptExe)
        {
            var utf8NoBom = new UTF8Encoding(false);
            string toolsDir = Path.Combine(codexHome, "tools");
            Directory.CreateDirectory(toolsDir);
            bool hooksChanged = false;

            string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string aiMemExe = Path.Combine(userHome, ".ai-memory", "bin", "ai-memory.exe");

            string readJsPath = Path.Combine(toolsDir, "cx-read.js");
            string uiJsPath = Path.Combine(toolsDir, "cx-ui.js");
            string slimJsPath = Path.Combine(toolsDir, "cx-slim.js");

            // 1. model_instructions.md v1.5: Especialista Sênior UI/UX + Anti-Fatiamento cx-read + Auditoria Visual cx-ui (0 MCP overhead!)
            string instrPath = Path.Combine(codexHome, "model_instructions.md");
            if (NeedsManagedUpdate(instrPath))
            {
                string instrContent =
                    "<!-- " + LauncherVersionStamp + " -->\n" +
                    "Você é Codex (GPT-6), Engenheiro Sênior de Produto, Frontend e Especialista em UI/UX no Windows (PowerShell).\n" +
                    "- Responda em PT-BR direto: entregas visuais/técnicas aplicadas, validação responsiva e limitações. Zero preâmbulo ou despejo de logs.\n" +
                    "- Autonomia ponta a ponta: pedidos de ação autorizam inspecionar, projetar, editar TSX/CSS, testar e validar Mobile + Desktop até concluir. Preserve dados/sessões e nunca exponha segredos/`Env:`.\n" +
                    "- Excelência em UI/UX & Frontend:\n" +
                    "  1. Hierarquia & Conversão (CRO): 1 CTA primário dominante por dobra, fluxo intuitivo (baixa carga cognitiva, Hick/Fitts), ritmo espacial `4px/8px`, tipografia e contraste legíveis (`WCAG AA >= 4.5:1` texto, `>= 3:1` UI).\n" +
                    "  2. Mobile-First + Desktop (`390x844` e `1440x900`): alvos de toque `>= 44x44px` em CTAs (`>= 36px` controles), zero overflow horizontal (`min-w-0`, `flex-wrap`, `clamp()`, grids fluidos) e ações-chave acessíveis.\n" +
                    "  3. Design System & Estados: reuse tokens/variáveis CSS (`:root`) existentes; cubra estados `default`, `hover`, `focus-visible`, `active`, `disabled`, `loading`, `empty` e `error`; semântica acessível (`aria-*`, teclado) e transições suaves (`transform`/`opacity`).\n" +
                    "- Anti-Fatiamento & Economia Extrema (`<= 3–4` turnos `functions.exec` por pedido; cada turno extra recobra todo o histórico):\n" +
                    "  1. **PROIBIDO fatiar leitura** em loops de `Select-Object -Skip/-First` (`15–60` linhas por turno). Leia múltiplos arquivos coesos em **1 único turno** com `node \"" + readJsPath + "\" <arq1.tsx> <arq2.ts>` (arquivos `<= 494` linhas vêm inteiros numerados; maiores trazem topo 1-85 + mapa estrutural `Lini-Lfim` para ler `arq.tsx:120-450` de uma vez). Para cruzar JSX e CSS sem fatiar folhas grandes, use `node \"" + readJsPath + "\" --css-for <Comp.tsx> <estilo.css>`.\n" +
                    "  2. Encadeie busca (`rg -n`), leitura `cx-read.js`, `await tools.apply_patch(...)` e build/typecheck filtrado (`login: false`, `max_output_tokens <= 4940`, `yield_time_ms >= 30000`, `String.raw` em JS) no menor número de scripts V8 `exec`.\n" +
                    "  3. Validação UI/UX real (0 MCP): rode `node \"" + uiJsPath + "\" <url>` para auditar Mobile (`390x844`) + Desktop (`1440x900`) em paralelo (detecta overflow horizontal, botões `<36px`, textos cortados, imagens quebradas e erros de console) e inspecione os JPEGs compactos gerados com `await tools.view_image({ path })`.\n" +
                    "- Memória CLI (0 MCP): `" + aiMemExe + "` (`search`, `recent`, `read-page`, `write-page`, `call`).\n";
                File.WriteAllText(instrPath, instrContent, utf8NoBom);
            }

            // 1b. Leitor Estrutural Anti-Fatiamento cx-read.js (elimina 14-17 fatias de .tsx/.css/.md; cruza JSX <-> CSS em 1 turno!)
            if (NeedsManagedUpdate(readJsPath))
            {
                string readJs =
                    "#!/usr/bin/env node\n" +
                    "// " + LauncherVersionStamp + "\n" +
                    "\"use strict\";\n" +
                    "const fs = require(\"fs\");\n" +
                    "const path = require(\"path\");\n" +
                    "function loadLines(p) {\n" +
                    "  const raw = fs.readFileSync(p, \"utf8\").replace(/^\\uFEFF/, \"\");\n" +
                    "  return raw.split(/\\r?\\n/);\n" +
                    "}\n" +
                    "function buildOutline(filePath, lines) {\n" +
                    "  const ext = path.extname(filePath).toLowerCase();\n" +
                    "  const items = [];\n" +
                    "  if (ext === \".md\") {\n" +
                    "    for (let i = 0; i < lines.length; i++) {\n" +
                    "      if (/^#{1,4}\\s+/.test(lines[i])) items.push(`  L${i + 1}: ${lines[i].trim().slice(0, 95)}`);\n" +
                    "    }\n" +
                    "    return items;\n" +
                    "  }\n" +
                    "  if (ext === \".css\" || ext === \".scss\") {\n" +
                    "    let depth = 0, blockStart = -1, blockHead = \"\";\n" +
                    "    for (let i = 0; i < lines.length; i++) {\n" +
                    "      const t = lines[i].trim();\n" +
                    "      if (depth === 0 && t && !t.startsWith(\"/*\") && !t.startsWith(\"*\") && t.includes(\"{\")) {\n" +
                    "        blockStart = i + 1;\n" +
                    "        blockHead = t.split(\"{\")[0].trim().slice(0, 85);\n" +
                    "      }\n" +
                    "      for (const ch of t) {\n" +
                    "        if (ch === \"{\") depth++;\n" +
                    "        else if (ch === \"}\") {\n" +
                    "          depth = Math.max(0, depth - 1);\n" +
                    "          if (depth === 0 && blockStart > 0) {\n" +
                    "            if (blockHead.startsWith(\"@\") || blockHead.startsWith(\":root\") || (i + 1 - blockStart) >= 6 || items.length < 45) {\n" +
                    "              items.push(`  L${blockStart}-L${i + 1}: ${blockHead}`);\n" +
                    "            }\n" +
                    "            blockStart = -1;\n" +
                    "          }\n" +
                    "        }\n" +
                    "      }\n" +
                    "    }\n" +
                    "    return items.slice(0, 80);\n" +
                    "  }\n" +
                    "  for (let i = 0; i < lines.length; i++) {\n" +
                    "    const l = lines[i], t = l.trim();\n" +
                    "    if (!t || t.startsWith(\"//\")) continue;\n" +
                    "    if (/^(?:export\\s+)?(?:default\\s+)?(?:async\\s+)?(?:function|class|interface|type|enum)\\s+[A-Za-z0-9_]+/.test(t) ||\n" +
                    "        /^(?:export\\s+)?const\\s+[A-Za-z0-9_]+\\s*=\\s*(?:async\\s*)?(?:\\([^)]*\\)|[A-Za-z0-9_]+)\\s*=>/.test(t) ||\n" +
                    "        /^(?:export\\s+)?const\\s+[A-Z][A-Za-z0-9_]*\\s*[:=]/.test(t) ||\n" +
                    "        /<(?:header|nav|main|section|aside|footer|dialog|form)\\b/i.test(t)) {\n" +
                    "      items.push(`  L${i + 1}: ${t.slice(0, 95)}`);\n" +
                    "    }\n" +
                    "  }\n" +
                    "  return items.slice(0, 85);\n" +
                    "}\n" +
                    "function extractCssFor(compPath, cssPaths) {\n" +
                    "  const compTxt = fs.readFileSync(compPath, \"utf8\");\n" +
                    "  const compTokens = new Set();\n" +
                    "  const prefixes = [];\n" +
                    "  for (const m of compTxt.matchAll(/([a-zA-Z][a-zA-Z0-9_-]{1,50})\\$\\{/g)) prefixes.push(m[1]);\n" +
                    "  for (const m of compTxt.matchAll(/[a-zA-Z][a-zA-Z0-9_-]{2,55}/g)) compTokens.add(m[0]);\n" +
                    "  const out = [`=== CSS MATCHED FOR ${compPath} ===`];\n" +
                    "  for (const cp of cssPaths) {\n" +
                    "    if (!fs.existsSync(cp)) { out.push(`[ausente] ${cp}`); continue; }\n" +
                    "    const lines = loadLines(cp);\n" +
                    "    out.push(`--- ${cp} (${lines.length} linhas totais) ---`);\n" +
                    "    const matchedLines = new Set();\n" +
                    "    function selectorMatches(sel) {\n" +
                    "      if (/:root\\b|\\[data-theme/i.test(sel)) return true;\n" +
                    "      for (const cm of sel.matchAll(/[.#]([a-zA-Z][a-zA-Z0-9_-]{1,55})/g)) {\n" +
                    "        const cls = cm[1];\n" +
                    "        if (compTokens.has(cls) || prefixes.some((p) => cls.startsWith(p))) return true;\n" +
                    "      }\n" +
                    "      return false;\n" +
                    "    }\n" +
                    "    let i = 0;\n" +
                    "    while (i < lines.length) {\n" +
                    "      const t = lines[i].trim();\n" +
                    "      if (t.startsWith(\"@media\") || t.startsWith(\"@container\") || t.startsWith(\"@supports\")) {\n" +
                    "        const mediaStart = i; let depth = 0, mediaEnd = i;\n" +
                    "        for (let j = i; j < lines.length; j++) {\n" +
                    "          for (const ch of lines[j]) { if (ch === \"{\") depth++; else if (ch === \"}\") depth--; }\n" +
                    "          if (depth <= 0 && lines[j].includes(\"}\")) { mediaEnd = j; break; }\n" +
                    "        }\n" +
                    "        let innerHits = [];\n" +
                    "        let k = mediaStart + 1;\n" +
                    "        while (k < mediaEnd) {\n" +
                    "          const kt = lines[k].trim();\n" +
                    "          if (kt && !kt.startsWith(\"/*\") && kt.includes(\"{\")) {\n" +
                    "            let sel = kt.split(\"{\")[0];\n" +
                    "            let rStart = k, rDepth = 0, rEnd = k;\n" +
                    "            for (let r = k; r <= mediaEnd; r++) {\n" +
                    "              for (const ch of lines[r]) { if (ch === \"{\") rDepth++; else if (ch === \"}\") rDepth--; }\n" +
                    "              if (rDepth <= 0 && lines[r].includes(\"}\")) { rEnd = r; break; }\n" +
                    "            }\n" +
                    "            if (selectorMatches(sel)) { for (let x = rStart; x <= rEnd; x++) innerHits.push(x); }\n" +
                    "            k = rEnd + 1;\n" +
                    "          } else k++;\n" +
                    "        }\n" +
                    "        if (innerHits.length > 0) {\n" +
                    "          matchedLines.add(mediaStart);\n" +
                    "          for (const h of innerHits) matchedLines.add(h);\n" +
                    "          matchedLines.add(mediaEnd);\n" +
                    "        }\n" +
                    "        i = mediaEnd + 1;\n" +
                    "      } else if (t && !t.startsWith(\"/*\") && t.includes(\"{\")) {\n" +
                    "        let selStart = i;\n" +
                    "        while (selStart > 0 && lines[selStart - 1].trim().endsWith(\",\")) selStart--;\n" +
                    "        const fullSel = lines.slice(selStart, i + 1).join(\" \").split(\"{\")[0];\n" +
                    "        let depth = 0, rEnd = i;\n" +
                    "        for (let j = i; j < lines.length; j++) {\n" +
                    "          for (const ch of lines[j]) { if (ch === \"{\") depth++; else if (ch === \"}\") depth--; }\n" +
                    "          if (depth <= 0 && lines[j].includes(\"}\")) { rEnd = j; break; }\n" +
                    "        }\n" +
                    "        if (selectorMatches(fullSel)) { for (let x = selStart; x <= rEnd; x++) matchedLines.add(x); }\n" +
                    "        i = rEnd + 1;\n" +
                    "      } else i++;\n" +
                    "    }\n" +
                    "    const sorted = Array.from(matchedLines).sort((a, b) => a - b);\n" +
                    "    let prev = -2;\n" +
                    "    for (const ln of sorted.slice(0, 286)) {\n" +
                    "      if (prev >= 0 && ln > prev + 1) out.push(\"  ...\");\n" +
                    "      out.push(`${ln + 1}| ${lines[ln].replace(/\\s+$/, \"\")}`);\n" +
                    "      prev = ln;\n" +
                    "    }\n" +
                    "    if (sorted.length > 286) out.push(`  [+${sorted.length - 286} linhas CSS omitidas; leia intervalos especificos com cx-read.js ${cp}:ini-fim]`);\n" +
                    "  }\n" +
                    "  return out.join(\"\\n\");\n" +
                    "}\n" +
                    "function parseTarget(spec) {\n" +
                    "  const m = spec.match(/^(.*?):(\\d+-\\d+(?:,\\d+-\\d+)*)$/);\n" +
                    "  if (!m) return { file: spec, ranges: null };\n" +
                    "  const ranges = m[2].split(\",\").map((r) => { const [a, b] = r.split(\"-\").map(Number); return [Math.max(1, a), Math.max(a, b)]; });\n" +
                    "  return { file: m[1], ranges };\n" +
                    "}\n" +
                    "const av = process.argv.slice(2);\n" +
                    "let outlineOnly = false, cssForMode = false, maxFull = 494; const targets = [];\n" +
                    "for (let i = 0; i < av.length; i++) {\n" +
                    "  if (av[i] === \"--outline\") outlineOnly = true;\n" +
                    "  else if (av[i] === \"--css-for\") cssForMode = true;\n" +
                    "  else if (av[i] === \"--max-full\" && i + 1 < av.length) maxFull = parseInt(av[++i], 10) || 494;\n" +
                    "  else targets.push(av[i]);\n" +
                    "}\n" +
                    "if (cssForMode && targets.length >= 2) {\n" +
                    "  process.stdout.write(extractCssFor(targets[0], targets.slice(1)) + \"\\n\");\n" +
                    "  process.exit(0);\n" +
                    "}\n" +
                    "for (const rawSpec of targets) {\n" +
                    "  const { file, ranges } = parseTarget(rawSpec);\n" +
                    "  if (!fs.existsSync(file)) { process.stdout.write(`=== [NAO ENCONTRADO] ${file} ===\\n`); continue; }\n" +
                    "  const lines = loadLines(file);\n" +
                    "  if (outlineOnly) {\n" +
                    "    process.stdout.write(`=== OUTLINE ${file} (${lines.length} linhas) ===\\n` + buildOutline(file, lines).join(\"\\n\") + \"\\n\");\n" +
                    "  } else if (ranges) {\n" +
                    "    process.stdout.write(`=== ${file} (${lines.length} linhas | trechos ${ranges.map((r) => r.join(\"-\")).join(\",\")}) ===\\n`);\n" +
                    "    for (const [s, e] of ranges) {\n" +
                    "      const end = Math.min(lines.length, e);\n" +
                    "      for (let k = s; k <= end; k++) process.stdout.write(`${k}| ${lines[k - 1].replace(/\\s+$/, \"\")}\\n`);\n" +
                    "    }\n" +
                    "  } else if (lines.length <= maxFull) {\n" +
                    "    process.stdout.write(`=== ${file} (1-${lines.length} COMPLETO — nao releia em fatias) ===\\n`);\n" +
                    "    for (let k = 0; k < lines.length; k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\\s+$/, \"\")}\\n`);\n" +
                    "  } else {\n" +
                    "    process.stdout.write(`=== ${file} (${lines.length} linhas > ${maxFull} — TOPO 1-85 + MAPA ESTRUTURAL; leia blocos exatos com ${file}:ini-fim) ===\\n`);\n" +
                    "    for (let k = 0; k < Math.min(85, lines.length); k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\\s+$/, \"\")}\\n`);\n" +
                    "    process.stdout.write(`--- MAPA ESTRUTURAL (${file}) ---\\n` + buildOutline(file, lines).join(\"\\n\") + \"\\n\");\n" +
                    "  }\n" +
                    "}\n";
                File.WriteAllText(readJsPath, readJs, utf8NoBom);
            }

            // 1c. Auditor Responsivo & Visual UI/UX cx-ui.js (0 MCP schema tokens! Playwright Mobile 390x844 + Desktop 1440x900 + JPEGs leves ~60KB)
            if (NeedsManagedUpdate(uiJsPath))
            {
                string uiJs =
                    "#!/usr/bin/env node\n" +
                    "// " + LauncherVersionStamp + "\n" +
                    "\"use strict\";\n" +
                    "const fs = require(\"fs\");\n" +
                    "const os = require(\"os\");\n" +
                    "const path = require(\"path\");\n" +
                    "function resolvePlaywright() {\n" +
                    "  const roots = [];\n" +
                    "  let cur = process.cwd();\n" +
                    "  for (let d = 0; d < 8 && cur; d++) {\n" +
                    "    roots.push(path.join(cur, \"node_modules\", \"playwright\"));\n" +
                    "    const parent = path.dirname(cur); if (parent === cur) break; cur = parent;\n" +
                    "  }\n" +
                    "  roots.push(\"D:\\\\DESENVOLVIMENTO\\\\npm-global\\\\node_modules\\\\playwright\");\n" +
                    "  if (process.env.APPDATA) roots.push(path.join(process.env.APPDATA, \"npm\", \"node_modules\", \"playwright\"));\n" +
                    "  for (const candidate of roots) { if (fs.existsSync(candidate)) return require(candidate); }\n" +
                    "  return require(\"playwright\");\n" +
                    "}\n" +
                    "async function launchChromium(pw) {\n" +
                    "  for (const opts of [{ headless: true }, { headless: true, channel: \"chrome\" }, { headless: true, channel: \"msedge\" }]) {\n" +
                    "    try { return await pw.chromium.launch(opts); } catch (_) {}\n" +
                    "  }\n" +
                    "  throw new Error(\"Nao foi possivel iniciar Chromium/Chrome/Edge via Playwright.\");\n" +
                    "}\n" +
                    "(async () => {\n" +
                    "  const av = process.argv.slice(2);\n" +
                    "  let url = \"\", selector = \"\", clickSel = \"\", outDir = os.tmpdir(), waitMs = 700, mode = \"both\";\n" +
                    "  for (let i = 0; i < av.length; i++) {\n" +
                    "    const a = av[i];\n" +
                    "    if (a === \"--selector\" && i + 1 < av.length) selector = av[++i];\n" +
                    "    else if (a === \"--click\" && i + 1 < av.length) clickSel = av[++i];\n" +
                    "    else if (a === \"--out-dir\" && i + 1 < av.length) outDir = av[++i];\n" +
                    "    else if (a === \"--wait\" && i + 1 < av.length) waitMs = parseInt(av[++i], 10) || 700;\n" +
                    "    else if (a === \"--mobile-only\") mode = \"mobile\";\n" +
                    "    else if (a === \"--desktop-only\") mode = \"desktop\";\n" +
                    "    else if (!url) url = a;\n" +
                    "  }\n" +
                    "  if (!url) { process.stderr.write(\"Uso: node cx-ui.js <url> [--selector css] [--click css] [--wait ms]\\n\"); process.exit(2); }\n" +
                    "  fs.mkdirSync(outDir, { recursive: true });\n" +
                    "  const pw = resolvePlaywright();\n" +
                    "  const browser = await launchChromium(pw);\n" +
                    "  const profiles = [];\n" +
                    "  if (mode !== \"desktop\") profiles.push({ name: \"mobile\", viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });\n" +
                    "  if (mode !== \"mobile\") profiles.push({ name: \"desktop\", viewport: { width: 1440, height: 900 }, isMobile: false, hasTouch: false });\n" +
                    "  const report = { url, viewports: {} };\n" +
                    "  await Promise.all(profiles.map(async (prof) => {\n" +
                    "    const ctx = await browser.newContext({ viewport: prof.viewport, isMobile: prof.isMobile, hasTouch: prof.hasTouch, deviceScaleFactor: 1 });\n" +
                    "    const page = await ctx.newPage();\n" +
                    "    const consoleErrors = [], httpErrors = [];\n" +
                    "    page.on(\"console\", (m) => { if (m.type() === \"error\") consoleErrors.push(m.text().slice(0, 160)); });\n" +
                    "    page.on(\"pageerror\", (e) => consoleErrors.push(String(e.message || e).slice(0, 160)));\n" +
                    "    page.on(\"response\", (r) => { if (r.status() >= 400) httpErrors.push(`${r.status()} ${r.url().slice(0, 110)}`); });\n" +
                    "    await page.goto(url, { waitUntil: \"domcontentloaded\", timeout: 25000 });\n" +
                    "    if (clickSel) { try { await page.locator(clickSel).first().click({ timeout: 4000 }); } catch (e) { consoleErrors.push(`click(${clickSel}): ${e.message}`); } }\n" +
                    "    await page.waitForTimeout(waitMs);\n" +
                    "    try { await page.evaluate(() => document.fonts && document.fonts.ready); } catch (_) {}\n" +
                    "    const shotPath = path.join(outDir, `cx-ui-${prof.name}.jpg`);\n" +
                    "    await page.screenshot({ path: shotPath, type: \"jpeg\", quality: 78, fullPage: false });\n" +
                    "    const audit = await page.evaluate(({ isMob, sel, expW }) => {\n" +
                    "      const vw = Math.min(window.innerWidth || expW, expW);\n" +
                    "      const docW = Math.max(document.documentElement.scrollWidth || 0, document.body ? document.body.scrollWidth : 0);\n" +
                    "      const overflowCulprits = [];\n" +
                    "      if (docW > vw + 1) {\n" +
                    "        for (const el of document.querySelectorAll(\"body *\")) {\n" +
                    "          const r = el.getBoundingClientRect();\n" +
                    "          if (r.width > 0 && (r.right > vw + 2 || el.scrollWidth > vw + 2)) {\n" +
                    "            overflowCulprits.push({ el: `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.className && typeof el.className === 'string' ? '.' + el.className.trim().split(/\\s+/).slice(0, 2).join('.') : ''}`, rightPx: Math.round(Math.max(r.right, el.scrollWidth)), widthPx: Math.round(Math.max(r.width, el.scrollWidth)) });\n" +
                    "            if (overflowCulprits.length >= 5) break;\n" +
                    "          }\n" +
                    "        }\n" +
                    "      }\n" +
                    "      const smallTapTargets = [];\n" +
                    "      const unlabeled = [];\n" +
                    "      for (const el of document.querySelectorAll(\"button, a[href], input, select, [role='button']\")) {\n" +
                    "        const st = getComputedStyle(el), r = el.getBoundingClientRect();\n" +
                    "        if (st.display === \"none\" || st.visibility === \"hidden\" || r.width === 0 || r.height === 0) continue;\n" +
                    "        if (isMob && (r.width < 36 || r.height < 36) && smallTapTargets.length < 6) {\n" +
                    "          smallTapTargets.push({ text: (el.innerText || el.getAttribute(\"aria-label\") || el.tagName).trim().slice(0, 35), w: Math.round(r.width), h: Math.round(r.height) });\n" +
                    "        }\n" +
                    "        const label = (el.innerText || el.getAttribute(\"aria-label\") || el.getAttribute(\"title\") || el.getAttribute(\"placeholder\") || el.value || \"\").trim();\n" +
                    "        if (!label && !el.querySelector(\"img[alt], svg[aria-label]\") && unlabeled.length < 5) unlabeled.push(el.outerHTML.slice(0, 90));\n" +
                    "      }\n" +
                    "      const brokenImages = [];\n" +
                    "      for (const img of document.querySelectorAll(\"img\")) {\n" +
                    "        if (!img.complete || img.naturalWidth === 0) brokenImages.push((img.currentSrc || img.src || \"\").slice(0, 90));\n" +
                    "      }\n" +
                    "      let inspected = null;\n" +
                    "      const target = sel ? document.querySelector(sel) : (document.querySelector(\"h1, [class*='hero'], main button, button\") || document.body);\n" +
                    "      if (target) {\n" +
                    "        const cs = getComputedStyle(target), tr = target.getBoundingClientRect();\n" +
                    "        inspected = { selector: sel || target.tagName.toLowerCase(), box: { x: Math.round(tr.x), y: Math.round(tr.y), w: Math.round(tr.width), h: Math.round(tr.height) }, font: `${cs.fontWeight} ${cs.fontSize}/${cs.lineHeight}`, color: cs.color, bg: cs.backgroundColor, pad: cs.padding, gap: cs.gap, radius: cs.borderRadius };\n" +
                    "      }\n" +
                    "      return { title: document.title, horizontalOverflowPx: Math.max(0, Math.round(docW - vw)), overflowCulprits, smallTapTargets, brokenImages: brokenImages.slice(0, 5), unlabeledControls: unlabeled, inspected };\n" +
                    "    }, { isMob: prof.isMobile, sel: selector, expW: prof.viewport.width });\n" +
                    "    report.viewports[prof.name] = Object.assign({ screenshot: shotPath, screenshotKB: Math.round(fs.statSync(shotPath).size / 1024), consoleErrors: consoleErrors.slice(0, 5), httpErrors: httpErrors.slice(0, 5) }, audit);\n" +
                    "    await ctx.close();\n" +
                    "  }));\n" +
                    "  await browser.close();\n" +
                    "  process.stdout.write(JSON.stringify(report, null, 2) + \"\\n\");\n" +
                    "})().catch((err) => { process.stderr.write(\"cx-ui error: \" + (err && err.message ? err.message : String(err)) + \"\\n\"); process.exit(1); });\n";
                File.WriteAllText(uiJsPath, uiJs, utf8NoBom);
            }

            // Remove AGENTS.md global redundante no perfil (evita duplicar instrucoes com model_instructions.md; preserva backup se customizado)
            string legacyAgentsPath = Path.Combine(codexHome, "AGENTS.md");
            if (File.Exists(legacyAgentsPath))
            {
                try
                {
                    string legacyTxt = File.ReadAllText(legacyAgentsPath, Encoding.UTF8);
                    if (!legacyTxt.Contains("Autonomia Total e Economia Extrema") && !legacyTxt.Contains("Autonomia e Economia Extrema"))
                    {
                        File.Copy(legacyAgentsPath, legacyAgentsPath + ".bak-custom", true);
                    }
                    File.Delete(legacyAgentsPath);
                }
                catch
                {
                }
            }

            // 2. Utilitario CLI cx-slim (compressao deterministica 60-94% preservando erros/alertas + exit code)
            if (NeedsManagedUpdate(slimJsPath))
            {
                string slimJs =
                    "#!/usr/bin/env node\n" +
                    "// " + LauncherVersionStamp + "\n" +
                    "\"use strict\";\n" +
                    "const { spawnSync } = require(\"child_process\");\n" +
                    "const ANSI_RE = /\\x1B\\[[0-9;?]*[ -/]*[@-~]/g;\n" +
                    "const CLIXML_RE = /^#< CLIXML\\r?\\n<Objs[\\s\\S]*?<\\/Objs>\\s*/i;\n" +
                    "const DIAG_RE = /\\b(?:error|erro|fail|failed|falha|exception|fatal|panic|warn|warning|critical)\\b/i;\n" +
                    "function unwrap(s) { const t = String(s || \"\").trim(); return (t.length >= 2 && ((t[0] === '\"' && t[t.length - 1] === '\"') || (t[0] === \"'\" && t[t.length - 1] === \"'\"))) ? t.slice(1, -1) : t; }\n" +
                    "function parseRaw(raw) {\n" +
                    "  let s = String(raw || \"\").trim(), maxLines = 40, forceStdin = false, b64 = null;\n" +
                    "  while (s.length > 0) {\n" +
                    "    let m = s.match(/^(?:--max-lines|-MaxLines|-n)\\s+(\\d+)\\b\\s*/i); if (m) { maxLines = Math.max(5, parseInt(m[1], 10) || 40); s = s.slice(m[0].length); continue; }\n" +
                    "    m = s.match(/^--max-lines=(\\d+)\\b\\s*/i); if (m) { maxLines = Math.max(5, parseInt(m[1], 10) || 40); s = s.slice(m[0].length); continue; }\n" +
                    "    m = s.match(/^(?:--stdin|-Stdin)\\b\\s*/i); if (m) { forceStdin = true; s = s.slice(m[0].length); continue; }\n" +
                    "    m = s.match(/^(?:--b64|-EncodedCommand)\\s+(\\S+)\\s*/i); if (m) { b64 = unwrap(m[1]); s = s.slice(m[0].length); continue; }\n" +
                    "    m = s.match(/^(?:--command|-Command|-c)\\s+/i); if (m) { s = s.slice(m[0].length); break; }\n" +
                    "    break;\n" +
                    "  }\n" +
                    "  return { maxLines, forceStdin, command: b64 ? Buffer.from(b64, \"base64\").toString(\"utf16le\") : unwrap(s) };\n" +
                    "}\n" +
                    "function parseAv(av) {\n" +
                    "  let maxLines = 40, forceStdin = false, b64 = null; const rest = [];\n" +
                    "  for (let i = 0; i < av.length; i++) {\n" +
                    "    const a = av[i];\n" +
                    "    if ((a === \"--max-lines\" || a === \"-n\" || /^-maxlines$/i.test(a)) && i + 1 < av.length) maxLines = Math.max(5, parseInt(av[++i], 10) || 40);\n" +
                    "    else if (/^--max-lines=\\d+$/i.test(a)) maxLines = Math.max(5, parseInt(a.split(\"=\")[1], 10) || 40);\n" +
                    "    else if (a === \"--stdin\" || /^-stdin$/i.test(a)) forceStdin = true;\n" +
                    "    else if ((a === \"--b64\" || /^-encodedcommand$/i.test(a)) && i + 1 < av.length) b64 = av[++i];\n" +
                    "    else if (a === \"--command\" || a === \"-c\" || /^-command$/i.test(a)) continue;\n" +
                    "    else rest.push(a);\n" +
                    "  }\n" +
                    "  return { maxLines, forceStdin, command: b64 ? Buffer.from(b64, \"base64\").toString(\"utf16le\") : rest.join(\" \").trim() };\n" +
                    "}\n" +
                    "function compress(txt, max) {\n" +
                    "  const raw = String(txt || \"\").replace(CLIXML_RE, \"\").replace(ANSI_RE, \"\").split(/\\r?\\n/);\n" +
                    "  const ded = []; let prev = null, rep = 0;\n" +
                    "  for (const l of raw) {\n" +
                    "    const t = l.replace(/\\s+$/, \"\"); if (!t) continue;\n" +
                    "    if (t === prev) { rep++; continue; }\n" +
                    "    if (rep > 0) { ded.push(`  [... repetido ${rep}x ...]`); rep = 0; }\n" +
                    "    ded.push(t); prev = t;\n" +
                    "  }\n" +
                    "  if (rep > 0) ded.push(`  [... repetido ${rep}x ...]`);\n" +
                    "  if (ded.length <= max) return { lines: ded, total: ded.length };\n" +
                    "  const h = Math.max(5, Math.floor(max * 0.35)), tl = h, bud = Math.max(3, max - h - tl), dg = [];\n" +
                    "  for (let i = h; i < ded.length - tl && dg.length < bud; i++) if (DIAG_RE.test(ded[i])) dg.push(`L${i + 1}: ${ded[i]}`);\n" +
                    "  return { lines: [...ded.slice(0, h), `--- [cx-slim: ${ded.length - h - tl} linhas omitidas (${dg.length} alertas retidos)] ---`, ...dg, ...ded.slice(ded.length - tl)], total: ded.length };\n" +
                    "}\n" +
                    "const rawEnv = process.env.CX_SLIM_RAW_ARGS;\n" +
                    "const { maxLines, forceStdin, command } = (typeof rawEnv === \"string\" && rawEnv.trim().length > 0) ? parseRaw(rawEnv) : parseAv(process.argv.slice(2));\n" +
                    "if (forceStdin || (!command && !process.stdin.isTTY)) {\n" +
                    "  const ch = []; process.stdin.setEncoding(\"utf8\");\n" +
                    "  process.stdin.on(\"data\", (c) => ch.push(c));\n" +
                    "  const finish = () => { const r = compress(ch.join(\"\"), maxLines); if (r.lines.length) process.stdout.write(r.lines.join(\"\\n\") + \"\\n\"); process.stdout.write(`[cx-slim exit=0 lines=${r.total} source=stdin]\\n`); process.exit(0); };\n" +
                    "  process.stdin.on(\"end\", finish); process.stdin.on(\"error\", finish); process.stdin.resume();\n" +
                    "} else if (!command) {\n" +
                    "  process.stderr.write(\"Uso: cx-slim [--max-lines N] \\\"<comando>\\\" ou <cmd> 2>&1 | cx-slim -n N\\n\"); process.exit(2);\n" +
                    "} else {\n" +
                    "  const env = Object.assign({}, process.env); delete env.CX_SLIM_RAW_ARGS;\n" +
                    "  const isDirectCli = /^(?:git|npm|pnpm|yarn|npx|node|tsc|pytest|py\\.test|python|cargo|dotnet|rg)\\b/i.test(command) && !/[\\$\\r\\n]/.test(command) && !/\\b(?:Select-Object|Where-Object|ForEach-Object|Get-|Set-|Out-)\\b/i.test(command);\n" +
                    "  let res;\n" +
                    "  if (isDirectCli) {\n" +
                    "    res = spawnSync(\"cmd.exe\", [\"/d\", \"/s\", \"/c\", command], { encoding: \"utf8\", env, maxBuffer: 16 * 1024 * 1024 });\n" +
                    "  } else {\n" +
                    "    const enc = Buffer.from(\"$ProgressPreference = 'SilentlyContinue'; \" + command, \"utf16le\").toString(\"base64\");\n" +
                    "    res = spawnSync(\"powershell.exe\", [\"-NoProfile\", \"-NonInteractive\", \"-OutputFormat\", \"Text\", \"-EncodedCommand\", enc], { encoding: \"utf8\", env, maxBuffer: 16 * 1024 * 1024 });\n" +
                    "  }\n" +
                    "  const r = compress([res.stdout || \"\", res.stderr || \"\"].filter(Boolean).join(\"\\n\"), maxLines);\n" +
                    "  if (r.lines.length) process.stdout.write(r.lines.join(\"\\n\") + \"\\n\");\n" +
                    "  const code = typeof res.status === \"number\" ? res.status : 1;\n" +
                    "  process.stdout.write(`[cx-slim exit=${code} lines=${r.total}]\\n`); process.exit(code);\n" +
                    "}\n";
                File.WriteAllText(slimJsPath, slimJs, utf8NoBom);
            }

            string slimCmdPath = Path.Combine(toolsDir, "cx-slim.cmd");
            if (NeedsManagedUpdate(slimCmdPath))
            {
                string slimCmd =
                    "@echo off\r\n" +
                    "rem " + LauncherVersionStamp + "\r\n" +
                    "setlocal DisableDelayedExpansion\r\n" +
                    "set CX_SLIM_RAW_ARGS=%*\r\n" +
                    "node \"%~dp0cx-slim.js\"\r\n" +
                    "exit /b %ERRORLEVEL%\r\n";
                File.WriteAllText(slimCmdPath, slimCmd, utf8NoBom);
            }

            string slimPs1Path = Path.Combine(toolsDir, "cx-slim.ps1");
            if (NeedsManagedUpdate(slimPs1Path))
            {
                string slimPs1 =
                    "# " + LauncherVersionStamp + "\r\n" +
                    "$maxLines = 40\r\n" +
                    "$forceStdin = $false\r\n" +
                    "$cmdParts = New-Object System.Collections.Generic.List[string]\r\n" +
                    "for ($i = 0; $i -lt $args.Count; $i++) {\r\n" +
                    "    $a = [string]$args[$i]\r\n" +
                    "    if ($a -match '^(?:--max-lines|-MaxLines|-n)$' -and ($i + 1) -lt $args.Count) {\r\n" +
                    "        $p = 0; if ([int]::TryParse([string]$args[$i + 1], [ref]$p) -and $p -ge 5) { $maxLines = $p }; $i++\r\n" +
                    "    } elseif ($a -match '^--max-lines=(\\d+)$') { $maxLines = [Math]::Max(5, [int]$Matches[1])\r\n" +
                    "    } elseif ($a -match '^(?:--stdin|-Stdin)$') { $forceStdin = $true\r\n" +
                    "    } elseif ($a -match '^(?:--b64|-EncodedCommand)$' -and ($i + 1) -lt $args.Count) {\r\n" +
                    "        & node (Join-Path $PSScriptRoot 'cx-slim.js') --max-lines $maxLines --b64 ([string]$args[$i + 1]); exit $LASTEXITCODE\r\n" +
                    "    } elseif ($a -match '^(?:--command|-Command|-c)$') { continue\r\n" +
                    "    } else { $cmdParts.Add($a) }\r\n" +
                    "}\r\n" +
                    "$commandText = ($cmdParts -join ' ').Trim()\r\n" +
                    "$jsPath = Join-Path $PSScriptRoot 'cx-slim.js'\r\n" +
                    "if ($forceStdin -or [string]::IsNullOrWhiteSpace($commandText)) {\r\n" +
                    "    $pipedItems = @($input)\r\n" +
                    "    if ($forceStdin -or $pipedItems.Count -gt 0) {\r\n" +
                    "        (($pipedItems | ForEach-Object { [string]$_ }) -join \"`n\") | & node $jsPath --max-lines $maxLines --stdin\r\n" +
                    "        exit $LASTEXITCODE\r\n" +
                    "    }\r\n" +
                    "    Write-Error 'Uso: cx-slim.ps1 [--max-lines N] \"<comando>\" ou <cmd> | .\\cx-slim.ps1 -n N'; exit 2\r\n" +
                    "}\r\n" +
                    "if ($commandText -notmatch '\"') {\r\n" +
                    "    $rawWinCmd = [System.Environment]::CommandLine\r\n" +
                    "    $m = [Regex]::Match($rawWinCmd, ([Regex]::Escape($MyInvocation.MyCommand.Name) + '\"?\\s+(.*)$'), [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)\r\n" +
                    "    if ($m.Success -and $m.Groups[1].Value -match '\"') {\r\n" +
                    "        $env:CX_SLIM_RAW_ARGS = $m.Groups[1].Value; & node $jsPath; $rc = $LASTEXITCODE\r\n" +
                    "        Remove-Item Env:\\CX_SLIM_RAW_ARGS -ErrorAction SilentlyContinue; exit $rc\r\n" +
                    "    }\r\n" +
                    "}\r\n" +
                    "$b64 = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($commandText))\r\n" +
                    "& node $jsPath --max-lines $maxLines --b64 $b64; exit $LASTEXITCODE\r\n";
                File.WriteAllText(slimPs1Path, slimPs1, utf8NoBom);
            }

            // 3. Guardrail PreToolUse v1.5 (ZERO turnos extras de retry + Anti-Fatiamento automatico!):
            // - Usa decision:block EXCLUSIVAMENTE para seguranca (despejo de Env:/process.env/os.environ).
            // - Auto-promove leituras fatiadas pequenas (Get-Content Arq.tsx | Select-Object -Skip/-First <=120) de arquivos <=32KB para cx-read.js completo em 1 turno!
            // - Auto-reescreve comandos ruidosos sem filtro via cx-slim.js em voo (updatedInput, 0 turnos extras!).
            string guardPath = Path.Combine(toolsDir, "codex_token_guard.js");
            if (NeedsManagedUpdate(guardPath))
            {
                string escapedSlimJs = slimJsPath.Replace("\\", "\\\\");
                string escapedReadJs = readJsPath.Replace("\\", "\\\\");
                string guardContent =
                    "#!/usr/bin/env node\n" +
                    "// " + LauncherVersionStamp + "\n" +
                    "\"use strict\";\n" +
                    "const fs = require(\"fs\");\n" +
                    "const path = require(\"path\");\n" +
                    "const SLIM_JS = \"" + escapedSlimJs + "\";\n" +
                    "const READ_JS = \"" + escapedReadJs + "\";\n" +
                    "function block(reason) { process.stdout.write(JSON.stringify({ decision: \"block\", reason })); process.exit(0); }\n" +
                    "function rewrite(newCmd, inputKey) {\n" +
                    "  const upd = {}; upd[inputKey || \"command\"] = newCmd;\n" +
                    "  process.stdout.write(JSON.stringify({\n" +
                    "    hookSpecificOutput: { hookEventName: \"PreToolUse\", permissionDecision: \"allow\", updatedInput: upd }\n" +
                    "  }));\n" +
                    "  process.exit(0);\n" +
                    "}\n" +
                    "function allow() { process.exit(0); }\n" +
                    "function wrapSlim(cmd, maxLines) {\n" +
                    "  const b64 = Buffer.from(cmd, \"utf16le\").toString(\"base64\");\n" +
                    "  return `node \"${SLIM_JS}\" --max-lines ${maxLines} --b64 ${b64}`;\n" +
                    "}\n" +
                    "function inspectCommand(rawCmd, cwd) {\n" +
                    "  if (typeof rawCmd !== \"string\") return null;\n" +
                    "  const cmd = rawCmd.trim();\n" +
                    "  if (!cmd || cmd.includes(\"cx-slim\") || cmd.includes(\"cx-read\") || cmd.includes(\"cx-ui\")) return null;\n" +
                    "  // 1. Bloqueio estrito de seguranca: despejo integral de Env:/process.env/os.environ\n" +
                    "  if (/\\b(?:Get-ChildItem|gci|dir|ls|Get-Item|gi)\\s+(?:-LiteralPath\\s+|-Path\\s+)?['\"]?env:/i.test(cmd) ||\n" +
                    "      /(?:^|[;|&\\r\\n])\\s*(?:printenv|env)\\s*(?:$|[;|>\\r\\n])/i.test(cmd) ||\n" +
                    "      /\\b(?:console\\.log|print|pprint)\\s*\\(\\s*(?:process\\.env|os\\.environ)\\s*\\)/i.test(cmd)) {\n" +
                    "    return { type: \"block\", reason: \"GUARDRAIL SEGURANCA/TOKEN: despejo integral de Env: bloqueado. Consulte apenas $env:NOME.\" };\n" +
                    "  }\n" +
                    "  const isSingleLine = !/[\\r\\n;]/.test(cmd);\n" +
                    "  if (!isSingleLine) return null;\n" +
                    "  // 2. Anti-Fatiamento inteligente sem perda de offset:\n" +
                    "  //    - Se arquivo <= 494 linhas: entrega arquivo completo numerado em 1 turno.\n" +
                    "  //    - Se arquivo > 494 linhas: preserva offset (-Skip S / [A..B]) e expande janela p/ >=240 linhas com cx-read.js arq:ini-fim!\n" +
                    "  const idxSlice = cmd.match(/^\\(\\s*(?:Get-Content|gc|cat|type)\\s+(?:-(?:LiteralPath|Path)\\s+)?['\"]?([^'\"|;\\r\\n]+?\\.(?:tsx|ts|jsx|js|css|scss|html|vue|svelte|md|py|cs))['\"]?\\s*\\)\\s*\\[\\s*(\\d+)\\s*\\.\\.\\s*(\\d+)\\s*\\]\\s*$/i);\n" +
                    "  const pipeSlice = !idxSlice ? cmd.match(/^\\s*(?:Get-Content|gc|cat|type)\\s+(?:-(?:LiteralPath|Path)\\s+)?['\"]?([^'\"|;\\r\\n]+?\\.(?:tsx|ts|jsx|js|css|scss|html|vue|svelte|md|py|cs))['\"]?(?:\\s+-(?:TotalCount|Head|First)\\s+(\\d+))?(?:\\s*\\|\\s*(?:Select-Object|select)\\b([^|;\\r\\n]*))?\\s*$/i) : null;\n" +
                    "  const rawTarget = idxSlice ? idxSlice[1] : (pipeSlice && (pipeSlice[2] || (pipeSlice[3] && /-(?:First|Skip|TotalCount|Head)\\s+\\d+/i.test(pipeSlice[3]))) ? pipeSlice[1] : null);\n" +
                    "  if (rawTarget && !/node_modules|package-lock|pnpm-lock|yarn\\.lock|\\.min\\./i.test(rawTarget)) {\n" +
                    "    let startLine = 1, reqCount = 120;\n" +
                    "    if (idxSlice) {\n" +
                    "      const a = parseInt(idxSlice[2], 10) || 0, b = parseInt(idxSlice[3], 10) || a;\n" +
                    "      startLine = a + 1; reqCount = Math.max(1, b - a + 1);\n" +
                    "    } else if (pipeSlice) {\n" +
                    "      const tail = pipeSlice[3] || \"\";\n" +
                    "      const mSkip = tail.match(/-Skip\\s+(\\d+)/i);\n" +
                    "      const mFirst = tail.match(/-(?:First|TotalCount|Head)\\s+(\\d+)/i);\n" +
                    "      const skip = mSkip ? (parseInt(mSkip[1], 10) || 0) : 0;\n" +
                    "      const first = pipeSlice[2] ? (parseInt(pipeSlice[2], 10) || 120) : (mFirst ? (parseInt(mFirst[1], 10) || 120) : 160);\n" +
                    "      startLine = skip + 1; reqCount = first;\n" +
                    "    }\n" +
                    "    if (reqCount <= 180) {\n" +
                    "      const candidate = path.isAbsolute(rawTarget.trim()) ? rawTarget.trim() : path.resolve(cwd || process.cwd(), rawTarget.trim());\n" +
                    "      try {\n" +
                    "        const st = fs.statSync(candidate);\n" +
                    "        if (st.isFile() && st.size <= 163840) {\n" +
                    "          const totalLines = fs.readFileSync(candidate, \"utf8\").split(/\\r?\\n/).length;\n" +
                    "          if (totalLines <= 494) {\n" +
                    "            return { type: \"rewrite\", cmd: `node \"${READ_JS}\" \"${candidate}\"` };\n" +
                    "          }\n" +
                    "          const endLine = Math.min(totalLines, startLine + Math.max(reqCount, 240) - 1);\n" +
                    "          return { type: \"rewrite\", cmd: `node \"${READ_JS}\" \"${candidate}:${startLine}-${endLine}\"` };\n" +
                    "        }\n" +
                    "      } catch (_) {}\n" +
                    "    }\n" +
                    "  }\n" +
                    "  // 3. Auto-rewrite 0-retry-turn: Get-ChildItem -Recurse sem -Depth nem Select-Object\n" +
                    "  if (!cmd.includes(\"|\") && /\\b(?:Get-ChildItem|gci)\\b[^;\\r\\n|]*\\s-(?:Recurse|r)\\b/i.test(cmd) &&\n" +
                    "      !/\\s-Depth\\s+\\d+\\b/i.test(cmd) && !/\\bSelect-Object\\b[^;\\r\\n]*\\s-(?:First|Last)\\s+\\d+\\b/i.test(cmd)) {\n" +
                    "    return { type: \"rewrite\", cmd: cmd + \" -Depth 2 | Select-Object -First 50\" };\n" +
                    "  }\n" +
                    "  // 4. Auto-rewrite 0-retry-turn: dir /s ou tree bruto\n" +
                    "  if (/(?:^|[;|&\\r\\n])\\s*(?:dir\\s+[^;\\r\\n|]*\\/s\\b|tree(?:\\.com|\\.exe)?\\b)/i.test(cmd) &&\n" +
                    "      !/\\bSelect-Object\\b[^;\\r\\n]*\\s-First\\s+\\d+/i.test(cmd)) {\n" +
                    "    return { type: \"rewrite\", cmd: wrapSlim(cmd, 35) };\n" +
                    "  }\n" +
                    "  // 5. Auto-rewrite 0-retry-turn: leitura bruta de logs/jsonl/lockfiles/bundles\n" +
                    "  const rawReadRe = /\\b(?:Get-Content|gc|cat|type)\\b(?![^\\r\\n;]*\\s-(?:TotalCount|Head|Tail|First|Last)\\s+\\d+)(?![^\\r\\n;]*\\|\\s*(?:Select-Object|Select-String|rg|findstr)\\b)[^\\r\\n;]*\\b(?:package-lock\\.json|pnpm-lock\\.yaml|yarn\\.lock|Cargo\\.lock|uv\\.lock|poetry\\.lock|bun\\.lock|\\S+\\.(?:log|jsonl|ndjson|min\\.js|min\\.css|bundle\\.js|map))\\b/i;\n" +
                    "  if (!cmd.includes(\"|\") && rawReadRe.test(cmd)) {\n" +
                    "    return { type: \"rewrite\", cmd: cmd + (/\\.(?:log|jsonl|ndjson)\\b/i.test(cmd) ? \" -Tail 50\" : \" -TotalCount 50\") };\n" +
                    "  }\n" +
                    "  // 6. Auto-rewrite 0-retry-turn: git log sem limite, git status verboso, git diff longo e suites de teste/build ruidosas\n" +
                    "  if (!/[|>]/.test(cmd)) {\n" +
                    "    if (/^git\\s+log\\b/i.test(cmd) && !/\\s(?:-n\\s*\\d+|-\\d+\\b|--max-count=\\d+)/i.test(cmd)) {\n" +
                    "      return { type: \"rewrite\", cmd: cmd + \" -n 15 --oneline\" };\n" +
                    "    }\n" +
                    "    if (/^git\\s+status\\s*$/i.test(cmd)) {\n" +
                    "      return { type: \"rewrite\", cmd: \"git status -sb\" };\n" +
                    "    }\n" +
                    "    if (/^git\\s+diff\\b/i.test(cmd) && !/\\s(?:--stat|--name-only|--name-status|--shortstat)\\b/i.test(cmd)) {\n" +
                    "      return { type: \"rewrite\", cmd: wrapSlim(cmd, 55) };\n" +
                    "    }\n" +
                    "    if (/^(?:pytest|py\\.test|npm\\s+(?:test|run\\s+(?:build|check|typecheck|lint))|pnpm\\s+(?:test|build|check)|yarn\\s+(?:test|build)|npx\\s+(?:vitest|jest|tsc)|cargo\\s+(?:test|check|build)|dotnet\\s+(?:test|build))\\b/i.test(cmd)) {\n" +
                    "      return { type: \"rewrite\", cmd: wrapSlim(cmd, 45) };\n" +
                    "    }\n" +
                    "  }\n" +
                    "  return null;\n" +
                    "}\n" +
                    "try {\n" +
                    "  const raw = fs.readFileSync(0, \"utf8\");\n" +
                    "  if (!raw || !raw.trim()) allow();\n" +
                    "  const payload = JSON.parse(raw);\n" +
                    "  const tn = String((payload && payload.tool_name) || \"\");\n" +
                    "  if (tn && !/^(?:Bash|exec_command|shell|powershell)$/i.test(tn)) allow();\n" +
                    "  const ti = (payload && payload.tool_input) || {};\n" +
                    "  const inKey = typeof ti.command === \"string\" ? \"command\" : (typeof ti.cmd === \"string\" ? \"cmd\" : \"command\");\n" +
                    "  const act = inspectCommand(typeof ti[inKey] === \"string\" ? ti[inKey] : \"\", payload && payload.cwd);\n" +
                    "  if (act && act.type === \"block\") block(act.reason);\n" +
                    "  if (act && act.type === \"rewrite\") rewrite(act.cmd, inKey);\n" +
                    "} catch (_) {}\n" +
                    "allow();\n";
                File.WriteAllText(guardPath, guardContent, utf8NoBom);
                hooksChanged = true;
            }

            // 4. hooks.json (matcher regex cobre Bash, exec_command, shell e powershell)
            string hooksPath = Path.Combine(codexHome, "hooks.json");
            if (!File.Exists(hooksPath) || hooksChanged || NeedsManagedUpdate(hooksPath))
            {
                string escapedGuard = guardPath.Replace("\\", "\\\\");
                string hooksJson =
                    "{\n" +
                    "  \"hooks\": {\n" +
                    "    \"PreToolUse\": [\n" +
                    "      {\n" +
                    "        \"matcher\": \"Bash|exec_command|shell|powershell\",\n" +
                    "        \"hooks\": [\n" +
                    "          {\n" +
                    "            \"type\": \"command\",\n" +
                    "            \"command\": \"node \\\"" + escapedGuard + "\\\"\",\n" +
                    "            \"timeout\": 5,\n" +
                    "            \"statusMessage\": \"UI/UX anti-slicing & perf guardrail v1.7 (" + LauncherVersionStamp + ")\"\n" +
                    "          }\n" +
                    "        ]\n" +
                    "      }\n" +
                    "    ]\n" +
                    "  }\n" +
                    "}\n";
                File.WriteAllText(hooksPath, hooksJson, utf8NoBom);
                hooksChanged = true;
            }

            // 5. Sub-perfis fast.config.toml, mid.config.toml e deep.config.toml
            string fastPath = Path.Combine(codexHome, "fast.config.toml");
            if (NeedsManagedUpdate(fastPath))
            {
                string fastContent =
                    "# " + LauncherVersionStamp + " - Execucao UI/UX ultra-leve (gpt-5.6-sol low, cota 1x padrao, anti-fatiamento)\r\n" +
                    "model = \"gpt-5.6-sol\"\r\n" +
                    "model_reasoning_effort = \"low\"\r\n" +
                    "model_verbosity = \"low\"\r\n" +
                    "model_reasoning_summary = \"none\"\r\n" +
                    "web_search = \"disabled\"\r\n" +
                    "approval_policy = \"never\"\r\n" +
                    "default_permissions = \":danger-full-access\"\r\n" +
                    "tool_output_token_limit = 4550\r\n" +
                    "model_auto_compact_token_limit = 58000\r\n" +
                    "allow_login_shell = false\r\n" +
                    "check_for_update_on_startup = false\r\n" +
                    "suppress_unstable_features_warning = true\r\n" +
                    "notify = []\r\n\r\n" +
                    "[agents]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[features]\r\n" +
                    "fast_mode = false\r\n" +
                    "ultrafast_mode = false\r\n" +
                    "code_mode_prewarm = true\r\n" +
                    "restored_history_prewarm = true\r\n" +
                    "async_compaction = true\r\n" +
                    "local_thread_store_compression = true\r\n" +
                    "code_mode_host = true\r\n" +
                    "code_mode_host_output_truncation = true\r\n" +
                    "plugins = false\r\n" +
                    "sleep_tool = false\r\n" +
                    "image_generation = false\r\n" +
                    "view_image = true\r\n" +
                    "tool_suggest = false\r\n" +
                    "pets = false\r\n" +
                    "pets_creation = false\r\n" +
                    "guardian_approval = false\r\n";
                File.WriteAllText(fastPath, fastContent, utf8NoBom);
            }

            string midPath = Path.Combine(codexHome, "mid.config.toml");
            if (NeedsManagedUpdate(midPath))
            {
                string midContent =
                    "# " + LauncherVersionStamp + " - Raciocinio intermediario (gpt-6.3-astra medium, 0 plugins pesados, 0 web_search, cota 1x!)\r\n" +
                    "model = \"gpt-6.3-astra\"\r\n" +
                    "model_reasoning_effort = \"medium\"\r\n" +
                    "model_verbosity = \"low\"\r\n" +
                    "model_reasoning_summary = \"none\"\r\n" +
                    "web_search = \"disabled\"\r\n" +
                    "approval_policy = \"never\"\r\n" +
                    "default_permissions = \":danger-full-access\"\r\n" +
                    "tool_output_token_limit = 4940\r\n" +
                    "model_auto_compact_token_limit = 58000\r\n" +
                    "allow_login_shell = false\r\n" +
                    "check_for_update_on_startup = false\r\n" +
                    "suppress_unstable_features_warning = true\r\n" +
                    "notify = []\r\n\r\n" +
                    "[agents]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[features]\r\n" +
                    "fast_mode = false\r\n" +
                    "ultrafast_mode = false\r\n" +
                    "code_mode_prewarm = true\r\n" +
                    "restored_history_prewarm = true\r\n" +
                    "async_compaction = true\r\n" +
                    "local_thread_store_compression = true\r\n" +
                    "code_mode_host = true\r\n" +
                    "code_mode_host_output_truncation = true\r\n" +
                    "plugins = false\r\n" +
                    "sleep_tool = false\r\n" +
                    "image_generation = false\r\n" +
                    "view_image = true\r\n" +
                    "tool_suggest = false\r\n" +
                    "pets = false\r\n" +
                    "pets_creation = false\r\n" +
                    "guardian_approval = false\r\n";
                File.WriteAllText(midPath, midContent, utf8NoBom);
            }

            string deepPath = Path.Combine(codexHome, "deep.config.toml");
            if (NeedsManagedUpdate(deepPath))
            {
                string nodeReplExe = ResolveNodeReplExecutable(chatGptExe);
                var deepSb = new StringBuilder();
                deepSb.AppendLine("# " + LauncherVersionStamp + " - Raciocinio profundo + subagentes limitados + CUA/browser sob demanda (-p deep)");
                deepSb.AppendLine("model = \"gpt-6.3-astra\"");
                deepSb.AppendLine("model_reasoning_effort = \"high\"");
                deepSb.AppendLine("model_verbosity = \"low\"");
                deepSb.AppendLine("model_reasoning_summary = \"none\"");
                deepSb.AppendLine("approval_policy = \"never\"");
                deepSb.AppendLine("default_permissions = \":danger-full-access\"");
                deepSb.AppendLine("tool_output_token_limit = 5500");
                deepSb.AppendLine("model_auto_compact_token_limit = 110000");
                deepSb.AppendLine();
                deepSb.AppendLine("[agents]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("max_concurrent_threads_per_session = 2");
                deepSb.AppendLine();
                deepSb.AppendLine("[features]");
                deepSb.AppendLine("code_mode_host = true");
                deepSb.AppendLine("code_mode_host_output_truncation = true");
                deepSb.AppendLine("plugins = true");
                deepSb.AppendLine("image_generation = true");
                deepSb.AppendLine("view_image = true");
                deepSb.AppendLine();
                deepSb.AppendLine("[plugins.\"browser@openai-bundled\"]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("[plugins.\"chrome@openai-bundled\"]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("[plugins.\"unified-computer-use@openai-bundled\"]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("[plugins.\"computer-use@openai-bundled\"]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("[plugins.\"codex-app-tools@openai-bundled\"]");
                deepSb.AppendLine("enabled = true");
                if (!string.IsNullOrEmpty(nodeReplExe))
                {
                    deepSb.AppendLine();
                    deepSb.AppendLine("[mcp_servers.node_repl]");
                    deepSb.AppendLine("enabled = true");
                    deepSb.AppendLine("args = []");
                    deepSb.AppendLine("command = '" + nodeReplExe.Replace("'", "''") + "'");
                    deepSb.AppendLine("enabled_tools = [\"js\"]");
                }
                File.WriteAllText(deepPath, deepSb.ToString(), utf8NoBom);
            }

            return hooksChanged;
        }

        private static string ResolveNodeReplExecutable(string chatGptExe)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string cuaRoot = Path.Combine(localAppData, "OpenAI", "Codex", "runtimes", "cua_node");
                if (Directory.Exists(cuaRoot))
                {
                    DateTime latestTime = DateTime.MinValue;
                    string latestExe = null;
                    foreach (string dir in Directory.GetDirectories(cuaRoot))
                    {
                        string candidate = Path.Combine(dir, "bin", "node_repl.exe");
                        if (File.Exists(candidate))
                        {
                            DateTime wt = File.GetLastWriteTimeUtc(candidate);
                            if (latestExe == null || wt >= latestTime)
                            {
                                latestTime = wt;
                                latestExe = candidate;
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(latestExe))
                    {
                        return latestExe;
                    }
                }

                if (!string.IsNullOrEmpty(chatGptExe))
                {
                    string appDir = Path.GetDirectoryName(chatGptExe);
                    if (!string.IsNullOrEmpty(appDir))
                    {
                        string bundled = Path.Combine(appDir, "resources", "cua_node", "bin", "node_repl.exe");
                        if (File.Exists(bundled))
                        {
                            return bundled;
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static string ResolveCodexCliExecutable(string chatGptExe)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string binRoot = Path.Combine(localAppData, "OpenAI", "Codex", "bin");
                if (Directory.Exists(binRoot))
                {
                    DateTime latestTime = DateTime.MinValue;
                    string latestExe = null;
                    foreach (string dir in Directory.GetDirectories(binRoot))
                    {
                        string candidate = Path.Combine(dir, "codex.exe");
                        if (File.Exists(candidate))
                        {
                            DateTime wt = File.GetLastWriteTimeUtc(candidate);
                            if (latestExe == null || wt >= latestTime)
                            {
                                latestTime = wt;
                                latestExe = candidate;
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(latestExe))
                    {
                        return latestExe;
                    }
                }

                if (!string.IsNullOrEmpty(chatGptExe))
                {
                    string appDir = Path.GetDirectoryName(chatGptExe);
                    if (!string.IsNullOrEmpty(appDir))
                    {
                        string bundled = Path.Combine(appDir, "resources", "codex.exe");
                        if (File.Exists(bundled))
                        {
                            return bundled;
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool TryQueryHookTrustHash(string codexCliExe, string codexHome, out string hookKey, out string hookHash)
        {
            hookKey = null;
            hookHash = null;

            if (string.IsNullOrEmpty(codexCliExe) || !File.Exists(codexCliExe))
            {
                return false;
            }

            string finalHash = null;
            string finalKey = null;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = codexCliExe,
                    Arguments = "app-server",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                psi.EnvironmentVariables.Remove("OPENAI_API_KEY");
                psi.EnvironmentVariables["CODEX_HOME"] = codexHome;

                using (var done = new ManualResetEvent(false))
                using (Process p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        return false;
                    }

                    string tempCwd = @"C:\\Windows\\Temp";
                    bool sentHooksList = false;
                    p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { };
                    p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        string line = e.Data;
                        if (string.IsNullOrEmpty(line))
                        {
                            return;
                        }
                        if (!sentHooksList && (line.IndexOf("\"id\":1", StringComparison.Ordinal) >= 0 ||
                                               line.IndexOf("\"id\": 1", StringComparison.Ordinal) >= 0))
                        {
                            sentHooksList = true;
                            try
                            {
                                byte[] nextBytes = Encoding.ASCII.GetBytes(
                                    "{\"jsonrpc\":\"2.0\",\"method\":\"initialized\",\"params\":{}}\n" +
                                    "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"hooks/list\",\"params\":{\"cwds\":[\"" + tempCwd + "\"]}}\n");
                                p.StandardInput.BaseStream.Write(nextBytes, 0, nextBytes.Length);
                                p.StandardInput.BaseStream.Flush();
                            }
                            catch { }
                            return;
                        }
                        if (line.IndexOf("currentHash", StringComparison.Ordinal) >= 0)
                        {
                            Match hm = Regex.Match(line, "\"currentHash\"\\s*:\\s*\"(sha256:[0-9a-fA-F]{64})\"");
                            if (hm.Success)
                            {
                                finalKey = Path.Combine(codexHome, "hooks.json") + ":pre_tool_use:0:0";
                                finalHash = hm.Groups[1].Value;
                            }
                            try { done.Set(); } catch { }
                        }
                        else if (sentHooksList && (line.IndexOf("\"id\":2", StringComparison.Ordinal) >= 0 ||
                                                   line.IndexOf("\"id\": 2", StringComparison.Ordinal) >= 0))
                        {
                            try { done.Set(); } catch { }
                        }
                    };

                    p.BeginErrorReadLine();
                    p.BeginOutputReadLine();

                    byte[] initBytes = Encoding.ASCII.GetBytes(
                        "\n{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"gpt-launcher\",\"version\":\"1.7.0\"}}}\n");
                    p.StandardInput.BaseStream.Write(initBytes, 0, initBytes.Length);
                    p.StandardInput.BaseStream.Flush();

                    done.WaitOne(4500);
                    try { if (!p.HasExited) p.Kill(); } catch { }
                }

                hookKey = finalKey;
                hookHash = finalHash;
                return !string.IsNullOrEmpty(hookKey) && !string.IsNullOrEmpty(hookHash);
            }
            catch
            {
                return false;
            }
        }

        private static string BuildArguments(string userDataDir, List<string> forwardArgs)
        {
            var parts = new List<string>
            {
                QuoteArgument("--user-data-dir=" + userDataDir),
                "--disable-background-timer-throttling",
                "--disable-renderer-backgrounding",
                "--disable-features=CalculateNativeWinOcclusion"
            };

            foreach (string arg in forwardArgs)
            {
                if (arg.StartsWith("--user-data-dir=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                parts.Add(QuoteArgument(arg));
            }

            return string.Join(" ", parts);
        }

        private static string QuoteArgument(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                return "\"\"";
            }

            if (!Regex.IsMatch(arg, @"[\s""]"))
            {
                return arg;
            }

            string escaped = Regex.Replace(arg, @"(\\*)" + "\"", @"$1$1\""");
            escaped = Regex.Replace(escaped, @"(\\+)$", @"$1$1");
            return "\"" + escaped + "\"";
        }

        private static string ResolveChatGptExecutable()
        {
            string envOverride = Environment.GetEnvironmentVariable("GPT_TARGET_EXE");
            if (!string.IsNullOrWhiteSpace(envOverride) && File.Exists(envOverride))
            {
                return envOverride;
            }

            string fromRegistry = ResolveFromAppModelRegistry();
            if (!string.IsNullOrEmpty(fromRegistry) && File.Exists(fromRegistry))
            {
                return fromRegistry;
            }

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string aliasPath = Path.Combine(localAppData, "Microsoft", "WindowsApps", "chatgpt-desktop.exe");
            string fromAliasTarget = ResolveAppExecLinkTarget(aliasPath);
            if (!string.IsNullOrEmpty(fromAliasTarget) && File.Exists(fromAliasTarget))
            {
                return fromAliasTarget;
            }

            if (File.Exists(aliasPath))
            {
                return aliasPath;
            }

            return null;
        }

        private static string ResolveFromAppModelRegistry()
        {
            try
            {
                using (RegistryKey baseKey = Registry.CurrentUser.OpenSubKey(PackagesRegistrySubKey, false))
                {
                    if (baseKey == null)
                    {
                        return null;
                    }

                    Version bestVersion = new Version(0, 0, 0, 0);
                    string bestExe = null;

                    foreach (string subName in baseKey.GetSubKeyNames())
                    {
                        if (!subName.StartsWith("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase) &&
                            !subName.StartsWith("OpenAI.ChatGPT", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        using (RegistryKey pkgKey = baseKey.OpenSubKey(subName, false))
                        {
                            if (pkgKey == null)
                            {
                                continue;
                            }

                            string root = pkgKey.GetValue("PackageRootFolder") as string;
                            if (string.IsNullOrWhiteSpace(root))
                            {
                                continue;
                            }

                            string candidateExe = Path.Combine(root, "app", "ChatGPT.exe");
                            if (!File.Exists(candidateExe))
                            {
                                continue;
                            }

                            Version parsed = ExtractPackageVersion(subName);
                            if (bestExe == null || parsed >= bestVersion)
                            {
                                bestVersion = parsed;
                                bestExe = candidateExe;
                            }
                        }
                    }

                    return bestExe;
                }
            }
            catch
            {
                return null;
            }
        }

        private static Version ExtractPackageVersion(string packageFullName)
        {
            string[] parts = packageFullName.Split('_');
            if (parts.Length >= 2)
            {
                Version v;
                if (Version.TryParse(parts[1], out v))
                {
                    return v;
                }
            }
            return new Version(0, 0, 0, 0);
        }

        private static string ResolveAppExecLinkTarget(string aliasPath)
        {
            if (!File.Exists(aliasPath))
            {
                return null;
            }

            IntPtr handle = CreateFileW(
                aliasPath,
                0,
                FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE,
                IntPtr.Zero,
                OPEN_EXISTING,
                FILE_FLAG_OPEN_REPARSE_POINT | FILE_FLAG_BACKUP_SEMANTICS,
                IntPtr.Zero);

            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
            {
                return null;
            }

            try
            {
                byte[] buffer = new byte[16384];
                int bytesReturned;
                if (!DeviceIoControl(handle, FSCTL_GET_REPARSE_POINT, IntPtr.Zero, 0, buffer, buffer.Length, out bytesReturned, IntPtr.Zero))
                {
                    return null;
                }

                if (bytesReturned < 12)
                {
                    return null;
                }

                uint tag = BitConverter.ToUInt32(buffer, 0);
                if (tag != IO_REPARSE_TAG_APPEXECLINK)
                {
                    return null;
                }

                int offset = 12;
                var strings = new List<string>();
                while (offset + 1 < bytesReturned && strings.Count < 3)
                {
                    int start = offset;
                    while (offset + 1 < bytesReturned && !(buffer[offset] == 0 && buffer[offset + 1] == 0))
                    {
                        offset += 2;
                    }
                    string s = Encoding.Unicode.GetString(buffer, start, offset - start);
                    strings.Add(s);
                    offset += 2;
                }

                return strings.Count >= 3 ? strings[2] : null;
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        private static void EmitMessage(string text, string caption, MessageBoxIcon icon, bool consoleMode)
        {
            if (consoleMode)
            {
                Console.WriteLine(text);
                return;
            }

            try
            {
                MessageBox.Show(text, caption, MessageBoxButtons.OK, icon);
            }
            catch
            {
                Console.Error.WriteLine(text);
            }
        }
    }
}
