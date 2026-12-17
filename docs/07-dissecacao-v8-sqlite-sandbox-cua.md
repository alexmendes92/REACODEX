# Dissecação Forense Profunda — V8 Code Mode Host, Subsistemas `codex.exe`, Windows Sandbox Service e `cua_node` (`@oai/sky`)

> [!NOTE]
> **Protocolo Forense:** Executado sob `/rea-orchestrator v5.1.0` (`REA Core 7.0.0`, `evidence_format: 2`), combinando probes estáticos MCP de classe **`E0`** (`inspect_pe_imports`, `inspect_binary_hardening`, `identify_native_toolchain`, `inspect_rust_binary`, `inspect_native_exports`), extração de schemas oficiais compilados (`codex.exe app-server generate-json-schema`) e leitura estática de `.rdata` / bundles JS. A Conta 1 (`C:/Users/conta/.codex` e `C:/Users/conta/AppData/Roaming/Codex`) permaneceu 100% intocada.

---

## Ledger Consolidado de Evidências REA (`E0` — Novos Alvos Auditados)

| Alvo Auditado | Bytes | SHA-256 (`[Observação]`) | `imphash` | `evidence_id`s REA `7.0.0` |
| :--- | ---: | :--- | :--- | :--- |
| `codex-code-mode-host.exe` | `67.983.664` | `f5443948d96afbd8522a8b4992786bd2ec1bfde25702abea882e177ad3c93d29` | `80894875a2946bb07862b48edfabe55c` | `ev_4d05b297...` (`imports`), `ev_b6b6e537...` (`hardening`), `ev_11199714...` (`toolchain`), `ev_11a9635a...` (`rust`), `ev_60e2c7fe...` / `ev_1d6aac2c...` (`exports`) |
| `codex.exe` | `400.557.360` | `99abe8e68b162c0fea1b4ebd536bd71d15bfb573f5fd884bc1782c8b2cbc1a44` | `87af8ff53a43b67b1747038bbee29f4b` | `ev_293c9d41...` (`rust`), `ev_16d72d8b...` (`imports`) |
| `codex-windows-sandbox-service.exe` | `58.330.928` | `2d8af9adbdf79f205fe987029a3c27c16a2915a33f2980014b09a90488ebac98` | `d5f99d61046e90ad0a0aceb7ee7a9264` | `ev_eb294b08...` (`imports`), `ev_d7d4b74c...` (`rust`), `ev_a81a7a2e...` (`hardening`) |
| `codex-windows-sandbox-setup.exe` | `8.751.920` | `6450402d85b8e1665f0081aab67897345eabf160f50101035f39a4f3b510abea` | `d1d13611ef902e11d2a0337284d8275b` | `ev_e2ef32e1...` (`imports`: `14` DLLs, `fwpuclnt.dll`, `netapi32.dll`) |
| `node_repl.exe` *(MSIX / `cua_node`)* | `28.983.600` | `e93974cbfcb725cbc918953c6eec3238a5a8195e6402b97b9ab8eb886703eb61` | `1448f4ae3e3f1ade07f8680c4b003184` | `ev_912859d2...` (`imports`: `31` entradas DLL, `348` funcs, `ncrypt.dll`, `PSAPI.DLL`) |
| `node_repl.exe` *(Standalone CLI cache)* | `13.573.120` | `cd5855513159366c6d2a9c9aca0a2fded24f79f6347a19254a109a119d310f08` | `843c9773eac13a7c8ba88700d05022cd` | `ev_bf092178...` (`imports`: `21` entradas DLL, `209` funcs) |
| `codex-computer-use-swift.exe` | `56.674.608` | `c67683f2ef91943aba313afe058307b2b5c921430d723ea51c0a803e44165598` | `fe0d7ff4639e10fd97d307c559bd63ea` | `ev_6be000de...` (`imports`: `90` DLLs, `680` funcs, Swift Win64 + D3D11/D2D1/DWM/User32) |
| `codex-computer-use.exe` | `1.588.016` | `c581c4f16a5a4dccb4160f78391d662c611052668e5b250c1303fc4cde0733f4` | `03bc61a40fc7454a07f550a7b036f441` | `ev_86019a16...` (`imports`: `34` DLLs, `319` funcs, `uiautomationcore.dll` + D3D11/DWM) |
| `sharp-win32-x64-0.35.6.node` | `459.568` | `eb610e41a7e64f2a4e3a34dcf4c2e7efdc90e13dab341784b90408b84951dc5e` | `6f06a2ac7e7f303a690c3aa87030ba6f` | `ev_b359fadd...` (`imports`: `libvips-42.dll` + `libvips-cpp-8.18.8.dll` + `node.exe` delay-load) |
| `classic-level.node` | `557.360` | `461ffad0a88c011f7bdecf2811df66c98bbf264aff46de9be6110976907cb765` | `75feb4c7773b828898e7a31429cf7196` | `ev_4c0b68da...` (`imports`: LevelDB N-API + `node.exe` delay-load) |

---

## 1. Frente 1 — Dissecação de `codex-code-mode-host.exe` (`67,98 MB` V8 Isolate Host)

### 1.1 Identidade Binária, Transporte gRPC e Hardening V8 (`[Observação]`)
- **Toolchain & Crates Internos:** Binário PE32+ `x86_64` compilado em Rust (`rustc 1.99.1-x86_64-pc-windows-msvc`, commit `/rustc/58cf8f9c3...`) embarcando `rusty_v8` (`90a65f8`) e três crates proprietários: `code-mode-host`, `code-mode-runtime` e `code-mode-protocol` (`codex.code_mode.v1.rs`).
- **Superfície Nativa Enxuta (`ev_4d05b297...` + `ev_1d6aac2c...`):** Importa apenas `11` DLLs básicas do sistema (`kernel32.dll`, `ws2_32.dll`, `crypt32.dll`, `advapi32.dll`, `secur32.dll`, `ntdll.dll`, `dbghelp.dll`, `WINMM.dll`, `bcrypt*.dll`, **zero** `winhttp.dll`/`user32.dll`/`fwpuclnt.dll`) e expõe **um único export PE**: `CrashForExceptionInNonABICompliantCodeRange` (`RVA 0x00b61770`, `0x140b61770`), trampolim obrigatório do V8 Sandbox/JIT para unwinding seguro de frames gerados em Windows x64 (`sandbox-enabled V8 required`).
- **Protocolo entre `codex.exe` e `codex-code-mode-host.exe`:** Não usa JSON-RPC simples; fala **gRPC HTTP/2 sobre `stdio`** (`--listen grpc+stdio://` via `tonic 0.14.3` / `h2 0.4.19`) expondo o serviço `codex.code_mode.v1.CodeModeHost`:
  `GetProcessMetrics`, `OpenSession`, `CloseSession`, `SubscribeToToolCalls`, `CompleteToolCall`, `AcknowledgeNotification`, `Execute`, `Wait`, `YieldObservation` e `Terminate`.
- **Segundo Executor Interno (`ui-plugin-executor` @ `0x2520a41`):** Além das células `functions.exec`, o mesmo binário hospeda um executor V8 restrito sem JIT (`--no-maglev --no-turbolev --no-turbo-inline-array-builtins --jitless`) para plugins de UI (`plugin.mjs`).

### 1.2 A Linguagem Interna Completa de `functions.exec` (`exec_main.mjs`)

O script enviado pelo modelo é compilado como **ES Module assíncrono** (`exec_main.mjs`), onde `import` estático ou dinâmico é bloqueado (`"Unsupported import in exec"` / `"module imports are unavailable"` @ `0x251c1b9`).

#### A. Globais Removidas por Segurança (`failed to remove global` @ `0x251c62c`)
Logo após criar o `v8::Context`, o `cell_actor` **deleta explicitamente `4` globais padrão do V8**:
- `console` (inexistente; `console.log` lança `ReferenceError` — deve-se usar `text(...)` ou `notify(...)`)
- `Atomics` e `SharedArrayBuffer` (mitigação de timers de alta resolução / side-channels)
- `WebAssembly` (compilação Wasm desativada dentro da célula)

#### B. Todos os Objetos e Funções Globais Injetados (Documentados + 3 Ocultos!)

| Identificador Global | Visível no Prompt? | Assinatura & Comportamento Real em `code-mode-runtime` (`0x251b4b8`–`0x251d2c0`) |
| :--- | :---: | :--- |
| **`tools.<nome>(args)`** | Sim | Proxy de funções assíncronas geradas por C++ callback (`tool-<id>`). Aceita `string` (ex.: `apply_patch`) ou `object` JSON; devolve `Promise<object \| string>`. |
| **`ALL_TOOLS`** | Parcial | Array de objetos `{ name, description, signature }`. **Descoberta (`0x251d150`):** além de `name` e `description`, cada entrada possui a propriedade **`signature`** contendo a assinatura TypeScript da tool (incluindo tools MCP diferidas omitidas do prompt!). |
| **`text(val)`** | Sim | Anexa um bloco de texto à saída final da célula (`JSON.stringify` automático para não-strings). |
| **`image(input)`** | Sim | Aceita `data:` URI base64, `{ image_url, detail?: "auto" \| "low" \| "high" \| "original" }` ou `ImageContent` MCP. Rejeita URLs HTTP(S) remotas (`0x251b76d`). |
| **`audio(input)`** | Sim | Aceita `data:` URI base64, `{ audio_url }` ou `AudioContent` MCP. |
| **`generatedImage(res)`** | Sim | `{ image_url, output_hint?: string }` (para resultados de `imagegen`). |
| **`store(key, val)`** | Sim | Persiste `val` na RAM da sessão Rust (`session_runtime`). Exige `typeof key === "string"` e objeto JSON plano (`"Unable to store {0}. Only plain serializable objects can be stored."`). |
| **`load(key)`** | Sim | Recupera o valor salvo por `store(key)` em chamadas/turnos anteriores da mesma sessão (`undefined` se ausente). |
| **`notify(val)`** | Sim | Emite imediatamente um `custom_tool_call_output` intermediário antes do término da célula (`"notify expects non-empty text"`). |
| **`yield_control()`** | Sim | Entrega a saída acumulada até o momento ao modelo enquanto o Isolate continua executando em background. |
| **`exit()`** | Sim | Encerra imediatamente a execução da célula com sucesso. |
| **`setTimeout` / `clearTimeout`** | Sim | Timers baseados em `code-mode-runtime\src\runtime\timers.rs` (não mantêm a célula viva sozinhos sem `Promise` aguardada). |
| **`content(val)`** | **OCULTO** | **Descoberto em `0x251c649`:** primitiva de baixo nível sobre a qual os emissores operam. Aceita um `ContentBlock` MCP bruto **ou qualquer iterável (`[Symbol.iterator]`) de blocos**, emitindo-os em sequência e fechando o iterador se o host rejeitar um bloco. |
| **`as_settled(promises)`** | **OCULTO** | **Descoberto em `0x251c649`:** recebe um `Array<Promise>` **ou `Map<Chave, Promise>`** e retorna um `async function*` que emite `{ index, status: "fulfilled" \| "rejected", value \| reason }` **na ordem exata em que cada promessa termina**, evitando perda de eventos ou vazamento de reações de `Promise.race` repetidos! |
| **`stream_settled(promises, emit)`** | **OCULTO** | **Descoberto em `0x251c649`:** helper assíncrono `for await (const r of as_settled(promises)) await emit(r)` ideal para fan-out paralelo de chamadas `tools.exec_command` ou MCP. |

### 1.3 Gramática Estrita de `// @exec: {...}` e Tabela `[code_mode]` no `config.toml`
A extração das mensagens de erro do parser em `codex.exe` (`@0x128de400`) comprova:
- **Gramática:** `PRAGMA_LINE: /[ \t]*\/\/ @exec:[^\r\n]*/` obrigatoriamente na **primeira linha** antes de `\n`.
- **Chaves válidas:** **Exatamente duas** — **`yield_time_ms`** e **`max_output_tokens`** (`"exec pragma must be a JSON object with supported fields 'yield_time_ms' and 'max_output_tokens'"`; ambas devem ser inteiros não-negativos seguros `Number.isSafeInteger`). Qualquer terceira chave falha o parse imediatamente.
- **Tabela TOML oculta `[code_mode]` (`CodeModeConfigToml` @ `0x126d7236`):** possui `6` campos configuráveis em `config.toml`:
  `default_exec_yield_time_ms`, `experimental_show_cell_overhead`, `tool_input_schema_max_bytes`, `excluded_tool_namespaces`, `direct_only_tool_namespaces` e `direct_only_tools`.

### 1.4 Limites Reais do Isolate V8 e Cache RAM Zero-Token (`code_mode_prewarm` vs `store`/`load`)

```mermaid
sequenceDiagram
    autonumber
    participant LLM as "Modelo (Turno 1..N)"
    participant CORE as "codex.exe (code_mode)"
    participant SESS as "codex-code-mode-host.exe (session_runtime IndexMap)"
    participant CELL1 as "Cell Actor #1 (V8 Isolate Efêmero)"
    participant CELL2 as "Cell Actor #2 (Novo V8 Isolate no Turno N)"

    Note over CORE,SESS: code_mode_prewarm = true pré-inicia o daemon gRPC + OpenSession no boot da thread
    LLM->>CORE: Turno 1: functions.exec("const ast = ...; store('repo_ast', ast);")
    CORE->>SESS: gRPC ExecuteRequest(yield_time_ms=30000, max_output_tokens=10000)
    SESS->>CELL1: Cria Isolate V8 novo (max_heap_size_bytes)
    CELL1->>SESS: store("repo_ast", ast) -> grava JSON em RAM no Rust IndexMap
    CELL1-->>SESS: Fim do script -> Isolate #1 é DESTRUÍDO (globalThis morre!)
    Note over LLM,SESS: 0 tokens do objeto 'ast' entram no histórico HTTP /responses!
    LLM->>CORE: Turno 5: functions.exec("const ast = load('repo_ast'); text(ast.routes);")
    CORE->>SESS: gRPC ExecuteRequest
    SESS->>CELL2: Cria Isolate V8 novo
    CELL2->>SESS: load("repo_ast") -> lê em microssegundos da RAM do session_runtime!
    CELL2-->>LLM: Retorna apenas ast.routes (~30 tokens)
```

1. **Limites de Tempo, Memória e Output (`0x2517fdb`, `0x2520bb3`):**
   - **Tempo (`yield_time_ms` vs `max_yield_time_ms`):** `yield_time_ms` (default `30.000 ms`, teto da sessão `SessionCellExecutionLimits.max_yield_time_ms`) **não mata** o Isolate ao expirar; ele faz *yield* retornando o ID da célula para continuação via `functions.wait(cell_id)`. O Isolate só é encerrado quando o código top-level termina, chama `exit()`, sofre `TerminateRequest` (interrupção do usuário) ou estoura o heap/limite de sessão.
   - **Memória e Delegação (`SessionCellExecutionLimits`):** `OpenSessionRequest` fixa `max_heap_size_bytes` (aplicado via callback V8 `detect_ineffective_gcs_near_heap_limit` / `enforce_global_heap_limit`), `max_pending_delegate_calls` (máximo de chamadas `tools.*` simultâneas em voo) e o orçamento acumulado da célula (`"[Code Mode session output limit reached: omitted N text bytes; discarded M text segments, I images, A audio items]"`).
2. **A Resposta Definitiva sobre `code_mode_prewarm = true` e Cache de ASTs/Índices a Zero Tokens:**
   - **Variáveis `globalThis` / `let` em JS sobrevivem entre turnos com `code_mode_prewarm = true`?** **Não.** A string `"code-mode host startup prewarm failed"` e a arquitetura `cell_actor` provam que `code_mode_prewarm = true` apenas pré-aquece o processo `codex-code-mode-host.exe` e a sessão gRPC no início da thread (eliminando os ~200 ms de cold-start no Turno 1). Cada chamada `functions.exec` continua criando um **V8 Isolate efêmero** que é destruído ao final da célula.
   - **Como cachear ASTs, grafos de CSS ou índices de arquivos em RAM entre turnos a ZERO tokens?** Usando **`store(key, objetoPlano)` e `load(key)`**! Como `store()` grava em um `IndexMap` Rust dentro de `code-mode-runtime\src\session_runtime\mod.rs` (vinculado ao `session_id` da thread inteira, fora do V8 Isolate efêmero e **fora** da transcrição enviada à Responses API), qualquer índice JSON salvo no Turno 1 permanece vivo em RAM nativa durante toda a conversa por **`0` tokens** de contexto.

---

## 2. Frente 2 — Subsistemas Internos do `codex.exe` (`400,56 MB` Rust Core)

### 2.1 Schema SQL Completo de `state_5.sqlite` (e Bancos Auxiliares `sqlx-sqlite`)
A string `open_state` / `migrate_state` (`@0x12f2c38a`) revela que o `codex.exe` particiona seu armazenamento SQLite em `CODEX_SQLITE_HOME` em **4 bancos `sqlx`**:
- **`state_5.sqlite`** (`39` migrations em `state\src\migrations.rs`, `UPDATE _sqlx_migrations SET version = 39`)
- **`goals_1.sqlite`** (`thread_goals`, `thread_goal_continuation_deferrals`)
- **`queue_1.sqlite`** (`queued_items`, `queued_thread_revisions`)
- **`memories_1.sqlite`** (`memories v2`, `turns`, `facts`)

Abaixo está o schema consolidado das **tabelas de `state_5.sqlite`** (combinando os `CREATE TABLE` + `51` `ALTER TABLE` extraídos de `.rdata`):

1. **Núcleo de Threads, Turnos e Projeção Incremental de Rollouts:**
   - `threads`: `id PK`, `rollout_path`, `created_at`, `created_at_ms`, `updated_at`, `recency_at`, `source`, `originator`, `model_provider`, `model`, `reasoning_effort`, `cwd`, `title`, `name`, `preview`, `first_user_message`, `sandbox_policy`, `approval_mode`, `tokens_used`, `has_user_event`, `cli_version`, `memory_mode` (`'enabled'`), `history_mode` (`'legacy'`), `is_pinned`, `daybreak_enabled`, `project_id FK`, `attached_thread_parent_id`, `creator_account_id`, `creator_user_id`, `agent_nickname`, `agent_path`, `agent_role`.
   - `thread_turns`: `(thread_id, turn_id) PK`, `client_turn_id`, `root_turn_id`, `rollout_ordinal`, `rollout_end_ordinal`, `rollout_byte_offset`, `rollout_end_byte_offset`, `status`, `error_json`, `started_at`, `completed_at`, `duration_ms`, `first_user_item_id`, `final_agent_item_id`.
   - `thread_items`: `(thread_id, turn_id, item_id) PK`, `item_type`, `rollout_ordinal`, `updated_at_ordinal`, `created_at_ms`, `started_at_ms`, `completed_at_ms`, `item_json`.
   - `thread_history_projection_state`: `thread_id PK`, `next_rollout_byte_offset`, `next_rollout_ordinal`, `items_revision`, `items_revision_byte_offset`.
   - `thread_realtime_items`: `(thread_id, item_id) PK`, `rollout_ordinal`, `created_at_ms`, `item_type`, `item_json`.
   - `thread_read_receipts`: `thread_id PK`, `first_unread_turn`, `revision`, `last_published_turn`.
2. **Projetos, Seções, Artefatos e Tools Dinâmicas:**
   - `projects` (`id PK`, `name`, `metadata`, `position`, `created_at_ms`, `updated_at_ms`), `project_roots` (`(project_id, position) PK`, `path`), `project_idempotency_keys` (`key PK`, `project_id`, `created_at_ms`).
   - `thread_sections` (`id PK`, `name`, `appearance`), `thread_artifacts` (`id PK`, `thread_id FK`, `artifact_type`, `identity_key`, `payload`, `created_at`).
   - `thread_dynamic_tools` (`(thread_id, position) PK`, `namespace`, `name`, `description`, `input_schema`, `defer_loading`).
3. **Subagentes, Quadro de Mensagens (`agent_message_board`) e Batch Jobs CSV:**
   - `thread_spawn_edges` (`parent_thread_id`, `child_thread_id PK`, `status`).
   - `board_templates` (`board PK`, `template`), `deleted_boards` (`board PK`), `channels` (`(board, name) PK`, `name_search`, `created_at`, `timestamp`, `author`, `description`), `posts` (`seq PK`, `board`, `id`, `channel`, `root`, `author`, `timestamp`, `body_search`, `payload`, `request_id`, `request`), `subscriptions` & `subscription_opt_outs` (`(board, target, agent) PK`).
   - `agent_jobs` (`id PK`, `name`, `status`, `instruction`, `output_schema_json`, `input_headers_json`, `input_csv_path`, `output_csv_path`, `auto_export`, `max_runtime_seconds`, timestamps) e `agent_job_items` (`job_id`, `item_id`, `row_index`, `row_json`, `status`, `assigned_thread_id`, `attempt_count`, `result_json`, `last_error`).
4. **Pipeline de Memória em 2 Fases, Guardian, Remote Control e Diagnóstico:**
   - `stage1_outputs` (`thread_id PK`, `source_updated_at`, `raw_memory`, `rollout_summary`, `rollout_slug`, `generated_at`, `usage_count`, `last_usage`, `selected_for_phase2`, `selected_for_phase2_source_updated_at`) e `consolidation_progress` (`singleton PK`, `max_thread_count`).
   - `guardian_review_feedback` (`id PK`, `thread_id FK`, `record BLOB`).
   - `remote_control_enrollments` (`(websocket_url, account_id, app_server_client_name) PK`, `server_id`, `environment_id`, `server_name`, `remote_control_enabled`, `updated_at`) e `device_key_bindings` (`key_id PK`, `account_user_id`, `client_id`, timestamps).
   - `jobs`, `backfill_state`, `rollout_migration_state`, `rollout_migration_skipped_rollouts`, `external_agent_config_imports`, `session_model_ids` e `logs` (`ts`, `ts_nanos`, `level`, `target`, `message`/`feedback_log_body`, `module_path`, `file`, `line`, `thread_id`, `process_uuid`, `estimated_bytes`).

### 2.2 O Que `thread/startAeon` Realmente Faz vs `thread/start` (`[Observação]`)
Ao contrário do que o nome sugere, **`thread/startAeon` não é um modo local de thread longa do `codex.exe`** (ele sequer existe no `ClientRequest.json` local do `codex app-server`). O cruzamento de `app-server-host-80-1b1690fb6979e180.js @ 352444`, `app-server-host.js @ 534274` e `codex.exe @ 0x12fe1f51` / `0x130dac28` prova que:
- **`"Aeon"` é o codinome interno das salas colaborativas multi-usuário na nuvem ("DotDot")**, roteadas pelo cliente `@oai/asb-rpc-client` (App-Server Backend) sobre `/messaging/rooms/{id}/messages` com campos `aeon_id`, `membership_status`, `members`, `read_receipts` e `aeon_reaction_delivery_unconfirmed` (`"Sign in with ChatGPT to open your DotDot conversation"`).
- **Diferença exata de despacho no `app-server-host`:**
  - Seleção: `method: persistence === "durable" && flavor === "aeon" ? "thread/startAeon" : "thread/start"`.
  - Enquanto `case "thread/start"` injeta `pluginsMcp: { productSku: "codex" }`, configura `productMetadata.cloud_threads` para side-conversations (`hide_from_history: true`) e converte chamadas de aquecimento em `"thread/prewarm"`, **`case "thread/startAeon": break;`** envia a criação diretamente ao ASB sem prewarm local, sem `pluginsMcp` de SKU local e proibindo threads efêmeras ou side-chats ocultos.

### 2.3 Como `async_compaction` e `thread_rollout_truncation.rs` Editam o Histórico (Impacto no KV-Cache)

Existem **três operações distintas** no `codex.exe`, com impactos completamente diferentes sobre o Prompt Cache (`cached_input_tokens`):

| Módulo em `codex.exe` | Quando Roda | Como Altera `input[0..N]` | Preserva o Prefixo do KV-Cache? |
| :--- | :--- | :--- | :--- |
| **`utils\output-truncation`** (`tool_output_token_limit`) | **Antes** de anexar o output da tool ao histórico | Corta o item novo na cauda (`<truncated omitted_approx_tokens="..." />`). Jamais toca em `input[0..N-1]`. | **100% preservado** em todos os turnos. |
| **`core\src\thread_rollout_truncation.rs`** | Somente em **Revert / Fork / Edit** manual de mensagem anterior (`beforeTurnId` / `lastTurnId`) | Poda a cauda do arquivo de rollout a partir de um turno canônico persistido (`beforeTurnId`), descartando apenas os turnos posteriores. | **Preserva 100% do prefixo anterior ao ponto de corte.** |
| **`core\src\compact.rs` & `session\async_compaction.rs`** | Ao atingir `model_auto_compact_token_limit` (ou `model_async_compact_threshold_percent` de `1` a `100`) | Gera um `CompactedItemWire` (`13` campos: `window_number + 1`, `window_id`, `previous_window_id`, `compaction_response_id`, **`replacement_history`**) que **substitui o histórico conversacional antigo** pelo resumo compactado + `retained_context`. | **Preserva o prefixo estático de sistema** (`additional_tools` + `base_instructions` + `AGENTS.md`), **mas invalida o sufixo conversacional uma vez por troca de janela (`window_number`)**. |

- **Por que `async_compaction = true` é superior à compactação síncrona:** Na compactação síncrona, quando a thread bate no limite, o usuário sofre uma pausa completa enquanto o LLM resume o histórico. Com `async_compaction = true` (`[async_compaction] model_async_compact_threshold_percent`), `session\async_compaction.rs` dispara a sumarização **em background** antes do teto crítico: os turnos em andamento continuam batendo `90%+` de KV-cache na janela atual (`window_number`) sem latência extra, e somente após a compactação assíncrona concluir com sucesso (se falhar, `"discarding unsuccessful background compaction"`) o turno seguinte vira a chave para `replacement_history` (`window_number + 1`).
- **Chave complementar descoberta no Schema (`AutoCompactTokenLimitScope`):** `model_auto_compact_token_limit_scope = "total" | "body_after_prefix"` permite cobrar contra o limite de compactação apenas o crescimento **após** o prefixo fixo carregado (`"body_after_prefix"`).

### 2.4 Contrato JSON Oficial de `account/rateLimits/read` (Pronto para Integrar no `gpt.exe`)

Extraído diretamente de `codex.exe app-server generate-json-schema` (`GetAccountRateLimitsParams` e `GetAccountRateLimitsResponse`):

- **Requisição stdio JSON-RPC (após `initialize` + `initialized`):**
  ```json
  {
    "jsonrpc": "2.0",
    "id": 2,
    "method": "account/rateLimits/read",
    "params": {
      "excludeResetCreditDetails": true,
      "supportsLunaReserve": false,
      "threadId": null
    }
  }
  ```
- **Payload `result` Exato (`GetAccountRateLimitsResponse`):**
  ```json
  {
    "accountId": "acct_...",
    "ordinaryUsageAllowed": true,
    "rateLimits": {
      "planType": "plus",
      "limitId": "codex",
      "limitName": "Codex",
      "normalModelSlug": "gpt-6.3-astra",
      "rateLimitReachedType": null,
      "spendControlReached": false,
      "primary": {
        "usedPercent": 18,
        "windowDurationMins": 300,
        "resetsAt": 1797400000
      },
      "secondary": {
        "usedPercent": 9,
        "windowDurationMins": 10080,
        "resetsAt": 1797900000
      },
      "credits": {
        "hasCredits": false,
        "unlimited": false,
        "balance": null
      },
      "individualLimit": null
    },
    "rateLimitsByLimitId": {
      "codex": { "...": "mesma estrutura RateLimitSnapshot por bucket tarifado" }
    },
    "rateLimitResetCredits": {
      "availableCount": 0,
      "credits": null
    }
  }
  ```
  > [!TIP]
  > **Integração Direta no `gpt.exe` (`gpt --quota`):** `primary` representa a janela curta de **5 horas** (`windowDurationMins: 300`) e `secondary` representa a janela semanal de **7 dias** (`windowDurationMins: 10080`), ambos entregando `usedPercent` (`int32`, `0–100`) e `resetsAt` (Unix epoch em segundos) + `ordinaryUsageAllowed` (`bool`).

---

## 3. Frente 3 — Auditoria Arquitetural de `CodexSandboxService` (`58,33 MB`), Starlark e WFP

### 3.1 Instalação, Contas Locais e Protocolo IPC (`[Observação]`)
- **Onde fica instalado e como roda:** O executável `codex-windows-sandbox-service.exe` reside dentro do pacote MSIX assinado (`WindowsApps\OpenAI.Codex_...\app\resources\`) e é registrado pelo `AppxManifest.xml` como o serviço Windows **`CodexSandboxService.OpenAI.Codex`** (`StartupType="auto"`, `StartAccount="localSystem"`).
- **Provisionamento de Identidades Windows (`setup_provisioning\sandbox_users.rs`):** Gerencia contas/grupos dedicados (`CodexSandboxUsers`, `CodexSandboxOffline`, `CodexSandboxOnline`), desktops isolados (`CodexSandboxDesktop-*`), ACLs de negação de leitura (`deny_read_state.rs`) e stubs `.sbx-denybin` sobre diretórios sensíveis (`.ssh`, `.gnupg`, `.aws`, `.azure`, `.kube`).
- **Protocolo IPC com `codex.exe` (2 Named Pipes):**
  1. **`\\.\pipe\OpenAI.CodexSandbox`** (`windows-sandbox-service\src\ipc.rs` + `ipc\authentication.rs`): pipe protegido por DACL onde o serviço autentica o pacote MSIX/versão do cliente (`"registered Core caller is not from this installed service version"`) e impersona o usuário chamador (`machine_policy.rs`) para provisionar ou lançar comandos via `codex-command-runner.exe`.
  2. **`\\.\pipe\codex-proxy-auth-<id>`** (`http-client\src\windows_proxy_auth\pipe.rs`): canal local de autenticação entre o processo e o proxy de rede.

### 3.2 Motor de Políticas Starlark (`execpolicy`) e Filtros WFP (`fwpuclnt.dll`) + Proxy `rama`

```mermaid
flowchart LR
    CMD["tools.exec_command(cmd)"] --> HOOK["1. PreToolUse Hook (codex_token_guard.js)"]
    HOOK --> STAR["2. Starlark execpolicy (prefix_rule: allow / prompt / forbidden)"]
    STAR --> MODE{"3. SandboxPolicy da Thread?"}
    MODE -- "danger-full-access" --> DIRECT["Spawn Direto no Token do Usuário (Sem Pipe Sandbox / Sem Filtro SID WFP)"]
    MODE -- "read-only / workspace-write" --> BACKEND{"[windows] sandbox = ?"}
    BACKEND -- "elevated (windows_sandbox_service=true)" --> PIPE["\\.\pipe\OpenAI.CodexSandbox (CodexSandboxOnline / Offline SID)"]
    BACKEND -- "unelevated" --> RTOK["CreateRestrictedToken (Recusa se exigir deny-read split ou proxy SID!)"]
    PIPE --> WFP["WFP (FwpmFilterAdd0): Bloqueia DNS 53/853, SMB 139/445 e ICMP por SID"]
    WFP --> PROXY["Proxy Local rama (TCP 3128-3159 / 8081-8112): allowed_domains + credential_broker"]
```

1. **Compilação e Aplicação de Regras Starlark (`execpolicy\src\parser.rs`, `execpolicy-rules\src\rule.rs`):**
   - Antes do spawn, o `codex.exe` compila os arquivos de política usando o crate `starlark` (`POLICY_BUILTINS_STATICS`), avaliando declarações `prefix_rule(pattern=[...], decision="allow" | "prompt" | "forbidden", justification="...", example=...)` e `host_executable(name, path)` (que exige caminhos absolutos). Regras `forbidden` bloqueiam o comando imediatamente; `prompt` aciona aprovação do usuário ou do subagente `guardian_subagent`.
2. **Filtros WFP (`fwpuclnt.dll`) + Proxy Local `rama` (`network-proxy\src\*`):**
   - Usando transações WFP (`FwpmEngineOpen0` → `FwpmTransactionBegin0` → `FwpmProviderAdd0` / `FwpmSubLayerAdd0` / `FwpmFilterAdd0` → `FwpmTransactionCommit0`), o subsistema instala **10 filtros de kernel vinculados aos SIDs das contas de sandbox** (`CodexSandboxOffline` / `CodexSandboxOnline`):
     - `wfp_dns_53_v4` e `wfp_dns_53_v6` (bloqueia DNS direto TCP/UDP porta `53`)
     - `wfp_dns_853_v4` e `wfp_dns_853_v6` (bloqueia DNS-over-TLS porta `853`)
     - `wfp_smb_445_v4`, `wfp_smb_445_v6` e `wfp_smb_139_v6` (bloqueia movimentação lateral SMB)
     - `wfp_icmp_assign_v4/v6` e `wfp_icmp_connect_v4/v6` (bloqueia raw ping/ICMP)
   - Com a saída direta vedada pelo WFP, os processos filhos no sandbox online só conseguem sair através do proxy HTTP/SOCKS5 local embutido (`rama-http-core` / `rama-socks5`, faixas `3128–3159` e `8081–8112`), onde `domain_matcher.rs` aplica `allowed_domains`, `body_budget.rs` limita exfiltração e `credential_broker` injeta credenciais sem expor segredos no `Env:` do processo filho.

### 3.3 Comportamento Exato com `-c features.windows_sandbox_service=true` + `[windows] sandbox = "unelevated"` + `danger-full-access`
As strings de `core\src\windows_sandbox.rs` e `windows-sandbox-rs\src\unified_exec\mod.rs` esclarecem exatamente a precedência entre essas três configurações:
1. **`features.windows_sandbox_service = true` (forçado pelo Desktop):** apenas habilita o serviço `CodexSandboxService` como transporte disponível para o modo `elevated` (evitando prompts UAC repetitivos do antigo `codex-windows-sandbox-setup.exe`). **Ele não força sandboxing quando a política da sessão é `danger-full-access`.**
2. **`sandbox_mode = "danger-full-access"`:** seleciona `SandboxPolicy::DangerFullAccess` (`Unrestricted`). Nesse estado (desde que não haja `requirements.toml` corporativo MDM restringindo `allowed_sandbox_implementations`), o `codex.exe` executa comandos diretamente com o token normal do usuário — **zero** chamadas a `\\.\pipe\OpenAI.CodexSandbox`, **zero** troca para SID `CodexSandboxOffline/Online` e **zero** interceptação WFP, mantendo ativos os hooks `PreToolUse` (`codex_token_guard.js`) e regras Starlark `forbidden`.
3. **Atenção Crítica sobre `[windows] sandbox = "unelevated"` caso o usuário mude a thread na UI para `Read-Only` ou `Workspace-Write`:**
   As mensagens em `unified_exec\backends\legacy.rs` revelam que o backend `unelevated` (`CreateRestrictedToken`) **recusa-se a executar** (fail-closed, *"refusing to run unsandboxed"*) sempre que a política exigir `deny-read` (ex.: proteção de subpastas), *writable carveouts* sob raízes somente-leitura ou rede gerenciada por SID (`"network proxy restricting SID requires the elevated Windows sandbox backend"`). Portanto, quando o usuário quiser usar o modo Sandboxed pela UI do Desktop, `[windows] sandbox = "elevated"` funciona de forma mais transparente com o `CodexSandboxService` já instalado do que `"unelevated"`.

---

## 4. Frente 4 — Mapeamento Completo de `cua_node` (`Node 24.24.0-cua.1` + `@oai/sky`)

### 4.1 Topologia de Diretórios e as Duas Gerações de `node_repl.exe`
O Codex mantém o runtime CUA em `MSIX\app\resources\cua_node\` e o materializa sob demanda por hash em `%LOCALAPPDATA%\OpenAI\Codex\runtimes\cua_node\457f63b81aec9053\`:
- **`node.exe` (`94.278.448 B`, Node `24.24.0-cua.1`):** binário Node.js completo que exporta símbolos N-API consumidos via `delay_load` pelos addons de imagem e banco.
- **`node_repl.exe` CUA Completo (`28.983.600 B`, SHA-256 `e93974cb...`, `ev_912859d2...`):** host REPL persistente usado pelo `cua_node` (vinculado a `ncrypt.dll`, `crypt32.dll`, `PSAPI.DLL`, `secur32.dll`, `WS2_32.dll`), distinto do `node_repl.exe` enxuto de `13,57 MB` (`bin\34ab3e1324cc55b5\`, `ev_bf092178...`) usado fora do bundle CUA completo.

### 4.2 Árvore de Processos e Módulos Nativos Carregados em `gpt.exe --deep` / `--cua`

```mermaid
flowchart TD
    CODEX["codex.exe app-server"] -- "stdio MCP (unified-computer-use: cua_repl)" --> NODE["cua_node/bin/node.exe (@oai/cua-repl v0.1.8 launch.js)"]
    NODE -- "spawna CUA_REPL_NODE_REPL_PATH (CUA_REPL_ENABLED_SURFACES=browser,computer)" --> REPL["cua_node/bin/node_repl.exe (28.98 MB Persistent JS REPL)"]

    subgraph BrowserSurface["Superfície 'browser' (@oai/browser-desktop v0.1.1 + playwright-core 1.57.0)"]
        LVL["classic-level.node (557 KB LevelDB)"]
        SHARP["sharp-win32-x64-0.35.6.node + libvips-42.dll (19.26 MB)"]
        IAB["In-App Browser Owl (shared-texture.node + browser-use-peer-authorization.node)"]
        EXTB["Browsers Externos CDP (chrome.exe / msedge.exe / brave.exe / vivaldi.exe / opera.exe)"]
    end

    subgraph ComputerSurface["Superfície 'sky' (@oai/sky v0.8.6 + @oai/cua v0.2.9)"]
        PIPE_CUA["Pipe Nativo SKY_CUA_NATIVE_PIPE (Frames 4B-LE JSON-RPC + requestComputerUseApproval)"]
        CUA_WIN["codex-computer-use.exe (1.59 MB: uiautomationcore.dll + d3d11.dll + dwmapi.dll)"]
        CUA_SWF["codex-computer-use-swift.exe (56.67 MB: Swift Win64 Desktop Helper + D3D11/D2D1/User32)"]
    end

    REPL --> LVL
    REPL --> SHARP
    REPL --> IAB
    REPL --> EXTB
    REPL --> PIPE_CUA
    PIPE_CUA -. "ou spawn direto (helper_transport.js)" .-> CUA_WIN
    REPL -- "target: windows_desktop (create_swift_transport.js)" --> CUA_SWF
```

Quando o usuário aciona Computer Use ou Browser Automation (`--deep` / `--cua`), `environment.js` lê `CUA_REPL_ENABLED_SURFACES` (`"browser,computer"`) e carrega dois subsistemas nativos dentro de `node_repl.exe`:

1. **Superfície `browser` (`@oai/browser-desktop/service` `v0.1.1`, bundle `browser-service-core.mjs` de `2,53 MB`):**
   - Carrega via N-API **`classic-level.node`** (`ev_4c0b68da...`, persistência LevelDB de sessões/perfis) e **`sharp-win32-x64-0.35.6.node`** (`ev_b359fadd...`) + **`libvips-42.dll`** (`19,26 MB`) + `libvips-cpp-8.18.8.dll` (redimensionamento, crop e diff visual junto com `pixelmatch 7.1.0` e `jpeg-js 0.4.4`).
   - Controla páginas via `playwright-core 1.57.0` tanto no **In-App Browser** do Electron (autorizado por `browser-use-peer-authorization.node` e capturado via GPU `shared-texture.node`) quanto anexando-se aos perfis existentes de `chrome.exe`, `msedge.exe`, `brave.exe`, `vivaldi.exe` ou `opera.exe`.
2. **Superfície `sky` (`@oai/sky/service` `v0.8.6` + `@oai/cua` `v0.2.9`):**
   - **Modo Pipe Confiável (`SKY_CUA_NATIVE_PIPE=1` em `computer_use_client.js`):** Conecta-se a `SKY_CUA_NATIVE_PIPE_DIRECTORY` trocando frames binários `[uint32_le length][JSON-RPC 2.0 utf8]` (limite de `8 MiB` no envio e `64 MiB` na recepção). Suporta callback bidirecional `requestComputerUseApproval`, que pausa os timeouts em voo e exibe o modal nativo de permissão por aplicativo no Codex Desktop (`createElicitation`).
   - **Helper Win32 por Aplicativo (`codex-computer-use.exe`, `1,59 MB`, `ev_86019a16...`):** Usa **Windows UI Automation** (`uiautomationcore.dll`), Direct3D 11 (`d3d11.dll`), Direct2D (`d2d1.dll`), Desktop Window Manager (`dwmapi.dll`), DPI Shcore (`api-ms-win-shcore-scaling-l1-1-1.dll`) e `user32.dll` (`75` funções) para inspecionar a árvore de acessibilidade, capturar janelas e sintetizar cliques/teclas em aplicativos Win32 isolados.
   - **Helper Full-Desktop em Swift para Windows (`codex-computer-use-swift.exe`, `56,67 MB`, `ev_6be000de...`):** Invocado por `create_swift_transport.js` para o alvo `windows_desktop` (`desktop_client.js` → `desktop_get_screenshot`), empacota o runtime Swift compilado para Windows x64 (`MSVCP140.dll`, `VCRUNTIME140*.dll`, `90` DLLs importadas, `USER32.dll` com `97` funções + `d3d11.dll`/`dwmapi.dll`) para controle global de área de trabalho.

---

## 5. Limitações Epistemológicas e Oportunidades Imediatas para o `REACODEX`

- **Limitações (`E0`):** Os tetos dinâmicos enviados em runtime por `OpenSessionRequest.cell_execution_limits` (`max_heap_size_bytes`) e gates experimentais do Statsig (`@statsig/js-client` em `@oai/sky` e `oai-statsig-rust-client` em `codex.exe`) dependem da configuração efetiva de sessão; toda a topologia de protocolos, imports, schemas JSON, DDL SQLite e código JS de bootstrap acima é `[Observação]` direta nos artefatos distribuídos.
- **Três Evoluções Práticas Habilitadas para o [gpt_launcher.cs](../src/launcher/gpt_launcher.cs) (`v1.8`):**
  1. **Comando `gpt.exe --quota` (0 tokens LLM):** consultar `account/rateLimits/read` via stdio JSON-RPC no `codex.exe app-server` e exibir instantaneamente o percentual consumido das janelas de `5h` (`primary.usedPercent`) e `7 dias` (`secondary.usedPercent`) + horário exato de reset (`resetsAt`) de cada perfil (`conta2`, `conta3`, etc.).
  2. **Cache RAM Zero-Token em `model_instructions.md`:** documentar `store(key, obj)` / `load(key)` (e `as_settled` para chamadas paralelas) dentro de `functions.exec` para reutilizar índices de código/CSS entre turnos sem reenviar JSON no contexto.
  3. **Calibração de Compactação (`body_after_prefix` + `code_mode_prewarm = true`):** habilitar `code_mode_prewarm = true` para eliminar a latência de spawn do `codex-code-mode-host.exe` no Turno 1 mantendo `store`/`load` aquecidos desde o boot da thread.
