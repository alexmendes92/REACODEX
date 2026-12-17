# Engenharia Reversa Completa — OpenAI Codex Desktop (`26.1212.4238.0` / Runtime `"Owl"`)

> [!NOTE]
> **Protocolo Forense:** Investigação executada sob `/rea-orchestrator v5.1.0` (`REA Core 7.0.0`, `evidence_format: 2`), utilizando exclusivamente probes estáticos de classe **`E0`** (zero execução de binários-alvo, zero tráfego externo e zero leitura ou mutação sobre os arquivos vivos da Conta 1 em `C:/Users/conta/.codex` e `C:/Users/conta/AppData/Roaming/Codex`).

---

## 1. Visão Geral: O Que é Realmente o Codex Desktop

O **OpenAI Codex Desktop** empacotado na Microsoft Store (`OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0`, versão interna `26.1212.32238`) **não é** um wrapper Electron convencional em torno de uma página web remota. Trata-se de uma estação de trabalho local multi-processo construída sobre **quatro pilares**:

1. **Fork Customizado Electron/Chromium batizado de `"Owl"` (`159.0.8154.59`):** Separa um executável stub leve (`ChatGPT.exe`, `5,08 MB`) do motor principal (`chrome.dll`, `346,84 MB`), adicionando cache proprietário de bytecode CommonJS (`.owl-cjs-cache`), canais IPC com confirmação nativa (`ipcRenderer.createAcknowledgedSender`) e telemetria interna de memória de tiles GPU (`webFrame.getTileMemoryBudgetCounts`).
2. **Arquitetura Dual-ASAR (`466,29 MB` combinados) + Barramento `MessagePort` Zero-Bottleneck:** Divide o backend Node/Main (`app.asar`, `29,28 MB`, `731` arquivos) do frontend React/WASM offline (`webview.asar`, `437,01 MB`, `15.147` arquivos). O Main Process atua apenas como broker inicial, entregando `MessagePort`s diretos entre a UI e `10` workers especializados + RPC orientado a capacidades (`capnweb`).
3. **Orquestrador Multi-Host do Daemon Rust (`app-server-host.js` ↔ `codex.exe app-server`):** A UI não executa LLMs nem ferramentas diretamente; ela comanda sessões `codex.exe app-server` locais ou remotas (`local`, `wsl`, `ssh`, `remote-control`, `chatgpt`) através de um protocolo **JSON-RPC v2 de `137` métodos**, enquanto expõe de volta ao motor Rust `10` tools de controle da própria interface gráfica via Named Pipe (`app-tools-v1` / `codex_app`).
4. **Subsistema Nativo Windows (`8` addons `.node` + Serviço `localSystem` + CUA `Node 24.24.0-cua.1`):** Integra COM Surrogate no Windows Explorer, chaves criptográficas em hardware (`ncrypt.dll` TPM/CNG), texturas GPU D3D compartilhadas (`shared-texture.node`), WebCodecs `VideoDecoder` para Picture-in-Picture remoto, captura de áudio de reuniões/ditado e sandbox de sistema operacional via Windows Filtering Platform (`fwpuclnt.dll`) + políticas Starlark.

```mermaid
flowchart TD
    subgraph Shell["1. Shell MSIX & Runtime Owl (Chromium 159)"]
        EXE["ChatGPT.exe (5.08 MB Launcher)"] --> DLL["chrome.dll (346.84 MB + 9 Fuses + N-API Host)"]
        DLL --> MAIN["Main Process: early-bootstrap.js -> chunk 916 (4.9 MB)"]
        DLL --> WV["Renderer UI: webview.asar (437 MB React + WASM)"]
        PRE["preload.js (window.electronBridge)"] -. "contextBridge" .- WV
    end

    subgraph Workers["2. Pool de Workers & UtilityProcesses (app.asar)"]
        ASH["app-server-host.js (2.08 MB + 6 chunks)"]
        SQW["sqlite-writer.js (better-sqlite3 WAL)"]
        GITW["worker.js (1.24 MB Git & Worktrees)"]
        CATW["thread-catalog-entry-worker.js"]
        SRCH["chat-search & document-search workers"]
        PRBW["runtime-probe & appshot & visualize workers"]
    end

    subgraph Native["3. Camada Nativa & Subprocessos"]
        NODES["8 Addons .node (windows-account, shared-texture, ncrypt, HID...)"]
        CODEX["codex.exe app-server (400.56 MB Rust Core)"]
        V8H["codex-code-mode-host.exe (67.98 MB V8 Isolate)"]
        SBX["CodexSandboxService (58.33 MB localSystem + WFP)"]
        CUA["cua_node (Node 24.24.0-cua.1 + node_repl.exe + @oai/sky)"]
    end

    MAIN -- "Cria & Supervisiona" --> ASH
    MAIN -- "Carrega N-API" --> NODES
    WV == "MessagePort Direto (connect-app-server-manager)" ==> ASH
    WV == "MessagePort Duplo (connect-app-data-worker)" ==> SQW
    WV == "MessagePort Direto (git-worker-port)" ==> GITW
    WV == "Zero-Copy GPU (codex-shared-texture-create)" ==> NODES
    ASH == "JSON-RPC v2 (137 métodos)" ==> CODEX
    CODEX -- "Pipe Reverso app-tools-v1" --> ASH
    CODEX --> V8H
    CODEX --> SBX
    CODEX --> CUA
```

---

## 2. Ledger Criptográfico & Evidências REA (`Classe E0`)

Todos os binários e bundles do pacote Desktop foram auditados estaticamente pelo servidor MCP `rea-forensics-kit_rea`:

| Componente Desktop | Bytes | SHA-256 (`[Observação]`) | `imphash` / Formato | `evidence_id` REA `7.0.0` & Fatos Verificados |
| :--- | ---: | :--- | :--- | :--- |
| `app\` *(Diretório MSIX)* | `3.536` arqs | `807e8f39...1976018c` | Diretório | `ev_78c1d1b8...` — Snapshot completo (`65` PEs sondados, `0` erros). |
| `ChatGPT.exe` | `5.079.856` | `c570339ed2962e0dcfbe51483433ec67b007b919c9490debb8ce2066e5d1571f` | `785ed794c84948356e871d8f71fa4e87` | `ev_b6ab4211...` / `ev_45d8a660...` — ASLR 64-bit, NX, **`GUARD_CF` + `CFG_INSTRUMENTED` ativos**, `chrome_elf.dll` direto + `12` DLLs delay-load, `0` sentinelas de fuse. |
| `chrome.dll` | `346.843.952` | `f315e2241fe6c4017a146ba4436651b2a012bba7cdf02f2a06213a9a3111998a` | PE32+ `x86_64` | `ev_365f7d54...` — **Abriga o sentinela Electron Fuses `v1` em `offset 298360424`** (`9` fuses) e exporta a ABI N-API para todos os `.node`. |
| `Codex.exe` | `20.272` | `42f2b12381372000fafc1f5ec08a13f1b16e02d208122011e454c4824eff5dad` | `22abb807656825b7a01fe5423084fcd5` | `ev_4cdd73d4...` — Stub auxiliar WinRT (`api-ms-win-core-winrt*`, `ole32.dll`, `9` imports). |
| `app.asar` | `29.280.957` | `3037e1c0b361f13e5150af8fc0d64c103a85c821971f241eaa36a46a83ef8023` | ASAR (`731` arqs) | `ev_9a7ae4d3...` / `ev_9f68a7a3...` — `openai-codex-electron@26.1212.32238`, `110` artefatos em `.vite/build/` (`55` `.js` + `55` `.owl-cjs-cache`). |
| `windows-account.node` | `1.263.408` | `65d44b8a283c52c663648dd2d98da49381f8aa6d4649125436c9c321aff39461` | `1a6136f4939b780293db5ec5279127a3` | `ev_704bf160...` / `ev_ec2a10f7...` — Binário híbrido: exporta `DllGetClassObject` + `DllCanUnloadNow` (COM Explorer) e `napi_register_module_v1` (`chrome.dll` em `delay_load: true`). |
| `windows-updater.node` | `1.653.040` | `cfbe5e099d9252b3dec2e1afa27e42cbc004976305eef419a84a8fca1ce835dc` | `aeadc4f591f6dcd6c18b749821734eb2` | `ev_c77e53c0...` — `10` DLLs (`chrome.dll` `46` imports + WinRT/COM para updates MSIX/Store). |
| `hid-topology-watcher.node` | `966.448` | `ecf012f74317782a947faeed9f639c56a7033320a52707a96d8ef6630f96bb48` | `3d84966505bba677dfa80fe923d4e3e8` | `ev_a9dc8b15...` — Monitora conexão USB/HID (`HID.DLL` `5` funcs + `CFGMGR32.dll` `4` funcs) para hardware `@worklouder`. |
| `remote-control-device-key.node` | `959.280` | `26ddf4e5469b0a32fe787a4648ad688efadfe408aab0cf5ae96c6e14b73711e6` | `20228f797aef1fcfe3b4cb2c5213f6de` | `ev_ea1bbb59...` — Assinatura de identidade de dispositivo via **Windows CNG / TPM** (`ncrypt.dll` `10` funcs + `bcrypt.dll` + `CRYPT32.dll`). |
| `shared-texture.node` | `787.760` | `c4faab91c351c2500833476ee6d73dcdd6385a3e38ae1044faec3a16c63440e3` | `4a86122afc2fd914d00012d3d5f1935a` | `ev_f9351626...` — Ponte N-API de compartilhamento de texturas GPU (`chrome.dll` `39` funcs) para Browser/CUA. |
| `browser-use-peer-authorization.node` | `767.280` | `ef914e159f50fb4ac9d5b57dc1ea1d5c784c7ff4628ba66678557bbc9a7bacb3` | `5e88db2bd6e576df25fe9d285f886163` | `ev_c07b529c...` — Verifica PID/SID/ACL de clientes de pipe local (`ADVAPI32.dll` `9` funcs + `KERNEL32.dll`). |
| `computer-use-app-icons.node` | `178.480` | `53d5c8858204b563b5bd7d0a3ddcdacdf0674a1d6508c880ebf3a0871232d60b` | `d75e32a5121e7c99d20595e96ca11d5b` | `ev_902180d8...` — Extrai bitmaps/ícones de janelas e executáveis Win32 (`shell32.dll`, `gdi32.dll`, `user32.dll`). |
| `dictation-ducking.exe` | `145.200` | `f6a9dc1c2d77cc32fdb429ff5a64237b4b45605b9f6e1655fbc5fd64e836c5d2` | `c603e1403b652c95c6c60a35729934e2` | `ev_d5f23d12...` — Utilitário COM (`ole32.dll` CoreAudio) que reduz o volume de outras aplicações durante ditado de voz. |

---

## 3. O Runtime Customizado `"Owl"` e os Electron Fuses

A leitura combinada de `owl-electron-app.json`, `owl-app.ini` e `owl-shell-runtime.json` comprova que a OpenAI compila o Codex Desktop a partir de `D:\a\minirepo\minirepo\codex\codex-apps\electron\out\Codex-win32-x64` usando um runtime próprio chamado **`owl`** (`runtimeArchiveSha: aece2f35...`).

### 3.1 Diferenças Estruturais do `Owl` vs Electron Padrão (`[Observação]`)
1. **Layout Multi-DLL estilo Google Chrome:** Em vez de um único `electron.exe` de ~180 MB exportando símbolos Node/V8, `ChatGPT.exe` tem apenas `5,08 MB` (stub `chrome_elf.dll`) e delega todo o motor Chromium `159.0.8154.59` + Node.js + Electron para `chrome.dll` (`346,84 MB`). Por consequência:
   - Todos os `7` addons `.node` vinculam suas importações N-API diretamente a **`chrome.dll`** (e não a `ChatGPT.exe`).
   - O vetor de **Electron Fuses (`wire_version: 1`)** está gravado dentro de **`chrome.dll` no offset `298360424`** (`ev_365f7d54...`):
     - `RunAsNode = disabled` (`ELECTRON_RUN_AS_NODE` é bloqueado no binário).
     - `EnableNodeOptionsEnvironmentVariable = disabled` (`NODE_OPTIONS` externo é ignorado).
     - `EnableNodeCliInspectArguments = disabled` (`--inspect` / `--inspect-brk` bloqueados).
     - `EnableCookieEncryption = enabled` (DPAPI/OSCrypt ativo nos cookies do `user-data`).
     - `EnableEmbeddedAsarIntegrityValidation = enabled` e `OnlyLoadAppFromAsar = enabled` (impede adulteração ou substituição por pasta `resources/app` descompactada).
     - `GrantFileProtocolExtraPrivileges = disabled` e `WasmTrapHandlers = enabled`.
2. **Cache Pré-Compilado V8/CommonJS (`.owl-cjs-cache`):** Na raiz de `app.asar` existe `.owl-cjs-cache.json`, e cada um dos `55` bundles `.js` em `.vite/build/` possui um arquivo irmão `<bundle>.js.owl-cjs-cache` (ex.: `sqlite-writer.js.owl-cjs-cache` com `691 KB` e `early-bootstrap-916-...js.owl-cjs-cache` com `199 KB`). O loader de módulos do Owl injeta `cachedData` V8 instantaneamente antes mesmo do código de usuário rodar, reduzindo o cold-start do Main Process e dos UtilityProcesses.
3. **APIs Internas Exclusivas no `electron` Module:** Em `preload.js`, o código invoca `ipcRenderer.createAcknowledgedSender("codex_desktop:message-from-view")` e `webFrame.getTileMemoryBudgetCounts()`, métodos inexistentes na distribuição pública do Electron.

---

## 4. Sequência Completa de Boot (Cold Start e Armadilhas de Inicialização)

```mermaid
sequenceDiagram
    autonumber
    participant OS as "Windows / MSIX Alias"
    participant EXE as "ChatGPT.exe + chrome.dll (Owl)"
    participant MAIN as "early-bootstrap.js + chunk 916"
    participant SQL as "sqlite-writer.js (WAL)"
    participant WV as "webview.asar (index.html + preload.js)"
    participant ASH as "app-server-host.js"
    participant CLI as "codex.exe app-server"

    OS->>EXE: Executa chatgpt-desktop.exe (ou gpt.exe --user-data-dir=...)
    EXE->>EXE: Valida Fuses + integridade ASAR + lê owl-app.ini (UserData=Codex)
    EXE->>MAIN: Carrega .vite/build/early-bootstrap.js + .owl-cjs-cache
    MAIN->>SQL: Inicia Worker SQLite (.codex-global-state.sqlite + codex.db em WAL)
    MAIN->>WV: Pré-aquece GPU (graphics-prewarmer.html) e abre janela app://.../index.html
    MAIN->>MAIN: Desdobra binários por hash em %LOCALAPPDATA%\OpenAI\Codex\bin\<hash>\
    MAIN->>MAIN: Materializa plugins bundled/curated e REESCREVE config.toml!
    MAIN->>ASH: Inicia UtilityProcess app-server-host.js
    ASH->>CLI: Spawna codex.exe app-server -c features.code_mode_host=true -c features.windows_sandbox_service=true
    ASH->>CLI: Abre Named Pipe CODEX_APP_TOOLS_PIPE_PATH (app-tools-v1)
    WV->>MAIN: postMessage("codex_desktop:connect-app-server-manager", [MessagePort])
    MAIN->>ASH: Transfere MessagePort direto Renderer <-> app-server-host
    WV-->>ASH: Tráfego JSON-RPC de streaming flui direto sem passar pelo Main Process!
```

> [!WARNING]
> **Duas Consequências Críticas dessa Sequência de Boot (observadas em código):**
> 1. **Re-inflação pós-boot do `config.toml`:** Durante os estágios 6–7, a menos que `BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1` e `COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1` estejam definidos e as entradas `[plugins."..."]` estejam explicitamente marcadas `enabled = false`, o Main Process reescreve `$CODEX_HOME/config.toml` reativando plugins `@openai-bundled` e `@openai-curated`.
> 2. **Flags Hardcoded no Spawn do Daemon:** `app-server-host.js` injeta via linha de comando `-c features.code_mode_host=true` e `-c features.windows_sandbox_service=true`, que têm precedência sobre os valores gravados em `config.toml`.

---

## 5. Arquitetura Interna de `app.asar`: Workers, Preloads e Barramento IPC

### 5.1 Os `10` Workers / UtilityProcesses de `.vite/build/`

| Bundle em `.vite/build/` | Tamanho JS (+ `.owl-cjs-cache`) | Papel Arquitetural no Codex Desktop |
| :--- | ---: | :--- |
| `app-server-host.js` *(+ 6 chunks)* | `2,08 MB` *(+ `3,79 MB` chunks/cache)* | Gerenciador central de conexões com `codex.exe app-server` (local, WSL, SSH e Remote Control), servidor do pipe MCP `app-tools-v1` (`chunk 845`) e roteador JSON-RPC para as janelas via `MessagePort`. |
| `document-search-worker.js` | `1,78 MB` | Indexação e busca lexical/estrutural de arquivos e documentos do projeto aberto. |
| `worker.js` *(+ chunks `492`, `797`, `862`)* | `1,24 MB` *(+ `202 KB` chunks)* | **Git & Worktree Worker:** executa `git status`, diffs, branches, PRs (GitHub/GitLab) e provisionamento de `CODEX_WORKTREE_PATH` conectado direto à UI via `codex_desktop:git-worker-port`. |
| `chat-search-worker.js` | `831 KB` *(+ `891 KB` cache)* | Busca instantânea no histórico local de mensagens e threads. |
| `sqlite-writer.js` | `720 KB` *(+ `691 KB` cache)* | Serializa escritas concorrentes nos bancos SQLite locais usando `better-sqlite3` nativo (`app.asar.unpacked`). |
| `thread-catalog-entry-worker.js` | `391 KB` *(+ `318 KB` cache)* | Varre rollouts/sessões e sincroniza incrementalmente as tabelas `local_thread_catalog*` e `thread_timeline_ledger`. |
| `runtime-probe-worker.js` | `298 KB` | Detecta toolchains instaladas no host (`git`, `gitBash`, `powershell`, `wsl`, `node`, `python`, `tectonic`) e integrações GitHub/GitLab. |
| `visualize-cache-worker.js` | `80 KB` | Mantém cache de artefatos interativos gerados pelo plugin `@visualize` e sugestões `live_visualization_suggestions`. |
| `process-telemetry-worker.js` | `61 KB` | Amostragem de RSS/CPU da árvore de processos e exportação OpenTelemetry (`@opentelemetry/otlp-transformer`) / Sentry. |
| `windows-appshot-worker.js` | `54 KB` | Captura screenshots de janelas Win32 específicas (`appshot`) para anexo rápido ou Computer Use. |

### 5.2 Os `5` Scripts de Preload e o Barramento `MessagePort` / `capnweb`

Em vez de registrar centenas de handlers `ipcMain.handle` que serializariam JSON gigante pela thread principal da UI, o Codex Desktop usa **5 preloads isolados por contexto de segurança**:

1. **`preload.js` (`61.965 B` — UI Principal `webview.asar`):**
   - Expõe `window.codexWindowType`, `window.__SENTRY_IPC__` e **`window.electronBridge`** contendo:
     - `windowType`, `buildFlavor`, `preloadStartedAtMs`, `desktopUserAgent` (`Codex Desktop/<ver> (Windows NT 10.0; x64)`), `initialDisplays`, `initialReducedMotionPreference`, `initialOpaqueWindowSurfaceEnabled`, `usesStagingWidgetSandbox`
     - `sendMessageFromView(msg)` (via `ipcRenderer.createAcknowledgedSender("codex_desktop:message-from-view")`) e `acknowledgeChunkedMessage(id, seq)` (`codex_desktop:chunked-message-ack`)
     - `connectGitWorker(req)` (`codex_desktop:connect-git-worker`), `getPathForFile(file)` (`webUtils.getPathForFile`), `startFileDrag(item)`, `getTileMemoryBudgetCounts()`
   - **Broker de `MessagePort`s via `window.postMessage`:** Intercepta mensagens da própria origem e transfere portas nativas (`ipcRenderer.postMessage`) para:
     - `codex_desktop:connect-app-server-manager` (`{hostId, generation}`, `1` porta → `app-server-host.js`)
     - `codex_desktop:connect-app-data-worker` (`2` portas → `sqlite-writer.js`)
     - `codex_desktop:connect-app-host` (`1` porta → RPC `capnweb` com o Main Process)
     - `codex-shared-texture-create` (`1` porta → `shared-texture.node`)
   - **Decodificador de Vídeo em Hardware (`codex_desktop:remote-hosted-pip-video-frame`):** Instancia `new VideoDecoder` (WebCodecs) com `hardwareAcceleration: "prefer-hardware"` e `optimizeForLatency: true`, decodificando quadros `EncodedVideoChunk` (`key`/`delta`) por `presentationID`/`threadID` e transferindo o `VideoFrame` resultante diretamente para a UI sem cópia em CPU.
2. **`sandbox-preload.js` (`118.360 B` — `codex-sandbox://*.web-sandbox.oaiusercontent.com`):** Isola iframes que renderizam MCP Apps, dashboards e widgets interativos (`@visualize`), tunelando apenas `codex_desktop:mcp-app-sandbox-guest-message` e `codex-shared-texture-create`.
3. **`browser-page-preload.js` (`641.418 B` — Páginas do In-App Browser):** Injeta a camada visual de **Design Overlay & Comentários Cirúrgicos no DOM** (`codex-browser-sidebar-comments-root`, `codex-site-annotation-preview-mask`, `codex-browser-design-draft-style`, `codex:annotation-surface-*`), permitindo ao usuário selecionar elementos CSS/DOM na página `localhost` aberta dentro do Codex, ajustar estilos ao vivo ("design scrub/tweaks") e enviar anotações visuais direto ao composer.
4. **`application-websocket-preload.js` (`55.941 B`):** Ponte `codex:application-websocket`.
5. **`experian-verification-preload.js` (`701 B`):** Ponte restrita a `--pinned-chatgpt-webview-url=` que expõe `window.experianDesktopVerification` (`takeRequest` / `finish`) para fluxos de verificação de conta.

---

## 6. Arquitetura de Dados e Persistência SQLite (`sqlite-writer.js`)

O Codex Desktop opera `5` arquivos de banco SQLite em modo **WAL** (`PRAGMA journal_mode = WAL`, `PRAGMA busy_timeout = 3000`, `PRAGMA cache_size = -2048`): `.codex-global-state.sqlite` / `codex.db`, `codex-thread-summaries.db`, `meeting-audio-backup.db`, `state_5.sqlite` (gerido pelo `sqlx-sqlite` do `codex.exe`) e `codex-dev.db`.

```mermaid
erDiagram
    SETTINGS {
        TEXT scope PK
        TEXT key PK
        TEXT value
    }
    LOCAL_THREAD_CATALOG_HOSTS {
        TEXT host_id PK
        TEXT host_kind "local | ssh | wsl | remote-control | chatgpt"
    }
    LOCAL_THREAD_CATALOG {
        TEXT host_id PK
        TEXT thread_id PK
        TEXT display_title
        REAL source_created_at
        REAL source_updated_at
        TEXT cwd
        TEXT source_kind
    }
    THREAD_TIMELINE_LEDGER {
        TEXT host_id PK
        TEXT thread_id PK
        INTEGER sequence PK
        TEXT record_id
        TEXT payload_json
    }
    AUTOMATION_RUNS {
        TEXT thread_id PK
        TEXT automation_id
        TEXT status
        INTEGER read_at
        TEXT inbox_title
        TEXT inbox_summary
    }
    INBOX_ITEMS {
        TEXT id PK
        TEXT title
        TEXT description
        TEXT thread_id
    }
    CAPTURES {
        TEXT scope PK
        TEXT owner
        TEXT sessionId UK
        TEXT state
        TEXT meetingId
    }
    AUDIO {
        TEXT scope PK
        INTEGER seq PK
        INTEGER size
        BLOB bytes
    }

    LOCAL_THREAD_CATALOG_HOSTS ||--o{ LOCAL_THREAD_CATALOG : "hospeda"
    LOCAL_THREAD_CATALOG ||--o{ THREAD_TIMELINE_LEDGER : "registra eventos"
    LOCAL_THREAD_CATALOG ||--o| AUTOMATION_RUNS : "executa cron/heartbeat"
    AUTOMATION_RUNS ||--o{ INBOX_ITEMS : "gera notificacao"
    CAPTURES ||--o{ AUDIO : "grava chunks"
```

- **Por que a UI ignora edições manuais de velocidade no `config.toml`:** A tabela `settings (scope, key, value) WITHOUT ROWID` armazena preferências da UI (como `composer-speed-by-model-v1` / `"serviceTier": "priority"` e `runCodexInWindowsSubsystemForLinux`). Ao iniciar um turno via `turn/start`, o frontend envia explicitamente os parâmetros lidos da tabela `settings`, sobrepondo defaults do `config.toml`.
- **Subsistema de Reuniões e Voz Local (`meeting-audio-backup.db`):** As tabelas `captures` (`meetingId`, `hostedSession`) e `audio` (`BLOB bytes` sequenciais com `PRAGMA secure_delete = ON` e `PRAGMA auto_vacuum = FULL`), somadas ao client `@oai/record-api-service-client` e ao binário `dictation-ducking.exe`, revelam um gravador resiliente de reuniões/voz com backup local de chunks de áudio contra quedas de rede.

---

## 7. Protocolo `app-server` (`137` Métodos JSON-RPC) e Subsistemas Avançados

A comunicação entre `app-server-host.js` e `codex.exe app-server` cobre **7 domínios funcionais principais** extraídos do código:

| Domínio JSON-RPC | Métodos Verificados (`[Observação]`) | Funcionamento no Desktop |
| :--- | :--- | :--- |
| **Autenticação & Multi-Cloud (`account/*`)** | `login/start`, `login/completed`, `logout`, `read`, `sessions/add`, `sessions/switch`, `sessions/logout`, `rateLimits/read`, `rateLimitResetCredit/consume`, `bedrock/discover`, `bedrock/setup`, `bedrock/checkGovCloudRequirements`, `gcp/setup`, `gatewayOAuth/login` | Suporta OAuth ChatGPT (`1455`/`1457`), troca rápida entre múltiplas sessões de conta, leitura ao vivo de rate-limits/créditos e provedores corporativos AWS Bedrock (incluindo GovCloud), GCP Vertex e Gateway OAuth. |
| **Ciclo de Vida de Threads (`thread/*`)** | `start`, `startAeon`, `resume`, `stop`, `fork`, `archive`, `unarchive`, `delete`, `prewarm`, `compacted`, `reverted`, `inject_items`, `items/list`, `turns/list`, `tokenUsage/updated`, `approveGuardianDeniedAction` | Gerencia sessões persistentes, pré-aquecimento (`prewarm`), modo de longa duração (`startAeon`), contadores de tokens em tempo real e aprovação humana quando o subagente supervisor **Guardian** nega uma ação de risco. |
| **Fila de Mensagens (`thread/queue/*`)** | `queue/add`, `queue/list`, `queue/update`, `queue/reorder`, `queue/delete`, `queue/start`, `queue/changed` | Permite enfileirar, editar e reordenar prompts futuros enquanto um turno ainda está executando. |
| **Voz Full-Duplex (`thread/realtime/*`)** | `realtime/start`, `realtime/sdp`, `realtime/appendAudio`, `realtime/appendSpeech`, `realtime/appendText`, `realtime/outputAudio/delta`, `realtime/transcript/delta`, `realtime/listVoices`, `realtime/stop` | Sessão WebRTC (`sdp`) / streaming de áudio bidirecional integrada diretamente à thread de código. |
| **Execução de Turno (`turn/*`)** | `turn/start`, `turn/addUserMessage`, `turn/steer`, `turn/interrupt`, `turn/plan/updated`, `turn/diff/updated`, `turn/completed` | **`turn/steer`** permite redirecionar o agente **no meio de um turno em andamento** sem abortar o trabalho já feito; `turn/diff/updated` alimenta o painel visual de diffs Git em tempo real. |
| **Terminal & Busca (`command/*`, `fuzzyFileSearch/*`)** | `command/exec`, `command/exec/write`, `command/exec/outputDelta`, `command/exec/terminate`, `fuzzyFileSearch/sessionStart`, `sessionUpdated`, `sessionStop` | Alimenta o terminal integrado da UI e o seletor rápido `@arquivo` (`fuzzyFileSearch` em Rust). |
| **Extensibilidade (`config/*`, `plugin/*`, `skills/*`, `hooks/*`, `app/*`)** | `config/read`, `config/value/write`, `config/batchWrite`, `plugin/list`, `plugin/install`, `plugin/uninstall`, `skills/list`, `hooks/list`, `mcp/www_authenticate`, `app/list` | Sincroniza `config.toml`, marketplace de plugins, descoberta de skills, OAuth de servidores MCP e fingerprints `Hook Trust`. |

### 7.1 Pipe Reverso `codex_app` (`app-tools-v1`) e Automações `RRULE`
Quando `app-server-host.js` sobe `codex.exe`, ele cria um Named Pipe (`CODEX_APP_TOOLS_PIPE_PATH`) autenticado por `browser-use-peer-authorization.node`. Por esse pipe, o próprio modelo LLM pode controlar o Codex Desktop usando `10` tools (`read_thread`, `create_thread`, `create_side_chat`, `fork_thread`, `handoff_thread`, `send_message_to_thread`, `move_thread_to_project`, `set_thread_speed`, `delete_thread` e `automation_update`). As automações suportam tanto **Cron** (agendamentos semanais/horários em `RRULE` local sem `DTSTART` UTC) quanto **Heartbeats** acoplados a uma thread (`FREQ=MINUTELY;INTERVAL=30`), depositando resultados na tabela `automation_runs` e na **Inbox** (`inbox_items`) da sidebar.

### 7.2 Frontend `webview.asar` (`437 MB`): WASM Local, 3D/CAD e Integração com IDEs
A inspeção de `webview.asar` revela três superfícies HTML (`index.html`, `detached-window.html` para janelas destacadas multi-monitor e `graphics-prewarmer.html` para aquecimento de contexto GPU) e capacidades client-side incomuns:
- **Motores WebAssembly Offline:** `DocumentFormat.OpenXml.12r8kplagm.wasm` (`4,44 MB`, renderização/manipulação local de `.docx`/`.xlsx`/`.pptx`, alinhado às FileTypeAssociations do `AppxManifest.xml`), `Walnut.venhprgt6g.wasm` (`4,12 MB`) e `orbit-characters.wasm` (`6,42 MB` + `1,82 MB` `.data` + spritesheets `hoots`, motor gráfico dos **Work Pets** interativos).
- **Visualizador 3D/CAD Nativo:** Suporte MIME registrado para `14` formatos de engenharia/3D (`3mf`, `e57`, `gltf-binary`, `iges`, `jt`, `mesh`, `mtl`, `obj`, `prc`, `step`, `stl`, `u3d`, `vrml`, `x3d-vrml`).
- **Abertura Direta em IDEs Externas (`webview/apps/`):** Catálogo embutido de `25` editores reconhecidos (incluindo `antigravity.png`, `cursor.png`, `vscode.png`, JetBrains, `ghostty` e `warp`), integrados ao botão "Open in..." da barra superior.
- **COM Surrogate no Windows Explorer:** Quando o usuário clica com o botão direito em uma pasta no Windows Explorer (*Open Project in Codex*), o `explorer.exe` instancia a classe COM `d28d30e7-17f3-41d9-93f0-9bae6dc4884b` em `windows-account.node` via `DllGetClassObject` (que funciona fora do Electron graças ao `delay_load` em `chrome.dll`) e encaminha o diretório para o processo `ChatGPT.exe` ativo via protocolo `codex://`.

---

## 8. Limitações Epistemológicas e Interoperabilidade com `gpt.exe`

- **Escopo Estático (`E0`):** Todos os achados acima são `[Observação]` direta sobre os binários/ASAR assinados (`OpenAI.Codex 26.1212.4238.0`) e `[Derivação]` de suas tabelas de importação/exportação e bundles JS. Comportamentos dependentes de feature flags remotas do servidor Statsig (`oai-statsig-rust-client`) podem estar ocultos na UI até ativação pela conta OpenAI (`[Inferência]`).
- **Incógnita Residual no Ledger REA:** `unk_e8b3e017fa87afd3a2d34a0d361c122118aeb68a676bde38ec234b885d468320` (`severity: "low"`) — o parse semântico monolítico de todos os `731` arquivos de `app.asar` em uma única chamada MCP excede `180s`, tendo sido contornado conforme o protocolo REA via `source_paths` seletivos (`ev_9a7ae4d3...` e `ev_9f68a7a3...`, `0` falhas de sintaxe).
- **Encaixe do [gpt_launcher.cs](../src/launcher/gpt_launcher.cs) (`v1.7.0.0`):** O launcher isolado do repositório intercepta exatamente os pontos de acoplamento revelados nesta engenharia reversa — segrega `--user-data-dir` (Owl), `CODEX_HOME` e `CODEX_SQLITE_HOME`, injeta `BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1` e `COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1`, limpa `serviceTier: "priority"` na tabela `settings` via `winsqlite3.dll`, neutraliza a re-inflação pós-boot de `config.toml` com sentinela de `15s` e registra o `trusted_hash` em `[hooks.state]` para o guardrail `PreToolUse`.
