# Auditoria Forense de 19 Threads Reais (`conta2`) e Evolução `gpt.exe v2.6.0.0`

> [!NOTE]
> **Protocolo Forense (`/rea-orchestrator` `E0`, `sqlite3 ?mode=ro`, `0` tokens pagos, Conta 1 `100%` intocada):** Este documento consolida a auditoria empírica de **19 conversas reais** do Codex Desktop no perfil isolado `conta2` (`01a28a82-008d-7c02-9d1b-6b753ba60baf` + threads `#3`–`#20`), os **7 vazamentos reais de tokens** + a **re-inflação MCP ao vivo** detectada pelo `--doctor`, o novo auditor reutilizável [codex_threads_forensic_audit.py](../forensics/benchmarks/codex_threads_forensic_audit.py) e as correções entregues no [gpt.exe](../gpt.exe) **`v2.6.0.0`** (deploy global `4/4` e cura em tempo real da `conta2` sem fechar a janela ativa do `ChatGPT.exe`).

---

## 1. Sumário Executivo da Auditoria das 19 Threads (`conta2`)

Artefato determinístico gerado por [codex_threads_forensic_audit.py](../forensics/benchmarks/codex_threads_forensic_audit.py) (`mode = sqlite_readonly_uri`, `paid_llm_tokens = 0`, zero segredos): [threads_forensic_audit_report.json](../forensics/benchmarks/threads_forensic_audit_report.json).

| Dimensão Auditada (`19` Threads Reais) | Valor Verificado | Observação Forense |
| :--- | ---: | :--- |
| **Volume JSONL inspecionado** | **`83,40 MB`** | `18,06 MB` (`01a28a82`) + `65,34 MB` (`#3`–`#20`) |
| **Turnos reais de API (`/responses`)** | **`792`** | `91` (`01a28a82`) + `701` (`#3`–`#20`) |
| **Tokens brutos acumulados (`raw_tokens`)** | **`26.488.492`** | `25.895.336` input + `593.156` output (`78.094` CoT) |
| **Tokens efetivos `1x` (`uncached + 0,1×cached + out`)** | **`5.516.238,4`** | Hit médio de Prompt Cache: **`89,99%`** (`23.302.504` cached) |
| **Desperdício de polling (`wait` / `yield_control` / `write_stdin`)** | **`8.257.761` wire tokens** | `138` `wait` + `63` `yield_control` + `56` `write_stdin({chars:""})` (`31,17%` do bruto!) |
| **Bypass de leitura (`raw` vs `cx-read.js`)** | **`84,95%`** | `333` leituras brutas (`123` `readFileSync`/`ReadAllText`, `37` `rg -n '^'`, `Get-Content`) vs `59` `cx-read.js` |
| **Micro-turnos de fatiamento em RAM (`load(...).slice(...)`)** | **`162`** | Ex.: `48` micro-turnos na `01a28a82` pagando prefixo inteiro a cada fatia |
| **Overrides de teto (`max_output_tokens`/`max_tokens > 4500`)** | **`110` chamadas** | `23` turnos acima de `62k` input; pico de **`107.728` tokens** em um turno (`#12`) |
| **Compactações / Truncamentos** | **`34` / `130`** | Amnésia pós-compactação levou a releituras repetidas (`CatalogStep.ts` `16×`, `singles.css`/`manutencao.md`) |
| **Imagens Base64 no histórico** | **`244` (`35,37 MB`)** | Flood multimodal em tarefas simples (ex.: `#3` queimou `2,48M` tokens e `35` screenshots) |
| **Cliffs de TTL `> 5 min` (`0%` cache hit)** | **`1` evento extremo** | `#7` T27 (`12,2 h` de pausa) zerou **`64.097` tokens** de cache |

---

## 2. Diagnóstico dos 7 Vazamentos + Re-Inflação MCP e Correções na `v2.6.0.0`

| # | Achado Forense Empírico | Causa Raiz Observada | Correção Implementada (`gpt.exe v2.6.0.0`) |
| :-: | :--- | :--- | :--- |
| **1** | **Fornalha de Polling (`8,26M` wire tokens = `31,2%`)** | Chamadas `yield_control()`, loops `wait` e `tools.write_stdin({chars:""})` reenviando o histórico inteiro dezenas de vezes. | [model_instructions.md](../src/launcher/gpt_launcher.cs) (`744` toks `o200k_base`) proíbe explicitamente `yield_control()`, `wait({max_tokens>4500})` e `write_stdin({chars:""})` em loop, impondo `// @exec: {"yield_time_ms":120000,"max_output_tokens":4500}`. |
| **2** | **Bypass do `PreToolUse` (`84,95%` leituras brutas)** | `codex_token_guard.js` abandonava qualquer comando com `\n` (`if (/[\r\n]/.test(cmd)) return null`), não resolvia `$var` em paths, não interceptava `rg -n '^'` nem `[System.IO.File]::ReadAllText(...)`. | [codex_token_guard.js](../src/runtime-tools/codex_token_guard.js) `v2.6.0.0` implementa `splitTopLevelStatements()` (multi-linha e `;` respeitando aspas/here-strings), expansão de variáveis PS (`$src = "..."`), Regra 2c estendida (`sh/bash/ps1/sql/yaml/yml/toml`), **Regra 2d** (`rg -n '^'` > 8 KiB / > 200 linhas → `cx-read.js`) e **Regra 2e** (`[System.IO.File]::ReadAllText(...)` > 18 KiB → `cx-read.js` / `--json-query`). |
| **3** | **Header Overrides e Turnos `> 62k` (pico `107.728t`)** | `tool_output_token_limit = 6000` somado a `// @exec: {"max_output_tokens":36000}` e `wait({"max_tokens":23500})`. | Cap endurecido em [gpt_launcher.cs](../src/launcher/gpt_launcher.cs) para **`4500`** (`default`/`xhigh`/`mid`) e **`4000`** (`--fast`/`fast.config.toml`), preservando `6000` apenas em `deep.config.toml`. |
| **4** | **Amnésia Pós-Compactação (`34` compactações)** | `compact_prompt` anterior era restrito a UX/UI/Frontend e omitia mapa de arquivos lidos, chaves `store()` na RAM V8 e estado de backend/deploy/SSH. | `UniversalCompactPromptToml` aplicado com `overwriteExisting: true` em `config.toml` e em todos os `4` sub-perfis (`xhigh`, `mid`, `fast`, `deep`), preservando mapa de arquivos/linhas/símbolos, chaves `store()` e estado técnico/UX validado. |
| **5** | **Flood Multimodal e Micro-Turnos RAM (`.slice()`)** | Até `72` screenshots na `01a28a82` (`14,91 MB`) e `35` na `#3`, além de `162` micro-turnos `text(load(...).slice(...))`. | `model_instructions.md v2.6` impõe `cx-ui.js` (JSON DOM/WCAG) **primeiro**, teto de **2** `image()`/`view_image` por validação, máximo **2** rodadas visuais por pedido e proibição de fatiar `load().slice()` entre turnos. |
| **6** | **Inflação de Prefixo `T1_In` (`+2,2k` tokens/turno)** | `project_doc_max_bytes = 8000` e `project_doc_fallback_filenames = ["GEMINI.md"]` puxavam arquivos `GEMINI.md` extensos (ex.: `12 KB`) além de `AGENTS.md`. | `project_doc_max_bytes` reduzido para **`5600`** e `project_doc_fallback_filenames` alterado para **`["CLAUDE.md"]`** em `config.toml` e nos `4` sub-perfis. |
| **7** | **Cliffs de TTL `> 5 min` e CoT `ultra` (`12,5×`)** | Pausas `> 5 min` invalidam o Prompt Cache do servidor; modo `ultra` eleva CoT para `674t`/turno. | Documentado no guia operacional e monitorado automaticamente pelo novo auditor [codex_threads_forensic_audit.py](../forensics/benchmarks/codex_threads_forensic_audit.py) (`ttl_cliffs_over_5min`, `reasoning_output_tokens`). |
| **8** | **Re-Inflação MCP ao Vivo (`ZERO_MCP_ECONOMIC_OK=0`)** | O Electron injetou `[mcp_servers.node_repl]` e `[mcp_servers.cua_repl]` em `conta2\codex-home\config.toml` após a sentinela single-shot de `10 s` da `v2.5` encerrar; além disso, o fast-path `.gpt-boot-fingerprint` poderia aceitar um `config.toml` contaminado. | **Sentinela Multi-Wave de `45 s`** em `RunDetachedSentinelWorker` (loop `while` com debounce `350 ms`, pausa de eventos durante auto-escrita e varredura final de saída) + **`ComputeBootFingerprint` auto-curativo** (retorna `null` se `[mcp_servers.` aparecer em modo econômico, forçando reconciliação). |

---

## 3. Verificações Determinísticas `v2.6.0.0` (`0` Tokens Pagos)

### 3.1 Build, Paridade Global (`4/4`), `--strict-config` (`5/5`) e Cura da `conta2`
* **Build & Deploy Global:** [build.ps1](../src/launcher/build.ps1) `-DeployGlobal` gerou `4/4` cópias idênticas (`dist\gpt.exe`, `gpt.exe`, `AppData\Local\agy\bin\gpt.exe`, `Desktop\gpt.exe`) com `FileVersion = 2.6.0.0`, `301.056 B` e `SHA-256 = d575181d1d10be2b6823cfeed3c35d172b980586487dde6705a62c415cd9db9b`.
* **Tamanho do `model_instructions.md v2.6`:** **`744` tokens `o200k_base`** (dentro do orçamento `<= 780`).
* **Cura da `conta2` ao vivo (sem `--restart`):** `gpt.exe --dry-run -p conta2` removeu `[mcp_servers.node_repl]`/`[mcp_servers.cua_repl]` e implantou os 4 runtime-tools `v2.6.0.0` com a janela do `ChatGPT.exe` preservada (`PROFILE_RUNNING=1`); `gpt.exe --doctor -p conta2` retornou **`DOCTOR_STATUS=HEALTHY`**, **`ZERO_MCP_ECONOMIC_OK=1`**, **`CONTA1_READONLY_INTACT=1`** (`rc = 0`).
* **Matriz `--strict-config` (`5/5` em `verify_v26` temporário, limpo após o teste):** `config.toml`, `xhigh.config.toml`, `mid.config.toml`, `fast.config.toml` (`rc = 0`, `has_mcp = False`) e `deep.config.toml` (`rc = 0`, `has_leantoken = True`).

### 3.2 Benchmarks Offline (`v2.6.0.0`, `rc = 0` em todos)
* **[leantoken_codex_audit.py](../forensics/benchmarks/leantoken_codex_audit.py) → [bench_v23_morluto_suite_results.json](../forensics/benchmarks/bench_v23_morluto_suite_results.json):**
  * Tool outputs (`o200k_base`): `53.428` (`raw`) → **`5.463`** (`v2.6` 4t, **`-89,78%` vs raw**, `-25,30%` vs `v2.3`).
  * Wire acumulado `/responses`: `184.917` (`raw`) → `35.366` (4t, `-80,87%`) → **`20.059`** (`v2.6` V8 2 turnos, **`-89,15%` vs raw**, **`-50,70%` vs `v2.3`**).
  * Regra 2c (`Get-Content src/launcher/gpt_launcher.cs`): `32.087t` → **`3.163t`** (**`-90,14%`**); `[UNCHANGED_JSON]`: **`28t`**.
  * Novas asserções `v2.6` (`V26_GUARD_3_OF_3`): **`multiline_var = OK`**, **`rg_caret_dump = OK`**, **`readalltext = OK`**; `leantoken --json episode audit` (`host_version = 2.6.0.0`): **`rc = 0`**.
* **[flameox_reacodex_profile.py](../forensics/benchmarks/flameox_reacodex_profile.py) → [flameox-runtime-ledger.json](../forensics/flameox-runtime-ledger.json) (`flameox 0.2.10`, `8/8 rc = 0`, execução isolada):**

| Alvo (`v2.6.0.0`) | Cold (`ms`) | Warm Med (`ms`) | Ganho Warm vs `v2.4` | `evidence_id` |
| :--- | ---: | ---: | :---: | :--- |
| **`gpt_dry_run_default`** | `516,47` | **`73,33`** | **`+48,06%`** | `fx_direct_8a8a2528b755341a05c26d12d82038fd` |
| **`gpt_dry_run_fast`** | `447,23` | **`87,90`** | — | `fx_direct_f513acd420623959105a97ad7f908f1c` |
| **`gpt_doctor`** | `95,32` | **`79,82`** | — | `fx_direct_ab9860e04ef9c9b77d7b7ec3a0c50e0d` |
| **`cx_read_outline_default`** | `853,34` | **`98,38`** | — | `fx_direct_ee63840391c735cd10df6e5789b0ed23` |
| **`cx_read_ast_outline`** | `551,11` | **`66,47`** | **`+89,41%`** | `fx_direct_216cf55f67a189ac9dd34e6b336abb2b` |
| **`cx_read_symbol_2fn`** | `412,95` | **`63,48`** | **`+94,50%`** | `fx_direct_e2d741f813b88aee496b91217af42f09` |
| **`cx_read_json_query`** | `73,57` | **`70,12`** | **`+88,47%`** | `fx_direct_5deed0f63d65b6da43a02f4748c0af36` |
| **`cx_slim_fast_path`** | `144,25` | **`161,18`** | estável | `fx_direct_45c0c153baa92fe75db85f289eb95ca9` |

* **[rea-smokinggun-scan.ps1](../scripts/rea-smokinggun-scan.ps1) → [smokinggun-hotspots.json](../forensics/smokinggun-hotspots.json):** `smokinggun/5.0.0`, `rc = 0`, `80` candidatos registrados offline.
* **[rea-inspect-codex.ps1](../scripts/rea-inspect-codex.ps1):** `rc = 0`, `rea-agents 7.0.0`, `leantoken 0.1.28`, `smokinggun 5.0.0`, `flameox 0.2.10`, `gitcontribute 3.0.2`, `internalcot 0.2.3`.

---

## 4. Ledger Forense REA `E0` (`gpt.exe v2.6.0.0`) e Invariante Conta 1

* **Artefato:** [gpt.exe](../gpt.exe) (`301.056 B`, `pe32-plus / x86_64`, `AssemblyVersion = 2.6.0.0`, `MVID: 47c4924b-b5d3-4181-bbac-9a972182e9be`)
* **`SHA-256`:** `d575181d1d10be2b6823cfeed3c35d172b980586487dde6705a62c415cd9db9b`
* **Operação REA `E0`:** `inspect_managed_artifact` (`detail: "summary"`, `evidence_format: 2`, `ManifestResource = 4`, `resources_size = 88.199 B`, `MethodDef = 69`, `TypeDef = 11`)
  * Parent `evidence_id`: `ev_d3b7d42ce7ddf8a9eacc42a9c572a695832c8ff546ae370eb55ae3557fda7c1f`
  * Summary view `evidence_id`: `ev_9b406468d6b273f639eba84cc581c8e54489f134d1c9115a0d1192a2b8949c32`
* **Registro:** indexado em [targets-manifest.json](../forensics/targets-manifest.json) (backup reversível da `v2.5.0.0` salvo fora do Git no diretório `scratch`).
* **Conta 1 (`100%` somente-leitura, intocada):** `C:\Users\conta\.codex\config.toml` (`mtime = 2026-12-18T18:26:19.5785589Z`, `19.786 B`) e `C:\Users\conta\.codex\AGENTS.md` (`mtime = 2026-12-18T18:27:49.8842549Z`, `3.254 B`) preservados integralmente.

---

## 5. Como Reexecutar a Auditoria de Threads a Qualquer Momento

```powershell
# Audita as 20 threads mais recentes do perfil conta2 a 0 tokens pagos (somente-leitura)
python .\forensics\benchmarks\codex_threads_forensic_audit.py --profile conta2 --last 20

# Audita threads especificas por ID
python .\forensics\benchmarks\codex_threads_forensic_audit.py --profile conta2 --threads "01a28a82-008d-7c02-9d1b-6b753ba60baf,01a28a40-6cb9-7d80-a2c6-df7bdcf11d44"
```
