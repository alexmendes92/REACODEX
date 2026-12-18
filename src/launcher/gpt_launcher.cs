using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("GPT-6.3 Astra Extra-Alto UX/UI & Frontend Ultra-Economy Launcher")]
[assembly: AssemblyDescription("Instancia isolada GPT-6.3-Astra (xhigh / Extra Alto) com >90% reducao de tokens, suite UX/UI/Frontend zero-MCP, Eco-RAM (-1.48 GiB) e cota 1x")]
[assembly: AssemblyCompany("REACODEX Local Tools")]
[assembly: AssemblyProduct("REACODEX Personalized Launcher — Astra 6.3 Extra-Alto UX/UI Edition (gpt.exe)")]
[assembly: AssemblyVersion("2.6.1.0")]
[assembly: AssemblyFileVersion("2.6.1.0")]

namespace GptMultiLauncher
{
    internal static class Program
    {
        private const string CurrentVersionNumber = "2.6.1.0";
        private const string LauncherVersionStamp = "gpt-launcher-version: 2.6.1.0";
        private const string DefaultModelSlug = "gpt-6.3-astra";
        private const string DefaultReasoningEffort = "xhigh";
        private const string UniversalCompactPromptToml = "\"Preserve obrigatoriamente: (1) objetivo exato e restricoes; (2) mapa de arquivos ja lidos/editados com faixas de linhas, simbolos e invariantes (proibido reler); (3) chaves ativas em store() na RAM V8; (4) estado de build/testes/deploy/SSH/portas e decisoes UX/WCAG/arquitetura validadas; (5) proximo passo. Omita logs brutos, diffs longos e base64.\"";

        private static readonly string[] DisabledSystemSkillNames = new string[]
        {
            "create-statusline",
            "imagegen",
            "match-settings-to-the-task",
            "openai-docs",
            "review-agent",
            "skill-creator",
            "skill-installer"
        };

        private static readonly string[] DeepModeBundledPlugins = new string[]
        {
            "browser@openai-bundled",
            "chrome@openai-bundled",
            "unified-computer-use@openai-bundled",
            "computer-use@openai-bundled",
            "codex-app-tools@openai-bundled"
        };

        private const int SQLITE_OK = 0;
        private const int SQLITE_OPEN_READWRITE = 0x00000002;
        private const int SQLITE_OPEN_CREATE = 0x00000004;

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
            "chrome-dev@openai-bundled",
            "chrome-internal@openai-bundled",
            "unified-computer-use@openai-bundled",
            "computer-use@openai-bundled",
            "computer-history@openai-bundled",
            "codex-dream-memory@openai-bundled",
            "deep-research@openai-bundled",
            "latex@openai-bundled",
            "messages@openai-bundled",
            "sites@openai-bundled",
            "plan@openai-bundled",
            "visualize@openai-bundled",
            "browser@openai-curated-remote",
            "pages@openai-curated-remote",
            "sites@openai-curated-remote",
            "work-pets@openai-curated-remote",
            "plugin-management@openai-curated-remote",
            "thread-management@openai-curated-remote",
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
            bool showQuota = false;
            bool showDoctor = false;
            bool cleanCache = false;
            bool sentinelWorker = false;
            bool autoQuotaMode = false;
            bool keepApiKey = false;
            bool enableUiPlugins = false;
            bool allowPriority2x = false;
            bool keepHotRam = false;
            bool noSentinel = false;
            bool forceRestart = false;
            bool litePreset = false;
            string explicitEffort = null;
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
                else if (string.Equals(arg, "--quota", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--limits", StringComparison.OrdinalIgnoreCase))
                {
                    showQuota = true;
                }
                else if (string.Equals(arg, "--doctor", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--health", StringComparison.OrdinalIgnoreCase))
                {
                    showDoctor = true;
                }
                else if (string.Equals(arg, "--clean-cache", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--gc", StringComparison.OrdinalIgnoreCase))
                {
                    cleanCache = true;
                }
                else if (string.Equals(arg, "--sentinel-worker", StringComparison.OrdinalIgnoreCase))
                {
                    sentinelWorker = true;
                }
                else if (string.Equals(arg, "--auto", StringComparison.OrdinalIgnoreCase))
                {
                    autoQuotaMode = true;
                }
                else if (string.Equals(arg, "--keep-api-key", StringComparison.OrdinalIgnoreCase))
                {
                    keepApiKey = true;
                }
                else if (string.Equals(arg, "--fast-priority", StringComparison.OrdinalIgnoreCase))
                {
                    allowPriority2x = true;
                }
                else if (string.Equals(arg, "--keep-hot", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--no-throttle", StringComparison.OrdinalIgnoreCase))
                {
                    keepHotRam = true;
                }
                else if (string.Equals(arg, "--eco-ram", StringComparison.OrdinalIgnoreCase))
                {
                    keepHotRam = false;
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
                else if (string.Equals(arg, "--lite", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--fast", StringComparison.OrdinalIgnoreCase))
                {
                    litePreset = true;
                    modelOverride = "gpt-5.6-sol";
                }
                else if (string.Equals(arg, "--low", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "low";
                }
                else if (string.Equals(arg, "--mid", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--medium", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "medium";
                }
                else if (string.Equals(arg, "--high", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "high";
                }
                else if (string.Equals(arg, "--xhigh", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--extra-high", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--extra-alto", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "xhigh";
                }
                else if (string.Equals(arg, "--max", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "max";
                }
                else if (string.Equals(arg, "--ultra", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = "ultra";
                }
                else if (string.Equals(arg, "--effort", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    explicitEffort = NormalizeReasoningEffort(args[++i]);
                }
                else if (arg.StartsWith("--effort=", StringComparison.OrdinalIgnoreCase))
                {
                    explicitEffort = NormalizeReasoningEffort(arg.Substring("--effort=".Length));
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

            if ((dryRun || showHelp || showQuota || showDoctor || cleanCache) && !Console.IsOutputRedirected)
            {
                try { AttachConsole(ATTACH_PARENT_PROCESS); } catch { }
            }

            if (showHelp)
            {
                string helpText =
                    "Uso: gpt.exe [opcoes] [argumentos extras]\r\n\r\n" +
                    "Edicao Personalizada REACODEX v2.6.1 — GPT-6.3-Astra Extra Alto + UX/UI/Frontend + Anti-Polling/Anti-Bypass/Sentinel-Session-Lifetime (>90% reducao de tokens, boot zero-wait):\r\n" +
                    "  (sem argumentos)       Abre instancia isolada (perfil: conta2, modelo: gpt-6.3-astra, effort: xhigh / Extra alto, compact 48k/80%, tool 4500, cota 1x, Eco-RAM)\r\n" +
                    "  <numero>               Atalho rapido de perfil isolado (ex.: 'gpt 3' -> conta3; Conta 1 jamais e tocada)\r\n" +
                    "  -p, --profile <nome>   Define o nome do perfil isolado (ex.: ux, trabalho, conta3)\r\n" +
                    "  --xhigh                Raciocinio Extra Alto (padrao desta edicao) com Chain-of-Draft V8 e 0 MCP bloat\r\n" +
                    "  --high / --mid / --low Ajusta nivel de raciocinio mantendo todas as otimizacoes >90% e suite UX/UI\r\n" +
                    "  --effort <nivel>       Define low, medium, high, xhigh (padrao), max, ultra ou persistent\r\n" +
                    "  --lite, --fast         Modo ultra-leve gpt-5.6-sol + effort low (-987 toks det / -1.168 raw, prewarm=false, 48k/75%)\r\n" +
                    "  --model <slug>         Substitui o modelo (ex.: gpt-6.3-astra, gpt-6.2-sol, gpt-6.1-terra, gpt-5.6-sol)\r\n" +
                    "  --quota                Consulta saldo ao vivo 5h/7d (account/rateLimits/read) em <0.4s a 0 tokens LLM\r\n" +
                    "  --auto                 Auto-ajusta modelo/effort em 2D (5h e 7d) antes de abrir\r\n" +
                    "  --doctor, --health     Diagnostico nativo instantaneo (binarios, Conta 1 intocada, Zero-MCP, SQLite/WAL, caches)\r\n" +
                    "  --clean-cache, --gc    Limpa recibos/cache AST e compacta WAL SQLite do perfil isolado (0 risco a Conta 1)\r\n" +
                    "  --keep-hot             Mantem renderers Chromium sem throttling em segundo plano (desativa Eco-RAM -1.85 GiB)\r\n" +
                    "  --restart              Recicla processos em bandeja SOMENTE deste perfil isolado para aplicar SQLite/TOML\r\n" +
                    "  --cua, --deep          Ativa plugins bundled CUA/Browser MCP + subagentes (compact 96k/75%)\r\n" +
                    "  --fast-priority        Permite service_tier=\"priority\" (atencao: queima 2x a cota Plus/Pro!)\r\n" +
                    "  --no-sentinel          Desativa sentinela pos-boot desacoplada contra re-inflacao do Electron\r\n" +
                    "  --dry-run, --info      Provisiona/reconcilia o perfil e imprime diagnostico completo sem abrir UI\r\n";
                EmitMessage(helpText, "REACODEX GPT Launcher v2.6.1 (Astra 6.3 Extra-Alto UX/UI)", MessageBoxIcon.Information, dryRun || Console.IsOutputRedirected || Console.OpenStandardOutput() != Stream.Null);
                return 0;
            }

            try
            {
                string targetExe = ResolveChatGptExecutable();
                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    string msg = "Nao foi possivel localizar o executavel do ChatGPT Desktop (OpenAI.Codex).\r\n" +
                                 "Verifique se o aplicativo ChatGPT/Codex da Microsoft Store esta instalado.";
                    EmitMessage(msg, "Erro - gpt.exe v2.6.1", MessageBoxIcon.Error, dryRun || showQuota || showDoctor || cleanCache);
                    return 2;
                }

                string codexCliExe = ResolveCodexCliExecutable(targetExe);
                string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

                if (showQuota)
                {
                    return RunQuotaReport(userHome, codexCliExe, explicitProfile, dryRun);
                }

                string profileSlug = ResolveProfileSlug(explicitProfile);
                string profilesRoot = Path.Combine(userHome, ".codex-profiles", profileSlug);
                string codexHome = Path.Combine(profilesRoot, "codex-home");
                string sqliteHome = Path.Combine(profilesRoot, "sqlite");
                string userDataDir = Path.Combine(profilesRoot, "user-data");
                string appliedStampFile = Path.Combine(codexHome, ".gpt-applied-runtime-version");
                string bootFpFile = Path.Combine(codexHome, ".gpt-boot-fingerprint");

                if (showDoctor)
                {
                    return RunDoctorReport(userHome, profileSlug, codexHome, sqliteHome, userDataDir, targetExe, codexCliExe);
                }

                if (cleanCache)
                {
                    return RunCleanCache(profileSlug, codexHome, sqliteHome, userDataDir);
                }

                string chosenModel = string.IsNullOrWhiteSpace(modelOverride) ? DefaultModelSlug : modelOverride.Trim();
                string chosenEffort = !string.IsNullOrEmpty(explicitEffort)
                    ? explicitEffort
                    : (litePreset ? "low" : DefaultReasoningEffort);

                if (sentinelWorker)
                {
                    string swUiEffort = MapUiThinkingEffort(chosenEffort);
                    RunDetachedSentinelWorker(profileSlug, codexHome, sqliteHome, userDataDir, codexCliExe, allowPriority2x, litePreset, chosenModel, chosenEffort, swUiEffort);
                    return 0;
                }

                string autoQuotaNote = "disabled";
                if (autoQuotaMode && !string.IsNullOrEmpty(codexCliExe) && Directory.Exists(codexHome))
                {
                    string qLine;
                    int p5h, p7d;
                    if (TryQueryAccountRateLimits(codexCliExe, codexHome, out qLine, out p5h, out p7d))
                    {
                        if (p5h >= 92 || p7d >= 92)
                        {
                            litePreset = true;
                            chosenModel = "gpt-5.6-sol";
                            chosenEffort = "low";
                            autoQuotaNote = "5h=" + p5h + "% 7d=" + p7d + "% (>=92% -> fallback economico gpt-5.6-sol low, -73% W/turno)";
                        }
                        else if ((p5h >= 80 || p7d >= 82) && string.IsNullOrEmpty(explicitEffort))
                        {
                            chosenEffort = "medium";
                            autoQuotaNote = "5h=" + p5h + "% 7d=" + p7d + "% (tier2 -> escalonado para " + chosenModel + " medium, -57% W/turno)";
                        }
                        else if ((p5h >= 65 || p7d >= 70) && string.IsNullOrEmpty(explicitEffort))
                        {
                            chosenEffort = "high";
                            autoQuotaNote = "5h=" + p5h + "% 7d=" + p7d + "% (tier1 -> escalonado para " + chosenModel + " high, -28% W/turno)";
                        }
                        else
                        {
                            autoQuotaNote = "5h=" + p5h + "% 7d=" + p7d + "% (livre -> mantido " + chosenModel + " " + chosenEffort + ")";
                        }
                    }
                    else
                    {
                        autoQuotaNote = "indisponivel";
                    }
                }

                string uiThinkingEffort = MapUiThinkingEffort(chosenEffort);
                bool profileRunning = IsProfileUserDataLocked(userDataDir);
                bool runtimeNeedsUpgrade = !File.Exists(appliedStampFile) ||
                    !string.Equals((File.ReadAllText(appliedStampFile, Encoding.UTF8) ?? "").Trim(), CurrentVersionNumber, StringComparison.Ordinal);

                bool recycledStaleRuntime = false;
                if (!dryRun && profileRunning && (forceRestart || runtimeNeedsUpgrade))
                {
                    recycledStaleRuntime = RecycleIsolatedProfileProcesses(profilesRoot, userDataDir);
                    profileRunning = IsProfileUserDataLocked(userDataDir);
                }

                // P0 fix: cria diretorios do perfil ANTES de OptimizeGlobalStateSqliteAndJson para garantir pre-semeadura SQLite no 1o boot!
                Directory.CreateDirectory(codexHome);
                Directory.CreateDirectory(sqliteHome);
                Directory.CreateDirectory(userDataDir);
                Directory.CreateDirectory(Path.Combine(codexHome, "tools"));

                string nodeCacheDir = Path.Combine(codexHome, ".node-compile-cache");
                if (!Directory.Exists(nodeCacheDir))
                {
                    try { Directory.CreateDirectory(nodeCacheDir); } catch { }
                }

                string currentFp = ComputeBootFingerprint(codexHome, chosenModel, chosenEffort, enableUiPlugins, allowPriority2x, litePreset);
                string savedFp = null;
                if (File.Exists(bootFpFile))
                {
                    try { savedFp = (File.ReadAllText(bootFpFile, Encoding.UTF8) ?? string.Empty).Trim(); } catch { }
                }
                bool warmFastPathHit = !forceRestart && !runtimeNeedsUpgrade &&
                    !string.IsNullOrEmpty(currentFp) &&
                    string.Equals(currentFp, savedFp, StringComparison.Ordinal);

                int sqliteChanges = 0;
                int sqliteHomeMaintained = 0;
                if (warmFastPathHit)
                {
                    CleanupExpiredReadReceipts(codexHome);
                    if (!profileRunning)
                    {
                        sqliteHomeMaintained = OptimizeSqliteHomeDatabasesOffline(sqliteHome, false);
                    }
                }
                else
                {
                    sqliteChanges = OptimizeGlobalStateSqliteAndJson(
                        codexHome,
                        enableUiPlugins,
                        allowPriority2x,
                        chosenModel,
                        chosenEffort,
                        uiThinkingEffort);

                    if (!profileRunning)
                    {
                        sqliteHomeMaintained = OptimizeSqliteHomeDatabasesOffline(sqliteHome, false);
                    }

                    EnsureIsolatedDirectoriesAndConfig(
                        codexHome,
                        sqliteHome,
                        userDataDir,
                        codexCliExe,
                        targetExe,
                        enableUiPlugins,
                        allowPriority2x,
                        litePreset,
                        chosenModel,
                        chosenEffort);

                    if (!profileRunning)
                    {
                        try { File.WriteAllText(appliedStampFile, CurrentVersionNumber + "\r\n", new UTF8Encoding(false)); } catch { }
                    }

                    string updatedFp = ComputeBootFingerprint(codexHome, chosenModel, chosenEffort, enableUiPlugins, allowPriority2x, litePreset);
                    if (!string.IsNullOrEmpty(updatedFp))
                    {
                        try { File.WriteAllText(bootFpFile, updatedFp + "\r\n", new UTF8Encoding(false)); } catch { }
                    }
                }

                string fullArgs = BuildArguments(userDataDir, keepHotRam, forwardArgs);

                if (dryRun)
                {
                    Console.WriteLine("VERSION=" + CurrentVersionNumber);
                    Console.WriteLine("EDITION=Astra-6.3-ExtraAlto-UX-UI-Frontend-90pct");
                    Console.WriteLine("PROFILE=" + profileSlug);
                    Console.WriteLine("MODEL=" + chosenModel);
                    Console.WriteLine("REASONING_EFFORT=" + chosenEffort);
                    Console.WriteLine("UI_THINKING_EFFORT=" + uiThinkingEffort);
                    Console.WriteLine("AUTO_QUOTA_DECISION=" + autoQuotaNote);
                    Console.WriteLine("PROFILE_RUNNING=" + (profileRunning ? "1" : "0"));
                    Console.WriteLine("RUNTIME_NEEDS_RESTART_ON_NEXT_LAUNCH=" + ((profileRunning && runtimeNeedsUpgrade) ? "1" : "0"));
                    Console.WriteLine("WARM_BOOT_FAST_PATH=" + (warmFastPathHit ? "1" : "0"));
                    Console.WriteLine("SQLITE_GLOBAL_STATE_OPTIMIZED=" + sqliteChanges);
                    Console.WriteLine("SQLITE_HOME_MAINTAINED=" + sqliteHomeMaintained);
                    Console.WriteLine("ECO_RAM_MODE=" + (!keepHotRam ? "1 (-1.85 GiB Private / -1.48 GiB WS)" : "0 (keep-hot)"));
                    int dryCompactLim = enableUiPlugins ? 96000 : 48000;
                    int dryCompactPct = (enableUiPlugins || litePreset) ? 75 : 80;
                    int dryToolLim = enableUiPlugins ? 6000 : (litePreset ? 4000 : 4500);
                    Console.WriteLine("PROMPT_CACHE_SCOPE=body_after_prefix (" + dryCompactLim + " toks, async_compaction " + dryCompactPct + "%, tool_limit=" + dryToolLim + ")");
                    Console.WriteLine("UX_UI_FRONTEND_SUITE=cx-ui.js v2.6.1 (compact JSON -37.3%, WCAG 2.2 AA + 390x844/1440x900) | cx-read.js v2.6.1 (AST-Cache SHA-256 + V8 JSON Fast-Path + --symbol + Delta-Read) | cx-slim.js v2.6.1 | codex_token_guard.js v2.6.1 (multiline + $var + rg-dump + ReadAllText + anti-dump >18KiB) | view_image=true");
                    Console.WriteLine("NODE_COMPILE_CACHE=" + nodeCacheDir);
                    Console.WriteLine("TARGET_EXE=" + targetExe);
                    Console.WriteLine("CODEX_CLI_EXE=" + (codexCliExe ?? ""));
                    Console.WriteLine("CODEX_HOME=" + codexHome);
                    Console.WriteLine("CODEX_SQLITE_HOME=" + sqliteHome);
                    Console.WriteLine("CODEX_ELECTRON_USER_DATA_PATH=" + userDataDir);
                    Console.WriteLine("MODEL_INSTRUCTIONS_FILE=" + Path.Combine(codexHome, "model_instructions.md"));
                    Console.WriteLine("ECONOMY_DISABLE_BUNDLED_UI_PLUGINS=" + (!enableUiPlugins ? "1" : "0"));
                    Console.WriteLine("BLOCK_PRIORITY_2X_TIER=" + (!allowPriority2x ? "1" : "0"));
                    Console.WriteLine("SENTINEL_ENABLED=" + (!noSentinel ? "1 (session-lifetime-fsw)" : "0"));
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
                    psi.EnvironmentVariables["SITE_CREATOR_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED"] = "1";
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

                if (!noSentinel && !enableUiPlugins)
                {
                    LaunchDetachedSentinelWorker(profileSlug, allowPriority2x, litePreset, chosenModel, chosenEffort);
                }

                return 0;
            }
            catch (Exception ex)
            {
                EmitMessage("Falha ao iniciar instancia isolada do ChatGPT/Codex:\r\n" + ex.Message,
                    "Erro - gpt.exe v2.6.1", MessageBoxIcon.Error, dryRun || showQuota || showDoctor || cleanCache);
                return 1;
            }
        }

        private static string NormalizeReasoningEffort(string raw)
        {
            string s = (raw ?? string.Empty).Trim().ToLowerInvariant();
            switch (s)
            {
                case "low":
                case "min":
                case "minimal":
                    return "low";
                case "medium":
                case "mid":
                case "standard":
                    return "medium";
                case "high":
                case "extended":
                    return "high";
                case "xhigh":
                case "extra-high":
                case "extra_high":
                case "extrahigh":
                case "extra-alto":
                case "extra_alto":
                case "extraalto":
                    return "xhigh";
                case "max":
                    return "max";
                case "ultra":
                    return "ultra";
                case "persistent":
                    return "persistent";
                default:
                    return DefaultReasoningEffort;
            }
        }

        private static string MapUiThinkingEffort(string reasoningEffort)
        {
            switch (reasoningEffort)
            {
                case "low":
                    return "min";
                case "medium":
                    return "standard";
                case "high":
                    return "extended";
                case "xhigh":
                    return "xhigh";
                case "max":
                case "ultra":
                case "persistent":
                    return "max";
                default:
                    return "xhigh";
            }
        }

        private static int RunQuotaReport(string userHome, string codexCliExe, string explicitProfile, bool consoleMode)
        {
            if (string.IsNullOrEmpty(codexCliExe) || !File.Exists(codexCliExe))
            {
                EmitMessage("codex.exe nao encontrado para consultar account/rateLimits/read.", "Quota - gpt.exe v2.0", MessageBoxIcon.Warning, true);
                return 2;
            }

            string root = Path.Combine(userHome, ".codex-profiles");
            var targets = new List<string>();
            if (!string.IsNullOrWhiteSpace(explicitProfile))
            {
                targets.Add(Path.Combine(root, ResolveProfileSlug(explicitProfile)));
            }
            else if (Directory.Exists(root))
            {
                foreach (string d in Directory.GetDirectories(root))
                {
                    string name = Path.GetFileName(d) ?? "";
                    if (!name.StartsWith("_", StringComparison.Ordinal))
                    {
                        targets.Add(d);
                    }
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== REACODEX QUOTA MONITOR (0 tokens LLM) ===");
            if (targets.Count == 0)
            {
                sb.AppendLine("Nenhum perfil isolado encontrado em " + root);
            }
            else
            {
                foreach (string profDir in targets)
                {
                    string slug = Path.GetFileName(profDir);
                    string ch = Path.Combine(profDir, "codex-home");
                    if (!Directory.Exists(ch))
                    {
                        continue;
                    }
                    string line;
                    int p5h, p7d;
                    if (TryQueryAccountRateLimits(codexCliExe, ch, out line, out p5h, out p7d))
                    {
                        sb.AppendLine("[" + slug + "] " + line);
                    }
                    else
                    {
                        sb.AppendLine("[" + slug + "] sem sessao autenticada ou rateLimits indisponivel.");
                    }
                }
            }

            EmitMessage(sb.ToString().TrimEnd(), "REACODEX Quota Monitor v2.0", MessageBoxIcon.Information, consoleMode || Console.OpenStandardOutput() != Stream.Null);
            return 0;
        }

        private static bool TryQueryAccountRateLimits(string codexCliExe, string codexHome, out string summaryLine, out int primaryUsedPct, out int secondaryUsedPct)
        {
            summaryLine = null;
            primaryUsedPct = -1;
            secondaryUsedPct = -1;

            if (string.IsNullOrEmpty(codexCliExe) || !File.Exists(codexCliExe))
            {
                return false;
            }

            string captured = null;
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

                    bool sentReq = false;
                    p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { };
                    p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        string line = e.Data;
                        if (string.IsNullOrEmpty(line))
                        {
                            return;
                        }
                        if (!sentReq && (line.IndexOf("\"id\":1", StringComparison.Ordinal) >= 0 ||
                                         line.IndexOf("\"id\": 1", StringComparison.Ordinal) >= 0))
                        {
                            sentReq = true;
                            try
                            {
                                byte[] req = Encoding.ASCII.GetBytes(
                                    "{\"jsonrpc\":\"2.0\",\"method\":\"initialized\",\"params\":{}}\n" +
                                    "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"account/rateLimits/read\",\"params\":{}}\n");
                                p.StandardInput.BaseStream.Write(req, 0, req.Length);
                                p.StandardInput.BaseStream.Flush();
                            }
                            catch { }
                            return;
                        }
                        if (sentReq && (line.IndexOf("\"id\":2", StringComparison.Ordinal) >= 0 ||
                                        line.IndexOf("\"id\": 2", StringComparison.Ordinal) >= 0))
                        {
                            captured = line;
                            try { done.Set(); } catch { }
                        }
                    };

                    p.BeginErrorReadLine();
                    p.BeginOutputReadLine();

                    byte[] initBytes = Encoding.ASCII.GetBytes(
                        "\n{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"gpt-launcher\",\"version\":\"2.0.0\"}}}\n");
                    p.StandardInput.BaseStream.Write(initBytes, 0, initBytes.Length);
                    p.StandardInput.BaseStream.Flush();

                    done.WaitOne(4500);
                    try { if (!p.HasExited) p.Kill(); } catch { }
                }

                if (string.IsNullOrEmpty(captured) || captured.IndexOf("\"error\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }

                Match planM = Regex.Match(captured, "\"planType\"\\s*:\\s*\"([^\"]+)\"");
                string plan = planM.Success ? planM.Groups[1].Value : "unknown";

                Match priM = Regex.Match(captured, "\"primary\"\\s*:\\s*\\{[^}]*?\"usedPercent\"\\s*:\\s*([0-9]+)");
                Match priResM = Regex.Match(captured, "\"primary\"\\s*:\\s*\\{[^}]*?\"resetsAt\"\\s*:\\s*([0-9]+)");
                Match secM = Regex.Match(captured, "\"secondary\"\\s*:\\s*\\{[^}]*?\"usedPercent\"\\s*:\\s*([0-9]+)");
                Match secResM = Regex.Match(captured, "\"secondary\"\\s*:\\s*\\{[^}]*?\"resetsAt\"\\s*:\\s*([0-9]+)");

                if (priM.Success) { int.TryParse(priM.Groups[1].Value, out primaryUsedPct); }
                if (secM.Success) { int.TryParse(secM.Groups[1].Value, out secondaryUsedPct); }

                string priReset = FormatEpochLocal(priResM.Success ? priResM.Groups[1].Value : null);
                string secReset = FormatEpochLocal(secResM.Success ? secResM.Groups[1].Value : null);

                summaryLine = string.Format(
                    "plan={0} | 5h={1}% (reset {2}) | 7d={3}% (reset {4})",
                    plan,
                    primaryUsedPct >= 0 ? primaryUsedPct.ToString() : "?",
                    priReset,
                    secondaryUsedPct >= 0 ? secondaryUsedPct.ToString() : "?",
                    secReset);
                return primaryUsedPct >= 0 || secondaryUsedPct >= 0;
            }
            catch
            {
                return false;
            }
        }

        private static string FormatEpochLocal(string rawSeconds)
        {
            long sec;
            if (!string.IsNullOrEmpty(rawSeconds) && long.TryParse(rawSeconds, out sec) && sec > 0)
            {
                try
                {
                    DateTime dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(sec).ToLocalTime();
                    return dt.ToString("dd/MM HH:mm");
                }
                catch { }
            }
            return "n/a";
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

        private static string EscapeSqlLiteral(string s)
        {
            return (s ?? string.Empty).Replace("'", "''");
        }

        private static int OptimizeGlobalStateSqliteAndJson(
            string codexHome,
            bool enableUiPlugins,
            bool allowPriority2x,
            string chosenModel,
            string targetReason,
            string targetThink)
        {
            int status = 0;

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
                    updated = Regex.Replace(updated, "\"site-creator-bundled-plugin-auto-install-disabled\"\\s*:\\s*false", "\"site-creator-bundled-plugin-auto-install-disabled\":true");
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

            string gsSqlPath = Path.Combine(codexHome, ".codex-global-state.sqlite");
            bool sqlExisted = File.Exists(gsSqlPath);
            if (!sqlExisted && enableUiPlugins)
            {
                return status;
            }

            try
            {
                if (sqlExisted)
                {
                    string backupOnce = gsSqlPath + ".bak-v2.0";
                    if (!File.Exists(backupOnce))
                    {
                        try { File.Copy(gsSqlPath, backupOnce, false); } catch { }
                    }
                }

                IntPtr db = IntPtr.Zero;
                int openFlags = sqlExisted ? SQLITE_OPEN_READWRITE : (SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE);
                int rcOpen = sqlite3_open_v2(ToUtf8NullTerminated(gsSqlPath), out db, openFlags, IntPtr.Zero);
                if (rcOpen == SQLITE_OK && db != IntPtr.Zero)
                {
                    try
                    {
                        sqlite3_busy_timeout(db, 2000);
                        IntPtr pragmaErr = IntPtr.Zero;
                        sqlite3_exec(db, ToUtf8NullTerminated("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;"), IntPtr.Zero, IntPtr.Zero, out pragmaErr);
                        if (pragmaErr != IntPtr.Zero) { sqlite3_free(pragmaErr); }

                        string safeModel = EscapeSqlLiteral(Regex.Replace(chosenModel ?? DefaultModelSlug, @"[^a-zA-Z0-9._-]+", ""));
                        string safeReason = EscapeSqlLiteral(NormalizeReasoningEffort(targetReason));
                        string safeThink = EscapeSqlLiteral(targetThink);
                        string tierLiteral = allowPriority2x ? "\"priority\"" : "null";

                        var sql = new StringBuilder();
                        sql.AppendLine("BEGIN IMMEDIATE;");
                        if (!sqlExisted)
                        {
                            // Schema exato verificado em .codex-global-state.sqlite (user_version=1, WITHOUT ROWID)
                            // Pre-semeia as 3 chaves *_bundled-plugin-auto-install-disabled ANTES do 1o boot do early-bootstrap.js (mod 55482)!
                            sql.AppendLine("CREATE TABLE IF NOT EXISTS settings (scope TEXT NOT NULL, key TEXT NOT NULL, value TEXT NOT NULL, PRIMARY KEY (scope, key)) WITHOUT ROWID;");
                            sql.AppendLine("PRAGMA user_version = 1;");
                        }

                        if (!allowPriority2x)
                        {
                            // Remove multiplicador 2x Priority memorizado na UI mantendo 100% da capacidade de raciocinio xhigh!
                            sql.AppendLine("UPDATE settings SET value = '{}' WHERE key = 'composer-speed-by-model-v1' AND value <> '{}';");
                        }

                        // Sincroniza modelo + esforco (padrao: gpt-6.3-astra + xhigh / Extra alto) no composer Codex e nos seletores Home/Work
                        sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'composer-recent-model-configurations-v1', '[{\"model\":\"" + safeModel + "\",\"reasoningEffort\":\"" + safeReason + "\",\"serviceTier\":" + tierLiteral + "}]');");
                        sql.AppendLine("UPDATE settings SET value = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(value, '\"thinkingEffort\":\"max\"', '\"thinkingEffort\":\"" + safeThink + "\"'), '\"thinkingEffort\":\"xhigh\"', '\"thinkingEffort\":\"" + safeThink + "\"'), '\"thinkingEffort\":\"extended\"', '\"thinkingEffort\":\"" + safeThink + "\"'), '\"thinkingEffort\":\"standard\"', '\"thinkingEffort\":\"" + safeThink + "\"'), '\"thinkingEffort\":\"min\"', '\"thinkingEffort\":\"" + safeThink + "\"') WHERE key IN ('chatgpt-last-selected-home-model-v1', 'chatgpt-work-model-settings-v1');");
                        sql.AppendLine("UPDATE settings SET value = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(value, '\"syncedEffort\":\"max\"', '\"syncedEffort\":\"" + safeThink + "\"'), '\"syncedEffort\":\"xhigh\"', '\"syncedEffort\":\"" + safeThink + "\"'), '\"syncedEffort\":\"extended\"', '\"syncedEffort\":\"" + safeThink + "\"'), '\"syncedEffort\":\"standard\"', '\"syncedEffort\":\"" + safeThink + "\"'), '\"syncedEffort\":\"min\"', '\"syncedEffort\":\"" + safeThink + "\"') WHERE key = 'chatgpt-work-model-settings-v1';");

                        if (string.Equals(safeModel, "gpt-6.3-astra", StringComparison.OrdinalIgnoreCase))
                        {
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'chatgpt-last-selected-home-model-v1', '{\"slug\":\"gpt-6.3-astra-wm\",\"thinkingEffort\":\"" + safeThink + "\",\"versionId\":\"6.3 Astra\"}');");
                        }
                        else if (string.Equals(safeModel, "gpt-5.6-sol", StringComparison.OrdinalIgnoreCase))
                        {
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'chatgpt-last-selected-home-model-v1', '{\"slug\":\"gpt-5.6-sol\",\"thinkingEffort\":\"" + safeThink + "\",\"versionId\":\"5.6 Sol\"}');");
                        }

                        if (!enableUiPlugins)
                        {
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-direct-app-tools-mcp-enabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-harness-statsig-enabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'electron-desktop-otraces-sample-rate', '0');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'computer-use-bundled-plugin-auto-install-disabled', 'true');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'browser-use-bundled-plugin-auto-install-disabled', 'true');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'site-creator-bundled-plugin-auto-install-disabled', 'true');");
                        }
                        else
                        {
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'computer-use-bundled-plugin-auto-install-disabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'browser-use-bundled-plugin-auto-install-disabled', 'false');");
                            sql.AppendLine("INSERT OR REPLACE INTO settings (scope, key, value) VALUES ('global', 'site-creator-bundled-plugin-auto-install-disabled', 'false');");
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

        private static int OptimizeSqliteHomeDatabasesOffline(string sqliteHome, bool forceAll)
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
                        string walPath = dbPath + "-wal";
                        bool hasBigWal = File.Exists(walPath) && new FileInfo(walPath).Length > 32768;
                        if (!forceAll && !isBloatedLogs && !hasBigWal)
                        {
                            continue;
                        }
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

        private static string ComputeBootFingerprint(
            string codexHome,
            string chosenModel,
            string chosenEffort,
            bool enableUiPlugins,
            bool allowPriority2x,
            bool litePreset)
        {
            try
            {
                string configPath = Path.Combine(codexHome, "config.toml");
                string gsSqlPath = Path.Combine(codexHome, ".codex-global-state.sqlite");
                string hooksPath = Path.Combine(codexHome, "hooks.json");
                string toolsDir = Path.Combine(codexHome, "tools");

                string[] requiredFiles = new string[]
                {
                    configPath,
                    hooksPath,
                    Path.Combine(codexHome, "model_instructions.md"),
                    Path.Combine(codexHome, "xhigh.config.toml"),
                    Path.Combine(codexHome, "mid.config.toml"),
                    Path.Combine(codexHome, "fast.config.toml"),
                    Path.Combine(codexHome, "deep.config.toml"),
                    Path.Combine(toolsDir, "cx-read.js"),
                    Path.Combine(toolsDir, "cx-ui.js"),
                    Path.Combine(toolsDir, "cx-slim.js"),
                    Path.Combine(toolsDir, "codex_token_guard.js")
                };

                foreach (string req in requiredFiles)
                {
                    if (!File.Exists(req))
                    {
                        return null;
                    }
                }

                if (!enableUiPlugins)
                {
                    string cfgTxt = File.ReadAllText(configPath, Encoding.UTF8);
                    if (cfgTxt.IndexOf("[mcp_servers.", StringComparison.Ordinal) >= 0)
                    {
                        return null;
                    }
                }

                var cfgInfo = new FileInfo(configPath);
                var hkInfo = new FileInfo(hooksPath);
                string gsSig = "missing";
                if (File.Exists(gsSqlPath))
                {
                    var gsInfo = new FileInfo(gsSqlPath);
                    gsSig = gsInfo.Length.ToString() + ":" + gsInfo.LastWriteTimeUtc.Ticks.ToString();
                }

                return string.Join("|", new string[]
                {
                    CurrentVersionNumber,
                    chosenModel ?? DefaultModelSlug,
                    chosenEffort ?? DefaultReasoningEffort,
                    enableUiPlugins ? "ui1" : "ui0",
                    allowPriority2x ? "p2x1" : "p2x0",
                    litePreset ? "lite1" : "lite0",
                    "cfg=" + cfgInfo.Length + ":" + cfgInfo.LastWriteTimeUtc.Ticks,
                    "gs=" + gsSig,
                    "hk=" + hkInfo.Length + ":" + hkInfo.LastWriteTimeUtc.Ticks
                });
            }
            catch
            {
                return null;
            }
        }

        private static void LaunchDetachedSentinelWorker(
            string profileSlug,
            bool allowPriority2x,
            bool litePreset,
            string chosenModel,
            string chosenEffort)
        {
            try
            {
                string selfExe = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
                {
                    return;
                }
                var argsList = new List<string>
                {
                    "--sentinel-worker",
                    "-p",
                    QuoteArgument(profileSlug),
                    "--model",
                    QuoteArgument(chosenModel ?? DefaultModelSlug),
                    "--effort",
                    QuoteArgument(chosenEffort ?? DefaultReasoningEffort)
                };
                if (allowPriority2x) { argsList.Add("--fast-priority"); }
                if (litePreset) { argsList.Add("--lite"); }

                var psi = new ProcessStartInfo
                {
                    FileName = selfExe,
                    Arguments = string.Join(" ", argsList),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private static string GetSentinelMutexName(string profileSlug)
        {
            return @"Local\REACODEX_Sentinel_" + (string.IsNullOrEmpty(profileSlug) ? "conta2" : profileSlug);
        }

        private static bool IsSentinelActiveForProfile(string profileSlug)
        {
            try
            {
                Mutex existing;
                if (Mutex.TryOpenExisting(GetSentinelMutexName(profileSlug), out existing))
                {
                    try { existing.Close(); } catch { }
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static void HealEconomicProfileIfNeeded(
            string codexHome,
            string sqliteHome,
            string codexCliExe,
            bool allowPriority2x,
            bool litePreset,
            string chosenModel,
            string chosenEffort,
            string uiThinkingEffort,
            bool forceReconcile)
        {
            try
            {
                string cfgPath = Path.Combine(codexHome, "config.toml");
                if (!File.Exists(cfgPath))
                {
                    return;
                }
                bool needsHeal = forceReconcile;
                if (!needsHeal)
                {
                    string txt = File.ReadAllText(cfgPath, Encoding.UTF8);
                    needsHeal = txt.IndexOf("[mcp_servers.", StringComparison.Ordinal) >= 0;
                }
                if (!needsHeal)
                {
                    return;
                }
                ReconcileExistingConfigToml(codexHome, sqliteHome, codexCliExe, false, allowPriority2x, litePreset, false, chosenModel, chosenEffort);
                OptimizeGlobalStateSqliteAndJson(codexHome, false, allowPriority2x, chosenModel, chosenEffort, uiThinkingEffort);
                string fp = ComputeBootFingerprint(codexHome, chosenModel, chosenEffort, false, allowPriority2x, litePreset);
                if (!string.IsNullOrEmpty(fp))
                {
                    try { File.WriteAllText(Path.Combine(codexHome, ".gpt-boot-fingerprint"), fp + "\r\n", new UTF8Encoding(false)); } catch { }
                }
            }
            catch
            {
            }
        }

        private static void RunDetachedSentinelWorker(
            string profileSlug,
            string codexHome,
            string sqliteHome,
            string userDataDir,
            string codexCliExe,
            bool allowPriority2x,
            bool litePreset,
            string chosenModel,
            string chosenEffort,
            string uiThinkingEffort)
        {
            try
            {
                if (!Directory.Exists(codexHome))
                {
                    return;
                }
                bool createdNew = false;
                using (var mutex = new Mutex(true, GetSentinelMutexName(profileSlug), out createdNew))
                {
                    if (!createdNew)
                    {
                        return;
                    }
                    try
                    {
                        HealEconomicProfileIfNeeded(codexHome, sqliteHome, codexCliExe, allowPriority2x, litePreset, chosenModel, chosenEffort, uiThinkingEffort, false);

                        string cfgPath = Path.Combine(codexHome, "config.toml");
                        DateTime bootGraceUntil = DateTime.UtcNow.AddSeconds(45);
                        long lastCheckedTicks = File.Exists(cfgPath) ? new FileInfo(cfgPath).LastWriteTimeUtc.Ticks : 0L;

                        using (var watcher = new FileSystemWatcher(codexHome, "config.toml"))
                        {
                            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size;
                            watcher.EnableRaisingEvents = true;
                            while (DateTime.UtcNow < bootGraceUntil || IsProfileUserDataLocked(userDataDir))
                            {
                                WaitForChangedResult res = watcher.WaitForChanged(
                                    WatcherChangeTypes.Changed | WatcherChangeTypes.Created | WatcherChangeTypes.Renamed,
                                    15000);
                                if (!res.TimedOut)
                                {
                                    Thread.Sleep(350);
                                    watcher.EnableRaisingEvents = false;
                                    try
                                    {
                                        HealEconomicProfileIfNeeded(codexHome, sqliteHome, codexCliExe, allowPriority2x, litePreset, chosenModel, chosenEffort, uiThinkingEffort, true);
                                    }
                                    finally
                                    {
                                        watcher.EnableRaisingEvents = true;
                                    }
                                    lastCheckedTicks = File.Exists(cfgPath) ? new FileInfo(cfgPath).LastWriteTimeUtc.Ticks : 0L;
                                }
                                else
                                {
                                    long curTicks = File.Exists(cfgPath) ? new FileInfo(cfgPath).LastWriteTimeUtc.Ticks : 0L;
                                    if (curTicks != lastCheckedTicks)
                                    {
                                        watcher.EnableRaisingEvents = false;
                                        try
                                        {
                                            HealEconomicProfileIfNeeded(codexHome, sqliteHome, codexCliExe, allowPriority2x, litePreset, chosenModel, chosenEffort, uiThinkingEffort, false);
                                        }
                                        finally
                                        {
                                            watcher.EnableRaisingEvents = true;
                                        }
                                        lastCheckedTicks = File.Exists(cfgPath) ? new FileInfo(cfgPath).LastWriteTimeUtc.Ticks : 0L;
                                    }
                                }
                            }
                        }

                        HealEconomicProfileIfNeeded(codexHome, sqliteHome, codexCliExe, allowPriority2x, litePreset, chosenModel, chosenEffort, uiThinkingEffort, false);
                        if (!IsProfileUserDataLocked(userDataDir))
                        {
                            OptimizeSqliteHomeDatabasesOffline(sqliteHome, false);
                        }
                    }
                    finally
                    {
                        try { mutex.ReleaseMutex(); } catch { }
                    }
                }
            }
            catch
            {
            }
        }

        private static int RunDoctorReport(
            string userHome,
            string profileSlug,
            string codexHome,
            string sqliteHome,
            string userDataDir,
            string targetExe,
            string codexCliExe)
        {
            string ltExe, ltArgs;
            bool ltOk = TryResolveLeanTokenMcpCommand(out ltExe, out ltArgs);
            string c1Cfg = Path.Combine(userHome, ".codex", "config.toml");
            string c1Ag = Path.Combine(userHome, ".codex", "AGENTS.md");
            bool c1Intact = File.Exists(c1Cfg) && File.Exists(c1Ag);
            bool locked = IsProfileUserDataLocked(userDataDir);

            string stampFile = Path.Combine(codexHome, ".gpt-applied-runtime-version");
            string appliedVer = File.Exists(stampFile) ? (File.ReadAllText(stampFile, Encoding.UTF8) ?? "").Trim() : "none";
            bool fpPresent = File.Exists(Path.Combine(codexHome, ".gpt-boot-fingerprint"));

            long sqliteBytes = 0;
            long walBytes = 0;
            try
            {
                string gsSql = Path.Combine(codexHome, ".codex-global-state.sqlite");
                if (File.Exists(gsSql)) { sqliteBytes += new FileInfo(gsSql).Length; }
                if (File.Exists(gsSql + "-wal")) { walBytes += new FileInfo(gsSql + "-wal").Length; }
                if (Directory.Exists(sqliteHome))
                {
                    foreach (string f in Directory.GetFiles(sqliteHome, "*.sqlite"))
                    {
                        sqliteBytes += new FileInfo(f).Length;
                        if (File.Exists(f + "-wal")) { walBytes += new FileInfo(f + "-wal").Length; }
                    }
                }
            }
            catch { }

            long astCacheBytes = 0;
            string astCachePath = Path.Combine(codexHome, ".tmp", "cx-ast-cache.json");
            if (File.Exists(astCachePath)) { try { astCacheBytes = new FileInfo(astCachePath).Length; } catch { } }
            long receiptBytes = 0;
            string receiptPath = Path.Combine(codexHome, ".tmp", "cx-read-receipts.json");
            if (File.Exists(receiptPath)) { try { receiptBytes = new FileInfo(receiptPath).Length; } catch { } }

            bool zeroMcpOk = true;
            foreach (string ecoToml in new string[] { "config.toml", "xhigh.config.toml", "mid.config.toml", "fast.config.toml" })
            {
                string p = Path.Combine(codexHome, ecoToml);
                if (File.Exists(p))
                {
                    try
                    {
                        if (File.ReadAllText(p, Encoding.UTF8).IndexOf("[mcp_servers.", StringComparison.Ordinal) >= 0)
                        {
                            zeroMcpOk = false;
                        }
                    }
                    catch { }
                }
            }

            bool sentinelActive = IsSentinelActiveForProfile(profileSlug);
            bool healthy = !string.IsNullOrEmpty(targetExe) && File.Exists(targetExe) &&
                !string.IsNullOrEmpty(codexCliExe) && File.Exists(codexCliExe) &&
                c1Intact && zeroMcpOk;

            Console.WriteLine("DOCTOR_VERSION=" + CurrentVersionNumber);
            Console.WriteLine("DOCTOR_STATUS=" + (healthy ? "HEALTHY" : "DEGRADED"));
            Console.WriteLine("PROFILE=" + profileSlug);
            Console.WriteLine("PROFILE_RUNNING=" + (locked ? "1" : "0"));
            Console.WriteLine("APPLIED_RUNTIME_VERSION=" + appliedVer);
            Console.WriteLine("BOOT_FINGERPRINT_PRESENT=" + (fpPresent ? "1" : "0"));
            Console.WriteLine("TARGET_EXE_OK=" + (File.Exists(targetExe) ? "1" : "0"));
            Console.WriteLine("CODEX_CLI_OK=" + ((!string.IsNullOrEmpty(codexCliExe) && File.Exists(codexCliExe)) ? "1" : "0"));
            Console.WriteLine("LEANTOKEN_NATIVE_OK=" + (ltOk ? "1" : "0"));
            Console.WriteLine("CONTA1_READONLY_INTACT=" + (c1Intact ? "1" : "0"));
            Console.WriteLine("ZERO_MCP_ECONOMIC_OK=" + (zeroMcpOk ? "1" : "0"));
            Console.WriteLine("SENTINEL_ACTIVE=" + (sentinelActive ? "1" : "0"));
            Console.WriteLine("SQLITE_TOTAL_BYTES=" + sqliteBytes);
            Console.WriteLine("SQLITE_WAL_BYTES=" + walBytes);
            Console.WriteLine("AST_CACHE_BYTES=" + astCacheBytes);
            Console.WriteLine("RECEIPT_STORE_BYTES=" + receiptBytes);
            return healthy ? 0 : 1;
        }

        private static int RunCleanCache(string profileSlug, string codexHome, string sqliteHome, string userDataDir)
        {
            long reclaimed = 0;
            foreach (string rel in new string[]
            {
                Path.Combine(".tmp", "cx-read-receipts.json"),
                Path.Combine(".tmp", "cx-ast-cache.json"),
                ".gpt-boot-fingerprint"
            })
            {
                string full = Path.Combine(codexHome, rel);
                if (File.Exists(full))
                {
                    try
                    {
                        reclaimed += new FileInfo(full).Length;
                        File.Delete(full);
                    }
                    catch { }
                }
            }

            int checkpointed = 0;
            bool running = IsProfileUserDataLocked(userDataDir);
            if (!running)
            {
                checkpointed = OptimizeSqliteHomeDatabasesOffline(sqliteHome, true);
            }

            Console.WriteLine("CLEAN_CACHE_OK=1");
            Console.WriteLine("PROFILE=" + profileSlug);
            Console.WriteLine("PROFILE_RUNNING=" + (running ? "1" : "0"));
            Console.WriteLine("RECLAIMED_BYTES=" + reclaimed);
            Console.WriteLine("SQLITE_CHECKPOINTED=" + checkpointed);
            return 0;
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
            bool litePreset,
            string chosenModel,
            string chosenEffort)
        {
            Directory.CreateDirectory(codexHome);
            Directory.CreateDirectory(sqliteHome);
            Directory.CreateDirectory(userDataDir);
            Directory.CreateDirectory(Path.Combine(codexHome, "tools"));

            bool hooksChanged = ProvisionInstructionsToolsAndHooks(codexHome, sqliteHome, chatGptExe);

            string configPath = Path.Combine(codexHome, "config.toml");
            if (!File.Exists(configPath))
            {
                string escapedSqlite = sqliteHome.Replace("'", "''");
                string escapedInstr = Path.Combine(codexHome, "model_instructions.md").Replace("'", "''");
                File.WriteAllText(
                    configPath,
                    BuildAutonomousEconomicConfigToml(codexHome, escapedSqlite, escapedInstr, null, null, litePreset, chosenModel, chosenEffort),
                    new UTF8Encoding(false));
            }

            ReconcileExistingConfigToml(codexHome, sqliteHome, codexCliExe, enableUiPlugins, allowPriority2x, litePreset, hooksChanged, chosenModel, chosenEffort);
        }

        private static string StripTomlSectionTree(string toml, string sectionPrefix)
        {
            string headerPattern = @"(?m)^[ \t]*\[" + Regex.Escape(sectionPrefix) + @"(?:\.[^\]]+)?\][^\r\n]*\r?\n?";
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

        private static string RemoveKeyInsideSection(string toml, string exactSectionHeader, string key)
        {
            int idx = toml.IndexOf(exactSectionHeader, StringComparison.Ordinal);
            if (idx < 0)
            {
                return toml;
            }
            int afterHeader = toml.IndexOf('\n', idx);
            if (afterHeader < 0)
            {
                return toml;
            }
            int bodyStart = afterHeader + 1;
            Match nextSec = Regex.Match(toml.Substring(bodyStart), @"(?m)^[ \t]*\[");
            int bodyLen = nextSec.Success ? nextSec.Index : (toml.Length - bodyStart);
            string body = toml.Substring(bodyStart, bodyLen);
            string cleaned = Regex.Replace(body, @"(?m)^[ \t]*" + Regex.Escape(key) + @"[ \t]*=[^\r\n]*\r?\n?", "");
            return toml.Substring(0, bodyStart) + cleaned + toml.Substring(bodyStart + bodyLen);
        }

        private static void ReconcileExistingConfigToml(
            string codexHome,
            string sqliteHome,
            string codexCliExe,
            bool enableUiPlugins,
            bool allowPriority2x,
            bool litePreset,
            bool forceRefreshHookTrust,
            string chosenModel,
            string chosenEffort)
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
            string effectiveModel = string.IsNullOrWhiteSpace(chosenModel) ? DefaultModelSlug : chosenModel.Trim();
            string effectiveEffort = NormalizeReasoningEffort(chosenEffort);
            int targetToolLimit = enableUiPlugins ? 6000 : (litePreset ? 4000 : 4500);
            int targetCompactLimit = enableUiPlugins ? 96000 : 48000;
            int targetCompactPct = (enableUiPlugins || litePreset) ? 75 : 80;
            string prewarmLiteral = litePreset ? "false" : "true";

            UpsertTopLevelTomlKey(ref existing, "model", "\"" + effectiveModel + "\"", true);
            UpsertTopLevelTomlKey(ref existing, "model_reasoning_effort", "\"" + effectiveEffort + "\"", true);
            UpsertTopLevelTomlKey(ref existing, "plan_mode_reasoning_effort", "\"" + effectiveEffort + "\"", true);
            UpsertTopLevelTomlKey(ref existing, "cli_auth_credentials_store", "\"file\"", true);
            UpsertTopLevelTomlKey(ref existing, "mcp_oauth_credentials_store", "\"file\"", true);
            UpsertTopLevelTomlKey(ref existing, "sqlite_home", "'" + escapedSqlite + "'", true);
            UpsertTopLevelTomlKey(ref existing, "approval_policy", "\"never\"", true);
            UpsertTopLevelTomlKey(ref existing, "default_permissions", "\":danger-full-access\"", true);
            UpsertTopLevelTomlKey(ref existing, "forced_login_method", "\"chatgpt\"", true);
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
            UpsertTopLevelTomlKey(ref existing, "tool_output_token_limit", targetToolLimit.ToString(), true);
            UpsertTopLevelTomlKey(ref existing, "model_auto_compact_token_limit", targetCompactLimit.ToString(), true);
            UpsertTopLevelTomlKey(ref existing, "model_auto_compact_token_limit_scope", "\"body_after_prefix\"", true);
            UpsertTopLevelTomlKey(ref existing, "compact_prompt", UniversalCompactPromptToml, true);
            UpsertTopLevelTomlKey(ref existing, "project_doc_max_bytes", "5600", true);
            UpsertTopLevelTomlKey(ref existing, "project_doc_fallback_filenames", "[\"CLAUDE.md\"]", true);

            if (!allowPriority2x)
            {
                existing = Regex.Replace(existing, @"(?m)^\s*service_tier\s*=\s*""priority""\s*\r?\n?", "");
            }

            // Antes de declarar sub-tabelas untagged FeatureToml ([features.code_mode], [features.async_compaction], [features.send_message_to_user_async]),
            // remove qualquer chave escalar homonima dentro de [features] vinda da v1.7 para evitar erro de chave duplicada sob --strict-config!
            existing = RemoveKeyInsideSection(existing, "[features]", "code_mode");
            existing = RemoveKeyInsideSection(existing, "[features]", "async_compaction");
            existing = RemoveKeyInsideSection(existing, "[features]", "send_message_to_user_async");
            existing = EnsureAndForceSectionRawKey(existing, "[features]", "hooks", "true");
            existing = ForceSectionRawKey(existing, "[features]", "code_mode_prewarm", prewarmLiteral);
            existing = EnsureAndForceSectionRawKey(existing, "[features.async_compaction]", "enabled", "true");
            existing = ForceSectionRawKey(existing, "[features.async_compaction]", "model_async_compact_threshold_percent", targetCompactPct.ToString());

            if (!enableUiPlugins)
            {
                UpsertTopLevelTomlKey(ref existing, "notify", "[]", true);
                existing = EnsureAndForceSectionRawKey(existing, "[analytics]", "enabled", "false");
                existing = EnsureAndForceSectionRawKey(existing, "[feedback]", "enabled", "false");
                existing = EnsureAndForceSectionRawKey(existing, "[shell_environment_policy]", "experimental_use_profile", "false");
                existing = EnsureAndForceSectionRawKey(existing, "[tools.experimental_request_user_input]", "enabled", "false");
                existing = EnsureAndForceSectionRawKey(existing, "[agents]", "enabled", "false");
                existing = EnsureAndForceSectionRawKey(existing, "[memories]", "generate_memories", "false");
                existing = ForceSectionRawKey(existing, "[memories]", "use_memories", "false");

                existing = EnsureAndForceSectionRawKey(existing, "[features]", "fast_mode", "false");
                existing = ForceSectionRawKey(existing, "[features]", "ultrafast_mode", "false");
                existing = ForceSectionRawKey(existing, "[features]", "enable_request_compression", "true");
                existing = ForceSectionRawKey(existing, "[features]", "app_server_websocket_compression", "true");
                existing = ForceSectionRawKey(existing, "[features]", "restored_history_prewarm", "true");
                existing = ForceSectionRawKey(existing, "[features]", "local_thread_store_compression", "true");
                existing = ForceSectionRawKey(existing, "[features]", "shell_snapshot", "true");
                existing = ForceSectionRawKey(existing, "[features]", "code_mode_host", "true");
                existing = ForceSectionRawKey(existing, "[features]", "code_mode_host_output_truncation", "true");
                existing = ForceSectionRawKey(existing, "[features]", "code_mode_mcp_result_dedup", "true");
                existing = ForceSectionRawKey(existing, "[features]", "defer_environment_context", "true");
                existing = ForceSectionRawKey(existing, "[features]", "defer_current_time_tool", "true");
                existing = ForceSectionRawKey(existing, "[features]", "omit_skill_descriptions", "true");
                existing = ForceSectionRawKey(existing, "[features]", "compress_skill_paths", "true");
                existing = ForceSectionRawKey(existing, "[features]", "skip_host_skill_discovery", "true");
                existing = ForceSectionRawKey(existing, "[features]", "compact_filesystem_context", "true");
                existing = ForceSectionRawKey(existing, "[features]", "cwd_relative_turn_diffs", "true");
                existing = ForceSectionRawKey(existing, "[features]", "hide_model_catalog_in_context", "true");
                existing = ForceSectionRawKey(existing, "[features]", "compaction_image_budget", "true");
                existing = ForceSectionRawKey(existing, "[features]", "unified_image_budget", "true");
                existing = ForceSectionRawKey(existing, "[features]", "mcp_lazy_stdio_startup", "true");
                existing = ForceSectionRawKey(existing, "[features]", "tool_call_mcp_elicitation", "false");
                existing = ForceSectionRawKey(existing, "[features]", "plugins", "false");
                existing = ForceSectionRawKey(existing, "[features]", "remote_plugin", "false");
                existing = ForceSectionRawKey(existing, "[features]", "plugin_sharing", "false");
                existing = ForceSectionRawKey(existing, "[features]", "skill_mcp_dependency_install", "false");
                existing = ForceSectionRawKey(existing, "[features]", "image_generation", "false");
                existing = ForceSectionRawKey(existing, "[features]", "view_image", "true");
                existing = ForceSectionRawKey(existing, "[features]", "tool_suggest", "false");
                existing = ForceSectionRawKey(existing, "[features]", "sleep_tool", "false");
                existing = ForceSectionRawKey(existing, "[features]", "default_mode_request_user_input", "false");
                existing = ForceSectionRawKey(existing, "[features]", "guardian_approval", "false");
                existing = ForceSectionRawKey(existing, "[features]", "apps", "false");
                existing = ForceSectionRawKey(existing, "[features]", "memories", "false");
                existing = ForceSectionRawKey(existing, "[features]", "chronicle", "false");
                existing = ForceSectionRawKey(existing, "[features]", "pets", "false");
                existing = ForceSectionRawKey(existing, "[features]", "pets_creation", "false");
                existing = Regex.Replace(existing, @"(?m)^[ \t]*omit_tool_namespace_descriptions[ \t]*=[^\r\n]+\r?\n?", "");
                existing = Regex.Replace(existing, @"(?m)^[ \t]*defer_async_user_messaging[ \t]*=[^\r\n]+\r?\n?", "");

                existing = EnsureAndForceSectionRawKey(existing, "[features.code_mode]", "enabled", "true");
                existing = ForceSectionRawKey(existing, "[features.code_mode]", "default_exec_yield_time_ms", "120000");
                existing = ForceSectionRawKey(existing, "[features.code_mode]", "excluded_tool_namespaces", "[\"clock\"]");

                existing = EnsureAndForceSectionRawKey(existing, "[features.send_message_to_user_async]", "root_agent", "false");
                existing = ForceSectionRawKey(existing, "[features.send_message_to_user_async]", "subagents", "false");
                existing = ForceSectionRawKey(existing, "[features.send_message_to_user_async]", "direct_only", "false");

                existing = StripTomlSectionTree(existing, "mcp_servers");

                HashSet<string> presentPlugins = CollectTomlPluginSections(existing);
                HashSet<string> presentSkillNames = CollectTomlKeyLiterals(existing, "name", false);
                var appendSb = new StringBuilder();

                foreach (string plug in DisabledPluginsCatalog)
                {
                    string header = "[plugins.\"" + plug + "\"]";
                    if (!presentPlugins.Add(plug))
                    {
                        existing = ForceSectionRawKey(existing, header, "enabled", "false");
                    }
                    else
                    {
                        appendSb.Append("\r\n\r\n").Append(header).Append("\r\nenabled = false");
                    }
                }

                foreach (string sysSkill in DisabledSystemSkillNames)
                {
                    if (presentSkillNames.Add(sysSkill))
                    {
                        appendSb.Append("\r\n\r\n[[skills.config]]\r\nname = \"").Append(sysSkill).Append("\"\r\nenabled = false");
                    }
                }

                if (appendSb.Length > 0)
                {
                    existing = existing.TrimEnd() + appendSb.ToString() + "\r\n";
                }
            }
            else
            {
                // P1 fix: --deep / --cua reativa explicitamente plugins CUA/browser + subagentes (max 2)
                existing = EnsureAndForceSectionRawKey(existing, "[agents]", "enabled", "true");
                existing = ForceSectionRawKey(existing, "[agents]", "max_concurrent_threads_per_session", "2");
                existing = EnsureAndForceSectionRawKey(existing, "[features]", "plugins", "true");
                existing = ForceSectionRawKey(existing, "[features]", "view_image", "true");
                existing = ForceSectionRawKey(existing, "[features]", "code_mode_host", "true");
                existing = ForceSectionRawKey(existing, "[features]", "code_mode_host_output_truncation", "true");
                existing = EnsureAndForceSectionRawKey(existing, "[features.code_mode]", "enabled", "true");
                existing = ForceSectionRawKey(existing, "[features.code_mode]", "default_exec_yield_time_ms", "120000");

                HashSet<string> presentPlugins = CollectTomlPluginSections(existing);
                var appendSb = new StringBuilder();

                foreach (string plug in DeepModeBundledPlugins)
                {
                    string header = "[plugins.\"" + plug + "\"]";
                    if (!presentPlugins.Add(plug))
                    {
                        existing = ForceSectionRawKey(existing, header, "enabled", "true");
                    }
                    else
                    {
                        appendSb.Append("\r\n\r\n").Append(header).Append("\r\nenabled = true");
                    }
                }

                if (appendSb.Length > 0)
                {
                    existing = existing.TrimEnd() + appendSb.ToString() + "\r\n";
                }
            }

            bool hasHookTrust = existing.IndexOf("[hooks.state.", StringComparison.Ordinal) >= 0;
            if ((!hasHookTrust || forceRefreshHookTrust) && File.Exists(Path.Combine(codexHome, "hooks.json")))
            {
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
                        existing = ForceSectionRawKey(existing, sectionHeader, "trusted_hash", "\"" + hookHash + "\"");
                        existing = ForceSectionRawKey(existing, sectionHeader, "enabled", "true");
                    }
                    else
                    {
                        existing = existing.TrimEnd() + "\r\n\r\n" + sectionHeader + "\r\n" +
                                   "enabled = true\r\n" +
                                   "trusted_hash = \"" + hookHash + "\"\r\n";
                    }
                }
            }

            // P1 fix: varre skills APOS TryQueryHookTrustHash para capturar as .system recem-desempacotadas no 1o boot!
            if (!enableUiPlugins)
            {
                HashSet<string> presentSkillPaths = CollectTomlKeyLiterals(existing, "path", true);
                var skillSb = new StringBuilder();
                foreach (string skPath in DiscoverGlobalSkillPaths(codexHome))
                {
                    string norm = skPath.Replace("\\", "/");
                    if (presentSkillPaths.Add(norm))
                    {
                        skillSb.Append("\r\n\r\n[[skills.config]]\r\npath = \"").Append(norm).Append("\"\r\nenabled = false");
                    }
                }
                if (skillSb.Length > 0)
                {
                    existing = existing.TrimEnd() + skillSb.ToString() + "\r\n";
                }
            }

            if (!string.Equals(original, existing, StringComparison.Ordinal))
            {
                File.WriteAllText(configPath, existing, new UTF8Encoding(false));
            }
        }

        private static HashSet<string> CollectTomlPluginSections(string toml)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(toml, @"\[plugins\.""([^""\r\n]+)""\]"))
            {
                set.Add(m.Groups[1].Value);
            }
            return set;
        }

        private static HashSet<string> CollectTomlKeyLiterals(string toml, string keyName, bool normalizeSlashes)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string pat = @"(?mi)^[ \t]*" + Regex.Escape(keyName) + @"[ \t]*=[ \t]*[""']([^""'\r\n]+)[""']";
            foreach (Match m in Regex.Matches(toml, pat))
            {
                string val = m.Groups[1].Value;
                set.Add(normalizeSlashes ? val.Replace("\\", "/") : val);
            }
            return set;
        }

        private static void CollectSkillFilesBounded(string dir, int depth, int maxDepth, List<string> acc)
        {
            if (depth > maxDepth || !Directory.Exists(dir))
            {
                return;
            }
            string sk = Path.Combine(dir, "SKILL.md");
            if (depth > 0 && File.Exists(sk))
            {
                acc.Add(sk);
            }
            if (depth >= maxDepth)
            {
                return;
            }
            foreach (string sub in Directory.GetDirectories(dir))
            {
                string name = Path.GetFileName(sub);
                if (string.Equals(name, ".git", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "node_modules", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                CollectSkillFilesBounded(sub, depth + 1, maxDepth, acc);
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
                roots.Add(Path.Combine(codexHome, "skills"));

                foreach (string r in roots)
                {
                    CollectSkillFilesBounded(r, 0, 3, result);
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

        private static string EnsureAndForceSectionRawKey(string toml, string exactSectionHeader, string key, string rawLiteral)
        {
            if (toml.IndexOf(exactSectionHeader, StringComparison.Ordinal) < 0)
            {
                toml = toml.TrimEnd() + "\r\n\r\n" + exactSectionHeader + "\r\n" + key + " = " + rawLiteral + "\r\n";
                return toml;
            }
            return ForceSectionRawKey(toml, exactSectionHeader, key, rawLiteral);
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
            bool litePreset,
            string chosenModel,
            string chosenEffort)
        {
            string effectiveModel = string.IsNullOrWhiteSpace(chosenModel) ? DefaultModelSlug : chosenModel.Trim();
            string effectiveEffort = NormalizeReasoningEffort(chosenEffort);
            int targetToolLimit = litePreset ? 4000 : 4500;
            int targetCompactPct = litePreset ? 75 : 80;
            string prewarmLiteral = litePreset ? "false" : "true";
            var sb = new StringBuilder();
            sb.AppendLine("# Configuracao isolada gerada por gpt.exe v2.6.1.0 (" + LauncherVersionStamp + ")");
            sb.AppendLine("model = \"" + effectiveModel + "\"");
            sb.AppendLine("model_reasoning_effort = \"" + effectiveEffort + "\"");
            sb.AppendLine("plan_mode_reasoning_effort = \"" + effectiveEffort + "\"");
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
            sb.AppendLine("tool_output_token_limit = " + targetToolLimit);
            sb.AppendLine("model_auto_compact_token_limit = 48000");
            sb.AppendLine("model_auto_compact_token_limit_scope = \"body_after_prefix\"");
            sb.AppendLine("compact_prompt = " + UniversalCompactPromptToml);
            sb.AppendLine("project_doc_max_bytes = 5600");
            sb.AppendLine("project_doc_fallback_filenames = [\"CLAUDE.md\"]");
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
            sb.AppendLine("[tools.experimental_request_user_input]");
            sb.AppendLine("enabled = false");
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
            sb.AppendLine("code_mode_prewarm = " + prewarmLiteral);
            sb.AppendLine("restored_history_prewarm = true");
            sb.AppendLine("shell_snapshot = true");
            sb.AppendLine("fast_mode = false");
            sb.AppendLine("ultrafast_mode = false");
            sb.AppendLine("code_mode_host = true");
            sb.AppendLine("code_mode_host_output_truncation = true");
            sb.AppendLine("code_mode_mcp_result_dedup = true");
            sb.AppendLine("defer_environment_context = true");
            sb.AppendLine("defer_current_time_tool = true");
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
            sb.AppendLine("remote_plugin = false");
            sb.AppendLine("plugin_sharing = false");
            sb.AppendLine("skill_mcp_dependency_install = false");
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
            sb.AppendLine("[features.code_mode]");
            sb.AppendLine("enabled = true");
            sb.AppendLine("default_exec_yield_time_ms = 120000");
            sb.AppendLine("excluded_tool_namespaces = [\"clock\"]");
            sb.AppendLine();
            sb.AppendLine("[features.async_compaction]");
            sb.AppendLine("enabled = true");
            sb.AppendLine("model_async_compact_threshold_percent = " + targetCompactPct);
            sb.AppendLine();
            sb.AppendLine("[features.send_message_to_user_async]");
            sb.AppendLine("root_agent = false");
            sb.AppendLine("subagents = false");
            sb.AppendLine("direct_only = false");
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

            foreach (string sysSkill in DisabledSystemSkillNames)
            {
                sb.AppendLine("[[skills.config]]");
                sb.AppendLine("name = \"" + sysSkill + "\"");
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

        private static bool SyncEmbeddedResourceFile(string filePath, string resourceName, Encoding utf8NoBom)
        {
            string expected = ExtractEmbeddedResourceText(resourceName);
            if (File.Exists(filePath))
            {
                try
                {
                    string current = File.ReadAllText(filePath, Encoding.UTF8);
                    if (string.Equals(current, expected, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
                catch
                {
                }
            }
            File.WriteAllText(filePath, expected, utf8NoBom);
            return true;
        }

        private static string ExtractEmbeddedResourceText(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                {
                    throw new InvalidOperationException("Recurso embarcado ausente no executavel: " + resourceName);
                }
                using (var sr = new StreamReader(s, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        private static bool ProvisionInstructionsToolsAndHooks(string codexHome, string sqliteHome, string chatGptExe)
        {
            var utf8NoBom = new UTF8Encoding(false);
            string toolsDir = Path.Combine(codexHome, "tools");
            Directory.CreateDirectory(toolsDir);
            bool hooksChanged = false;
            string escapedSqliteSub = (sqliteHome ?? Path.Combine(codexHome, "sqlite")).Replace("'", "''");
            string escapedInstrSub = Path.Combine(codexHome, "model_instructions.md").Replace("'", "''");

            string userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string aiMemExe = Path.Combine(userHome, ".ai-memory", "bin", "ai-memory.exe");

            string readJsPath = Path.Combine(toolsDir, "cx-read.js");
            string uiJsPath = Path.Combine(toolsDir, "cx-ui.js");
            string slimJsPath = Path.Combine(toolsDir, "cx-slim.js");
            string guardPath = Path.Combine(toolsDir, "codex_token_guard.js");

            CleanupExpiredReadReceipts(codexHome);

            // 1. model_instructions.md v2.6 (slim <=780 toks): Velocidade + Profundidade xhigh + Anti-Polling/Anti-Bypass/Anti-RAM-Slicing/Anti-Screenshot-Flood + Cap 4500t
            string instrPath = Path.Combine(codexHome, "model_instructions.md");
            if (NeedsManagedUpdate(instrPath))
            {
                string instrContent =
                    "<!-- " + LauncherVersionStamp + " -->\n" +
                    "Codex (GPT-6.3-Astra Extra-Alto) — Full-Stack, UX/UI, Design Systems e Frontend Reativo (Windows/PowerShell).\n" +
                    "- PT-BR direto: causa raiz, decisões profundas, validação técnica/WCAG e limitações. Zero preâmbulo ou dump de logs.\n" +
                    "- Economia V8 (`functions.exec`, `<=2–3` turnos, `store`/`load` em RAM a 0 toks):\n" +
                    "  1. **PROIBIDO polling/overshoot:** nunca chame `yield_control()`, `wait({max_tokens>4500})`, `tools.write_stdin({chars:\"\"})` em loop, nem `max_output_tokens > 4500` (`@exec` ou `exec_command`). Use `// @exec: {\"yield_time_ms\":120000,\"max_output_tokens\":4500}` e filtre em JS na RAM emitindo `<=3500` toks via `text()`.\n" +
                    "  2. **Leitura em lote (`Promise.all`):** use `rg -n` e `node \"" + readJsPath + "\" --context \"<tarefa>\" --budget 1600|--symbol <f1,f2> <arq>|--ast-outline|--json-query|--tokens|--css-for <Comp> <css>|<arq>` (`--ux-scan`). **PROIBIDO** `rg -n '^' <arq>`, `Get-Content -Raw`/`.ReadAllText`/`readFileSync` em código/JSON `>18KB`, e micro-turnos `text(load(...).slice(...))` (filtre na RAM ou use `--symbol`). Deduplicação SHA-256 ativa.\n" +
                    "  3. **Edição cirúrgica:** `xhigh` em causa raiz/contratos/bordas; células `<150` linhas com `await tools.apply_patch(...)` (nunca reescreva arquivos inteiros).\n" +
                    "  4. **Verificação (`login:false`, `yield_time_ms:120000`):** rode `--ux-scan`, build/test via `cx-slim` e checagens em paralelo.\n" +
                    "- UX/UI: 1 CTA primário/dobra, ritmo `4/8px`; WCAG 2.2 AA (`>=4.5:1` texto, `>=3:1` UI, alvos `>=44px` CTAs/`>=24px` piso, `390x844`+`1440x900` sem overflow, `:focus-visible`, `prefers-reduced-motion`); reuse tokens (`--*`/Tailwind/DTCG) com estados completos.\n" +
                    "- Visual (0 MCP): rode `node \"" + uiJsPath + "\" <url>` (`--dark`/`--tablet`/`--click`/`--hover`/`--focus`) PRIMEIRO para JSON DOM/WCAG; máx **2** `image()`/`tools.view_image({path,detail:\"high\"})` por validação e máx **2** rodadas visuais por pedido.\n" +
                    "- Memória CLI (0 MCP): `" + aiMemExe + "` (`search|recent|read-page|write-page|call`).\n";
                File.WriteAllText(instrPath, instrContent, utf8NoBom);
            }

            SyncEmbeddedResourceFile(readJsPath, "GptMultiLauncher.cx-read.js", utf8NoBom);
            SyncEmbeddedResourceFile(uiJsPath, "GptMultiLauncher.cx-ui.js", utf8NoBom);
            SyncEmbeddedResourceFile(slimJsPath, "GptMultiLauncher.cx-slim.js", utf8NoBom);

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

            if (SyncEmbeddedResourceFile(guardPath, "GptMultiLauncher.codex_token_guard.js", utf8NoBom))
            {
                hooksChanged = true;
            }

            string hooksPath = Path.Combine(codexHome, "hooks.json");
            if (!File.Exists(hooksPath) || hooksChanged || NeedsManagedUpdate(hooksPath))
            {
                string escapedGuard = guardPath.Replace("\\", "\\\\");
                string hooksJson =
                    "{\n" +
                    "  \"hooks\": {\n" +
                    "    \"PreToolUse\": [\n" +
                    "      {\n" +
                    "        \"matcher\": \"Bash|exec_command|shell|shell_command|powershell\",\n" +
                    "        \"hooks\": [\n" +
                    "          {\n" +
                    "            \"type\": \"command\",\n" +
                    "            \"command\": \"node \\\"" + escapedGuard + "\\\"\",\n" +
                    "            \"timeout\": 5,\n" +
                    "            \"statusMessage\": \"UX/UI/Frontend anti-slicing, anti-bypass & token guardrail v2.6.1 (" + LauncherVersionStamp + ")\"\n" +
                    "          }\n" +
                    "        ]\n" +
                    "      }\n" +
                    "    ]\n" +
                    "  }\n" +
                    "}\n";
                File.WriteAllText(hooksPath, hooksJson, utf8NoBom);
                hooksChanged = true;
            }

            // Sub-perfis CLI para 'codex -p xhigh|mid|fast|deep' (com paridade de prefixo slim + hooks)
            string xhighPath = Path.Combine(codexHome, "xhigh.config.toml");
            if (NeedsManagedUpdate(xhighPath))
            {
                string xhighContent =
                    "# " + LauncherVersionStamp + " - Perfil principal UX/UI/Frontend (gpt-6.3-astra xhigh, 0 plugins ociosos, cota 1x)\r\n" +
                    "model = \"gpt-6.3-astra\"\r\n" +
                    "model_reasoning_effort = \"xhigh\"\r\n" +
                    "plan_mode_reasoning_effort = \"xhigh\"\r\n" +
                    "model_verbosity = \"low\"\r\n" +
                    "model_reasoning_summary = \"none\"\r\n" +
                    "personality = \"none\"\r\n" +
                    "web_search = \"disabled\"\r\n" +
                    "approval_policy = \"never\"\r\n" +
                    "default_permissions = \":danger-full-access\"\r\n" +
                    "sqlite_home = '" + escapedSqliteSub + "'\r\n" +
                    "model_instructions_file = '" + escapedInstrSub + "'\r\n" +
                    "include_permissions_instructions = false\r\n" +
                    "include_apps_instructions = false\r\n" +
                    "include_collaboration_mode_instructions = false\r\n" +
                    "include_environment_context = false\r\n" +
                    "include_environment_context_time = false\r\n" +
                    "allow_login_shell = false\r\n" +
                    "check_for_update_on_startup = false\r\n" +
                    "suppress_unstable_features_warning = true\r\n" +
                    "notify = []\r\n" +
                    "tool_output_token_limit = 4500\r\n" +
                    "model_auto_compact_token_limit = 48000\r\n" +
                    "model_auto_compact_token_limit_scope = \"body_after_prefix\"\r\n" +
                    "compact_prompt = " + UniversalCompactPromptToml + "\r\n" +
                    "project_doc_max_bytes = 5600\r\n" +
                    "project_doc_fallback_filenames = [\"CLAUDE.md\"]\r\n\r\n" +
                    "[tools.experimental_request_user_input]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[agents]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[features]\r\n" +
                    "hooks = true\r\n" +
                    "fast_mode = false\r\n" +
                    "ultrafast_mode = false\r\n" +
                    "code_mode_prewarm = true\r\n" +
                    "restored_history_prewarm = true\r\n" +
                    "local_thread_store_compression = true\r\n" +
                    "defer_environment_context = true\r\n" +
                    "defer_current_time_tool = true\r\n" +
                    "plugins = false\r\n" +
                    "remote_plugin = false\r\n" +
                    "plugin_sharing = false\r\n" +
                    "sleep_tool = false\r\n" +
                    "image_generation = false\r\n" +
                    "view_image = true\r\n" +
                    "tool_suggest = false\r\n" +
                    "pets = false\r\n" +
                    "pets_creation = false\r\n" +
                    "guardian_approval = false\r\n\r\n" +
                    "[features.code_mode]\r\n" +
                    "enabled = true\r\n" +
                    "default_exec_yield_time_ms = 120000\r\n" +
                    "excluded_tool_namespaces = [\"clock\"]\r\n\r\n" +
                    "[features.async_compaction]\r\n" +
                    "enabled = true\r\n" +
                    "model_async_compact_threshold_percent = 80\r\n";
                File.WriteAllText(xhighPath, xhighContent, utf8NoBom);
            }

            string fastPath = Path.Combine(codexHome, "fast.config.toml");
            if (NeedsManagedUpdate(fastPath))
            {
                string fastContent =
                    "# " + LauncherVersionStamp + " - Execucao UI/UX ultra-leve (gpt-5.6-sol low, cota 1x, prewarm=false, 48k/75%)\r\n" +
                    "model = \"gpt-5.6-sol\"\r\n" +
                    "model_reasoning_effort = \"low\"\r\n" +
                    "model_verbosity = \"low\"\r\n" +
                    "model_reasoning_summary = \"none\"\r\n" +
                    "personality = \"none\"\r\n" +
                    "web_search = \"disabled\"\r\n" +
                    "approval_policy = \"never\"\r\n" +
                    "default_permissions = \":danger-full-access\"\r\n" +
                    "sqlite_home = '" + escapedSqliteSub + "'\r\n" +
                    "model_instructions_file = '" + escapedInstrSub + "'\r\n" +
                    "include_permissions_instructions = false\r\n" +
                    "include_apps_instructions = false\r\n" +
                    "include_collaboration_mode_instructions = false\r\n" +
                    "include_environment_context = false\r\n" +
                    "include_environment_context_time = false\r\n" +
                    "tool_output_token_limit = 4000\r\n" +
                    "model_auto_compact_token_limit = 48000\r\n" +
                    "model_auto_compact_token_limit_scope = \"body_after_prefix\"\r\n" +
                    "compact_prompt = " + UniversalCompactPromptToml + "\r\n" +
                    "project_doc_max_bytes = 5600\r\n" +
                    "project_doc_fallback_filenames = [\"CLAUDE.md\"]\r\n" +
                    "allow_login_shell = false\r\n" +
                    "check_for_update_on_startup = false\r\n" +
                    "suppress_unstable_features_warning = true\r\n" +
                    "notify = []\r\n\r\n" +
                    "[tools.experimental_request_user_input]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[agents]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[features]\r\n" +
                    "hooks = true\r\n" +
                    "fast_mode = false\r\n" +
                    "ultrafast_mode = false\r\n" +
                    "code_mode_prewarm = false\r\n" +
                    "restored_history_prewarm = true\r\n" +
                    "local_thread_store_compression = true\r\n" +
                    "defer_environment_context = true\r\n" +
                    "defer_current_time_tool = true\r\n" +
                    "plugins = false\r\n" +
                    "remote_plugin = false\r\n" +
                    "plugin_sharing = false\r\n" +
                    "sleep_tool = false\r\n" +
                    "image_generation = false\r\n" +
                    "view_image = true\r\n" +
                    "tool_suggest = false\r\n" +
                    "pets = false\r\n" +
                    "pets_creation = false\r\n" +
                    "guardian_approval = false\r\n\r\n" +
                    "[features.code_mode]\r\n" +
                    "enabled = true\r\n" +
                    "default_exec_yield_time_ms = 120000\r\n" +
                    "excluded_tool_namespaces = [\"clock\"]\r\n\r\n" +
                    "[features.async_compaction]\r\n" +
                    "enabled = true\r\n" +
                    "model_async_compact_threshold_percent = 75\r\n";
                File.WriteAllText(fastPath, fastContent, utf8NoBom);
            }

            string midPath = Path.Combine(codexHome, "mid.config.toml");
            if (NeedsManagedUpdate(midPath))
            {
                string midContent =
                    "# " + LauncherVersionStamp + " - Raciocinio intermediario (gpt-6.3-astra medium, 0 plugins pesados, 48k/80%, cota 1x)\r\n" +
                    "model = \"gpt-6.3-astra\"\r\n" +
                    "model_reasoning_effort = \"medium\"\r\n" +
                    "model_verbosity = \"low\"\r\n" +
                    "model_reasoning_summary = \"none\"\r\n" +
                    "personality = \"none\"\r\n" +
                    "web_search = \"disabled\"\r\n" +
                    "approval_policy = \"never\"\r\n" +
                    "default_permissions = \":danger-full-access\"\r\n" +
                    "sqlite_home = '" + escapedSqliteSub + "'\r\n" +
                    "model_instructions_file = '" + escapedInstrSub + "'\r\n" +
                    "include_permissions_instructions = false\r\n" +
                    "include_apps_instructions = false\r\n" +
                    "include_collaboration_mode_instructions = false\r\n" +
                    "include_environment_context = false\r\n" +
                    "include_environment_context_time = false\r\n" +
                    "tool_output_token_limit = 4500\r\n" +
                    "model_auto_compact_token_limit = 48000\r\n" +
                    "model_auto_compact_token_limit_scope = \"body_after_prefix\"\r\n" +
                    "compact_prompt = " + UniversalCompactPromptToml + "\r\n" +
                    "project_doc_max_bytes = 5600\r\n" +
                    "project_doc_fallback_filenames = [\"CLAUDE.md\"]\r\n" +
                    "allow_login_shell = false\r\n" +
                    "check_for_update_on_startup = false\r\n" +
                    "suppress_unstable_features_warning = true\r\n" +
                    "notify = []\r\n\r\n" +
                    "[tools.experimental_request_user_input]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[agents]\r\n" +
                    "enabled = false\r\n\r\n" +
                    "[features]\r\n" +
                    "hooks = true\r\n" +
                    "fast_mode = false\r\n" +
                    "ultrafast_mode = false\r\n" +
                    "code_mode_prewarm = true\r\n" +
                    "restored_history_prewarm = true\r\n" +
                    "local_thread_store_compression = true\r\n" +
                    "defer_environment_context = true\r\n" +
                    "defer_current_time_tool = true\r\n" +
                    "plugins = false\r\n" +
                    "remote_plugin = false\r\n" +
                    "plugin_sharing = false\r\n" +
                    "sleep_tool = false\r\n" +
                    "image_generation = false\r\n" +
                    "view_image = true\r\n" +
                    "tool_suggest = false\r\n" +
                    "pets = false\r\n" +
                    "pets_creation = false\r\n" +
                    "guardian_approval = false\r\n\r\n" +
                    "[features.code_mode]\r\n" +
                    "enabled = true\r\n" +
                    "default_exec_yield_time_ms = 120000\r\n" +
                    "excluded_tool_namespaces = [\"clock\"]\r\n\r\n" +
                    "[features.async_compaction]\r\n" +
                    "enabled = true\r\n" +
                    "model_async_compact_threshold_percent = 80\r\n";
                File.WriteAllText(midPath, midContent, utf8NoBom);
            }

            string deepPath = Path.Combine(codexHome, "deep.config.toml");
            if (NeedsManagedUpdate(deepPath))
            {
                string nodeReplExe = ResolveNodeReplExecutable(chatGptExe);
                var deepSb = new StringBuilder();
                deepSb.AppendLine("# " + LauncherVersionStamp + " - Raciocinio Extra-Alto + subagentes limitados + CUA/browser sob demanda (-p deep)");
                deepSb.AppendLine("model = \"gpt-6.3-astra\"");
                deepSb.AppendLine("model_reasoning_effort = \"xhigh\"");
                deepSb.AppendLine("model_verbosity = \"low\"");
                deepSb.AppendLine("model_reasoning_summary = \"none\"");
                deepSb.AppendLine("personality = \"none\"");
                deepSb.AppendLine("approval_policy = \"never\"");
                deepSb.AppendLine("default_permissions = \":danger-full-access\"");
                deepSb.AppendLine("sqlite_home = '" + escapedSqliteSub + "'");
                deepSb.AppendLine("model_instructions_file = '" + escapedInstrSub + "'");
                deepSb.AppendLine("include_permissions_instructions = false");
                deepSb.AppendLine("include_apps_instructions = false");
                deepSb.AppendLine("include_collaboration_mode_instructions = false");
                deepSb.AppendLine("include_environment_context = false");
                deepSb.AppendLine("include_environment_context_time = false");
                deepSb.AppendLine("allow_login_shell = false");
                deepSb.AppendLine("check_for_update_on_startup = false");
                deepSb.AppendLine("suppress_unstable_features_warning = true");
                deepSb.AppendLine("tool_output_token_limit = 6000");
                deepSb.AppendLine("model_auto_compact_token_limit = 96000");
                deepSb.AppendLine("model_auto_compact_token_limit_scope = \"body_after_prefix\"");
                deepSb.AppendLine("compact_prompt = " + UniversalCompactPromptToml);
                deepSb.AppendLine("project_doc_max_bytes = 5600");
                deepSb.AppendLine("project_doc_fallback_filenames = [\"CLAUDE.md\"]");
                deepSb.AppendLine();
                deepSb.AppendLine("[agents]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("max_concurrent_threads_per_session = 2");
                deepSb.AppendLine();
                deepSb.AppendLine("[features]");
                deepSb.AppendLine("hooks = true");
                deepSb.AppendLine("code_mode_host = true");
                deepSb.AppendLine("code_mode_host_output_truncation = true");
                deepSb.AppendLine("defer_environment_context = true");
                deepSb.AppendLine("defer_current_time_tool = true");
                deepSb.AppendLine("plugins = true");
                deepSb.AppendLine("image_generation = true");
                deepSb.AppendLine("view_image = true");
                deepSb.AppendLine();
                deepSb.AppendLine("[features.code_mode]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("default_exec_yield_time_ms = 120000");
                deepSb.AppendLine("excluded_tool_namespaces = [\"clock\"]");
                deepSb.AppendLine();
                deepSb.AppendLine("[features.async_compaction]");
                deepSb.AppendLine("enabled = true");
                deepSb.AppendLine("model_async_compact_threshold_percent = 75");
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
                string ltCmd, ltArgsToml;
                if (TryResolveLeanTokenMcpCommand(out ltCmd, out ltArgsToml))
                {
                    deepSb.AppendLine();
                    deepSb.AppendLine("[mcp_servers.leantoken]");
                    deepSb.AppendLine("enabled = true");
                    deepSb.AppendLine("command = '" + ltCmd.Replace("'", "''") + "'");
                    deepSb.AppendLine("args = " + ltArgsToml);
                }
                File.WriteAllText(deepPath, deepSb.ToString(), utf8NoBom);
            }

            return hooksChanged;
        }

        private static void CleanupExpiredReadReceipts(string codexHome)
        {
            try
            {
                string receiptPath = Path.Combine(codexHome, ".tmp", "cx-read-receipts.json");
                if (File.Exists(receiptPath))
                {
                    DateTime lastWriteUtc = File.GetLastWriteTimeUtc(receiptPath);
                    if ((DateTime.UtcNow - lastWriteUtc).TotalMinutes > 45.0)
                    {
                        File.Delete(receiptPath);
                    }
                }
                string astCachePath = Path.Combine(codexHome, ".tmp", "cx-ast-cache.json");
                if (File.Exists(astCachePath))
                {
                    DateTime astWriteUtc = File.GetLastWriteTimeUtc(astCachePath);
                    if ((DateTime.UtcNow - astWriteUtc).TotalHours > 24.0)
                    {
                        File.Delete(astCachePath);
                    }
                }
            }
            catch
            {
            }
        }

        private static bool TryResolveLeanTokenMcpCommand(out string commandExe, out string argsToml)
        {
            commandExe = null;
            argsToml = null;
            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                var nativeCandidates = new List<string>
                {
                    @"D:\DESENVOLVIMENTO\npm-global\node_modules\leantoken\bin\native\x86_64-pc-windows-msvc\leantoken.exe"
                };
                if (!string.IsNullOrEmpty(appData))
                {
                    nativeCandidates.Add(Path.Combine(appData, "npm", "node_modules", "leantoken", "bin", "native", "x86_64-pc-windows-msvc", "leantoken.exe"));
                }

                foreach (string exe in nativeCandidates)
                {
                    if (File.Exists(exe))
                    {
                        commandExe = exe;
                        argsToml = "[\"mcp\", \"--result-mode\", \"text\"]";
                        return true;
                    }
                }

                var cjsCandidates = new List<string>
                {
                    @"D:\DESENVOLVIMENTO\npm-global\node_modules\leantoken\bin\leantoken.cjs"
                };
                if (!string.IsNullOrEmpty(appData))
                {
                    cjsCandidates.Add(Path.Combine(appData, "npm", "node_modules", "leantoken", "bin", "leantoken.cjs"));
                }
                foreach (string cjs in cjsCandidates)
                {
                    if (File.Exists(cjs))
                    {
                        string nodeExe = File.Exists(@"C:\nvm4w\nodejs\node.exe") ? @"C:\nvm4w\nodejs\node.exe" : "node";
                        commandExe = nodeExe;
                        argsToml = "['" + cjs.Replace("'", "''") + "', \"mcp\", \"--result-mode\", \"text\"]";
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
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
                        "\n{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"gpt-launcher\",\"version\":\"2.0.0\"}}}\n");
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

        private static string BuildArguments(string userDataDir, bool keepHotRam, List<string> forwardArgs)
        {
            var parts = new List<string>
            {
                QuoteArgument("--user-data-dir=" + userDataDir)
            };

            // Eco-RAM por padrao (economiza ~1.48 GiB de WorkingSet64 no Windows 11); opt-in com --keep-hot para split-screen continuo
            if (keepHotRam)
            {
                parts.Add("--disable-background-timer-throttling");
                parts.Add("--disable-renderer-backgrounding");
                parts.Add("--disable-features=CalculateNativeWinOcclusion");
            }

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
