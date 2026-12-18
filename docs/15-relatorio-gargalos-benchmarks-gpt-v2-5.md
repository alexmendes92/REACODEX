# Relatório Consolidado de Gargalos, Benchmarks (`7/7` Scripts) e Evolução `gpt.exe v2.5.0.0`

> [!NOTE]
> **Auditoria Determinística (`0` tokens pagos, `/rea-orchestrator` `E0`, `flameox` *cold* vs *warm*):** Este relatório consolida a execução integral dos **7 scripts** do REACODEX, o diagnóstico causal dos **8 gargalos** encontrados no `gpt.exe v2.4.0.0` / runtime-tools, as correções implementadas na release **`v2.5.0.0`** (implantada globalmente com paridade `4/4`) e as medições verificadas antes vs depois. Para a evolução subsequente **`v2.6.0.0`** baseada na auditoria forense de `19` threads reais (`conta2`), consulte [16-auditoria-forense-19-threads-e-gpt-v2-6.md](./16-auditoria-forense-19-threads-e-gpt-v2-6.md).

---

## 1. Diagnóstico Causal dos 8 Gargalos e Correções Implementadas (`v2.5.0.0`)

| # | Gargalo / Bug Diagnosticado (`v2.4.0.0`) | Causa Raiz Verificada | Correção Implementada (`v2.5.0.0`) | Impacto Medido |
| :-: | :--- | :--- | :--- | :--- |
| **1** | **Bloqueio síncrono de `15 s` no lançamento UI do `gpt.exe`** | `RunPostBootEconomySentinel` executava `10 × Thread.Sleep(1500)` dentro de `Main()` antes de retornar `0`. | Flag interna `--sentinel-worker` desacoplada (`CreateNoWindow = true`) usando `FileSystemWatcher` em `config.toml` (`janela 10 s`, zero polling). | Saída de boot UI cai de `~15.300 ms` para **`< 140 ms`** (`-99%`). |
| **2** | **Re-reconciliação redundante no boot *warm* (`141–287 ms`)** | Todo boot reabria `.codex-global-state.sqlite` (`11` SQLs), todos os `sqliteHome/*.sqlite`, lia `12` arquivos e rodava `85+` passadas Regex. | `.gpt-boot-fingerprint` (`WARM_BOOT_FAST_PATH=1`) + checkpoint SQLite seletivo (`WAL > 32 KiB` ou `logs_*.sqlite > 2 MiB`). | `gpt_dry_run_fast` warm em **`96,05 ms`**; `gpt_doctor` em **`95,98 ms`**; `0` escritas desnecessárias. |
| **3** | **`--symbol` multi-função levando `1.154,74 ms` warm** | `runSymbolMode` spawnava `leantoken.exe read --symbol` dentro de `for (const sym of symbols)` (`N × ~580 ms`) sem cache. | Cache AST `SHA-256` persistente (`.tmp/cx-ast-cache.json`, `TTL 24h`, `--max-results 100` respeitando o limite do `leantoken`) consultado 1 vez fora do loop + fatiamento em RAM. | `1.154,74 ms` → **`79,68 ms`** (**`-93,10%`**, `14,5x` mais rápido; cold `-46,66%`). |
| **4** | **`--ast-outline` levando `627,71 ms` warm** | Spawnava `leantoken.exe outline` com `reconcile_working_tree` em toda chamada mesmo para arquivo inalterado. | Consome o mesmo cache AST `SHA-256` com `--consistency indexed_generation` no primeiro acesso e `0` spawns no hit. | `627,71 ms` → **`81,10 ms`** (**`-87,08%`**, `7,7x` mais rápido). |
| **5** | **`--json-query` levando `607,98 ms` warm sem dedup** | Spawnava `leantoken.exe` para resumir JSON local de `22 KB` em vez de usar `JSON.parse` nativo do V8, sem recibo de sessão. | Fast-path V8 nativo para JSON `<= 4 MiB` sem JMESPath complexo + recibo `[UNCHANGED_JSON sha256=...]` (`26t`). | Cold `805,89` → **`77,04 ms`** (`-90,44%`); warm `607,98` → **`71,73 ms`** (**`-88,20%`**, `8,5x`). |
| **6** | **Brecha de dump bruto `> 18 KiB` no `codex_token_guard.js`** | `Get-Content src\launcher\gpt_launcher.cs` (`118 KB`, `31.411` tokens) passava sem rewrite porque Regra 2 só tratava leituras fatiadas e 2b só `.json`. | **Regra 2c** (auto-rewrite `0-retry-turn` para `cx-read.js`) + `countLinesFast(buf)` sem decode UTF-8/split em memória. | `31.411t` → **`3.021t`** (**`-90,38%`** em 1 turno, `0` retry). |
| **7** | **1º boot SQLite (`UPDATE` 0-row) e sub-perfis sem slimming/hooks** | `composer-recent-model-configurations-v1` usava `UPDATE` em tabela recém-criada; `xhigh/mid/fast/deep.config.toml` omitiam `model_instructions_file`, `include_* = false` e `hooks = true`. | `INSERT OR REPLACE` + paridade completa de prefixo slim e hooks nos `4` sub-perfis (`5/5` aprovados em `--strict-config`), mantendo Zero-MCP nos `4` econômicos + modos nativos `--doctor` e `--clean-cache` + `AttachConsole` seguro (`!Console.IsOutputRedirected`). | `5/5` `--strict-config rc=0`, `DOCTOR_STATUS=HEALTHY`, stdout redirecionado 100% íntegro no PS 5.1. |
| **8** | **`codex_wire_bench.py` quebrado por paths legados** | `CODEX_EXE` fixo em hash obsoleto (`fda7808cfaebb6d9`), `SCRATCH_ROOT` hardcoded de outra sessão e asserção `T3` legada esperando bloqueio em vez do rewrite `-Tail 50`. | Descoberta dinâmica `resolve_codex_exe()`, `TemporaryDirectory`, relatório em `forensics/benchmarks/bench_90pct_comparison.json` e asserção `T3` compatível com rewrite `0-retry-turn`. | `codex_wire_bench.py` restaurado (`rc = 0`, `6/6` asserções, `-95,15%` tokens). |

> [!TIP]
> **Descoberta empírica do profiling (`flameox`):** A 1ª tentativa do cache AST passou `--max-results 220` ao `leantoken outline`, mas o `leantoken 0.1.28` impõe teto `limit = 100` (`request_limit_exceeded`), o que causava *cache miss* silencioso (`1.176 ms` / `1.677 ms`). A medição determinística imediatamente expôs a regressão; ajustar para `--max-results 100` ativou o hit de `79–81 ms`.

---

## 2. Resultados Medidos dos 7 Scripts (`0` Tokens Pagos)

### 2.1 Profiling *Cold* vs *Warm* — [flameox_reacodex_profile.py](../forensics/benchmarks/flameox_reacodex_profile.py) → [flameox-runtime-ledger.json](../forensics/flameox-runtime-ledger.json)
* **Backend:** `flameox_cli_direct` (`flameox 0.2.10`, `schema_version = 2`, `cwd = C:\Users\conta\Projetos\REACODEX`, `0` tokens LLM pagos).

| Alvo (`argv` explícito) | `v2.4` Cold (`ms`) | `v2.5` Cold (`ms`) | `v2.4` Warm Med (`ms`) | `v2.5` Warm Med (`ms`) | Ganho Warm (`v2.5` vs `v2.4`) | `evidence_id` |
| :--- | ---: | ---: | ---: | ---: | :---: | :--- |
| **`cx_read_symbol_2fn`** (`--symbol` 2 fns) | `1.221,62` | **`651,63`** (`-46,66%`) | `1.154,74` | **`79,68`** | **`+93,10%` (`14,5x`)** | `fx_direct_41b102a1080b2ee15192c1cf2f70d683` |
| **`cx_read_json_query`** (`targets-manifest.json`) | `805,89` | **`77,04`** (`-90,44%`) | `607,98` | **`71,73`** | **`+88,20%` (`8,5x`)** | `fx_direct_7f2be934ca7d85c4eb92f4633bb24fca` |
| **`cx_read_ast_outline`** (`gpt_launcher.cs`) | `916,31` | `2.028,22` *(1º index)* | `627,71` | **`81,10`** | **`+87,08%` (`7,7x`)** | `fx_direct_35530bc70453eb8b36602b565bd4eb41` |
| **`cx_read_outline_default`** (`gpt_launcher.cs`) | — | `720,80` | — | **`120,11`** | *(vs `2.215 ms` v2.3)* | `fx_direct_2ea6ff6980615ee63cd2842b4a5b0643` |
| **`gpt_dry_run_default`** (`-p flameox_probe`) | `917,47` | `8.090,37` *(AV scan pós-build)* | `141,17` | **`138,17`** (`97,35` 1ª rod.) | **`+2,13%` a `+31,04%`** | `fx_direct_9ae65ae75d5d2bcc9dfaf785786634cd` |
| **`gpt_dry_run_fast`** (`--fast`) | — | `3.286,45` | — | **`96,05`** | novo alvo | `fx_direct_2b453852fc929b778ba60789b9564889` |
| **`gpt_doctor`** (`--doctor`) | — | **`100,74`** | — | **`95,98`** | novo comando | `fx_direct_a79c884c8e3722a07a38b7959ecda76a` |
| **`cx_slim_fast_path`** (`git status -sb`) | — | `142,79` | — | **`133,83`** | estável | `fx_direct_5b0475782d8ecbc5d616e2ef30753038` |

### 2.2 Benchmark Multi-Turno `O(N^2)` + `episode audit` — [leantoken_codex_audit.py](../forensics/benchmarks/leantoken_codex_audit.py) → [bench_v23_morluto_suite_results.json](../forensics/benchmarks/bench_v23_morluto_suite_results.json)
| Braço (`o200k_base`) | Turnos | Tool Outputs | Wire Acumulado `/responses` | Economia vs `raw` (Tool / Wire) | Economia vs `v2.3` (Tool / Wire) |
| :--- | :---: | ---: | ---: | :---: | :---: |
| **`raw_full_read`** | `4` | `49.372` | `174.300` | baseline | — |
| **`cx_read_v22_no_dedup`** | `4` | `14.571` | `56.471` | `-70,49%` / `-67,60%` | — |
| **`cx_read_v23` (histórico)** | `4` | `7.313` | `40.688` | `-85,19%` / `-76,66%` | baseline |
| **`cx_read_v25_4turn`** (`T1=1.198t, T2=3.400t, T3=61t, T4=183t`) | `4` | **`4.842`** | **`33.617`** | **`-90,19%` / `-80,71%`** | **`-33,79%` / `-17,38%`** |
| **`cx_read_v25_v8_batched_2turn`** (`T1=4.782t, T2=87t`) | **`2`** | **`4.869`** | **`18.811`** | **`-90,14%` / `-89,21%`** | **`-33,42%` / `-53,77%`** |

* **Regra 2c (`codex_token_guard.js v2.5`):** `Get-Content src/launcher/gpt_launcher.cs` (`31.411t`) reescrito em `0` retries para `cx-read.js` (`3.021t`, **`-90,38%`**).
* **Recibo JSON repetido (`[UNCHANGED_JSON]`):** **`26` tokens** (vs `183t` na 1ª leitura V8 e `1.184t` na `v2.3`).
* `leantoken --json episode audit --adapter mcp-wire-report-v2` (`host_version = 2.5.0.0`): **`rc = 0`**.

### 2.3 Benchmark E2E Wire Real `codex.exe` — [codex_wire_bench.py](../forensics/benchmarks/codex_wire_bench.py) → [bench_90pct_comparison.json](../forensics/benchmarks/bench_90pct_comparison.json)
Executado contra mock SSE `/v1/responses` em `127.0.0.1` (`0` tokens pagos, `codex.exe` resolvido dinamicamente em `bin\d548e7a364c983ca\codex.exe`, **`6/6` asserções funcionais aprovadas**):

| Métrica E2E (`3` tarefas reais) | Baseline Stock (`19` turnos) | Otimizado `gpt.exe v2.5` (`7` turnos) | Redução Verificada |
| :--- | ---: | ---: | :---: |
| **`input_tokens`** | `771.615` | **`37.403`** | **`-95,15%`** |
| **`uncached_input_tokens`** | `73.503` | **`8.347`** | **`-88,64%`** |
| **`output_tokens` (visível + CoT)** | `26.399` | **`1.326`** | **`-94,98%`** |
| **`total_tokens`** | `798.014` | **`38.729`** | **`-95,15%`** |
| **`effective_tokens_90pct_cache`** | `169.713,2` | **`12.578,6`** | **`-92,59%`** |
| **`plus_quota_weighted_tokens` (`2x` vs `1x`)** | `339.426,4` | **`12.578,6`** | **`-96,29%`** |
| **vs média real histórica dos rollouts OpenAI** | — | — | **`-98,46%`** |

### 2.4 Demais 4 Scripts Executados (`rc = 0` em todos)
* **[responses_cot_probe.py](../forensics/benchmarks/responses_cot_probe.py) → [internalcot_probe_results.json](../forensics/benchmarks/internalcot_probe_results.json):** `internalcot` 2 rodadas (`715t`, `246t` fixo/rodada, `69t` scratchpad) vs **Single-Pass CoD SSE** 1 rodada (`76t`, `28t` fixo total `-94,31%`, `27t` scratchpad `-60,87%`, **`-89,37%` no fio**).
* **[rea-smokinggun-scan.ps1](../scripts/rea-smokinggun-scan.ps1) → [smokinggun-hotspots.json](../forensics/smokinggun-hotspots.json):** `smokinggun/5.0.0`, `9` arquivos analisados offline (`0` modificados), `68` candidatos (`high: 1` em `codex_wire_bench.py:43` sobre tupla fixa de 2 padrões glob, `0` `high` em `src/`, `medium: 67`; `python-collection-membership-in-loop` zerado de `2` → `0`).
* **[codex-upstream-radar.ps1](../scripts/codex-upstream-radar.ps1) (`-Action Doctor`):** `gitcontribute 3.0.2 (windows/amd64)`, `rc = 0` (`git`/`rg`/`config` OK; corpus local offline ainda não sincronizado com `SyncContext`, sem mutação remota).
* **[rea-inspect-codex.ps1](../scripts/rea-inspect-codex.ps1):** `rc = 0`, confirmou `gpt.exe --dry-run` (`VERSION=2.5.0.0`, `SENTINEL_ENABLED=1 (detached-fsw)`, `conta2` atualizada offline) e `gpt.exe --doctor` (`DOCTOR_STATUS=HEALTHY`, `ZERO_MCP_ECONOMIC_OK=1`, `LEANTOKEN_NATIVE_OK=1`, `SQLITE_WAL_BYTES=0`).

---

## 3. Ledger Forense REA `E0` (`gpt.exe v2.5.0.0`)

* **Arquivo:** [gpt.exe](../gpt.exe) (`292.352 B`, `pe32-plus / x86_64`, `AssemblyVersion = 2.5.0.0`, `MVID: c9199a91-d3b2-42df-a77b-8dae083ebc88`)
* **Deploy Global (`4/4` idênticos byte-a-byte):** `REACODEX\gpt.exe`, `REACODEX\dist\gpt.exe`, `C:\Users\conta\AppData\Local\agy\bin\gpt.exe` e `C:\Users\conta\Desktop\gpt.exe` (backup reversível da `v2.4.0.0` salvo no diretório `scratch`).
* **`SHA-256`:** `32ea38032218390f38e08f993801e5ca3c9f08ba0e9793c0abe304e034349d75`
* **Operação REA (`E0`):** `inspect_managed_artifact` (`detail: "summary"`, `evidence_format: 2`, `ManifestResource = 4`, `resources_size = 83.859 B`, `MethodDef = 69`, `TypeDef = 11`)
* **`evidence_id`s REA:**
  * Parent: `ev_1ee257e90064ed9492f467a3fa03aa400be8eeeab920f14397c11555167a1171`
  * Summary view: `ev_8807f70d2de13933d043e6f85b849e803b07bdb43d47039dfe420cd28378c6f0`
