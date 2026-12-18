# Configuração Ótima e Release `gpt.exe v2.1.0.0` — Benchmarks do Swarm (`#19–#23`)

> [!NOTE]
> **Protocolo Forense (`/swarm` + `/rea-orchestrator` `E0`):** Baseado nas 4 frentes de benchmark offline (`#19` `perf-quota-modeler`, `#20` `tools-bench-tester`, `#21` `launcher-e2e-tester`, `#22` `prefix-ab-tester`), aprovação cruzada independente (`#23` `opt-verifier`, `4/4 VERIFIED`) e validação E2E real do binário `gpt.exe v2.1.0.0` (`codex.exe 0.178.0-alpha.5`, `tiktoken 0.12.0` `o200k_base`, **Conta 1 100% intocada**, **0 tokens pagos**).

---

## 1. Ledger REA `E0` do Binário Compilado (`gpt.exe v2.1.0.0`)

* **Arquivo:** [gpt.exe](../gpt.exe) (`241.152 B`, `pe32-plus / x86_64`, `assembly version 2.1.0.0`, `mvid: c921edda-dc26-42e2-ba36-a5c15fc1b524`)
* **`SHA-256`:** `bcf15c46c93bf2362ee59611138acfa272445d04f43b94be3a63043833796dc6`
* **Operação REA (`E0`):** `inspect_managed_artifact` (`detail: "summary"`, `evidence_format: 2`, `ManifestResource = 4`, `resources_size = 46.379 B`)
* **`evidence_id`:** `ev_ee23fe60a4fed928450d6423573e5c631f70a1b7b06b4a4ecd683e78e203efeb`

---

## 2. Alterações Aplicadas na `v2.1.0.0`

### 2.1 `config.toml` e Sub-Perfis (`xhigh`, `fast`, `mid`, `deep`)
* **`[features.code_mode]`:** adicionado **`excluded_tool_namespaces = ["clock"]`** (`clk = 0` no Turno 1, removendo `~199` toks do bloco adiado `clock`).
* **Compactação (`scope = "body_after_prefix"`):** `model_auto_compact_token_limit` ajustado de `64000` → **`48000`** (`default`/`xhigh`/`mid`/`fast`, `model_async_compact_threshold_percent = 80` no `default`/`mid` e **`75`** no `fast`/`--lite`/`deep`), reduzindo **`-13,5%` tokens totais** e **`-7,1%` cota Plus** (`w.25`) sem stalls síncronos.
* **Truncamento:** `tool_output_token_limit` ajustado de `4940` → **`6000`** (`default`/`xhigh`/`mid`/`deep`) e `4550` → **`4500`** (`--lite`/`--fast`), eliminando truncamentos residuais em leituras cheias do `cx-read.js`.
* **`fast.config.toml` / `--fast` / `--lite`:** **`code_mode_prewarm = false`** (`-13,3 ms` em chamadas single-shot CLI).
* **Skills `sk = 0` no 1º boot:** pré-semeadura de `[[skills.config]] enabled = false` por **`name`** para todas as **7** `.system` skills (`create-statusline`, `imagegen`, `match-settings-to-the-task`, `openai-docs`, `review-agent`, `skill-creator`, `skill-installer`) + varredura `DiscoverGlobalSkillPaths` executada **após** `TryQueryHookTrustHash`.
* **`model_instructions.md` (`slim500`):** comprimido de **`953` → `575` tokens `o200k_base` (`-378` toks/turno)** preservando 100% das diretrizes UX/UI/WCAG/CRO, V8 `exec` e tools CLI.

### 2.2 Launcher (`src/launcher/gpt_launcher.cs`) — Correções `P0–P2`
* **P0 (1º boot SQLite):** `Directory.CreateDirectory(codexHome)` movido para **antes** de `OptimizeGlobalStateSqliteAndJson`, garantindo criação e pré-semeadura de `.codex-global-state.sqlite` (`user_version=1`, `WITHOUT ROWID`, 3 chaves `*_bundled-plugin-auto-install-disabled = 'true'`) já no **1º boot**.
* **P1 (`hooks = true`):** `ReconcileExistingConfigToml` agora força `[features] hooks = true` em perfis legados.
* **P1 (`--deep`/`--cua`):** reativa explicitamente `[features] plugins = true`, `[agents] enabled = true` (`max_concurrent_threads_per_session = 2`), `model_auto_compact_token_limit = 96000` (`75%`), os 5 plugins bundled CUA/browser e alterna as 3 chaves SQLite para `'false'`.
* **P2 (`--fast` + `--auto` 2D):** adicionado alias CLI `--fast` e política `--auto` 2D `(p5h, p7d)`:
  * `p5h < 65%` e `p7d < 70%` → `gpt-6.3-astra xhigh`
  * `p5h ∈ [65,79]%` ou `p7d ∈ [70,81]%` → `gpt-6.3-astra high` (`-28% W/turno`)
  * `p5h ∈ [80,91]%` ou `p7d ∈ [82,91]%` → `gpt-6.3-astra medium` (`-57% W/turno`)
  * `p5h >= 92%` ou `p7d >= 92%` → `gpt-5.6-sol low` (`-73% W/turno`, `48k/75%`, `prewarm=false`)

### 2.3 Runtime Tools (`src/runtime-tools/`, `v2.1.0.0`)
* [cx-read.js](../src/runtime-tools/cx-read.js): `--max-full` `494` → **`350` linhas + cap de `18.432 B` (`18 KiB`)**; corrigido off-by-one de `\n` final; `buildOutline` agora cobre C# (`69` itens em `gpt_launcher.cs`) e Python `def`/`class`; `--css-for` suporta aliases de CSS Modules (`css.*`, `*Styles.*`, `s.*`) e `cn`/`cva`; `--ux-scan` cobre tags JSX multilinhas.
* [cx-slim.js](../src/runtime-tools/cx-slim.js): `isDirectCli` agora exclui `;` e `'` (evitando erro silencioso no `cmd.exe`); `DIAG_RE`/`STACK_RE` preservam headers `diff --git` / `@@`, erros `tsc`/`cargo`/`pytest` e stack traces.
* [codex_token_guard.js](../src/runtime-tools/codex_token_guard.js): removido `\` como escape de aspas PS em `splitTopLevelSemicolons`; fechados os 7 bypasses de despejo `Env:` (`[Environment]::GetEnvironmentVariables()`, `JSON.stringify(process.env)`, `cmd /c set`, `Get-ChildItem -Force Env:`, etc.); adicionado `tool_name="shell_command"`; threshold FULL alinhado em `<= 350L && <= 18432 B` e `wrapSlim(..., 55)` em testes/build/diff.
* [cx-ui.js](../src/runtime-tools/cx-ui.js): JSON de saída compactado (`JSON.stringify(report)`, **`-37,3%` / `-655` toks por auditoria**).

---

## 3. Validação Empírica E2E (`gpt.exe v2.1.0.0`, `[Observação]`)

| Cenário E2E (perfil temporário limpo) | `--strict-config` | Itens | `raw_o200k` | `compact_o200k` | Invariantes Verificadas |
| :--- | :---: | :---: | ---: | ---: | :--- |
| **1º Boot `default`** (`gpt.exe --dry-run`) | `0` | **3** | **`4.579`** | **`4.426`** | `sqlite_exists_boot1=true`, 3 chaves `'true'`, `sk=0`, `clk=0`, `env=0`, `core_tools=true` (`-678` raw vs `v2.0` Boot 1) |
| **1º Boot `--fast`** (`gpt.exe --dry-run --fast`) | `0` | **3** | **`4.403`** | **`4.250`** | `prewarm=false`, `tool_limit=4500`, `sk=0`, `clk=0`, `env=0`, `core_tools=true` |
| **`--deep` sobre perfil existente** | `0` | — | — | — | `plugins=true`, `compact=96000`, 3 chaves SQLite flipadas para `'false'` |
| **Migração legado `v1.7`** (`hooks=false`, `priority`, `ai-memory`) | `0` | **3** | **`4.577`** | **`4.424`** | `hooks=true` restaurado, `priority` e `ai-memory` removidos, `core_tools=true` |
| **Sub-perfis `xhigh` / `fast` / `mid` / `deep`** | `0/0/0/0` | — | — | — | 4/4 válidos sob `--strict-config` |
