# 09 — Auditoria Forense Completa: PrimaryRuntime, WASM/Walnut, Nativos Ghidra, Protocolo App-Server e Unknowns Ledger

**Data da auditoria:** 2026-12-17  
**Escopo:** Fechamento sistemático de todas as camadas pendentes do **OpenAI Codex Desktop** (`OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0` / Owl `26.1212.32238` + `codex.exe 0.178.0-alpha.5` + `OpenAI.CodexPrimaryRuntime.v26-1215-218-0_26.1215.218.0_x64__3k8sg7r9htsxt`), conduzido sob o protocolo `/rea-orchestrator` (`rea-forensics-kit_rea` v7.0.0 + Ghidra 12.2 + verificações determinísticas).  
**Isolamento:** **Conta 1 (`C:/Users/conta/.codex*` e `C:/Users/conta/AppData/Roaming/Codex*`) 100% intocada**; zero segredos copiados; zero chamadas de API com gasto de cota.

---

## Epistemologia Quádrupla desta Auditoria

| Rótulo | Critério nesta investigação |
| --- | --- |
| **Observação** | Bytes lidos em disco, saída bruta de ferramentas REA (`ev_*`), strings/constantes PE/WASM/Webcil/SQLite e respostas JSON-RPC offline de `codex.exe app-server`. |
| **Derivação** | Pseudocódigo descompilado pelo Ghidra 12.2 (`procedure_pseudo_code`), schemas `FileDescriptorProto` extraídos do heap `.NET BSJB` e assinatura `RSA_PKCS1_SHA256` validada sobre `plugin.tar.gz`. |
| **Inferência** | Arquitetura funcional inferida a partir de símbolos, imports e fluxos estáticos quando a execução dinâmica completa depende de serviço/ambiente privilegiado ou host com maior folga de RAM. |
| **Incógnita** | Registrada formalmente no **Unknowns Ledger** do REA (`unk_8069b348...`, `unk_0af7ca6f...`, `unk_13a28bd9...`) com `evidence_id` de suporte e probe recomendada. |

---

## 1. Arquitetura Consolidada (Descobertas desta Fase)

```mermaid
flowchart LR
  subgraph Electron["ChatGPT.exe / app.asar (Electron 40)"]
    Main["main.js / windows-updater.node"]
    Workers["8 Workers + app-server-host + sqlite-writer"]
    Preloads["4 Preloads (sandbox, ws, experian, preload)"]
    OwlCache[".owl-cjs-cache (Header 32B + V8 0xc0de06bc)"]
  end

  subgraph Webview["webview.asar (437 MB / 15.148 arquivos)"]
    React["UI SPA (99 rotas, 246 flags, 77 gates DJB2)"]
    Blazor["Blazor WebAssembly + Walnut.venhprgt6g.wasm (20 Reflection)"]
    Zxing["zxing_reader.wasm + browser-accessibility.wasm.br (SwiftWasm)"]
  end

  subgraph Native["app/resources/ & PrimaryRuntime"]
    Codex["codex.exe 0.178.0-alpha.5 (400 MB)"]
    CodeMode["codex-code-mode-host.exe (gRPC V8 jitless)"]
    SandboxSvc["codex-windows-sandbox-service.exe (WFP + AppContainer)"]
    Sky["@oai/sky codex-computer-use.exe (DXGI WGC + SendInput)"]
    PrimRT["OpenAI.CodexPrimaryRuntime (17.576 arquivos, 5 plugins)"]
  end

  Main -->|"JSON-RPC stdio / pipe"| Codex
  Main -->|"MSIX Add/Pin + _3k8sg7r9htsxt"| PrimRT
  Codex -->|"grpc+stdio:// (11 RPCs)"| CodeMode
  Codex -->|"CodexSandboxOnline/Offline/User"| SandboxSvc
  Codex -->|"tcp-tunnel HTTP/3 CONNECT"| MASQUE["codex-portals.api.openai.com"]
  Workers -->|"WindowsHelperTransport"| Sky
```

---

## 2. Fechamento de Incógnitas Históricas (`U1–U3` e MASQUE)

| ID Anterior | Status | Evidência Verificada (Observação / Derivação) |
| --- | --- | --- |
| **U1 (`core/src/guardian/prompt.rs`)** | **FECHADO (Observação)** | Localizado em texto plano CRLF na seção `.rdata` de `codex.exe` em **`0x12de847f`** (`22.782 B`, política e taxonomia de risco do revisor bloqueante: `## Environment Profile`, `## Risk Taxonomy and Allow/Deny Rules`, `### Data Exfiltration`, `### Credential Probing`, `### Persistent Security Weakening`, `### Destructive Actions`, `### Low-Risk Actions`, `# User Authorization Scoring`, `# Outcome Policy`, `# Computer and Browser Use`) e em **`0x12deddc8`** (`10.432 B`, revisor assíncrono preditivo de 1.º passo: `"You are acting as a first-step asynchronous security reviewer..."`, `# Predictive Assessment`, `# Predictive Consequence Classification`). Ver [doc 08](file:///c:/Users/conta/Projetos/REACODEX/docs/08-internos-avancados-codex-desktop.md) para histórico anterior. |
| **U2 (`GuardianV3ConfigToml` 7 campos)** | **FECHADO (Observação)** | Extraído dos descritores Serde em `codex.exe` `@0x126d7c10` / `@0x126e54a4` / `@0x131e9b8c`: os **7 campos** de `GuardianV3ConfigToml` são `shadow_board_limit_mib`, `message_board_in_memory`, `enabled`, `shadow_enabled`, `housekeeper` (`GuardianV3HousekeeperConfigToml`: `routing_instructions`, `batch_limit`, `batch_timeout_ms`), `reviewer` (`GuardianV3ReviewerConfigToml`: `retrieval_instructions`) e `max_instruction_tokens`. |
| **U3 (Tabela USB VID/PID `wl_const.ts`)** | **FECHADO (Observação)** | Extraído de `app.asar` (`@9806071` / `@25524443`): `WL_VID = 12346` (`0x303A` Espressif); PIDs `33431` (`0x8297`) e `33432` (`0x8298`) -> **`CreatorMicroV2`**; `33632` (`0x8360`) -> **`CodexMicro`**; `33606` (`0x8346`) -> **`XYZ`**. |
| **Contradição `masque-proxy-origins.txt`** | **CORRIGIDO (Observação)** | Ao contrário da suposição inicial no [doc 08](file:///c:/Users/conta/Projetos/REACODEX/docs/08-internos-avancados-codex-desktop.md), `masque-proxy-origins.txt` (`38 B`, `sha256: a382b71fc30e83201dc0a97ac1be92a8a81e9d1de3e98c523af4175ff10e5f80`, conteúdo `https://codex-portals.api.openai.com`) **é usado ativamente** pela classe `etd` em `app.asar` (`@13856818`) como allowlist de `ProxyCommand` OpenSSH invocando `codex.exe tcp-tunnel --proxy-url ... --token-file ...` (`--transport auto\|connect\|websocket`, `"Internal: forward SSH stdio or a local TCP socket through an HTTP/3 CONNECT proxy"`). |
| **Cache legado `AppData\Local\OpenAI\Codex`** | **ESCLARECIDO (Observação)** | `runtimes\cua_node\f8d2abcb7481383b` (`Node v24.14.0`), `bin\5b9024f90663758b\node.exe` (`v24.14.0`) e `bin\34ab3e1324cc55b5\node_repl.exe` (`20260716.1`) pertencem ao bundle legado `26.527.x` (`chrome-native-hosts.json`), enquanto o build atual `26.1212.4238.0` utiliza `457f63b81aec9053` (`Node v24.24.0-cua.1`). |

---

## 3. `OpenAI.CodexPrimaryRuntime`, Exposure e Assinaturas de Plugins

### 3.1 `OpenAI.CodexPrimaryRuntime` (`26.1215.218.0`)

- **Artifact REA:** `ev_b33cd44f31a455c5959e7c0924aad988157e433669f090cf80750cf679c84676` (`parent_evidence_id: ev_01e6aed6b1c5d9e60757ce0b163a5e381529e27df7f04ddb9ed912fe81978807`), `sha256: a86d53050b25d610b016aa02ff942fb6365650b4f1c1f98ba3f0f69eaeeae06b`, **`17.576` arquivos**, **`1.930` diretórios**, `0` contradições de integridade.
- **Metadados (`runtime.json`):** `bundleFormatVersion: 2`, `bundleVersion: "26.1215.10338"`, `artifactToolVersion: "2.8.260"`, `nodeVersion: "24.24.0-cua.1"`, `pnpmVersion: "11.25.0"`, `pythonVersion: "3.12.16"`.
- **Dependências nativas (`native-executables.json` + `dependencies/native/`):** `git`, `jxrlib` (`JxrDecApp.exe`), `libheif` (`heif-convert.exe`), `poppler` (`pdfinfo.exe`, `pdftoppm.exe`), `powershell`, `tectonic` (`tectonic.exe`).
- **`plugins/openai-primary-runtime/plugins/` (`5` plugins):** `documents`, `pdf`, `presentations`, `spreadsheets`, `template-creator`.
- **Gerenciamento de ciclo de vida (`windows-updater.node` + `app.asar @11471774`):** pin/unpin dinâmico do pacote MSIX `<Framework>true</Framework>`, travado em código nativo para prefixo `OpenAI.CodexPrimaryRuntime.v` e Publisher ID `_3k8sg7r9htsxt` (`ev_ea64c66be0a52796de020e3ff2172976c460db8b11b720a53386643b23a088f4`).

### 3.2 Auditoria de Exposição de Release (`audit_release_exposure`)

- **`OpenAI.Codex\app`:** `ev_3e84b96e8a5dc1172af4bc10e2ec06208d37340aa73c10e7be9ad84f054a9d36` (`sha256` agregado `92878ca1...`): detecta ASAR extraível (`app.asar` + `webview.asar`), caminhos PDB CodeView (`D:\a\minirepo\...\windows_update_trampoline.pdb`, `chrome.exe.pdb`, `chrome_elf.dll.pdb`) e `8` contradições de assinatura de acompanhantes unpacked.
- **`OpenAI.CodexPrimaryRuntime`:** `ev_cb901dd136beff814e14da73b87580f9a72b8164b8fe19e6b86c4a0d44a1f301`: `3` exposições (`bcrypt.min.map`, `Microsoft.PowerShell.PSResourceGet.pdb` e caminhos PDB do `git`).

### 3.3 Verificação Criptográfica de Plugins Empacotados e Skills Curadas

- **`plugin-signatures/openai-bundled/`:** Todos os **`9` plugins** assinados (`browser`, `chrome`, `codex-app-tools`, `computer-use`, `deep-research`, `latex`, `plan`, `unified-computer-use`, `visualize`) passaram **100%** na verificação dupla em `receipt.json` + `plugin.signature.json` com **`RSA_PKCS1_SHA256` diretamente sobre os bytes brutos de `plugin.tar.gz`** usando a chave pública DER (`key_id: HgpaWpe6JrsUeaYYl1BO13UkeKwa-pc_u8sqXxJE1-g`).
- **`skills/skills/.curated/` (`app/resources/`):** `hatch-pet`, `onboard-new-user` (`39` arquivos no total em `skills/`).
- **`tectonic/compiler/` (`4` scripts):** `compile_desktop.py`, `compile_latex.py`, `detect_tectonic.py`, `detect_texlive.py`.

---

## 4. `webview.asar`, Blazor Webcil (`Walnut`), WASM e Ausência de Engine 3D CAD

- **Inventário REA (`webview.asar`):** `437.013.672 B` (`sha256: e40eeadcdb710dd4539e6dba7d788191008dccb8251019291da2c30e8db407da`), **`ev_affa6052914b02a1c37844c30454808a10571593b8c405ed5a1ed587108aa0f5`** (`parent: ev_f84bfceb649fc22aa7d2f7de9f0b8e826397aa62963a52a0a7ac9837852da447`), `15.148` arquivos, `191` diretórios, `35` módulos `.wasm`, `0` contradições; extração parcial `ev_17a9518d5403f76e4b470091ea3df4d597c56da38d3120647757caef981f8169`.
- **UI SPA:** **`99` rotas** mapeadas, **`246` feature flags nomeadas** (`codex_dream_memory`, `codex_fast_mode_eligible`, etc.) e **`77` gates Statsig** com hash DJB2.
- **`Walnut.venhprgt6g.wasm` (`4.121.881 B`, `sha256: c7d53054d17133f1075e0c2d88a6e09b89a1eea4519a01676a9e414e1ff58ea2`):**
  - Formato Webcil `\0asm` contendo metadados ECMA-335 `BSJB` (`v4.0.30319`). Nota de ferramenta: `recover_protobuf_descriptors` e `inventory_managed_features` exigem header PE `MZ` e rejeitam Webcil diretamente.
  - Extraídos **`20` classes `*Reflection`** do metadata stream (`AnimationAuthoringReflection`, `AnimationReflection`, `BehaviorReflection`, `BoxStyleReflection`, `BundleReflection`, `CanvasElementsReflection`, `CanvasReflection`, `ChartReflection`, `ComponentReflection`, `DocumentReflection`, `FromProtoReflection`, `MathReflection`, `Model3DReflection`, `PresentationReflection`, `RefReflection`, `ShapeReflection`, `SpreadsheetReflection`, `StructReflection`, `ToProtoReflection`, `UtilsReflection`), recuperando descritores completos `oaiproto/coworker/*` de **`bundle`**, **`docx`**, **`xlsx`**, **`artifact`** (`behavior`, `canvas`, `canvas_elements`, `component`, `ref`) e **`pptx`** (`animation`, `animation_authoring`, `box_style`, `chart`, `math`, `model3d`, `presentation`, `shape`, `utils`).
- **Solução sobre engine 3D/CAD:** **Inexiste** engine WebGL/3D/CAD (como Three.js ou OpenCascade) em `webview.asar`. Os `14` MIME types (`model/iges`, `model/gltf-binary`, etc.) pertencem apenas ao catálogo `mime-db` (`"source":"iana"`) e ao seletor de ícone de anexo (`iconKey: "three-d"`).
- **`browser-accessibility.wasm.br` -> `browser-accessibility.wasm` (`3.518.837 B` br -> `13.238.421 B`, `sha256: b5077ac28135eb313e0bf43a52d2203ca1b9e701df0f47ea117dfb900fdcbe7c`):**
  - Excede o limite padrão de `8 MiB` de `inspect_wasm_artifact` e seu `wasm2wat` (~90,8 MB) expirou em 120s (`ev_ee14f295c8cc9ad31db01f04f7b01adeb5fa04c1de7e1c0d821bc167ec4be789`).
  - Inspecionado via `wasm-objdump`: módulo **SwiftWasm + WASI (`wasi_snapshot_preview1`, `.swift1_autolink_entries`)**, **`35.742` funções**, `32` imports e **`11` exports** (`_initialize`, `memory`, `computer_use_browser_wasm_{allocate,deallocate,revision_create,release,text_length,copy_text,identity_length,copy_identity,is_value_settable}`).
- **`plugins/openai-bundled/plugins/browser/scripts/zxing_reader.wasm` (`1.065.866 B`, `sha256: 0e8d688d71932ebb6b8b33f700d43d3cb997f59ed9cab3c05102d7f10288a392`):** inspecionado via `inspect_wasm_artifact` (`ev_310ebfeb13a88abc6b34aeb34b01a9a10627a10b218d7c0e6f31f324213c2da6`, `10` seções, `77` imports, `21` exports `ev_3f025ff9a13673e706908ad52f37156abf7d27bcf51d4421c4e1e552804ae5db`).

---

## 5. Workers, Preloads, `.owl-cjs-cache` e Subsistema JS (`app.asar`)

- **Inventário REA (`app.asar` `29.280.957 B`, `sha256: 3037e1c0b361f13e5150af8fc0d64c103a85c821971f241eaa36a46a83ef8023`):** `ev_d116a4bc989fbb9e38ce5b43dcc571b5f1ecdadb0de09e35ec709cdff1912db3`; **`316` ocorrências/subclasses de `RpcTarget`** mapeadas entre `app-server-host*.js` e `early-bootstrap*.js`.
- **Formato exato do `.owl-cjs-cache` (`sqlite-writer.v8cache`):**
  - Primeiros **`32` bytes**: cabeçalho/digest Owl (`47dc77b19d79f1d5...`, não é magic V8 direto -> `inspect_v8_code_cache` rejeita o arquivo bruto).
  - Offset **`0x20` (`[32:]`)**: magic V8 **`0xc0de06bc`** (`sha256: 8f58508b8f2098580b099accc6f1d9a977b419e6466136cbf6ae57346aa653d1`). Referenciado em UTF-16 `L"owl-cjs-cache"` dentro de `chrome.dll`.
- **Todos os `8` workers restantes:**
  1. `document-search-worker.js` (`1.780.077 B`) — extração/busca PDF, OOXML e XMP (`62` tipos de mensagem).
  2. `worker.js` (`1.238.392 B`) — worktrees Git e telemetria/Sentry (`111` tipos de mensagem).
  3. `chat-search-worker.js` (`831.307 B`) — índice de conversas e Markdown `marked`.
  4. `thread-catalog-entry-worker.js` (`391.264 B`) — catálogo local de threads.
  5. `runtime-probe-worker.js` (`298.136 B`) — detecção de Chrome/Edge e extensões WebStore.
  6. `visualize-cache-worker.js` (`80.551 B`) — cache em `plugins/cache/openai-curated-remote/visualize/.../skills/live`.
  7. `process-telemetry-worker.js` (`61.719 B`) — métricas RSS/CPU por `MessagePort`.
  8. `windows-appshot-worker.js` (`54.458 B`) — `WindowsHelperTransport` com `--parent-pid` e `CODEX_HOME`.
- **Todos os `3` preloads adicionais (além de `preload.js`):**
  1. `sandbox-preload.js` (`118.360 B`) — canais `codex-shared-texture-create`, `codex:enter-dashboard-drawer`, `codex_desktop:mcp-app-sandbox-guest-message`.
  2. `application-websocket-preload.js` (`55.941 B`) — canal `codex:application-websocket` com teto `maxIncomingBytes`.
  3. `experian-verification-preload.js` (`701 B`) — expõe `window.experianDesktopVerification` restrito ao mainframe (`experian-verification-{ready,start,result}`).
- **Ferramentas locais bundled e `@oai/*`:**
  - `codex-app-tools/server.mjs`: named pipe Windows **`CODEX_APP_TOOLS_PIPE_PATH`** + `CODEX_APP_TOOLS_TOKEN`, framing **`UInt32LE` JSON-RPC 2.0**, limite **`8 MiB`** por quadro, suporta `tools/cancel`.
  - `@oai/sky`: pipe `SKY_CUA_NATIVE_PIPE`, targets `windows_desktop` / `windows_3`, `requestComputerUseApproval`, `@statsig/js-client`.

---

## 6. Descompilação Nativa no Ghidra 12.2 + Hardening PE

> **Armadilha de ambiente descoberta:** A ACL de `C:\Program Files\WindowsApps` nega admissão de snapshot ao Ghidra (`Win32 error 5 / EACCES`). Copiamos cada PE pequeno/médio para área de staging NTFS temporária com paridade SHA-256 `100%` verificada e serializamos uma abertura Ghidra por vez (`close_binary` entre alvos).

| Binário / Módulo | Bytes | SHA-256 (prefixo) | Procs / Descobertas Derivadas no Ghidra (`evidence_id`) |
| --- | --- | --- | --- |
| `codex-computer-use.exe` (`@oai/sky`) | `1.588.016` | `c581c4f16a5a4dcc...` | **`3.963` procs**, `1.613` strings (`ev_e279f4ad51c6b2fef5e476c12a44ee3e81ddb8be76a43c3acb917c3d8536b96e`). **`FUN_1400ad9ac`** (`ev_729414cf2e33c17f24054417bd2e894c39dd242422af401e24abd03935168ebb`): lê `GetSystemMetrics(0x4c..0x4f)` (virtual screen), ajusta `SetThreadDpiAwarenessContext`, normaliza `dx/dy` para `0..0xffff` com flags `MOUSEEVENTF_MOVE\|ABSOLUTE\|VIRTUALDESK` (`0xc0010000`) e chama `FUN_1400b3f3c -> SendInput` (`ev_3c94a96259d5a69f681132939f0d4b0bd06550544d1df3da2a6b323f4f18b391`). **`FUN_14003f422`** (`src\capture\worker.rs`, `ev_4ae2e8f087c82f460278bced6078efc799b1625295e50f8ce3f7945185a18795`): `D3D11CreateDevice` -> `CreateDirect3D11DeviceFromDXGIDevice` (Windows.Graphics.Capture DXGI) + `RoUninitialize`. Strings `ElementClickParams`, `include_screenshot` (`FUN_1400714de`) e blocklist (`backgroundtaskhost`, `ctfmon`, `lockapp`). |
| `windows-updater.node` | `1.653.040` | `cfbe5e099d9252b3...` | **`6.108` procs**, `1.078` strings (`ev_7084dc78d9e85a4604d65525443b06b68d33ea157b357d9820e13cd98392d527`). Init `FUN_180024dd0` (`ev_5ae41fa9888aa12435bdc9983d933704017b05293ef549676ca63ef02d65bf4e`): registra `stagePackage`, `activateStagedPackage`, `armTerminateCurrentProcess`, `installPrimaryRuntimePackage`, `findPrimaryRuntimePackage`, `readPackageMetadata`, `getWindowsUpdateBuildRevision`, `getCurrentPackageFamily`, `getCurrentPackagePublisher`, `getPackageLocalCachePath`. `FUN_180039790` (`deferPrimaryRuntimeRemoval`, `ev_ea64c66be0a52796de020e3ff2172976c460db8b11b720a53386643b23a088f4`) exige `GetCurrentPackagePath` e valida literalmente **`OpenAI.CodexPrimaryRuntime.v`** + sufixo **`_3k8sg7r9htsxt`**. Integração `Windows.Services.Store.StoreContext` (`windows-store-updates.cc`). |
| `windows-account.node` | `1.263.408` | `65d44b8a283c52c6...` | **`FUN_1800139c0`** (`ev_5e8417eee525f324aa5fc278cb148066206a84dbddd2740579784141191cd33e`): registra **14 funções N-API**, incluindo `getMicrophoneAccessStatus`, `readSystemManufacturer`, `readSystemSerialNumber`, `protectUserData`, `unprotectUserData` (DPAPI), `getWebBrowserState`, `getSystemPerformanceSnapshot`, `isCurrentAccountAdministratorCapable`, `isNetworkDrive`, `listProcesses`, `readCurrentUserRegistryStringValue`, `supportsPersistentAcls`, `observeWallpaperChanges`, `getWallpaperColor`. Também exporta factory COM WinRT `DllGetClassObject` (`InitOnceExecuteOnce`, `ev_cbfe38aa973825bc7578d00c670b173834a0ebd9c6068cad9750f1a44d862360`). |
| `hid-topology-watcher.node` | `966.448` | `ecf012f74317782a...` | **`3.312` procs**, `641` strings (`ev_500e46100ea5b9030fb2c0b61cfe8defa5f87bb524cbb2597673be920af84cb8`). `FUN_180010250` (`ev_74c6971a268157d70b9c624a38ef5608e0618801a5e275db82772c2723025169`) + `FUN_180010360` (`ev_46641f063f1338514da2cc49c82dc2e21b27d0badfb007cc599fc17684e4c95a`) registram classe **`HidTopologyWatcher`** (`dispose`), **`watch`** e **`findCodexMicroInterfaces`** (`FUN_18000fed0`, async worker `napi_queue_async_work`, `ev_d5f6be450f2c243448886aad73db8dbde1c91a5554c97df4d055e81ee5165792`), enumerando dispositivos via `HID.DLL` (`HidD_GetAttributes`, `HidP_GetCaps`). |
| `remote-control-device-key.node` | `959.280` | `26ddf4e5469b0a32...` | `FUN_18000bb30` (`ev_1f96444235c4b342186794cf0036a326e428dfac85d52b44183010b6f8409ffd`) exporta `createDeviceKey`, `deleteDeviceKey`, `getDeviceKeyPublic` e `signDeviceKey` via `napi_queue_async_work`. Exige política `"allow_os_protected_nonextractable"` ou `"hardware_only"` (`0xd` bytes) e valida prefixo de chave `dk_tpm_` ou `dk_osn_` (`FUN_180010b10`). |
| `shared-texture.node` | `787.760` | `c4faab91c351c250...` | Exporta `listen`. Handler `FUN_180010110` (`ev_98bf88620484f841945e6cf349940ebacee28a166ea3188ee5df09b32095c2df`) autentica peer com **`EqualSid(TokenUser)` + segredo de `64` bytes** (timeout `1000 ms`), lê pacote de **`0xb8` bytes** com magic **`0x43545802` (`CTX\x02`)**, executa `DuplicateHandle(..., DUPLICATE_SAME_ACCESS=2)` e impõe teto global de **`256 MiB`** (`0x10000001`) em texturas compartilhadas. |
| `browser-use-peer-authorization.node` | `767.280` | `ef914e159f50fb4a...` | `FUN_18000b680` (`ev_35a88274e4d1b41110a876fd4b045809390bc76dc9f0a8fb863114148e12b118`) exporta `creationTime` (`GetProcessTimes` FILETIME em string) e `listen`; `FUN_18000cab0` cria pipe assíncrono `CreateNamedPipeW(..., PIPE_REJECT_REMOTE_CLIENTS=8, 0x10000, ...)`, valida `EqualSid(TokenUser)` e envolve em `uv_open_osfhandle`. |
| `extension-host.exe` | `630.064` | `151af5036de4f9c2...` | **`FUN_1400180e0`** (`ev_75305524dfee632bacde6426c6f3ad4f40e808ffa8efcb2615a86eaba9e96d54`): ponte Chrome Native Messaging (`stdin`/`stdout`) que abre via `CreateFileW` o named pipe `\\.\pipe\codex-browser-use...`. |
| `computer-use-app-icons.node` | `178.480` | `53d5c8858204b563...` | **`553` procs**, `302` strings (`ev_ce01b6f3bb311945b8a2c4fc7be879adacfaf941ed0467f9b13633e9fbb3b29d`). `napi_register_module_v1` (`0x1800045d0`, `ev_59095ce43de45870bd765ea621269f78e2dfb6af5af5bea2956c062961eb1e1f`) expõe apenas `iconSmallForAppPath` (`ExtractAssociatedIconW` -> `image/x-icon` / PNG). |
| `dictation-ducking.exe` | `145.200` | `f6a9dc1c2d77cc32...` | **`516` procs**, `293` strings (`ev_dc77eca1ce2a6c4b92c40ee2cb97b5b8717d6d53649a09810f940fb7832a7d02`). `FUN_140001a10` (`ev_89ab2d69ea9d7472519a6acdb88dab0d3eadd85c51d6eb8c63c928a421e1b944`): lê `HKCU\Software\Microsoft\Multimedia\Audio\UserDuckingPreference` (`0 -> 0.0`, `1 -> 0.12589253` [-18 dB], `2 -> 0.5` [-6 dB], `>=3 -> 1.0`) e monitora `stdin` (`PeekNamedPipe`/`ReadFile`) para `'d'` (duck) e `'u'` (unduck) aplicando curva **smoothstep cúbica de `400 ms`** (`Sleep(10)`) em sessões WASAPI. |

- **Chromium / Electron (`chrome.dll` + Fuses):** `inspect_electron_fuses` (`ev_365f7d54f4c019960930e64d223fab9bac77c402209ca18ace2b7bf3703660f6`) e `inspect_native_exports` (`ev_f2a8146c57c5e11bf8409fed8d4c65093d3f429d48ecf9be1b2bf823e4763007`, `3.228` exports). Confirmado em `chrome.dll`: string UTF-16 `L"owl-cjs-cache"` (`2` ocorrências), `createAcknowledgedSender` (`8`) e `getTileMemoryBudgetCounts` (`1`).
- **Hardening PE (`inspect_binary_hardening`):**
  - `ChatGPT.exe` (`5.079.856 B`, `sha256: c570339ed2962e0dcfbe51483433ec67b007b919c9490debb8ce2066e5d1571f`, `ev_b6ab42112eddbcc039132b309211c28e4db6116c403f2ea54d5496ed5ce96a21`): `dynamic_base`, `high_entropy_va`, `nx_compat`, **`guard_cf = enabled`**, `cfg_instrumented`, `authenticode_present`, `debug_record_present`.
  - Binários Rust (`codex.exe` `ev_f4979ff94afebfe49923f07bbd1f976dbed1dcb31f660f3d9799bc65410df885`, `codex-code-mode-host.exe` `ev_b7d26a518cdad7a209d3739f8cc0eca8e2e000985a99deb0537816e4fa741706`, `codex-windows-sandbox-service.exe` `ev_3047a513c2b7153509fef096970854ec594c987394f12f954d1ff92cbe1824a8`, `codex-windows-sandbox-setup.exe` `ev_9b6d7474c3593f85a21b64b2498399f58221abc59eb61881d0590d3d5b6fd57e`, `codex-command-runner.exe` `ev_df781f2f644fc346fc1853e8e697f6c3dbb97daf1ed64e1e12fc122c15f1e8e3`): possuem `dynamic_base`, `high_entropy_va`, `nx_compat`, `cfg_instrumented`, `authenticode_present` e `guard_cf = disabled` no campo `DllCharacteristics`.
  - `codex-windows-sandbox-service.exe` (`58.330.928 B`, `sha256: 2d8af9adbdf79f205fe987029a3c27c16a2915a33f2980014b09a90488ebac98`, `ev_24196288c3bf829569da9bb5af7b6454f823fb9f6fcd84fda52965108258e295`, `imphash: d5f99d61046e90ad0a0aceb7ee7a9264`): **24 DLLs / 407 imports** incluindo `fwpuclnt.dll` (WFP firewall), `userenv.dll` (AppContainer), `wevtapi.dll`, `wtsapi32.dll`, `secur32.dll`, além de strings `CodexSandboxOffline`, `CodexSandboxOnline`, `CodexSandboxUser` e `CreateProcessSecurityEnvironment` (`ProcessContainer`).

---

## 7. `codex-code-mode-host.exe`, Protocolo `app-server` e Bancos SQLite Isolados

### 7.1 `codex-code-mode-host.exe` (V8 + Tonic gRPC)

- **CLI (`--help`):** `--listen <URL>` aceita `grpc+stdio://` (padrão; aliases `stdio`, `stdio://`) ou `grpc://IP:PORT`; telemetria OTLP opcional via `--otel-trace-listen <WebSocket>` e `--otel-trace-exporter <HTTP JSON>`.
- **Runtime V8:** `rusty_v8` com flags `--jitless --no-maglev --no-turbolev --no-turbo-inline-array-builtins`.
- **Todos os `11` métodos gRPC extraídos (`codex.code_mode.v1.CodeModeHost`):**
  `OpenSession`, `CloseSession`, `Execute`, `Wait`, `CancelWait`, `SubscribeToToolCalls`, `CompleteToolCall`, `YieldObservation`, `AcknowledgeNotification`, `GetProcessMetrics`, `Terminate`.

### 7.2 Contrato JSON-RPC Completo do `codex app-server` e Sonda Offline E2

- **`codex.exe app-server generate-json-schema --experimental`:** gerou **`499` arquivos JSON Schema** diretamente do binário:
  - **`196`** métodos em `ClientRequest.json`
  - **`88`** notificações em `ServerNotification.json`
  - **`10`** solicitações do servidor ao cliente em `ServerRequest.json` (`item/commandExecution/requestApproval`, `item/fileChange/requestApproval`, `item/tool/requestUserInput`, `mcpServer/elicitation/request`, `item/permissions/requestApproval`, `item/tool/call`, `account/chatgptAuthTokens/refresh`, `attestation/generate`, `applyPatchApproval`, `execCommandApproval`)
  - **`1`** `ClientNotification.json` (`initialized`)
- **Execução controlada offline (`CODEX_HOME` isolado vazio, sem tokens, 0 chamadas OpenAI):**
  - `initialize` respondeu com `userAgent: "rea-offline-probe/0.178.0-alpha.5 (Windows 10.0.26200; x86_64) dumb (rea-offline-probe; 1.0.0)"`, `platformFamily: "windows"`, `platformOs: "windows"`.
  - `config/read` retornou exatamente **`109` chaves raiz** de configuração.
  - `experimentalFeature/list` retornou **`254` feature flags** (`90` `defaultEnabled`; estágios: `stable=83`, `beta=6`, `underDevelopment=110`, `deprecated=4`, `removed=51`).
  - `collaborationMode/list` confirmou `Plan` (`reasoning_effort: "medium"`) e `Default`; `hooks/list` e `skills/list` operaram normalmente sobre o workspace isolado.

### 7.3 Schemas SQLite (`inspect_sqlite_database`, perfil isolado `conta2`)

| Banco | `evidence_id` | Tabelas Observadas |
| --- | --- | --- |
| `goals_1.sqlite` | `ev_d14732c4247638bb2531f80da45fd0ca3a81aab81ac2880984c8cb0ef0ef7750` | `_sqlx_migrations`, `thread_goals`, `thread_goal_continuation_deferrals` |
| `queue_1.sqlite` | `ev_2d74b208cf1c4add1b1d50872693d4179f54f876a3021e67c4fbe3727722f044` | `_sqlx_migrations`, `queued_items`, `queued_thread_revisions`, `sqlite_sequence` |
| `memories_1.sqlite` | `ev_e71967f057276b0e2801a44a83078adb4673257e1686438553292fbd34bf66b2` | `_sqlx_migrations`, `stage1_outputs`, `jobs`, `consolidation_progress` |
| `logs_2.sqlite` | `ev_2400fcbe90d4771200b33a467ed0fd7fb63397f2fcc15554acc99ae9c76faa6c` | `_sqlx_migrations`, `sqlite_sequence`, `logs` |
| `state_5.sqlite` | `ev_800b7d72ce862d790beb31b862a77a032774b985f65a9333b06bd2c730f21ea2` | `_sqlx_migrations`, `threads` (43 cols), `sqlite_sequence`, `thread_dynamic_tools`, `backfill_state`, `thread_spawn_edges`, `remote_control_enrollments`, `external_agent_config_imports`, `thread_sections`, `rollout_migration_state`, `rollout_migration_skipped_rollouts`, `projects`, `project_roots`, `project_idempotency_keys`, `thread_attachments`, `guardian_review_feedback`, `thread_read_receipts`, `session_model_ids` |

---

## 8. Unknowns Ledger Residual (REA Deterministic Unknowns)

As lacunas estáticas locais e contratuais listadas anteriormente foram encerradas. Permanecem registradas **3 incógnitas legítimas** no REA (`export_evidence_bundle`), todas bloqueadas apenas por exigência de tráfego externo autenticado, teto de RAM livre do host (`0,59–2,81 GB` de `15,84 GB`) ou execução interativa elevada:

| `unknown_id` | Domínio / Severidade | Escopo Residual |
| --- | --- | --- |
| `unk_8069b348488b8616e01adc8ceca509269c60f3dc868bb308ce0f0b2c0cc4f76d` | `wire-protocol` (`medium`) | Validação ao vivo dos headers de resposta HTTP/3 e WebSocket `/responses` (`U4` `x-codex-protocol-version` e `U5` headers de cota/rate-limit) contra endpoint autenticado (não executada para preservar cota do usuário). |
| `unk_0af7ca6fbc9f3f96a408fd8b8cfd2b29d7ce3dcf205c32c6547ea6a0c3e1dbf0` | `native-decompilation` (`medium`) | Descompilação Ghidra integral dos PEs pesados (`codex.exe` 400 MB, `chrome.dll` 346 MB, `codex-code-mode-host.exe` 68 MB, `codex-windows-sandbox-service.exe` 58 MB) mais `setup`/`runner` e lógica matemática interna de `guardian/review.rs` além dos structs/prompts de `.rdata` (requer host com `>= 8 GB` de RAM livre). |
| `unk_13a28bd92660d7ee8b920421646b12417bf9424f1347b06e80cc7ef500445be9` | `dynamic-runtime-isolation` (`low`) | Captura dinâmica em runtime isolado do handoff D3D11/WGC de frames, criação real de regras WFP/AppContainer pelo `CodexSandbox` e execução dos alvos `ARM64`/`Swift` de `@oai/sky`. |
