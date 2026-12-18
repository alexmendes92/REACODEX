# Dossiê de Engenharia Reversa Profunda — REACODEX Swarm (`#7–#11`)

> [!NOTE]
> **Protocolo Forense (`/swarm` + `/rea-orchestrator` `E0`):** Produzido por 4 investigadores em faixas disjuntas (`#7` `runtime-state-mapper`, `#8` `asar-hunter`, `#9` `pe-rdata-diver`, `#10` `native-wasm-scout`) e aprovado integralmente (`4/4 PASS`) por verificação cruzada independente (`#11` `verifier`). **Conta 1 100% intocada**, **zero segredos/tokens**, **zero Ghidra/JADX** (respeitando gate de RAM livre `2,7 GB < 8 GB`).

---

## 1. Descoberta #1 — `app.asar` & `webview.asar` (`#8` `asar-hunter`)

* **Contêineres verificados (`[Observação]`):** `app.asar` (`29.280.957 B`, `731` arquivos, `data_offset=193952`) e `webview.asar` (`437.013.672 B`, `15.147` arquivos, `data_offset=4062028`).
* **Correção crítica para o `gpt.exe` (`early-bootstrap.js`, `613.731 B`, mod `55482`):**
  * `BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED` (`"browser-use-bundled-plugin-auto-install-disabled"`), `COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED` (`"computer-use-bundled-plugin-auto-install-disabled"`) e `SITE_CREATOR_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED` (`"site-creator-bundled-plugin-auto-install-disabled"`) são **chaves da tabela `settings` do `.codex-global-state.sqlite`**, e **não** variáveis de ambiente `process.env`.
  * `visualize: { installWhenMissing: !0, name: "visualize" }` não possui entrada no mapa de desabilitação `g` — exige `enabled = false` em `config.toml`.
  * `early-bootstrap-916` (`4.902.293 B`): registra marketplace `"openai-bundled"` + variantes (`agent`/`alpha`/`beta`/`dev`/`nightly`/`owl`) e plugins `computer-history`, `chrome-dev`, `chrome-internal`, `visualize`, `computer-use`, `codex-dream-memory@openai-bundled`; em `@482479` reescreve `config.toml` injetando `notify = [windowsHelperPath, ...]`; em `@461155`, `CODEX_ELECTRON_SKIP_COMPUTER_USE_CANONICAL_REFRESH=1` é restrito a `"darwin" === process.platform` (macOS).
* **Flags hardcoded e protocolo `codex-app-tools` (`app-server-host.js`, `2.081.301 B`):**
  * Injeta incondicionalmente `-c features.code_mode_host=true`, condicionalmente `-c features.windows_sandbox_service=true`, e por requisição `"features.mcp_app_ui": true` (`@533761`).
  * Pipe `codex-app-tools` (`app-server-host-845`, `116.015 B`): framing **`uint32` Big-Endian** (`readUInt32BE`, teto `8 MiB`), token `CODEX_APP_TOOLS_TOKEN` (`32 B` `base64url`) e 8 métodos JSON-RPC 2.0 (5 protegidos por nonce `^[0-9a-f]{64}$`: `taskThread/read`, `taskProject/list`, `taskProject/assign`, `prepareIab`, `taskWorkspace/prepare`; e 3 de tools: `tools/list`, `tools/call`, `tools/cancel`).
* **Split-brain de `CODEX_SQLITE_HOME` (`sqlite-writer.js`, `720.437 B`):**
  * `sqlite-writer.js` **não lê** `CODEX_SQLITE_HOME` (grava `codex.db` `user_version=34` em `<codexHome>/sqlite/`), enquanto `early-bootstrap-916` (`@4222179`, `@4398286`) pula explicitamente `withCoreState(...).reconcile(e)` quando `CODEX_SQLITE_HOME` está definido.
* **`browser-page-preload.js` (`641.418 B`) & `webview.asar`:**
  * Tetos DOM: `maxTargets: 128`, `maxRegistrations: 64`, `maxDepth: 256`, `maxSerializedBytes: 2048`, `maxMessageSize: 32 MiB`.
  * Rotas ocultas em `832345.b060684981.js`: `/internal/demo-tools`, `/verify_guardian`, `/verify_age`, `/avatar-overlay`, `/dots`, `/spotlight`, `/codex-mobile`, `/codex/cloud`, `/remote-connections`, `/rosalind/application`, `/settings/codex-micro`.

---

## 2. Internos PE32+ `.rdata` de `codex.exe` e `codex-code-mode-host.exe` (`#9` `pe-rdata-diver`)

### 2.1 Prompts `Memories v2` em `codex.exe` (`o200k_base` exato)

| Template em `.rdata` | Offset Hex | Bytes | Tokens `o200k_base` | Redução v2 vs v1 (`[Derivação]`) |
| :--- | :--- | ---: | ---: | :--- |
| `memories/read_path_v2.md` | `0x12c37948..0x12c381a7` | `2.143` | **`460`** | **`-70,5%`** vs `read_path.md` (`6.723 B` / `1.561` tok) |
| `memories/consolidation_v2.md` | `0x12c4038e..0x12c40ffa` | `3.180` | **`625`** | **`-94,2%`** vs `consolidation.md` (`52.117 B` / `10.823` tok) |
| `memories/stage_one_input.md` | `0x12c401d8..0x12c40373` | `411` | `89` | v1 |
| `memories/stage_one_input_v2.md` | `0x12c41016..0x12c413d6` | `960` | `185` | adiciona `rollout_git_branch` |
| `stage_one_system` (Phase 1) | `0x12c4e613..0x12c56bc3` | `34.224` | `6.696` | prompt de sistema da Fase 1 |
| `imported_external_agent_memory` | `0x12b08167..0x12b08d2f` | `3.016` | `593` | importação de agentes externos |

### 2.2 Guardian V2/V3, Budgets & gRPC (`[Observação]`)

* **19 módulos Rust** sob `core\src\guardian\` (`review.rs`, `decision.rs`, `input_budget.rs`, `request_budget.rs`, `response_resampling.rs`, `score_authorization.rs`, `shadow.rs`, etc.).
* **Prompts Guardian:** sync bloqueante (`0x12d4f54b`, `18.757 B` / **`3.725` tok**), V2 async (`0x12deddc8`, `10.432 B` / **`1.998` tok**, saída single-token `high`/`low`), V3 board (`0x12ba1158`, `2.408 B` / **`421` tok**), payload `GuardianAssessmentPayload` (`risk_level`, `user_authorization`, `p_deny` inteiro `0..100`, `outcome`, `rationale`).
* **Budgets distintos:** `TokenBudgetConfigToml` (`0x126d7570`, 8 campos incl. `use_history_notes_extension`, `auto_compact_fallback_buffer_tokens`) vs `RolloutBudgetConfigToml` (`0x126d7670`, 8 campos incl. `limit_tokens`, `limit_budget`, `sampling_token_weight`, `prefill_token_weight`).
* **`codex-code-mode-host.exe` (`67.983.664 B`):** `tonic 0.14.3` + `axum 0.8.8` + `tokio 1.52.3`, **11 métodos gRPC** (`/codex.code_mode.v1.CodeModeHost/*` em `0x25197d0`); `OpenSessionRequest` recebe `SessionCellExecutionLimits { max_yield_time_ms, max_heap_size_bytes }` dinamicamente.
* **JSON-RPC ocultos (`0x127dde80..0x127dedbd`, ~150+ métodos) & Headers HTTP:** `thread/goal/*`, `thread/queue/*`, `thread/guardianReview`, `thread/memoryMode/set`, `rollout/compress`, `remoteControl/*`, `account/bedrock/*`, `account/gcp/setup`, `thread/realtime/*`, `x-codex-credits-{unlimited,balance}`, `x-codex-safety-buffering-faster-model`, `x-openai-tool-output-truncation-policy`, `x-openai-codex-luna-reserve`, `x-openai-memgen-request`, `x-openai-internal-codex-responses-lite`.

---

## 3. Esquemas SQLite, Caches, Plugins e IPC Windows (`#7` `runtime-state-mapper`)

* **Bancos SQLite (`conta2`, abertura read-only `immutable=1`, `[Observação]`):**
  * `conta2\sqlite\state_5.sqlite` (`376.832 B`, `20` tabelas, `49` índices, `5` triggers, `64` migrações `_sqlx_migrations`).
  * `conta2\sqlite\thread_history_1.sqlite` (`26.910.720 B`, `thread_items`: `3.040`, `thread_turns`: `83`, `1` trigger cleanup).
  * `conta2\sqlite\turn_metadata_1.sqlite` (`282.624 B`, `user_version=4096`, `turns`: `73`, `facts`: `1.897`).
  * `conta2\sqlite\goals_1.sqlite` (`thread_goals` com `CHECK(status IN ('active','paused','blocked','usage_limited','budget_limited','complete'))`, `token_budget`, `tokens_used`), `memories_1.sqlite` (`stage1_outputs`, `jobs`, `consolidation_progress`), `queue_1.sqlite` (`3` triggers de revisão), `logs_2.sqlite` (`4,18 MB` + `3,71 MB` WAL).
  * `conta2\codex-home\sqlite\codex.db` (`421.888 B` + `4,12 MB` WAL, `user_version=34`, `15` tabelas: `local_thread_catalog` `160`, `automations`, `automation_runs`, `live_visualization_suggestions`).
  * `conta2\codex-home\.codex-global-state.sqlite` (`4,35 MB` + `1,64 MB` WAL, `user_version=1`, `settings(scope, key, value) WITHOUT ROWID`, `332` linhas).
* **IPC Windows (`[Observação]`):** nenhum `app-server-control.sock` (`AF_UNIX`) em disco; **36 Named Pipes ativos** em 5 famílias (`OpenAI.CodexSandbox.*`, `codex-app-tools-*`, `codex-computer-use-*`, `codex-browser-use-*`, `codex-mcp-*`) + `%LOCALAPPDATA%\OpenAI\Codex\chrome-native-hosts-v2.json` (`32.031 B`, `schemaVersion=2`, `com.openai.codexextension`).
* **Runtimes & Plugins:** `OpenAI.CodexPrimaryRuntime` (`26.1215.10338`, Node `24.24.0-cua.1`, Python `3.12.16`, `5` plugins OOXML/PDF/Slides/Sheets/Templates) e `openai-bundled` (`9` plugins assinados RSA-SHA256).

---

## 4. Addons Nativos, Sandbox WFP, CUA e WASM (`#10` `native-wasm-scout`)

* **Assimetria de Hardening (`[Observação]`):** os 7 addons customizados em `native\*.node` (`DllCharacteristics=0x160`) e `codex-windows-sandbox-service.exe` (`0x8160`) compilam com **`CFG = False`**, enquanto `node-pty\{conpty,conpty_console_list,pty}.node` (`0x4160`) compilam com **`CFG = True`**.
* **Addons & Sandbox:** `windows-account.node` (DPAPI `CryptProtectData` + SMBIOS `GetSystemFirmwareTable`), `windows-updater.node` (ciclo de pin do `PrimaryRuntime`), `remote-control-device-key.node` (`ncrypt.dll` TPM non-exportable `dk_tpm_`/`dk_osn_`), `shared-texture.node` & `browser-use-peer-authorization.node` (`GetNamedPipeClientProcessId` + `EqualSid`), `codex-windows-sandbox-service.exe` (5 filtros WFP exatos incl. `codex_sandbox_offline_block_outbound` e `codex_sandbox_offline_allow_loopback_proxy`).
* **CUA (`@oai/sky`):** dois helpers (Rust `1,58 MB` padrão + Swift `56,6 MB` com delta Authenticode de `+15.664 B` vs manifesto), 17 métodos NDJSON RPC (`get_window_state`, `click_element`, `type_text`, `start/stop_audio_recording`, etc.).
* **WASM (`[Observação]`):**
  * `browser-accessibility.wasm.br` (`3.518.837 B` → `13.238.421 B`, Swift WASI, `35.742` funções, 11 exports `computer_use_browser_wasm_*`, 32 imports `wasi_snapshot_preview1`).
  * `webview.asar!Walnut.venhprgt6g.wasm` (`4.121.881 B`, Blazor Webcil `.NET`, `BSJB` em `0x1947d4`, 9 métodos `[JSExport]` OOXML↔Protobuf explicando `libreOfficeVersion: null`).

---

## 5. Incógnitas Remanescentes (`[Incógnita]`)

1. Valor dinâmico de `max_heap_size_bytes` enviado em runtime por `codex.exe` em `OpenSession`.
2. Nomes em texto claro dos gates Statsig pré-hasheados numericamente em `webview.asar`.
3. Ausência de `.owl-cjs-cache` em disco no momento da inspeção.
4. Motivo de `CFG = False` nos 7 `native\*.node` e em `codex-windows-sandbox-service.exe`.
