# Integração do Ecossistema `morluto` no REACODEX (`v2.3.0.0` → `v2.6.0.0`)

> [!NOTE]
> **Protocolo Forense (`/rea-orchestrator` `E0`, `0` tokens pagos, Conta 1 `100%` intocada):** Integração ponta a ponta das 7 frentes do ecossistema [morluto](https://github.com/morluto) (`leantoken`, `rea`, `smokinggun`, `flameox`, `gitcontribute`, `internalcot` e `awesome-reverse-engineering`) sobre o **REACODEX**, separada em **Camada 1 (Runtime Zero-MCP `gpt.exe v2.6.0.0`)** e **Camada 2 (Bancada Forense & Pesquisa Offline)**. Para os relatórios de evolução `v2.4` → `v2.5` e a auditoria forense das `19` threads reais (`v2.6`), consulte [15-relatorio-gargalos-benchmarks-gpt-v2-5.md](./15-relatorio-gargalos-benchmarks-gpt-v2-5.md) e [16-auditoria-forense-19-threads-e-gpt-v2-6.md](./16-auditoria-forense-19-threads-e-gpt-v2-6.md).

---

## 1. Ledger Forense REA `E0` (`gpt.exe v2.4.0.0` / `v2.3.0.0`) e Estado do `REA 7.0.0`

### 1.1 Artefato Compilado Atual (`gpt.exe v2.4.0.0`, Deploy Global `4/4`)
* **Arquivo:** [gpt.exe](../gpt.exe) (`272.896 B`, `pe32-plus / x86_64`, `AssemblyVersion = 2.4.0.0`, `MVID: 3e116925-d0f2-46fd-8e4f-5689e0cbe593`)
* **Paridade Global (`4/4` idênticos byte-a-byte):** `REACODEX/gpt.exe`, `REACODEX/dist/gpt.exe`, `AppData/Local/agy/bin/gpt.exe` e `Desktop/gpt.exe` (backup reversível da `v2.3.0.0` preservado fora do Git).
* **`SHA-256`:** `3a31fe75f4d7d5c48bcdba4930def3cd52ee4518f2e1cb2123d7f3595042f87a`
* **Operação REA (`E0`):** `inspect_managed_artifact` (`detail: "summary"`, `evidence_format: 2`, `ManifestResource = 4`, `resources_size = 74.814 B`, `MethodDef = 62`, `TypeDef = 11`)
* **`evidence_id`s REA:**
  * Parent: `ev_2d4484dc546afc742770ba7b805a5b43886ec80893bbbd717d8017148c48ec2a`
  * Summary view: `ev_bd05a10260c379525e9fd89acd244e4ea47dbc60642fe372bb9fdff8faaa15fc`
* **Baseline anterior (`gpt.exe v2.3.0.0`):** `263.680 B`, `MVID: d417477e-eb01-478f-b62f-86fc9d1d47ce`, `SHA-256: 670c056ad786f585f8ac1bdfce2715d1bcd435c4cabc22ff5b5e2004d27b31d2` (`ev_d999469c012e7e4609255485f66d4b9c5eed874d75eb7b9ddd4937edec12f6d6` / `ev_e00e634e83d5ecd28c15c7030a2630430e759d35c8bfafa88509c7ad2a218e58`).

### 1.2 Preservação do Symlink e Diagnóstico de Fronteira do `REA` no Windows
* **Estado mantido:** `D:\DESENVOLVIMENTO\npm-global\node_modules\rea-agents` permanece como symlink (`Directory, ReparsePoint`) apontando para `C:\Users\conta\Projetos\REA` (`v7.0.0`, commit `10ccc5ba85`, com os `10` patches locais Windows `+274/-3` preservados e backup reversível gravado fora do Git).
* **Workers já presentes e ativos em `7.0.0`:** `dist/composition/javascriptAnalysisWorkerProcess.js` (`#javascript-analysis-worker`) e `dist/composition/webBundleAnalysisWorkerProcess.js` (`#web-bundle-analysis-worker`).
* **Limitação verificada (não-upgrade para `7.1.0`):** O `main` upstream de `morluto/rea` encontra-se em `7.1.0`, mas o registro npm encerra em `rea-agents@6.10.1` (não há tarball publicado `7.1.0` para extrair `native/windows/build/rea-windows-x64.node`). O loader nativo Windows do REA exige correspondência criptográfica estrita entre `manifest.json.packageVersion` (`7.0.0`), `package.json.version`, ABI e `SHA-256`, e a compilação nativa (`scripts/build-windows-native.mjs`) exige Linux + `x86_64-w64-mingw32-g++` / `dlltool` (ausentes no host Windows e no WSL2 Ubuntu). Conforme a cláusula de reversibilidade do plano e `native/windows/README.md`, o checkout foi mantido integralmente em `7.0.0` com autoridade nativa Windows 100% íntegra.

---

## 2. Camada 1 — Runtime Zero-MCP (`gpt.exe v2.3.0.0` + `src/runtime-tools/`)

### 2.1 Binários CLI Win64 Provisionados (Zero Wizards `setup`)
| Ferramenta | Versão Verificada | Caminho / Distribuição | Restrição de Isolamento |
| :--- | :--- | :--- | :--- |
| **`leantoken`** | `0.1.28` | Nativo Rust Win64 (`...\leantoken\bin\native\x86_64-pc-windows-msvc\leantoken.exe`) | Zero `setup`; consumido via CLI em `cx-read.js` e MCP `--result-mode text` apenas em `deep.config.toml` |
| **`smokinggun`** | `5.0.0` | `D:\DESENVOLVIMENTO\npm-global\smokinggun.cmd` (`web-tree-sitter` WASM + SCIP) | Somente-leitura offline via [rea-smokinggun-scan.ps1](../scripts/rea-smokinggun-scan.ps1) |
| **`flameox`** | `0.2.10` | `C:\Users\conta\.local\bin\flameox.exe` (`uv tool`) | `FLAMEOX_DATA_DIR` isolado em diretório temporário fora do Git |
| **`gitcontribute`** | `3.0.2` | `D:\DESENVOLVIMENTO\npm-global\gitcontribute.cmd` (Go Win64 `amd64`) | Somente-leitura; SQLite em `%LOCALAPPDATA%\gitcontribute\Data\gitcontribute.db` |
| **`internalcot`** | `0.2.3` | `D:\DESENVOLVIMENTO\npm-global\internalcot.cmd` | Harness offline `/v1/responses` mock em `127.0.0.1` |

### 2.2 Evolução do `cx-read.js v2.4`, `codex_token_guard.js v2.4` e `gpt_launcher.cs v2.4`
* **[cx-read.js](../src/runtime-tools/cx-read.js) `v2.4.0.0` (sobre a base `v2.3.0.0`):**
  * **Zero-Line-Prefix padrão (`--numbered` opt-in):** elimina o prefixo por linha `${k}| ` que desperdiçava `2–3` tokens/linha em leituras integrais, fatiadas, `--symbol` e `--context`;
  * **`--symbol <fn1[,fn2]> <arq>`:** extrai funções/classes exatas via `leantoken.exe --json read --symbol <sym>` (com fallback estrutural por chaves) e registra as faixas entregues no store da sessão;
  * **Deduplicação Cross-Mode + Delta-Read (`store.ranges`, `TTL 45 min`):** faixas já entregues por `--context`, `--symbol` ou `arq:ini-fim` são omitidas em leituras subsequentes do mesmo arquivo (`/* [OMITTED L<s>-<e> ...] */`) e releituras integrais usam recibo ultracompacto (`[UNCHANGED sha256=<12hex> <arq> L1-<N> — use --force]`);
  * **`--context` com filtro de ruído e teto real de budget:** aplica fator `0,68x` no `--budget` repassado ao `leantoken`, `--max-fragments 6`, `--focus src/**` em tarefas de código, descarta JSONs de resultados gerados (`bench_*.json`, `*_results.json`, `*-ledger.json`, `*-hotspots.json`) e aplica `charCap = budget * 3,6`;
  * **`--json-query` sem envelope de telemetria:** modo resumo usa `--projection collapsed --array-sample-size 1 --max-tokens 420`, remove `meta`/`sources`/`kind` do stdout do `leantoken` e abrevia hashes/IDs `>= 40` chars no resumo (preservando valores completos em queries explícitas JSON Pointer/JMESPath).
* **[codex_token_guard.js](../src/runtime-tools/codex_token_guard.js) `v2.4.0.0`:**
  * Bloqueio preventivo (`decision: "block"`) contra wizards `setup` globais (`leantoken|flameox|gitcontribute|internalcot|jacobian|rea-agents setup`) e contra qualquer escrita/mutação direta em `C:\Users\conta\.codex\` ou `AppData\Roaming\Codex` (preservando `.codex-profiles`);
  * Auto-rewrite `0-retry-turn` de `Get-Content`/`cat`/`type` bruto em `.json` `> 18.432 B` (exceto lockfiles) para `node "<cx-read.js>" --json-query "<arq>"`.
* **[gpt_launcher.cs](../src/launcher/gpt_launcher.cs) `v2.4.0.0`:**
  * `model_instructions.md` atualizado com `--symbol <fn1,fn2> <arq>` e batching V8 em célula única (`Promise.all([...])`);
  * `CleanupExpiredReadReceipts(codexHome)` remove recibos `.tmp/cx-read-receipts.json` com idade `> 45 min` no boot;
  * `[mcp_servers.leantoken]` (`args = ["mcp", "--result-mode", "text"]`) injetado **exclusivamente** em `deep.config.toml`, mantendo `0` MCPs nos `4` perfis econômicos (`default`, `xhigh`, `mid`, `fast`), validados `5/5` com `codex.exe app-server --strict-config --print-startup-config` (`rc = 0`).

### 2.3 Validação `--strict-config` e Invariante Zero-MCP (`5/5` Perfis)
| Perfil | `app-server --strict-config --print-startup-config` | `[mcp_servers.*]` | `PROMPT_INPUT` em `cwd=REACODEX` (`raw / compact o200k`) |
| :--- | :---: | :---: | ---: |
| **`default` (`config.toml`)** | `rc = 0` | `0` (`has_mcp=False`) | `6.902 / 6.834` (inclui `AGENTS.md` do repo) |
| **`xhigh` (`xhigh.config.toml`)** | `rc = 0` | `0` (`has_mcp=False`) | `6.900 / 6.832` |
| **`mid` (`mid.config.toml`)** | `rc = 0` | `0` (`has_mcp=False`) | `6.900 / 6.832` |
| **`fast` (`fast.config.toml`)** | `rc = 0` | `0` (`has_mcp=False`) | `6.716 / 6.648` |
| **`deep` (`deep.config.toml`)** | `rc = 0` | `node_repl` + `leantoken` (`--result-mode text`) | — (modo expandido sob demanda) |

---

## 3. Camada 2 — Resultados Empíricos da Bancada Forense & Tática (`0` Tokens Pagos)

### 3.1 Benchmark Multi-Turno `O(N^2)` (`v2.3` vs `v2.4`) + `leantoken episode audit`
Artefato: [bench_v23_morluto_suite_results.json](../forensics/benchmarks/bench_v23_morluto_suite_results.json) (gerado por [leantoken_codex_audit.py](../forensics/benchmarks/leantoken_codex_audit.py), `schema_version = 2`, `tiktoken o200k_base`, `0` tokens pagos):

| Braço do Episódio | Turnos | Tool Outputs (`o200k`) | Wire Acumulado `/responses` (`o200k`) | Economia vs `raw` (Tool / Wire) | Economia vs `v2.3` (Tool / Wire) |
| :--- | :---: | ---: | ---: | :---: | :---: |
| **`raw_full_read`** (leitura bruta integral) | `4` | `44.085` | `155.306` | baseline | — |
| **`cx_read_v22_no_dedup`** (`--no-dedup --numbered`) | `4` | `13.000` | `51.384` | `-70,51%` / `-66,91%` | — |
| **`cx_read_v23` (baseline histórico congelado)** | `4` | `7.313` | `40.688` | `-83,41%` / `-73,80%` | baseline |
| **`cx_read_v23_numbered`** (`v2.4` `--context`/`--json-query`, `--numbered` leitura integral) | `4` | `5.782` | `36.477` | `-86,88%` / `-76,51%` | `-20,94%` / `-10,35%` |
| **`cx_read_v24_4turn`** (`--context` limpo `1.161t`, `--symbol` `3.134t`, T3 dedup `65t`, `--json-query` `216t`) | `4` | **`4.576`** | **`32.712`** | **`-89,62%` / `-78,94%`** | **`-37,43%` / `-19,60%`** |
| **`cx_read_v24_v8_batched_2turn`** (mesma carga `v2.4` em 2 turnos via V8 `Promise.all`) | **`2`** | **`4.577`** | **`18.249`** | **`-89,62%` / `-88,25%`** | **`-37,41%` / `-55,15%`** |

* Ganhos cirúrgicos verificados na `v2.4` vs `v2.3`: `--context` caiu de `2.189t` → `1.161t` (`-47,0%`, agora abaixo do budget `1.600`), `--json-query` caiu de `1.184t` → `216t` (`-81,8%`), e o batching V8 em 2 turnos cortou o custo fixo de prefixo pela metade (`-44,21%` no wire vs `v2.4` 4 turnos).
* Auditoria normalizada `leantoken --json episode audit --adapter mcp-wire-report-v2` sobre `v2.4`: executada com `rc = 0` e incorporada no JSON final.

### 3.2 Profiling de Runtime (`flameox_reacodex_profile.py`)
Artefato: [flameox-runtime-ledger.json](../forensics/flameox-runtime-ledger.json) (gerado por [flameox_reacodex_profile.py](../forensics/benchmarks/flameox_reacodex_profile.py), 3 repetições por alvo):

| Alvo Local (`0` tokens pagos) | `exit_code` | Mediana (`ms`) | Média (`ms`) | `stdout` (`B`) | `evidence_id` |
| :--- | :---: | ---: | ---: | ---: | :--- |
| `gpt.exe --dry-run` (`default`) | `0` | `147,91` | `656,00` | `1.408` | `fx_direct_fff00aafc608d367650ff9b1d57589a5` |
| `gpt.exe --dry-run --fast` | `0` | `153,55` | `216,07` | `1.437` | `fx_direct_892e02b73baf098f9b5440e7b5c50d5e` |
| `cx-read.js --outline gpt_launcher.cs` | `0` | `436,13` | `575,71` | `6.804` | `fx_direct_fab5f541a06e12bad0dfd441b43648a8` |
| `cx-read.js --ast-outline gpt_launcher.cs` | `0` | `451,52` | `448,69` | `6.804` | `fx_direct_9252d63ec97d57833175489f70bef976` |
| `cx-slim.js --max-lines 25 "git status -sb"` | `0` | `147,23` | `143,80` | `735` | `fx_direct_cd17a048f961c270d14ec801f98797bb` |

> [!WARNING]
> **Limitação Upstream Verificada (`flameox==0.2.10` no Windows):** No Python 3.12 sobre Windows UCRT, `flameox/command_binding.py:200-222` compara `_fingerprint_metadata(os.fstat(fd))` (`st_dev=0, st_ino=0` no UCRT) contra `_fingerprint_metadata(canonical_target.stat())` (volume/inode NTFS reais), disparando `OSError: Executable target changed before fingerprinting.` -> `DomainError: Executable target cannot be read.` no próprio `sys.executable` antes de lançar o alvo. O script sonda `flameox capture --provider direct` primeiro e, ao detectar essa falha conhecida no Windows, registra explicitamente `bug_code: "flameox_0_2_10_win32_ucrt_fstat_inode_mismatch"` no ledger e realiza a medição determinística direta em Python (ativando `flameox capture` automaticamente assim que o upstream corrigir o bug).

### 3.3 Varredura Estática de Hotspots `O(N^2)` (`smokinggun 5.0.0`)
Artefato: [smokinggun-hotspots.json](../forensics/smokinggun-hotspots.json) (gerado por [rea-smokinggun-scan.ps1](../scripts/rea-smokinggun-scan.ps1)):
* **Escopo auditado offline:** `9` arquivos (`1` C#, `4` JS, `4` Python em `src/` + `forensics/benchmarks/`), `0` arquivos modificados.
* **Candidatos detectados:** **`73`** (`high: 2`, `medium: 71`), sendo `sort-in-loop: 2`, `nested-or-callback-loop: 33`, `membership-in-loop: 19`, `typescript-collection-operation-in-loop: 15`, `python-collection-membership-in-loop: 2`, `repeated-scan: 2`.
* **Uso em bundles do Codex Desktop:** aceita `-TargetPath <dir>` para auditar `app.asar` / `webview.asar` desempacotados em pasta temporária fora do repositório.

### 3.4 Radar Upstream (`gitcontribute 3.0.2`) e Probe `/v1/responses` SSE (`internalcot 0.2.3`)
* **[codex-upstream-radar.ps1](../scripts/codex-upstream-radar.ps1):** validado em `-Action Doctor` (`gitcontribute 3.0.2 windows/amd64`, `rc = 0`, corpus isolado em `%LOCALAPPDATA%\gitcontribute\Data\gitcontribute.db`, zero mutação no GitHub). Suporta `-Action SyncContext | Radar | SearchCode` sobre `openai/codex`.
* **[responses_cot_probe.py](../forensics/benchmarks/responses_cot_probe.py)** + [internalcot_probe_results.json](../forensics/benchmarks/internalcot_probe_results.json) (`schema_version = 2`, mock SSE local `127.0.0.1`, `0` tokens pagos): compara lado a lado o fluxo original `internalcot observe` (2 rodadas HTTP + tool schema) contra `Single-Pass Chain-of-Draft SSE` (1 rodada HTTP, `0` tool schemas, demuxer streaming `<draft>...</draft>` → `stderr` e resposta `"391"` → `stdout`):

| Arquitetura `/v1/responses` SSE | Rodadas HTTP | Overhead Fixo / Rodada (`o200k`) | Overhead Fixo Total | Scratchpad (`stderr`) | Resposta (`stdout`) | Wire Total (`o200k`) |
| :--- | :---: | ---: | ---: | ---: | ---: | ---: |
| **`internalcot_2round_tool`** (`observe` + tool schema) | `2` | `246` (`140` instr + `106` schema) | `492` | `69` | `1` | `715` |
| **`single_pass_cod_stream`** (`<draft>` streaming demuxer) | **`1`** (`-50,0%`) | **`28`** (`28` instr + `0` schema) | **`28`** (`-94,31%`) | **`27`** (`-60,87%`) | `1` | **`76`** (**`-89,37%`**) |

* Economia verificada do `Single-Pass CoD` sobre `internalcot_2round_tool`: **`-639` tokens/turno no fio** (`715` → `76` tokens `o200k_base`, mantendo separação estrita `stderr`/`stdout` e validação `internalcot note --no-pace --receipt`: `recorded=true`, `9t` stderr / `33t` recibo).

---

## 4. Playbook Forense `morluto/awesome-reverse-engineering` Mapeado ao Codex Desktop

Matriz prática curada a partir de [morluto/awesome-reverse-engineering](https://github.com/morluto/awesome-reverse-engineering) para os 4 domínios binários/protocolo do Codex Desktop no Windows:

| Domínio Alvo no Codex Desktop | Ferramentas Selecionadas (`awesome-reverse-engineering`) | Aplicação Direta no REACODEX |
| :--- | :--- | :--- |
| **1. Electron / `app.asar` / V8 `.owl-cjs-cache` & Bundles JS** | **`hexvero`**, **`webcrack`**, **`jscdec`** + workers REA (`#javascript-analysis-worker`, `#web-bundle-analysis-worker`) | Triagem estática de canais IPC/preload (`hexvero`), desempacotamento e desofuscação de chunks JS (`webcrack`), inspeção de bytecode V8 Ignition `.jsc`/cache (`jscdec`) e reconciliação estático-runtime via REA. |
| **2. WebAssembly (`webview.asar`: `Walnut` Webcil ECMA-335, `browser-accessibility` SwiftWasm, `orbit-characters`)** | **`wasm-tools`** (Bytecode Alliance) + REA (`inspect_wasm_artifact`, `inspect_managed_artifact`) | Conversão/validação WAT e inspeção de seções/imports/exports dos `35` módulos WASM embarcados, combinada com extração ECMA-335 de assemblies Webcil. |
| **3. `codex.exe` (`Rust PE32+`), `codex-code-mode-host.exe` e Addons N-API `.node`** | **`Ghidra`**, **`ghidriff`**, **`BinDiff`**, **`Diaphora`**, **`Fission`**, **`Frida`** / **`QBDI`** | Binary diffing entre builds alpha sucessivos de `codex.exe` (`ghidriff`/`BinDiff`/`Diaphora`) para detectar novas feature flags, chaves `ConfigToml` e mudanças de protocolo; descompilação JSON via `Fission` e instrumentação controlada (`Frida`/`QBDI`) apenas em perfis isolados. |
| **4. Protocolo de Fio (`HTTP/2 SSE /responses`, `app-server` WebSocket, `MASQUE/Noise`)** | **`mitmproxy`**, **`friTap`**, **`Wireshark`** | Captura e medição exata de payloads SSE/WebSocket (`mitmproxy` com scripts Python + `tiktoken o200k_base`), extração controlada de chaves TLS em laboratório isolado (`friTap`) e dissecação HTTP/2 + QUIC/MASQUE (`Wireshark`). |
