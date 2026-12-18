# Auditoria Profunda de Consumo de Tokens por Arquivos Indiretos (`P0–P3`)

> [!NOTE]
> **Protocolo Forense (`/rea-orchestrator`):** Executado offline com `tiktoken 0.12.0` (`o200k_base`), `codex.exe 0.178.0-alpha.5` em `CODEX_HOME` temporário isolado, inspeção estática `E0` somente-leitura (`mmap` `.rdata` + `REA Core 7.0.0`, **zero Ghidra** sob gate de RAM livre `2,7 GB < 8 GB`), **0 tokens pagos**, **Conta 1 100% intocada** e **zero segredos**.
> **Artefato JSON Bruto Sanitizado:** [forensics/indirect-files-deep-audit.json](../forensics/indirect-files-deep-audit.json)

---

## 1. Medições Exatas `o200k_base` — Arquivos Indiretos de Config, Instruções e Tools (`P1`)

| Arquivo | Bytes | Linhas | Tokens `o200k_base` (`[Observação]`) | Bytes / Token | Papel Indireto |
| :--- | ---: | ---: | ---: | ---: | :--- |
| `AGENTS.md` (repo) | `5.856` | `58` | **`1.522`** | `3,848` | Instruções do repo; eleva `user` de `284` → `2.004` (`+1.720` toks com wrapper) |
| `GEMINI.md` (repo) | `996` | `7` | **`303`** | `3,287` | Fallback doc; eleva `user` de `284` → `688` (`+404` toks com wrapper) |
| `mcp.json` (repo) | `1.462` | `34` | **`478`** | `3,059` | Config MCP (`REA_AGENT_RESULT_BUDGET_BYTES=9216`, `SCHEMA_PROFILE=off`) |
| `conta2/model_instructions.md` | `2.976` | `13` | **`953`** | `3,123` | Injetado como **`1.093` toks** no Turno 1, substituindo `3.727` toks default (**`-2.634` toks/turno**) |
| `conta2/config.toml` | `10.900` | `361` | **`3.176`** | `3,432` | Não entra literal no prompt; governa flags/skills/plugins |
| `conta2/xhigh\|fast\|mid\|deep.config.toml` | `1.118–1.205` | `38–46` | **`297–319`** | `3,50–3,87` | Sub-perfis TOML |
| `conta2/hooks.json` | `462` | `17` | **`136`** | `3,397` | Hook `PreToolUse` -> `codex_token_guard.js` |
| `src/runtime-tools/cx-read.js` | `13.718` | `301` | **`4.338`** | `3,162` | Tool CLI zero-MCP (não entra no prefixo) |
| `src/runtime-tools/cx-ui.js` | `14.931` | `311` | **`4.337`** | `3,443` | Tool CLI zero-MCP (Playwright/WCAG) |
| `src/runtime-tools/cx-slim.js` | `5.298` | `107` | **`1.786`** | `2,966` | Compressor `stdout` |
| `src/runtime-tools/codex_token_guard.js` | `7.078` | `133` | **`2.447`** | `2,893` | Guardrail `PreToolUse` |

---

## 2. Decomposição Item-a-Item do Turno 1 & A/B Offline (`codex debug prompt-input`, `P1`)

### 2.1 Zero-Config vs `conta2` (`gpt-6.3-astra`, prompt `"ping"`)

* **`zero_config_skip_skills` (`11.786` toks, 7 itens) `[Observação]`:**
  1. `developer[0]` (`additional_tools`): **`5.357` toks**
  2. `developer[1]` (`base_instructions`): **`3.727` toks**
  3. `developer[2]` (`<skills_instructions>`): **`1.495` toks** *(mesmo sem nenhuma skill e com `skip_host_skill_discovery = true`)*
  4. `developer[3]` (`<multi_agent_role>`): **`626` toks**
  5. `developer[4]` (`<multi_agent_mode>`): **`177` toks** *(total multi-agente default = **`803` toks**)*
  6. `user[5]` (`<environment_context>`): **`284` toks**
  7. `user[6]` (`"ping"` + envelope JSON): **`120` toks** *(explica parte central do delta de `~291–303` toks entre `debug prompt-input` JSON e `/responses` wire, pois o envelope JSON de cada item adiciona ~119 toks sobre `"ping"` de 1 token `[Derivação]`)*
* **`conta2_prompt_input` (`5.130` toks, 4 itens, `--strict-config rc=0`) `[Observação]`:**
  1. `developer[0]` (`additional_tools`): **`3.590` toks**
  2. `developer[1]` (`model_instructions.md` v2.0.0.0): **`1.093` toks**
  3. `developer[2]` (`<tools> Deferred tool namespaces:`): **`328` toks**
  4. `user[3]` (`"ping"`): **`119` toks**

### 2.2 A/B de `skills` (5 skills em `$CODEX_HOME/skills` + 2 aninhadas em `.agents/skills/nested/`)

| Cenário | Total `input` | `<skills_instructions>` | Delta vs `default` | Conclusão (`[Observação]` / `[Derivação]`) |
| :--- | ---: | ---: | ---: | :--- |
| `skills_discover_default` | `12.053` | **`1.743`** | `0` | Baseline com 7 skills sintéticas (`+248` toks vs 0 skills) |
| `skills_skip_host = true` | `12.041` | **`1.742`** | `-12` (`-1` no bloco) | Não suprime skills em `$CODEX_HOME/skills` nem `.agents/skills` |
| `skills_omit_desc = true` | `12.037` | **`1.741`** | `-16` (`-2` no bloco) | Sem efeito prático na tabela de skills do Turno 1 nesta build |
| **`skills_compress_paths = true`** | **`11.856`** | **`1.552`** | **`-197` (`-191` no bloco)** | **Única flag de skills que reduziu efetivamente o bloco no Turno 1** |

### 2.3 Adesão das 12 Flags do `gpt.exe v2.0` sob `--strict-config` (`codex.exe 0.178.0-alpha.5`)

* **`[Observação]` Todas as 12 flags passaram com `strict_rc = 0`** (nenhuma rejeitada pelo parser TOML):
  * **Impacto imediato no Turno 1 (`prompt-input`):** `include_*_instructions = false` (**`-1.211` toks**), `defer_current_time_tool = true` (**`-67` toks**), `defer_environment_context = true` (**`-41` toks**), `include_environment_context_time = false` (**`-15` toks** + estabilidade de KV-cache).
  * **Flags aceitas (`rc = 0`) com efeito em runtime/compactação/diff (sem redução estática no Turno 1):** `hide_model_catalog_in_context`, `compaction_image_budget`, `unified_image_budget`, `code_mode_mcp_result_dedup`, `code_mode_host_output_truncation`, `compact_filesystem_context`, `cwd_relative_turn_diffs` e `model_auto_compact_token_limit_scope = "body_after_prefix"`.

---

## 3. Auditoria de Rollouts (`30` arquivos `conta2`) e Runtime Tools (`P0 + P2`)

* **Descoberta crítica em `rollout-*.jsonl` (`[Observação]`):**
  * **100% das chamadas de shell foram via `functions.exec` (`code_mode`)**: `exec_code_mode_calls = 816`, contra `0` chamadas diretas a `exec_command`/`shell`/`Bash` no topo.
  * Dentro dos `816` scripts V8 `exec`: `131` invocaram `exec_command` internamente, dos quais **`12` (`9,2%`)** continham `;` (bypass do `codex_token_guard.js` `L44-45`) e **`51` (`38,9%`)** invocaram `Get-Content`/`gc`/`cat`.
  * **Distribuição real de `output` nos `rollout-*.jsonl`:** `100` saídas continham `data:image/*` em Base64 (elevando o `max` bruto em JSON para `1,86M` chars/tokens quando tokenizado como texto bruto); isolando apenas as **`907` saídas textuais puras**, a média real é **`2.392,2` tokens** e o máximo **`30.598` tokens**.
  * Invocações registradas das tools: `cx-read.js` (`48` chamadas), `cx-ui.js` (`27` chamadas), `cx-slim` (`9` chamadas), `spawn_agent` (`4` chamadas).
* **Defeitos reproduzidos nas Runtime Tools (`[Observação]`):**
  1. **`cx-read.js --css-for` (falsos positivos):** no fixture `UserCard.tsx` + `styles.css` (`144` toks totais), incluiu **5/5 seletores não utilizados** (`.title`, `.label`, `.active`, `.button`, `.helper`) apenas porque as palavras existiam como props ou comentários, emitindo **`236` tokens** (mais que o CSS inteiro!).
  2. **`cx-slim.js --stdin --max-lines 40` (perda de stack trace):** reduziu `937 → 356` tokens (`-62%`) e manteve `TypeError:`, mas **descartou 100% (3/3) dos frames `at ... (file:line:col)`** por não casarem com `DIAG_RE`.
  3. **`cx-slim.js --b64` (inflação de input):** codificação UTF-16LE + Base64 expande `npx tsc --noEmit -p tsconfig.json` de `33` chars (`12` toks) para `88` chars (**`56` toks — `4,67×` em tokens `o200k_base`**, `2,67×` em chars).
  4. **`cx-ui.js` (prova matemática dos patches `32×32`):** `detail="high"` (`2.500` patches / `2.048 px`) vs `detail="original"` (`10.000` patches / `6.000 px`) economiza **`0%`** em `390×844` (`351` patches), `1440×900` (`1.305`) e `1920×1080` (`2.040`), **`36,0%`** em `2560×1440` (`3.600 → 2.304`) e exatamente **`59,47%`** em `3000×2000` (`5.922 → 2.400`).

---

## 4. Pipelines Ocultos em Background & Ledger REA (`P3`, `E0` Estático)

* **Prompts do Guardian em `.rdata` de `codex.exe` (`[Observação]`):**
  * `guardian_sync_prompt` (`0x12de847f`, `22.782 B`): **`4.332` tokens `o200k_base`** por invocação bloqueante.
  * `guardian_async_prompt` (`0x12deddc8`, `10.432 B`): **`1.998` tokens `o200k_base`** por invocação assíncrona (`gpt-5.6-luna` confirmado adjacente em `0x12b57c78`, `ext\guardian-v2\src\async_scorer\config.rs`).
* **Memories v2 em `.rdata` (`[Observação]`):** confirmados `memories/stage_one_input.md` (`0x12c4037c`) e `memories/read_path_v2.md` (`0x12c381b0`, bloco `MEMORY_SUMMARY BEGINS ... MEMORY_SUMMARY ENDS` em `0x12c38147`).
* **Catálogo de Plugins Bundled + Skills Curated em disco (`[Observação]`):**
  * `29` arquivos (`SKILL.md` / `plugin.json`) em `app\resources` + `OpenAI.CodexPrimaryRuntime` somam **`48.447` tokens `o200k_base`** latentes se descobertos/carregados: destaques para `hatch-pet/SKILL.md` (**`7.460` toks**), `visualize/SKILL.md` (**`6.209` toks**), `plan/SKILL.md` (**`5.522` toks**), `onboard-new-user/SKILL.md` (**`3.448` toks**), `@oai/sky` (`5` arquivos = **`9.299` toks**), `browser/SKILL.md` (**`2.808` toks**) e `chrome/SKILL.md` (**`2.706` toks**).
* **Status do Ledger de Incógnitas REA (`[Incógnita]`):**
  * `unk_0af7ca6f...` (`guardian/review.rs` & defaults numéricos internos em código de máquina): permanece **em aberto por gate de host** (`FreeRAM = 2,7 GB < 8 GB` exigidos para Ghidra em PE de `400 MB`).
  * `unk_8069b348...` (headers vivos `x-codex-*` em `/responses` sem CoT sintético) e `unk_13a28bd9...` (captura dinâmica DXGI/WGC + `@oai/sky` + `browser-accessibility.wasm`): permanecem **em aberto aguardando sessão isolada online** (0 tokens pagos gastos nesta auditoria).
