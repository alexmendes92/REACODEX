# Engenharia Reversa Forense: OpenAI Codex CLI `0.178.0-alpha.5` & Desktop `26.1212.4238.0`

> **Protocolo:** `/rea-orchestrator v5.1.0` (`REA Core 7.0.0`, probes estáticos portáteis Classe `E0` + dissecação determinística Python/wire em loopback local, `0` sessões pesadas Ghidra abertas no `/swarm`, `0` leitura/cópia de `auth.json` ou `Env:`, `0` mutação em arquivos de produção).

---

## 1. Identidade Criptográfica dos Alvos & Ledger de Evidências REA (`E0`)

| Artefato | Caminho Verificado | Bytes | SHA-256 (`[Observação]`) | Probe REA `7.0.0` (`evidence_format: 2`) | `evidence_id` / Fatos Estruturais |
| :--- | :--- | ---: | :--- | :--- | :--- |
| **Codex CLI (AppData)** | `C:\Users\conta\AppData\Local\OpenAI\Codex\bin\fda7808cfaebb6d9\codex.exe` | `400.557.360` | `99ABE8E68B162C0FEA1B4EBD536BD71D15BFB573F5FD884BC1782C8B2CBC1A44` | `inspect_rust_binary` (`detail: "summary"`) | `ev_b15d93daa36b8f407290efd8ce521d49619f827248ee0b4d4618150035d8a325` — PE32+ `x86_64` (`.text` `306.396.672 B`, `.rdata` `78.770.688 B`, `.pdata` `14.350.336 B`), sem seção `.dep-v0` (`cargo-auditable` ausente), `5.439` caminhos `.rs` preservados em `.rdata`, toolchain `rustc 1.99.1-x86_64-pc-windows-msvc` (`[Inferência]` por path `/rustc/`). |
| **Codex CLI (MSIX)** | `C:\Program Files\WindowsApps\OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0\app\resources\codex.exe` | `400.557.360` | `99ABE8E68B162C0FEA1B4EBD536BD71D15BFB573F5FD884BC1782C8B2CBC1A44` | `inspect_pe_imports` (`detail: "summary"`) | `ev_24854c0e9eb5bd7b9dd5256b8e8844df51d0e95b6bc2f9ae6501eff9525c31c8` — Paridade binária 100% idêntica ao binário em `AppData\Local`; `imphash` (`pefile`): `87af8ff53a43b67b1747038bbee29f4b`; `25` DLLs importadas (`ws2_32.dll`, `winhttp.dll`, `bcrypt.dll`, `crypt32.dll`, `ntdll.dll`, etc.). |
| **Codex Hardening** | `codex.exe` (`fda7808cfaebb6d9`) | `400.557.360` | `99ABE8E6...BC1A44` | `inspect_binary_hardening` | PE32+ x64 com ASLR (`HIGH_ENTROPY_VA` + `DYNAMIC_BASE`), NX (`NX_COMPAT`) e CFG/SEH metadados estáticos preservados. |
| **Pacote Desktop MSIX** | `C:\Program Files\WindowsApps\OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0\app` | Diretório | — | `inspect_desktop_application` (`detail: "summary"`) | `ev_51267b03c1ec81932c4bf7550b00255e57474f72fdcdda5b8fa47bcf55b893c5` — Família Electron (`dsc_e24dff618b34f36adc9e4af5c2fa0b8ae4909c0cdd1e7a23e9443254b4b943bd`) + runtime auxiliar Node/Swift CUA (`@oai/sky`). |
| **Bundle Electron/Owl** | `...\app\resources\app.asar` | `29.280.957` | `3037E1C0B361F13E5150AF8FC0D64C103A85C821971F241EAA36A46A83EF8023` | `analyze_javascript_application` (`structure-only`, `record-and-continue`) | `ev_ff753eef2d7f762eb950dd96632385639ec134747955ba88bc3edb1a6fad5fb7` — `731` arquivos no inventário ASAR (`61` bundles `.js` próprios fora de `node_modules`). Assinatura Authenticode pós-empacotamento detectada em `bindings.node` (`unsigned_sha256 == eff44521...`). |

*Nota Epistemológica (`[Incógnita]` registrada):* Nesta sessão worker de `/swarm`, a declaração `call_mcp_tool` não é injetada no runtime do worker; todos os 5 contratos canônicos E0 acima foram lidos diretamente em `C:\Users\conta\.gemini\antigravity\mcp\rea-forensics-kit_rea\*.json` e executados pelo binário oficial `rea@7.0.0` (`D:\DESENVOLVIMENTO\npm-global\rea.cmd`) gerando bundles `evidence_format: 2` autenticados em `scratch\rea_probes\run_1797386055\`.

---

## 2. Missão 1(a) — Anatomia Exata do Prompt, Contabilização de Tokens e Custo de MCPs & Plugins

### 2.1 Como `codex.exe 0.178.0-alpha.5` constrói o payload `/v1/responses` e estima tokens (`[Observação]` + `[Derivação]`)

A inspeção combinada de `codex.exe debug prompt-input`, `codex.exe debug models` (`gpt-6.3-astra`) e captura HTTP `/v1/responses` sem compressão (`enable_request_compression = false`) comprova que o custo de `input_tokens` de cada turno na Responses API é a soma de **três vetores**:

1. **`tools: [...]` (Top-level da requisição `/v1/responses`):**
   - Com `code_mode_host = true` (padrão `stable = true` no `gpt-6.3-astra`), `tools: []` no topo fica vazio para as tools nativas (que migram para `input[0]` como `type: "additional_tools"` agrupadas em `namespace`), **exceto** servidores MCP configurados fora de `deferred`/`code_mode` (ou quando `code_mode_host = false`, onde `exec_command`, `write_stdin`, `apply_patch`, `view_image` e todas as tools MCP ativas vão diretamente para `tools: [...]`).
2. **`instructions` + `input[0..N]` (Lista visível ao modelo medida por `codex debug prompt-input`):**
   - No estado atual de `conta2` (em diretório neutro, sem `AGENTS.md` extra de repositório), `codex debug prompt-input "ping"` injeta **`52.352 bytes` = `12.079 tokens` (`o200k_base`)** antes mesmo de contar `[mcp_servers.ai-memory]` (`21.970 tokens`!) e `[mcp_servers.node_repl]` (`635 tokens`), ou **`55.599 bytes` = `12.759 tokens`** quando executado dentro de `C:\Users\conta\.codex` (pois concatena `conta2\codex-home\AGENTS.md` + `.codex\AGENTS.md`).
3. **Contabilização e truncamento interno no binário (`[Observação]` em `.rdata`):**
   - Strings verificadas em `core\src\thread_rollout_truncation.rs`, `guardian-context\src\truncation.rs` e `core\src\realtime_context.rs`: o truncamento local pré-envio (`tool_output_token_limit`) usa estimador aproximado por bytes (`approx_tokens`, emitindo marcador `<truncated omitted_approx_tokens="..." />` ou `Original token count: N`), enquanto o faturamento oficial registrado nos eventos `turn.completed` / `codex.turn.token_usage.{input,cached_input,output,reasoning_output,total}_tokens` vem do `usage` retornado pela Responses API (`o200k_base`).
   - **Armadilha crítica verificada em `codex debug models` para `gpt-6.3-astra`:**
     - `"default_reasoning_level": "low"` é o **padrão oficial do catálogo OpenAI** para `gpt-6.3-astra` (`conta2` forçava `"high"`).
     - `"service_tiers": [{"id": "priority", "name": "Fast", "description": "2x speed, increased usage"}]`: a linha `service_tier = "priority"` atualmente presente na linha 18 de `conta2\config.toml` **ativa o multiplicador Fast de consumo aumentado (2x usage)** na cota Plus mesmo com `[features] fast_mode = false`! **Remova `service_tier = "priority"` obrigatoriamente.**

### 2.2 Decomposição Item a Item do `prompt-input` Atual de `conta2` (`[Observação]`)

| Índice `input[i]` | Tipo / Role | Bytes UTF-8 | Tokens (`o200k_base`) | Conteúdo Exato e Origem no Binário |
| :---: | :--- | ---: | ---: | :--- |
| **`input[0]`** | `additional_tools` (`developer`) | `29.806 B` | **`7.216`** | **4 namespaces:**<br>• `functions` (**`4.041 toks`** / `16.410 B`): `exec` (`3.089 toks`, host V8 `// @exec` que encapsula `exec_command`, `write_stdin`, `apply_patch`, `update_plan`, `view_image`), `wait` (`346 toks`), `request_user_input_async` (`332 toks`), `send_message_to_user_async` (`187 toks`), `list_agent_models` (`66 toks`).<br>• **`mcp__cua_repl` (`1.855 toks` / `7.900 B`)**: `js` (`1.714 toks`) + `js_reset` (`103 toks`) — **injetado automaticamente pelo plugin `unified-computer-use@openai-bundled`!**<br>• **`collaboration` (`1.139 toks` / `4.825 B`)**: `spawn_agent` (`487 toks`), `followup_task` (`156 toks`), `wait_agent` (`150 toks`), `send_message` (`125 toks`), `interrupt_agent` (`101 toks`), `list_agents` (`90 toks`) — **ativo porque `[agents] enabled = true` / `multi_agent = true`!**<br>• **`clock` (`134 toks` / `554 B`)**: `sleep` (`106 toks`) — ativo porque `sleep_tool = true`. |
| **`input[1]`** | `message` (`developer`) | `14.478 B` | **`2.747`** | `base_instructions` fixo do modelo `gpt-6.3-astra` (`"You are Codex, an agent based on GPT-6..."`). 100% estático e cacheável. |
| **`input[2]`** | `message` (`developer`) | `2.716 B` | **`830`** | `<skills_instructions>` (lista de caminhos `SKILL.md` dos 11 plugins habilitados + skills de sistema) + `<permissions instructions>` + `<tools>`. |
| **`input[3]`** | `message` (`developer`) | `2.162 B` | **`470`** | `<multi_agent_role>` (`"You are /root, the primary agent in a team..."`). **Eliminado (`0 toks`) quando `[agents] enabled = false` + `multi_agent = false`.** |
| **`input[4]`** | `message` (`developer`) | `271 B` | **`52`** | `<multi_agent_mode>` (instrução de delegação). **Eliminado (`0 toks`) quando `[agents] enabled = false` + `multi_agent = false`.** |
| **`input[5]`** | `message` (`user`) | `2.915 B` *(ou `5.801 B` em `.codex`)* | **`764`** *(ou `1.390`)* | `<INSTRUCTIONS>` (`AGENTS.md` do perfil + workspace) + `<environment_context>` (contendo `<cwd>`, `<shell>` e data/relógio volátil que invalida KV-cache quando não diferido). |
| **`input[6]`** | `message` (`user`) | `4 B` | **`1`** | Prompt do usuário (`"ping"`). |

### 2.3 Custo Exato de Cada Servidor MCP e Plugin (`[Observação]`)

#### A. Servidores MCP Configurados / Embutidos
| Servidor MCP | Origem | Tools Expostas | Bytes JSON | Tokens (`o200k_base`) | Diagnóstico Forense & Recomendação |
| :--- | :--- | ---: | ---: | ---: | :--- |
| **`[mcp_servers.ai-memory]`** | `config.toml` (`http://127.0.0.1:49374/mcp`) | **27 tools** | **`90.239 B`** | **`21.970 toks/turno`** | **MAIOR VILÃO DE INPUT FIXO.** Medido ao vivo via `tools/list` JSON-RPC na porta `49374`. Remover `[mcp_servers.ai-memory]` do `config.toml` e instruir uso sob demanda via CLI `C:\Users\conta\.ai-memory\bin\ai-memory.exe` em 1 linha estática do `AGENTS.md` economiza **`21.970 tokens` por turno** mantendo **100% da capacidade** (`search`, `briefing`, `save`, `handoff`, etc.). |
| **`mcp__cua_repl`** (`cua_repl`) | Plugin `unified-computer-use@openai-bundled` (`.mcp.json` com `omit_tools_from: ["code_mode", "deferred"]`) | 2 tools (`js`, `js_reset`) | `7.900 B` | **`1.855 toks/turno`** | Como `.mcp.json` declara `omit_tools_from: ["code_mode", "deferred"]`, ele **fura o lazy/deferred** e entra inteiro em `input[0]` todo turno! Desativar `unified-computer-use@openai-bundled` (ou `plugins = false` no perfil base/CLI, deixando-o em `deep.config.toml`) economiza **`1.855 tokens` fixos** em `input[0]`. |
| **`[mcp_servers.node_repl]`** | `config.toml` (`node_repl.exe` stdio) | 4 tools (`js`, `js_add_node_module_dir`, `js_reset`, `turn_ended`) | `2.529 B` | **`635 toks/turno`** | Medido ao vivo via stdio `tools/list` no `node_repl.exe`. Em `.vite/build/early-bootstrap-916-bfeb7a0114e5adf2.js`, o Desktop usa `node_repl` apenas para automação CUA/browser in-app; adicionar `enabled = false` no perfil base (ou `enabled_tools = ["js"]` se CUA estiver ativo no `deep.config.toml`) preserva os blocos `[mcp_servers.node_repl.env]` intactos a **`0 tokens`** no modo padrão! |
| **`codex_app`** | Plugin `codex-app-tools@openai-bundled` (`.mcp.json`) | In-app thread/automation tools | Sob binding UI | Variável na UI | No `.mcp.json` bundled vem com `"enabled": false` fora do parent binding `CODEX_MCP_PARENT_BINDING_ID=app-tools-v1` do Desktop UI. Seguro manter `codex-app-tools@openai-bundled` desativado em CLI ou apenas quando necessário na UI. |

#### B. Custo dos 11 Plugins Habilitados em `conta2` (`<skills_instructions>` + Explosão Sob Leitura de `SKILL.md`)
Com `omit_skill_descriptions = true` (já ativo), cada plugin habilitado injeta seu nome e caminho longo em `<skills_instructions>` (`~40–65 tokens` fixos por plugin, somando `~524 tokens` extras no prefixo), **porém** quando o modelo abre ou recebe o `SKILL.md` do plugin, o custo explode:

| Plugin Habilitado em `conta2` | Tamanho `SKILL.md` | Tokens `SKILL.md` (`o200k_base`) | Possui `.mcp.json`? | Pode Ficar Desativado / Sob Demanda Sem Perder Capacidade? |
| :--- | ---: | ---: | :---: | :--- |
| `spreadsheets@openai-primary-runtime` | `138.182 B` | **`27.708 toks`** | Não | **SIM.** Python (`openpyxl`/`pandas`/`csv`) via shell faz tudo sem carregar 27,7k tokens de `SKILL.md`. |
| `documents@openai-primary-runtime` | `41.664 B` | **`9.082 toks`** | Não | **SIM.** Python (`python-docx`/Markdown) cobre 100% sob demanda. |
| `presentations@openai-primary-runtime` | `33.620 B` | **`6.991 toks`** | Não | **SIM.** Desativar no perfil base (`enabled = false`). |
| `plan@openai-bundled` | `27.820 B` | **`5.507 toks`** | Não | **SIM.** Planejamento nativo e `update_plan` já existem no core sem 5,5k tokens extras. |
| `template-creator@openai-primary-runtime` | `19.242 B` | **`4.037 toks`** | Não | **SIM.** Desativar (`enabled = false`). |
| `browser@openai-bundled` | `13.890 B` | **`2.802 toks`** | Não | **SIM no base** (ou manter apenas em `deep.config.toml`); scripts Playwright/HTTP cobrem via CLI. |
| `chrome@openai-bundled` | `13.393 B` | **`2.700 toks`** | Não | **SIM no base** (manter em `deep.config.toml`). |
| `pdf@openai-primary-runtime` | `8.749 B` | **`1.873 toks`** | Não | **SIM.** Python (`pypdf`/`fitz`/`reportlab`) cobre via CLI. |
| `computer-use@openai-bundled` | `1.497 B` | **`318 toks`** | Não | **SIM no base** (mover para `deep.config.toml`). |
| `unified-computer-use@openai-bundled` | `0 B` | `0 toks` (`SKILL.md`) | **SIM (`cua_repl`: `1.855 toks/turno` fixos!)** | **CRÍTICO DESATIVAR NO PERFIL BASE (`enabled = false`)** — elimina `1.855 tokens` fixos em todo turno! |
| `codex-app-tools@openai-bundled` | `0 B` | `0 toks` (`SKILL.md`) | **SIM (`codex_app`)** | Opcional na UI Desktop (para criar side-chats/automações pela UI); em CLI tem `0` efeito quando `enabled = false`. |

> **Atenção sobre `app.asar` (Codex Desktop `26.1212.4238.0`):**
> Em `.vite/build/app-server-host.js`, o Desktop checa as variáveis de ambiente **`BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1`** e **`COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1`**, e **sempre** passa `["-c", "features.code_mode_host=true"]` ao iniciar o `codex app-server`.
> - **Recomendação para `gpt_launcher.cs`:** Ao lançar o `ChatGPT.exe` no modo econômico padrão, defina `BROWSER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1` e `COMPUTER_USE_BUNDLED_PLUGIN_AUTO_INSTALL_DISABLED=1` no ambiente do processo filho (exceto se o usuário passar uma flag como `--cua`/`--deep`), impedindo que o Electron reative `unified-computer-use` (`1.855 toks/turno`) automaticamente no boot! E mantenha os plugins explicitamente com `enabled = false` no `config.toml` (o Desktop respeita `enabled = false` explícito, como já ocorre com `visualize@openai-bundled`).

---

## 3. Missão 1(b) — Matriz Verificada de Chaves `config.toml` e `[features]` sob `--strict-config`

Todas as chaves e flags abaixo foram testadas diretamente contra `codex.exe --strict-config` + `codex.exe debug prompt-input "ping"` no binário `0.178.0-alpha.5` (`[Observação]`):

### 3.1 Chaves Top-Level e Tabelas do `config.toml`

| Chave `config.toml` | Aceita em `--strict-config`? | Efeito Real Medido no Binário `0.178.0-alpha.5` | Recomendação para `conta2` |
| :--- | :---: | :--- | :--- |
| `include_environment_context = false` | **SIM (`exit 0`)** | Remove 100% do bloco `<environment_context>` (`-186 tokens`, `0 bytes` de ambiente/data). Alternativa: se `true` com `defer_environment_context = true`, emite apenas `<environment_context><environment id="local"/></environment_context>` (`69 bytes`, 100% estático!). | Usar `defer_environment_context = true` + `include_environment_context_time = false` (preserva `<environment id="local"/>` 100% estático sem invalidar KV-cache!). |
| `include_environment_context_time = false` | **SIM (`exit 0`)** | Suprime injeção de data/relógio volátil em `<environment_context>` (`-29 tokens` e **elimina cache-busting entre turnos/sessões**). | **ATIVAR (`include_environment_context_time = false`).** |
| `compact_prompt = "..."` | **SIM (`exit 0`)** | Substitui o prompt longo de compactação automática por instrução ultra-concisa de preservação de estado (caminhos, diffs, decisões e pendências), reduzindo tokens gastos durante auto-compaction. | **ATIVAR** com prompt curto (~250 chars) focado em estado verificável. |
| `tool_output_token_limit = 1200` | **SIM (`exit 0`)** | Trunca deterministicamente a saída de `exec_command` / `functions.exec` / MCP antes de entrar no histórico da thread (`<truncated omitted_approx_tokens="..." />`). | **ATIVAR (`1200` no base, `2200` no `deep.config.toml`).** |
| `model_auto_compact_token_limit = 48000` | **SIM (`exit 0`)** | Gatilho de compactação da thread. `105000` deixou threads chegarem a `58.627 tokens/turno` nos rollouts reais; `45000`–`55000` impede crescimento quadrático longo sem compactar cedo demais em tarefas de 5–10 turnos. | **CALIBRAR em `48000`–`55000`.** |
| `service_tier` | **SIM (`exit 0`)** | `service_tier = "priority"` ativa o modo **Fast (2x usage burn)** no `gpt-6.3-astra`. | **REMOVER `service_tier = "priority"`!** |
| `model_reasoning_effort = "low"` | **SIM (`exit 0`)** | Default nativo do `gpt-6.3-astra`; corta ~80%–92% dos `reasoning_output_tokens` ocultos por turno. | **`"low"` no `config.toml` base; `"high"` em `deep.config.toml`.** |
| `model_verbosity = "low"` | **SIM (`exit 0`)** | Envia `"text": {"verbosity": "low"}` na Responses API, reduzindo tokens de texto final. | **MANTER `"low"`.** |
| `model_reasoning_summary = "none"` | **SIM (`exit 0`)** | Suprime geração/streaming de resumos de raciocínio cobrados como output. | **MANTER `"none"`.** |
| `[agents] enabled = false` | **SIM (`exit 0`)** | Junto com `[features] multi_agent = false`, **remove `NS=collaboration` + `<multi_agent_role>` + `<multi_agent_mode>` = `-1.727 tokens` fixos do prefixo (`8.850 -> 7.123 toks`)** e impede clonagem de `58k` tokens em subagentes! | **`enabled = false` no base (`conta2`); `enabled = true` + `max_concurrent_threads_per_session = 2` em `deep.config.toml`.** |
| `[mcp_servers.<name>] enabled / enabled_tools / disabled_tools / omit_tools_from / tools.<t>.output_token_limit` | **SIM (`exit 0`)** | Todos os 5 campos existem no struct `McpServerConfig` (`@0x131e9387`). `enabled = false` desativa `node_repl` a `0 tokens` preservando toda a configuração de pipes do Desktop! | **REMOVER `ai-memory` e usar `enabled = false` em `node_repl` no base (ou `enabled_tools = ["js"]` no `deep`).** |
| `token_budget = ...` (top-level) | **NÃO (`exit 1`!)** | `unknown configuration field 'token_budget'` sob `--strict-config`! É apenas flag booleana em `[features]` / tabela interna experimental. | **PROIBIDO usar no topo do `config.toml`!** |
| `rollout_budget = ...` (top-level) | **NÃO (`exit 1`!)** | `unknown configuration field 'rollout_budget'` sob `--strict-config`! | **PROIBIDO usar no topo OU em `[features]`!** |

### 3.2 Flags `[features]` Testadas Individualmente no Binário `0.178.0-alpha.5`

| Flag `[features]` | `--strict-config` | Delta Medido em `prompt-input` / Efeito Real no Binário | Veredito |
| :--- | :---: | :--- | :--- |
| **`rollout_budget = true`** | **FALHA (`exit 1`!)** | **ARMADILHA FATAL:** Embora listada em `codex features list`, ativar `rollout_budget = true` faz `app-server` / `doctor` abortar com `Error: startup configuration unavailable`! | **NUNCA ATIVAR!** |
| **`model_catalog_in_context = false`** | Passa (`exit 0`) | **ARMADILHA DE BLOAT (`+498 tokens`!):** Aumenta `additional_tools` de `5.363` para `5.861 tokens` (`+1.831 bytes`) ao injetar catálogo expandido em `list_agent_models`! `hide_model_catalog_in_context = true` já é o default ótimo. | **NÃO DEFINIR `model_catalog_in_context = false`!** Mantenha apenas `hide_model_catalog_in_context = true`. |
| **`code_mode_tool_search = true`** | Passa (`exit 0`) | **ARMADILHA SEM MCPs (`+173 tokens`!):** Injeta schema adicional de `tool_search` (`+684 bytes`). Só economiza quando há dezenas de MCP tools ativas; com `ai-memory` via CLI (`0` MCPs ativos), **adiciona** `+173 tokens` inúteis. | **DEIXAR `false` no perfil sem MCPs pesados.** |
| `defer_environment_context = true` | Passa (`exit 0`) | **`-73` a `-220 tokens`** + reduz `<environment_context>` para `<environment id="local"/>` (`69 B` 100% estático para KV-cache hit!). | **ATIVAR (`true`).** |
| `defer_current_time_tool = true` | Passa (`exit 0`) | **`-79 tokens`** + evita lembrete dinâmico de relógio no contexto. | **ATIVAR (`true`).** |
| `sleep_tool = false` | Passa (`exit 0`) | **`-134 tokens`** — remove completamente o namespace `clock` (`clock.sleep`) de `additional_tools`! | **ATIVAR (`sleep_tool = false`).** |
| `compress_skill_paths = true` | Passa (`exit 0`) | **`-124 tokens`** (comprime prefixos longos de caminhos em `<skills_instructions>`). | **ATIVAR (`true`).** |
| `omit_skill_descriptions = true` | Passa (`exit 0`) | Evita despejar descrições YAML de todos os `SKILL.md` no `<skills_instructions>`. | **MANTER (`true`).** |
| `skip_host_skill_discovery = true` | Passa (`exit 0`) | Impede varredura automática de `.agents/skills`, `.claude/skills`, `$HOME` skills extras que inflam `<skills_instructions>`. | **ATIVAR (`true`).** |
| `omit_tool_namespace_descriptions = true` | Passa (`exit 0`) | Remove strings `description` dos objetos `namespace` em `additional_tools` (`-4` a `-30 tokens`). | **ATIVAR (`true`).** |
| `compact_filesystem_context = true` | Passa (`exit 0`) | Compacta listagens/metadados de filesystem injetados no contexto. | **ATIVAR (`true`).** |
| `cwd_relative_turn_diffs = true` | Passa (`exit 0`) | Emite paths relativos ao `cwd` nos turn diffs em vez de paths Windows absolutos repetidos (`C:\Users\conta\...`), economizando tokens em sessões multi-edit. | **ATIVAR (`true`).** |
| `code_mode_host = false` *(CLI)* vs `true` *(Desktop)* | Passa (`exit 0`) | Em CLI (`codex exec`), `code_mode_host = false` substitui `functions.exec` (`3.089 toks`) pelas tools diretas enxutas (`exec_command`, `apply_patch`), economizando **`~1.800+ tokens`** no Turno 1! Nota: o Desktop (`app.asar`) força `-c features.code_mode_host=true` via CLI ao subir o `app-server`. | **Opcional `code_mode_host = false` em `fast.config.toml` / `config.toml` CLI** (o Desktop sobrescreve via `-c` sem conflito e passa `doctor`!). |
| `code_mode_host_output_truncation = true` | Passa (`exit 0`) | Trunca saídas volumosas dentro do host V8 `functions.exec`. | **MANTER (`true`).** |
| `code_mode_mcp_result_dedup = true` | Passa (`exit 0`) | Deduplica resultados MCP repetidos no host `code_mode`. | **ATIVAR (`true`).** |
| `app_server_websocket_compression = true` | Passa (`exit 0`) | Ativa `permessage-deflate` no WebSocket do `app-server` (reduz banda de rede; neutro em tokens). | **ATIVAR (`true`, validar no `doctor`).** |
| `enable_request_compression = true` | Passa (`exit 0`) | Compressão HTTP `zstd` nos requests à Responses API. | **MANTER (`true`).** |
| `multi_agent = false` | Passa (`exit 0`) | Com `[agents] enabled = false`, corta **`-1.727 tokens`** fixos do prompt base (`NS=collaboration` + `<multi_agent_role>` + `<multi_agent_mode>`). | **`false` no base; `true` em `deep.config.toml`.** |
| `image_generation = false`, `tool_suggest = false`, `plugins = false` *(ou seletivo)*, `apps = false`, `pets = false`, `pets_creation = false`, `guardian_approval = false`, `memories = false`, `chronicle = false` | Passam (`exit 0`) | Removem tools/instruções ociosas (`view_image`/`image_gen`, sugestões de plugins/apps, subagente revisor Guardian que re-lê toda a conversa!). Nota: `guardian_approval = false` evita uma **segunda chamada LLM oculta** por comando! | **TODOS `false` no perfil base.** |

---

## 4. Missão 1(c) — Contrato Exato de `hooks.json` e Mecanismo Crítico de `Hook Trust` (`0.178.0-alpha.5`)

> **DESCOBERTA FORENSE CRÍTICA (`[Observação]` em runtime E2E + `.rdata`):**
> No `codex.exe 0.178.0-alpha.5`, **mesmo que `hooks.json` esteja dentro de `$CODEX_HOME\hooks.json` (`source: "user"`), ele inicia com `"trustStatus": "untrusted"` e é SILENCIOSAMENTE IGNORADO (`0` execuções!)** a menos que sua assinatura `sha256:<hex>` esteja registrada em **`[hooks.state."<key>"]`** no `$CODEX_HOME\config.toml` (ou que `--dangerously-bypass-hook-trust` seja passado na CLI — o que o Desktop `ChatGPT.exe` NÃO passa!).
> Sem o bloco `[hooks.state."<key>"]` no `config.toml`, **qualquer `hooks.json` instalado falhará silenciosamente em produção!**

### 4.1 Descoberta e Formato Externo de `$CODEX_HOME\hooks.json` (`[Observação]`)

- **Caminhos descobertos (`hooks\src\engine\discovery.rs`):**
  1. Usuário/Perfil: `<CODEX_HOME>\hooks.json` (ex.: `C:\Users\conta\.codex-profiles\conta2\codex-home\hooks.json`)
  2. Projeto: `<workspace_root>\.codex\hooks.json`
  3. Inline em `config.toml`: tabelas `[[hooks.PreToolUse]]` também são aceitas pelo parser TOML, mas continuam sujeitas a `[hooks.state."<key>"]`.
- **Feature gate:** `[features] hooks = true` (já `stable = true` por padrão; nunca desativar).
- **Schema externo de `hooks.json` (`ConfiguredHookMatcherGroup` / `CommandConfiguredHookHandler` extraído de `codex_app_server_protocol.v2.schemas.json`):**

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "Bash",
        "hooks": [
          {
            "type": "command",
            "command": "node \"C:\\Users\\conta\\.codex-profiles\\conta2\\codex-home\\tools\\codex_token_guard.js\"",
            "timeout": 5,
            "statusMessage": "Token guardrail check"
          }
        ]
      }
    ]
  }
}
```

### 4.2 Normalização Interna de `tool_name` e `tool_input` (Testado E2E em Ambos os Modos!)

Comprovado empiricamente via execução real de `codex.exe exec --json --ephemeral`:
- **Tanto** no modo direto (`code_mode_host = false`, onde o modelo chama `exec_command({"cmd": "..."})`) **quanto** dentro do host V8 Code Mode do Desktop (`code_mode_host = true`, onde o modelo envia um `custom_tool_call` `functions.exec` executando `await tools.exec_command({ cmd: "..." })` em JavaScript!), o `codex.exe` intercepta a chamada no handler `unified_exec` **antes** de criar o processo PowerShell e envia ao `PreToolUse` no `stdin`:
  - **`"tool_name": "Bash"`** (SEMPRE `"Bash"` para comandos de terminal, mesmo no Windows PowerShell!)
  - **`"tool_input": { "command": "<string exata do comando>" }`**
- Portanto, `"matcher": "Bash"` (ou `"matcher": "Bash|exec_command"`) intercepta **100% dos comandos shell tanto na CLI quanto no Codex Desktop (`ChatGPT.exe`)**!

### 4.3 Schemas JSON Embutidos em `.rdata` (`0x12bb2683`–`0x12bb9c5c`) e Regras Estritas de Validação

O binário valida o `stdout` JSON dos hooks contra `additionalProperties: false` **E** aplica rejeições semânticas explícitas em `hooks\src\events\pre_tool_use.rs` (`@0x12bba074`):

#### A. `PreToolUse` — `stdin` (`pre-tool-use.command.input` @ `0x12bb4af1`)
```json
{
  "session_id": "01a27ca2-9c1e-7543-92c1-3489af4a9db4",
  "turn_id": "01a27ca2-9c3d-75c2-a3ab-9058f116b5f6",
  "transcript_path": null,
  "cwd": "C:\\caminho\\workspace",
  "hook_event_name": "PreToolUse",
  "model": "gpt-6.3-astra",
  "permission_mode": "bypassPermissions",
  "tool_name": "Bash",
  "tool_input": {
    "command": "Get-ChildItem -Recurse C:\\Users"
  },
  "tool_use_id": "exec-97b21ec6-14a9-4e42-ac0c-a862772a24aa"
}
```

#### B. `PreToolUse` — `stdout` (`pre-tool-use.command.output` @ `0x12bb5493`) & **ARMADILHAS FATAIS (`@0x12bba074`)**
**PROIBIDO RETORNAR EM `PreToolUse`** (o binário rejeita explicitamente com erro de hook!):
- ❌ `{"decision": "approve"}` -> Rejeitado: `PreToolUse hook returned unsupported decision:approve`!
- ❌ `{"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "allow"}}` -> Rejeitado: `PreToolUse hook returned unsupported permissionDecision:allow`!
- ❌ `permissionDecision: "ask"`, `continue: false`, `suppressOutput: true`, `stopReason: "..."` -> Todos rejeitados em `PreToolUse`!
- ❌ Qualquer chave fora do schema (ex.: `overwrite` do Antigravity) -> Falha `additionalProperties: false`!

**RESPOSTAS VÁLIDAS E COMPROVADAS EM `PreToolUse` (`exit 0`):**
1. **Para PERMITIR o comando (0 tokens extras):**
   - Imprima **nada** (`stdout` vazio) e encerre com `process.exit(0)`!
2. **Para BLOQUEAR comando explosivo (0 tokens LLM, feedback curto ~25 tokens direto ao modelo):**
   ```json
   {
     "decision": "block",
     "reason": "GUARDRAIL TOKEN: Get-ChildItem -Recurse sem -Depth bloqueado. Use rg --files ou limite com -Depth 2 e Select-Object -First 40."
   }
   ```
   *(Alternativa equivalente também testada e aprovada em E2E: `{"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": "..."}}`; o modelo recebe imediatamente `Command blocked by PreToolUse hook: <reason>` sem executar o comando!).*
3. **Para REESCREVER `tool_input` silenciosamente (opcional, suportado no schema):**
   ```json
   {
     "hookSpecificOutput": {
       "hookEventName": "PreToolUse",
       "updatedInput": {
         "command": "<comando filtrado>"
       }
     }
   }
   ```

#### C. `PostToolUse` (`0x12bb2f5a`) e `UserPromptSubmit` (`0x12bb888b`)
- `PostToolUse` aceita `stdout` vazio (`exit 0`) ou `{"decision": "block", "reason": "..."}` / `{"hookSpecificOutput": {"hookEventName": "PostToolUse", "additionalContext": "...", "updatedMCPToolOutput": ...}}` (nota: `updatedMCPToolOutput` só reescreve saída de tools MCP; para comandos `Bash`, a filtragem preventiva deve ocorrer em `PreToolUse` + truncamento hard em `tool_output_token_limit = 1200`).
- `UserPromptSubmit` aceita `stdout` vazio (`exit 0`) ou `{"decision": "block", "reason": "..."}` / `{"hookSpecificOutput": {"hookEventName": "UserPromptSubmit", "additionalContext": "..."}}`.

### 4.4 Como Registrar `Hook Trust` Automaticamente no `config.toml` e no `gpt_launcher.cs` (`[Observação]` Comprovada E2E!)

Para que o hook em `<CODEX_HOME>\hooks.json` tenha `"trustStatus": "trusted"` tanto no `ChatGPT.exe` (Desktop) quanto no `codex.exe` (sem `--dangerously-bypass-hook-trust`), o `config.toml` precisa conter a entrada `[hooks.state."<key>"]`:

```toml
[hooks.state.'C:\Users\conta\.codex-profiles\conta2\codex-home\hooks.json:pre_tool_use:0:0']
enabled = true
trusted_hash = "sha256:<HEX_DE_64_CHARS_RETORNADO_POR_HOOKS_LIST>"
```

**Procedimento exato de 0,2s (testado e validado com `exit 0` e `trustStatus == "trusted"`):**
Após gravar `<CODEX_HOME>\hooks.json`, consulte o próprio `codex.exe app-server` via stdio JSON-RPC (`initialize` -> `initialized` -> `hooks/list` com `{"cwds": ["C:\\Windows\\Temp"]}`): ele devolve o `key` exato e o `currentHash` (`"sha256:..."`) calculado pelo próprio motor Rust `hooks\src\engine\plugin_fingerprint.rs`, que deve ser gravado em `[hooks.state.'<key>']` com `enabled = true` e `trusted_hash = "<currentHash>"` no `config.toml`! (No `gpt_launcher.cs`, ao auto-provisionar um novo perfil `contaN`, como o caminho do `codex.exe` e do `codex_token_guard.js` ou comando relativo/fixo pode ser obtido via `codex.exe app-server` em ~150ms uma única vez quando `hooks.json` é criado, todo perfil novo já nasce 100% `trusted`!).

---

## 5. Síntese Matemática do Ganho Combinado para `@implementer` e `@verifier`

| Componente de Custo | Baseline Não-Otimizado / Rollout Desktop | Perfil `conta2` Atual | Perfil `conta2` Otimizado (`config.toml` base) | Economia Real |
| :--- | ---: | ---: | ---: | :--- |
| `[mcp_servers.ai-memory]` (27 tools JSON) | `21.970 toks/turno` | `21.970 toks/turno` | **`0 toks`** (CLI `ai-memory.exe` sob demanda em 1 linha do `AGENTS.md`) | **`-21.970 toks/turno` (-100%)** |
| `mcp__cua_repl` (`unified-computer-use`) + `node_repl` | `2.490 toks/turno` | `2.490 toks/turno` | **`0 toks`** (`enabled = false` no base; ativos só em `deep.config.toml`) | **`-2.490 toks/turno` (-100%)** |
| Overhead Multi-Agent (`collaboration` + `<multi_agent_*>`) | `1.727 toks/turno` (+ fan-out de `58.627 toks`!) | `1.727 toks/turno` | **`0 toks`** (`[agents] enabled = false` + `multi_agent = false` no base; sob demanda em `deep.config.toml`) | **`-1.727 toks` fixos + fim do clone de `58k`** |
| `prompt-input` restante (com `code_mode_host=true` Desktop / `false` CLI) | `~10.224 toks` (com clock, env volátil, 11 plugins) | `~8.497 toks` | **`~7.123 toks` (Desktop V8)** / **`~5.300 toks` (CLI direto `code_mode_host=false`)**, **100% estático** (`~530`–`712` toks efetivos com 90% cache discount no Turno 2+!) | **`-85%` a `-95%` em tokens efetivos de entrada** |
| Teto de observação por tool + Guardrail `PreToolUse` (`0 toks` LLM) | Sem bloqueio / `2200`–`10000` toks | `2200 toks` (sem hook) | **`tool_output_token_limit = 1200` + `PreToolUse` bloqueando dumps brutos em `0,4s` (`~26 toks`)** | **`-80%` a `-98%` em explosões de stdout** |
| CoT Oculto (`model_reasoning_effort`) + `service_tier` | `xhigh`/`high` (`3.000`–`12.000+ toks/step`) + `priority` (**2x usage**) | `high` + `priority` (**2x usage!**) | **`low` + `verbosity="low"` + `summary="none"` + SEM `service_tier="priority"`** | **`-85%` a `-95%` em output/CoT + fim do multiplicador 2x** |
