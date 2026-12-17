# Matriz Paramétrica e Experimental Completa para o `gpt.exe v2.0` — Modelos, Funções, Desempenho e Tokens

> [!NOTE]
> **Protocolo Forense (`/rea-orchestrator`):** Executado sob `REA Core 7.0.0` (`evidence_format: 2`, servidor `rea-forensics-kit_rea`), introspecção local offline (`codex.exe 0.178.0-alpha.5`), leitura estática PE64 (`.rdata`/`.pdata` + `dumpbin.exe /DISASM /RANGE`, **zero Ghidra em PEs >50 MB**) e benchmarks locais `N = 7` no Windows 11. **0 tokens pagos gastos**, **Conta 1 100% intocada**, **zero segredos** e `accountId` mascarado com `sha256[:12]`.
> **Artefato JSON Bruto Estruturado:** [forensics/codex-v2-parametric-matrix.json](./../forensics/codex-v2-parametric-matrix.json) | **Referências Cruzadas:** [docs/07-dissecacao-v8-sqlite-sandbox-cua.md](./07-dissecacao-v8-sqlite-sandbox-cua.md), [docs/09-auditoria-completa-primaria-wasm-nativos-ghidra.md](./09-auditoria-completa-primaria-wasm-nativos-ghidra.md), [src/launcher/gpt_launcher.cs](./../src/launcher/gpt_launcher.cs).

---

## 0. Ledger Forense REA `E0` (`REA Core 7.0.0`, `evidence_format: 2`)

- **Registros `E0` exportados:** `13` (`unknowns = 0`, `evidence_format = 2`).

| # | Alvo | Operação REA (`E0`) | Formato / Arch | SHA-256 (`[Observação]`) | `evidence_id` |
| ---: | :--- | :--- | :--- | :--- | :--- |
| 1 | `codex.exe` | `inspect_pe_unwind_ranges` | `pe / x86_64` | `99abe8e68b162c0fea1b4ebd536bd71d15bfb573f5fd884bc1782c8b2cbc1a44` | `ev_1bb1297ee8ac9b78024c107da616bb9e3a6c7cd2ccf5e47af9221da5d5315f22` |
| 2 | `codex-code-mode-host.exe` | `inspect_rust_binary` | `pe / x86_64` | `f5443948d96afbd8522a8b4992786bd2ec1bfde25702abea882e177ad3c93d29` | `ev_2b11396168ff0f111ecd3366749ed2b3c556de31132aa686dfe41ce00b90c42b` |
| 3 | `gpt.exe` | `inspect_managed_artifact` | `pe / x86_64` | `684844b5ca44ca85ddfa0341fb4081a4c556824746dbe750676b36a5a54d9e49` | `ev_2b5708fa53932b9701eaef30d218cebd2529bd0aa2aee5dc8c37248040d5d7c1` |
| 4 | `app.asar` | `inspect_artifact` | `asar / —` | `3037e1c0b361f13e5150af8fc0d64c103a85c821971f241eaa36a46a83ef8023` | `ev_6279cc874e9b1999236055ebe4a4a6098c52c872c036f8f8b1df4c8f2dc9717b` |
| 5 | `codex-code-mode-host.exe` | `inspect_binary_hardening` | `pe / x86_64` | `f5443948d96afbd8522a8b4992786bd2ec1bfde25702abea882e177ad3c93d29` | `ev_70d23ee54a6b6f78f03bbcdeeddc4d411b4de33ad3ff84181cfc2b31be7b5266` |
| 6 | `codex.exe` | `inspect_binary_hardening` | `pe / x86_64` | `99abe8e68b162c0fea1b4ebd536bd71d15bfb573f5fd884bc1782c8b2cbc1a44` | `ev_a58c2b1207a43ef343f357cb86d0a19388e9d4505d4d6a9ab84edd2ab5679b75` |
| 7 | `codex.exe` | `inspect_rust_binary` | `pe / x86_64` | `99abe8e68b162c0fea1b4ebd536bd71d15bfb573f5fd884bc1782c8b2cbc1a44` | `ev_b0a0b65c5524d0ac740ae2db66f8bf9461b095303a6cadb369777897cefc89e7` |
| 8 | `codex.exe` | `inspect_rust_binary` | `pe / x86_64` | `99abe8e68b162c0fea1b4ebd536bd71d15bfb573f5fd884bc1782c8b2cbc1a44` | `ev_b8fa5ce87ed60983c14174a62ac83b6f9fa46dec0e95f94758f68b3e1e55af8a` |
| 9 | `gpt.exe` | `inspect_managed_artifact` | `pe / x86_64` | `684844b5ca44ca85ddfa0341fb4081a4c556824746dbe750676b36a5a54d9e49` | `ev_c3142c772dbe4b5e6b021208680d4264465831c45bc7122b4d2f0a039d8fcfce` |
| 10 | `codex-code-mode-host.exe` | `inspect_pe_unwind_ranges` | `pe / x86_64` | `f5443948d96afbd8522a8b4992786bd2ec1bfde25702abea882e177ad3c93d29` | `ev_c86132a5e7ca8ad0ab17566bdec03df4ed410b800b724376c47993c160417379` |
| 11 | `app.asar` | `inspect_artifact` | `asar / —` | `3037e1c0b361f13e5150af8fc0d64c103a85c821971f241eaa36a46a83ef8023` | `ev_d116a4bc989fbb9e38ce5b43dcc571b5f1ecdadb0de09e35ec709cdff1912db3` |
| 12 | `codex-code-mode-host.exe` | `inspect_rust_binary` | `pe / x86_64` | `f5443948d96afbd8522a8b4992786bd2ec1bfde25702abea882e177ad3c93d29` | `ev_f3b77b4798667e3531bdc40e35096ececd18301db5e721043e7b75432ecac73c` |
| 13 | `app.asar` | `inventory_artifact` | `asar / —` | `3037e1c0b361f13e5150af8fc0d64c103a85c821971f241eaa36a46a83ef8023` | `ev_f8b67578af7ae2e3f3c3f1a5c53600b0bee53d0ff6aec3b73b324f42301d84be` |

---

## Bloco 1 — Matriz Completa de Modelos, Capabilities e Pesos de Cota (`models_cache.json` + `debug models` + `model/list` + `account/rateLimits/read`)

- **Cobertura de Fontes (`[Observação]`):** União de **`16` slugs** (`13` em `conta2/models_cache.json` [etag `W/"72f3761f02c6d5430cbb4b4487bd49e9"`, fetched `2026-12-17T07:30:50.600438700Z`, identity mascarada `f9eeccb1e6e5b58ac9631b2c02e18a3edc4b2deda4f67e404a06e3be4b735acc`], `15` em `codex.exe debug models`, `15` em `model/list` limpo e `13` em `model/list` da `conta2`).

### 1.1 Catálogo Integral de Modelos — Janelas, Auto-Compact, Truncamento e Níveis de Raciocínio

| # | Slug | Nome | Fontes (`MC/DM/RPC2`) | Visibilidade / Tier | `context_window` | `max_context` | `eff%` / Auto-Compact Efetivo | `truncation_policy` | Default Effort | `supported_reasoning_levels` |
| ---: | :--- | :--- | :---: | :--- | ---: | ---: | ---: | :--- | :--- | :--- |
| 1 | `gpt-6.3-astra` | GPT-6.3-Astra | `S/S/S` | list (p=1, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra, persistent` |
| 2 | `gpt-6.2-astra` | GPT-6.2-Astra | `S/S/S` | list (p=2, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 3 | `gpt-6.2-sol` | GPT-6.2-Sol | `S/S/S` | list (p=3, hidden=False) | 500.000 | 872.000 | 95% / 475.000 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 4 | `gpt-reserve` | GPT-Reserve | `S/N/S` | hide (p=4, hidden=True) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max` |
| 5 | `gpt-6.1-terra` | GPT-6.1 Terra | `S/S/S` | list (p=5, hidden=False) | 500.000 | 872.000 | 95% / 475.000 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 6 | `gpt-6.1-sol` | GPT-6.1-Sol | `S/S/S` | list (p=6, hidden=False) | 500.000 | 872.000 | 95% / 475.000 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 7 | `gpt-6-astra` | GPT-6-Astra | `S/S/S` | list (p=7, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 8 | `gpt-6-sol` | GPT-6-Sol | `S/S/S` | list (p=8, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max, ultra` |
| 9 | `gpt-6-luna` | GPT-6-Luna | `S/S/S` | list (p=9, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max` |
| 10 | `gpt-5.6-sol` | GPT-5.6-Sol | `S/S/S` | hide (p=10, hidden=True) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 11 | `gpt-5.6-terra` | GPT-5.6-Terra | `S/S/S` | hide (p=11, hidden=True) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max, ultra` |
| 12 | `gpt-5.6-luna` | GPT-5.6-Luna | `S/S/S` | list (p=12, hidden=False) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max` |
| 13 | `codex-auto-review` | Codex Auto Review | `S/S/S` | hide (p=13, hidden=True) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max` |
| 14 | `gpt-daybreak-blue-latest` | Daybreak Blue | `N/S/N` | hide (p=12, hidden=True) | 272.000 | 872.000 | 95% / 258.400 | `tokens:10000` | `low` | `low, medium, high, xhigh, max, ultra` |
| 15 | `gpt-daybreak-red-latest` | Daybreak Red | `N/S/N` | hide (p=13, hidden=True) | 372.000 | 372.000 | 95% / 353.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh, max, ultra` |
| 16 | `gpt-5.5` | GPT-5.5 | `N/S/N` | list (p=14, hidden=False) | 272.000 | 272.000 | 95% / 258.400 | `tokens:10000` | `medium` | `low, medium, high, xhigh` |

### 1.2 Tamanho Exato de `base_instructions` (`o200k_base`) e Capabilities por Modelo

| # | Slug | `base_instructions` (Bytes / Toks `o200k` / SHA12) | `tool_mode` / `shell_type` | `apply_patch` | `detail=original` / Modalidades | `service_tiers` / `speed` | `multi_agent` | `experimental_supported_tools` |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `gpt-6.3-astra` | 18.161 B / **3.471 t** (`6e6fec53f844`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image,audio]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `request_user_input_async, send_message_to_user_async, clock, literature_search_query, multi_agent_v2_in_code_mode` |
| 2 | `gpt-6.2-astra` | 25.959 B / **5.059 t** (`aa47d2dee261`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `request_user_input_async, send_message_to_user_async, clock, literature_search_query, multi_agent_v2_in_code_mode` |
| 3 | `gpt-6.2-sol` | 25.959 B / **5.059 t** (`aa47d2dee261`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `request_user_input_async, send_message_to_user_async, clock, literature_search_query, multi_agent_v2_in_code_mode` |
| 4 | `gpt-reserve` | 0 B / **0 t** (`—`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v1` (—) | `—` |
| 5 | `gpt-6.1-terra` | 21.183 B / **4.079 t** (`4ddce5803b63`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `send_user_message_async, clock` |
| 6 | `gpt-6.1-sol` | 21.534 B / **4.143 t** (`d12e6dbdfd4a`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `send_user_message_async, clock` |
| 7 | `gpt-6-astra` | 21.183 B / **4.079 t** (`4ddce5803b63`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (xhigh) | `send_user_message_async, clock` |
| 8 | `gpt-6-sol` | 18.754 B / **3.631 t** (`a8567d97e0fb`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (—) | `send_user_message_async, clock` |
| 9 | `gpt-6-luna` | 17.799 B / **3.452 t** (`e52174f354e3`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (—) | `send_user_message_async, clock` |
| 10 | `gpt-5.6-sol` | 17.766 B / **3.552 t** (`a91357a1cd27`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (—) | `—` |
| 11 | `gpt-5.6-terra` | 17.766 B / **3.552 t** (`a91357a1cd27`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v2` (—) | `—` |
| 12 | `gpt-5.6-luna` | 17.766 B / **3.552 t** (`a91357a1cd27`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v1` (—) | `—` |
| 13 | `codex-auto-review` | 17.766 B / **3.552 t** (`a91357a1cd27`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `v1` (—) | `—` |
| 14 | `gpt-daybreak-blue-latest` | 17.766 B / **3.552 t** (`a91357a1cd27`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`[]` speed=`[]` | `v2` (—) | `—` |
| 15 | `gpt-daybreak-red-latest` | 17.765 B / **3.552 t** (`0972574f9d43`) | `code_mode_only` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`[]` speed=`[]` | `v2` (—) | `—` |
| 16 | `gpt-5.5` | 21.473 B / **4.429 t** (`2351631dfc56`) | `—` / `unified_exec` | `freeform` | `orig=True` / `[text,image]` | tiers=`['priority']` speed=`['fast']` | `—` (—) | `—` |

### 1.3 `account/rateLimits/read` (`conta2`, `accountId` mascarado) e Comportamento de `LunaReserve`

- **`accountId` mascarado:** `sha256:15736ad56b31` | **`ordinaryUsageAllowed`:** `True` | **Diferença de payload entre `supportsLunaReserve: true` vs `false` na conta Plus atual:** `False`.
- **Buckets em `rateLimitsByLimitId` (`false`):** `['codex']` | **(`true`):** `['codex']`.

| Modo `supportsLunaReserve` | Bucket Key | `limitId` | `planType` | `normalModelSlug` | Janela 5h (`300m`) `used%` / `resetsAt` | Janela 7d (`10080m`) `used%` / `resetsAt` | `credits` (`has/unlim/bal`) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `false` | `codex` | `codex` | `plus` | `—` | **63%** (`300m`, epoch `1797501984`) | **43%** (`10080m`, epoch `1797968738`) | `False/False/0` |
| `true` | `codex` | `codex` | `plus` | `—` | **63%** (`300m`, epoch `1797501984`) | **43%** (`10080m`, epoch `1797968738`) | `False/False/0` |

- **Semântica de `LunaReserve` (`.rdata` + `app.asar`):** O parâmetro `supportsLunaReserve` sinaliza ao backend de rate-limits se o cliente suporta o bucket de fallback/reserva do modelo `gpt-reserve` / `gpt-6-luna` (`codex_exe_refs=11`, `app_asar_refs=0`). Na assinatura `plus` ativa sem bucket secundário habilitado, ambos os modos retornam exclusivamente o bucket `codex` idêntico (`63%` na janela 5h e `43%` na janela 7d).

### 1.4 Correlação Empírica de Cota (`rollout-*.jsonl` da `conta2` × `usedPercent` 5h e 7d)

- **Amostra Auditada (somente metadados numéricos):** `29` arquivos `rollout-*.jsonl`, `943` turnos registrados.

#### Consumo Total por Modelo e `service_tier`

| Modelo | `service_tier` | Turnos | `input_tokens` | `cached_input` | `uncached_input` | `output_tokens` | `reasoning_output` | `total_tokens` |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `gpt-6.3-astra` | `standard` | 917 | 25.870.583 | 23.006.966 | 2.863.617 | 609.396 | 76.101 | **26.479.979** |
| `gpt-6.2-sol` | `standard` | 20 | 234.639 | 188.762 | 45.877 | 10.443 | 1.619 | **245.082** |
| `gpt-6.1-terra` | `standard` | 6 | 48.852 | 30.679 | 18.173 | 1.741 | 64 | **50.593** |

#### Janelas Ativas e Estimativa Empírica de Tokens por `1%` de `usedPercent`

| Janela | Duração | `usedPercent` | Turnos na Janela | `total_tokens` | `uncached_in + output` | `output_tokens` | `total_tokens / 1%` | `(uncached_in + out) / 1%` | `output / 1%` |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Ativa 5h (`primary`) | `300m` | **63%** | 150 | 4.583.208 | 654.102 | 97.843 | **72.749,3** | **10.382,6** | 1.553,1 |
| Ativa 7d (`secondary`) | `10080m` | **43%** | 943 | 26.775.654 | 3.549.247 | 621.580 | **622.689,6** | **82.540,6** | 14.455,3 |

#### Histórico de Janelas `5h` (`300 min`) nos Rollouts com Delta Observável (`ΔusedPercent > 0`)

| `resets_at` (UTC) | `min% -> max%` (`Δ%`) | Turnos (`span`) | `total_tokens` | `uncached + out` | `output` | `total / 1%` | `(uncached+out) / 1%` | Modelos / Tiers |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | :--- |
| `2026-12-16T04:21:48+00:00` | `97.0% -> 100.0%` (**+3.0%**) | 13 | 258.824 | 30.979 | 3.781 | 86.274,7 | 10.326,3 | `gpt-6.3-astra\|standard` |
| `2026-12-16T06:23:04+00:00` | `52.0% -> 92.0%` (**+40.0%**) | 77 | 3.352.504 | 164.561 | 27.344 | 83.812,6 | 4.114,0 | `gpt-6.3-astra\|standard` |
| `2026-12-16T09:24:18+00:00` | `0.0% -> 70.0%` (**+70.0%**) | 241 | 4.640.782 | 524.863 | 131.658 | 66.296,9 | 7.498,0 | `gpt-6.1-terra\|standard, gpt-6.3-astra\|standard` |
| `2026-12-16T09:24:19+00:00` | `3.0% -> 66.0%` (**+63.0%**) | 218 | 4.417.353 | 490.977 | 128.012 | 70.116,7 | 7.793,3 | `gpt-6.3-astra\|standard` |
| `2026-12-16T15:25:30+00:00` | `2.0% -> 72.0%` (**+70.0%**) | 136 | 3.751.190 | 671.040 | 97.080 | 53.588,4 | 9.586,3 | `gpt-6.1-terra\|standard, gpt-6.3-astra\|standard` |
| `2026-12-16T22:06:31+00:00` | `0.0% -> 14.0%` (**+14.0%**) | 24 | 938.918 | 138.900 | 25.211 | 67.065,6 | 9.921,4 | `gpt-6.3-astra\|standard` |
| `2026-12-17T01:44:07+00:00` | `1.0% -> 42.0%` (**+41.0%**) | 92 | 2.661.308 | 480.118 | 57.941 | 64.910,0 | 11.710,2 | `gpt-6.2-sol\|standard, gpt-6.3-astra\|standard` |
| `2026-12-17T06:45:06+00:00` | `2.0% -> 97.0%` (**+95.0%**) | 207 | 6.537.015 | 832.779 | 178.974 | 68.810,7 | 8.766,1 | `gpt-6.3-astra\|standard` |
| `2026-12-17T10:06:24+00:00` | `0.0% -> 63.0%` (**+63.0%**) | 149 | 4.564.933 | 652.949 | 97.680 | 72.459,3 | 10.364,3 | `gpt-6.3-astra\|standard` |

#### Histórico de Janelas `7d` (`10080 min`) nos Rollouts

| `resets_at` (UTC) | `min% -> max%` (`Δ%`) | Turnos (`span`) | `total_tokens` | `uncached + out` | `output` | `total / 1%` | `(uncached+out) / 1%` | Modelos / Tiers |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | :--- |
| `2026-12-22T17:50:20+00:00` | `31.0% -> 57.0%` (**+26.0%**) | 416 | 9.629.555 | 1.405.623 | 259.077 | 370.367,5 | 54.062,4 | `gpt-6.1-terra\|standard, gpt-6.3-astra\|standard` |
| `2026-12-22T17:50:21+00:00` | `32.0% -> 54.0%` (**+22.0%**) | 355 | 8.149.341 | 1.198.501 | 225.863 | 370.424,6 | 54.477,3 | `gpt-6.3-astra\|standard` |
| `2026-12-22T17:50:23+00:00` | `42.0% -> 42.0%` (**+0.0%**) | 1 | 15.902 | 5.070 | 4.962 | — | — | `gpt-6.3-astra\|standard` |
| `2026-12-22T19:45:38+00:00` | `24.0% -> 43.0%` (**+19.0%**) | 943 | 26.775.654 | 3.549.247 | 621.580 | 1.409.244,9 | 186.802,5 | `gpt-6.3-astra\|standard` |
| `2026-12-23T20:43:53+00:00` | `0.0% -> 0.0%` (**+0.0%**) | 1 | 12.064 | 12.064 | 401 | — | — | `gpt-6.3-astra\|standard` |
| `2026-12-23T20:44:07+00:00` | `0.0% -> 22.0%` (**+22.0%**) | 299 | 9.198.323 | 1.312.897 | 236.915 | 418.105,6 | 59.677,1 | `gpt-6.2-sol\|standard, gpt-6.3-astra\|standard` |

---

## Bloco 2 — Dicionário Integral das `109` Chaves Raiz de `ConfigToml` e Todas as Sub-Tabelas (`config/read` + `generate-json-schema --experimental` + `.rdata` + `--strict-config`)

- **Exportação JSON Schema:** `499` arquivos JSON (`v2/ConfigReadResponse.json` projeta apenas `26` chaves públicas via RPC `config/read`, enquanto o parser Rust `ConfigToml` em `codex.exe` [tabela PE64 `.rdata` @ `0x126ec310`] valida **`109` chaves raiz** sob `--strict-config` e **`21` structs de sub-tabelas**).
- **Descoberta Estrutural Crítica (`FeatureToml`):** Na versão `0.178.0-alpha.5`, `[features]` usa um enum `serde` *untagged* (`FeatureToml = bool | Table`), montando `CodeModeConfigToml` em **`[features.code_mode]`**, `AsyncCompactionConfigToml` em **`[features.async_compaction]`**, `ToolRegistryConfigToml` em **`[features.tool_registry]`**, `SendMessageToUserAsyncConfigToml` em **`[features.send_message_to_user_async]`**, `MultiAgentV2ConfigToml` em **`[features.multi_agent_v2]`**, `GuardianV2ConfigToml` em **`[features.guardianv2]`**, `GuardianV3ConfigToml` em **`[features.guardianv3]`**, `TokenBudgetConfigToml` em **`[features.token_budget]`**, `RolloutBudgetConfigToml` em **`[features.rollout_budget]`** e `NetworkProxyConfigToml` em **`[features.network_proxy]`**; já a chave raiz `[code_mode]` (`CodeModeToml`) aceita apenas `heartbeat_interval_s`.

### 2.1 Tabela Integral das `109` Chaves Raiz de `ConfigToml` (`#1` a `#109`)

| # | Chave Raiz (`config.toml`) | Em `config/read`? | Default Limpo (`config/read`) | Tipo / Enum Aceito (`--strict-config`) | Sub-tabela? | Impacto Direto |
| ---: | :--- | :---: | :--- | :--- | :---: | :--- |
| 1 | `model` | Sim | `—` | `string` | Não | Modelos |
| 2 | `daybreak` | Não | `—` | `a boolean` | Não | Modelos |
| 3 | `review_model` | Sim | `—` | `a string` | Não | Modelos |
| 4 | `model_provider` | Sim | `—` | `a string` | Não | Modelos |
| 5 | `model_context_window` | Sim | `—` | `i64` | Não | Modelos, Tokens |
| 6 | `model_auto_compact_token_limit` | Sim | `—` | `i64` | Não | Modelos, Tokens |
| 7 | `model_auto_compact_token_limit_scope` | Sim | `—` | ``total` or `body_after_prefix`` | Não | Modelos, Tokens |
| 8 | `model_post_turn_compact_threshold_percent` | Não | `—` | `u8` | Não | Modelos, Tokens |
| 9 | `approval_policy` | Sim | `—` | `enum(untrusted, on-failure, on-request, granular, never)` | Não | Funções |
| 10 | `approvals_reviewer` | Sim | `—` | `enum(user, auto_review, guardian_subagent)` | Não | Modelos, Funções |
| 11 | `auto_review` | Não | `—` | `struct AutoReviewToml` | Sim | Modelos |
| 12 | `browser_use` | Sim | `—` | `struct BrowserUseConfigToml` | Sim | Funções |
| 13 | `computer_use` | Sim | `—` | `struct ComputerUseConfigToml` | Sim | Funções |
| 14 | `shell_environment_policy` | Não | `{"inherit": null, "ignore_default_excludes": null, "exclude": null, "set": null, "include_only": null, "filters": null, "experimental_use_profile": null}` | `struct ShellEnvironmentPolicyTomlRaw` | Sim | Funções |
| 15 | `allow_login_shell` | Não | ``true`` | `a boolean` | Não | Funções, Desempenho |
| 16 | `sandbox_mode` | Sim | `—` | `enum(read-only, workspace-write, danger-full-access)` | Não | Funções |
| 17 | `allow_symlinked_codex_home` | Não | `—` | `a boolean` | Não | Funções/Operação |
| 18 | `sandbox_workspace_write` | Sim | `—` | `struct SandboxWorkspaceWrite` | Sim | Funções |
| 19 | `default_permissions` | Não | `—` | `a string` | Não | Funções |
| 20 | `permissions` | Não | `—` | `struct PermissionsToml` | Sim | Funções |
| 21 | `notify` | Não | `—` | `a sequence` | Não | Funções |
| 22 | `instructions` | Sim | `—` | `string` | Não | Tokens |
| 23 | `developer_instructions` | Sim | `—` | `string` | Não | Tokens |
| 24 | `include_permissions_instructions` | Não | ``true`` | `a boolean` | Não | Funções, Tokens |
| 25 | `include_apps_instructions` | Não | ``true`` | `a boolean` | Não | Funções, Tokens |
| 26 | `include_collaboration_mode_instructions` | Não | ``true`` | `a boolean` | Não | Tokens |
| 27 | `include_environment_context` | Não | ``true`` | `a boolean` | Não | Tokens |
| 28 | `include_environment_context_time` | Não | ``true`` | `a boolean` | Não | Tokens |
| 29 | `model_instructions_file` | Não | `—` | `path string` | Não | Modelos, Tokens |
| 30 | `compact_prompt` | Sim | `—` | `string` | Não | Tokens |
| 31 | `forced_chatgpt_workspace_id` | Sim | `—` | `string \| (Error: C:\Users\conta\AppData\Local\Temp\reacodex_b123_u__y_f6o\sc_probes\reacodex_sc_anwfb58o\config.toml...` | Não | Funções/Operação |
| 32 | `forced_login_method` | Sim | `—` | ``chatgpt` or `api`` | Não | Funções/Operação |
| 33 | `cli_auth_credentials_store` | Não | `file` | `enum(file, keyring, auto, ephemeral)` | Não | Funções/Operação |
| 34 | `mcp_servers` | Não | `{}` | `a map` | Sim | Funções |
| 35 | `mcp_enterprise_managed_auth` | Não | `—` | `struct McpEnterpriseManagedAuthConfig` | Sim | Funções |
| 36 | `mcp_oauth_credentials_store` | Não | `auto` | `enum(auto, file, keyring, disabled)` | Não | Funções |
| 37 | `mcp_oauth_callback_port` | Não | `—` | `u16` | Não | Funções |
| 38 | `mcp_oauth_callback_url` | Não | `—` | `string` | Não | Funções |
| 39 | `mcp_optional_startup_grace_ms` | Não | `—` | `u64` | Não | Funções |
| 40 | `model_providers` | Não | `{}` | `a map` | Sim | Modelos |
| 41 | `project_doc_max_bytes` | Não | `32768` | `usize` | Não | Desempenho, Tokens |
| 42 | `project_doc_fallback_filenames` | Não | `[]` | `a sequence` | Não | Tokens |
| 43 | `tool_output_token_limit` | Não | `—` | `usize` | Não | Funções, Tokens |
| 44 | `background_terminal_max_timeout` | Não | `300000` | `u64` | Não | Desempenho |
| 45 | `thread_unload_delay_secs` | Não | `—` | `u64` | Não | Desempenho |
| 46 | `js_repl_node_path` | Não | `—` | `string \| (path string)` | Não | Funções/Operação |
| 47 | `js_repl_node_module_dirs` | Não | `—` | `a sequence` | Não | Funções/Operação |
| 48 | `profile` | Não | `—` | `a string` | Não | Funções/Operação |
| 49 | `profiles` | Não | `{}` | `a map` | Sim | Funções/Operação |
| 50 | `history` | Não | `{"persistence": "save-all", "max_bytes": null}` | `struct History` | Sim | Tokens |
| 51 | `rollout_trace` | Não | `—` | `struct RolloutTraceToml` | Sim | Tokens |
| 52 | `sqlite_home` | Não | `—` | `string \| (path string)` | Não | Desempenho |
| 53 | `log_dir` | Não | `—` | `string \| (path string)` | Não | Funções/Operação |
| 54 | `file_opener` | Não | `vscode` | `enum(vscode, vscode-insiders, windsurf, cursor, none)` | Não | Funções/Operação |
| 55 | `tui` | Não | `—` | `struct Tui` | Sim | Desempenho |
| 56 | `hide_agent_reasoning` | Não | ``false`` | `a boolean` | Não | Modelos, Funções, Tokens |
| 57 | `show_raw_agent_reasoning` | Não | `—` | `a boolean` | Não | Modelos, Funções, Tokens |
| 58 | `model_reasoning_effort` | Sim | `—` | `string` | Não | Modelos, Tokens |
| 59 | `plan_mode_reasoning_effort` | Não | `—` | `string` | Não | Modelos, Tokens |
| 60 | `model_reasoning_summary` | Sim | `—` | `enum(auto, concise, detailed, none)` | Não | Modelos, Tokens |
| 61 | `model_verbosity` | Sim | `—` | `string only` | Não | Modelos, Tokens |
| 62 | `model_catalog_json` | Não | `—` | `path string` | Não | Modelos |
| 63 | `personality` | Não | `—` | `enum(none, friendly, pragmatic)` | Não | Modelos |
| 64 | `service_tier` | Sim | `—` | `string` | Não | Modelos, Tokens |
| 65 | `chatgpt_base_url` | Não | `https://chatgpt.com/backend-api/` | `string` | Não | Funções/Operação |
| 66 | `apps_mcp_product_sku` | Não | `—` | `a string` | Não | Funções |
| 67 | `responses` | Não | `—` | `struct ResponsesToml` | Sim | Funções/Operação |
| 68 | `responses_api_metadata` | Não | `—` | `a map` | Sim | Funções/Operação |
| 69 | `orchestrator` | Não | `—` | `struct OrchestratorToml` | Sim | Funções/Operação |
| 70 | `cloud` | Não | `—` | `struct CloudToml` | Sim | Funções/Operação |
| 71 | `openai_base_url` | Não | `—` | `a string` | Não | Funções/Operação |
| 72 | `audio` | Não | `—` | `struct RealtimeAudioToml` | Sim | Funções/Operação |
| 73 | `experimental_realtime_ws_base_url` | Não | `—` | `string` | Não | Modelos |
| 74 | `experimental_realtime_webrtc_call_base_url` | Não | `—` | `string` | Não | Modelos |
| 75 | `experimental_realtime_ws_model` | Não | `—` | `string` | Não | Modelos |
| 76 | `realtime` | Não | `—` | `struct RealtimeToml` | Sim | Modelos |
| 77 | `experimental_realtime_ws_backend_prompt` | Não | `—` | `string` | Não | Modelos, Tokens |
| 78 | `experimental_realtime_ws_startup_context` | Não | `—` | `string` | Não | Modelos, Tokens |
| 79 | `experimental_realtime_start_instructions` | Não | `—` | `string` | Não | Modelos, Tokens |
| 80 | `experimental_thread_store_endpoint` | Não | `—` | `a string` | Não | Desempenho |
| 81 | `experimental_thread_store` | Não | `—` | `internally tagged enum ThreadStoreToml` | Não | Desempenho |
| 82 | `projects` | Não | `—` | `a map` | Sim | Funções/Operação |
| 83 | `web_search` | Sim | `—` | `enum(disabled, cached, indexed, live)` | Não | Funções, Tokens |
| 84 | `tools` | Sim | `—` | `struct ToolsToml` | Sim | Funções |
| 85 | `tool_suggest` | Não | `—` | `struct ToolSuggestConfig` | Sim | Funções |
| 86 | `code_mode` | Não | `—` | `struct CodeModeToml` | Sim | Funções, Tokens |
| 87 | `agents` | Não | `—` | `struct AgentsToml` | Sim | Funções |
| 88 | `goals` | Não | `—` | `struct GoalsToml` | Sim | Funções/Operação |
| 89 | `memories` | Não | `—` | `struct MemoriesToml` | Sim | Modelos, Tokens |
| 90 | `skills` | Não | `—` | `struct SkillsConfig` | Sim | Funções, Tokens |
| 91 | `hooks` | Não | `—` | `struct HooksToml` | Sim | Funções |
| 92 | `plugins` | Não | `{}` | `struct PluginsConfigToml` | Sim | Funções, Tokens |
| 93 | `marketplaces` | Não | `{}` | `a map` | Sim | Funções/Operação |
| 94 | `features` | Não | `{"api_key_cyber_access_programs": true, "api_key_model_discovery": true, "auth_elicitation": true, "background_paginated_rollout_migration": false, "codex_apps_mcp_2026_07_28": false, "daybreak_program_propagation": false, "mcp_2026_07_28": false, "mcp_connection_sharing": true, "mcp_lazy_stdio_startup": true, "mcp_shared_repl_cwd": true, "memories": false, "mentions_v2": true, "realtime_frames_local": false, "remote_control": false, "remote_plugin": true, "chatgpt_account_switching": false, "tool_suggest": true, "windows_sandbox_service": false}` | `struct FeaturesToml` | Sim | Funções |
| 95 | `suppress_unstable_features_warning` | Não | `—` | `a boolean` | Não | Funções |
| 96 | `ghost_snapshot` | Não | `—` | `struct GhostSnapshotToml` | Sim | Funções/Operação |
| 97 | `project_root_markers` | Não | `[".git"]` | `a sequence` | Não | Funções/Operação |
| 98 | `check_for_update_on_startup` | Não | `—` | `a boolean` | Não | Desempenho |
| 99 | `disable_paste_burst` | Não | `—` | `a boolean` | Não | Desempenho |
| 100 | `analytics` | Sim | `—` | `struct AnalyticsConfigToml` | Sim | Desempenho |
| 101 | `feedback` | Não | `—` | `struct FeedbackConfigToml` | Sim | Desempenho |
| 102 | `apps` | Sim | `—` | `struct AppsConfigToml` | Sim | Funções |
| 103 | `desktop` | Sim | `—` | `a map` | Sim | Desempenho |
| 104 | `otel` | Não | `—` | `struct OtelConfigToml` | Sim | Desempenho |
| 105 | `windows` | Não | `—` | `struct WindowsToml` | Sim | Desempenho |
| 106 | `notice` | Não | `—` | `struct Notice` | Sim | Funções/Operação |
| 107 | `experimental_compact_prompt_file` | Não | `—` | `path string` | Não | Tokens |
| 108 | `experimental_use_unified_exec_tool` | Não | `—` | `a boolean` | Não | Funções |
| 109 | `oss_provider` | Não | `—` | `string` | Não | Modelos |

### 2.2 Dicionário Completo das `21` Sub-Tabelas de Configuração (`100%` dos Campos Extraídos do `.rdata`)

| Struct Rust (`codex.exe`) | Seção TOML | Offset `.rdata` | # Campos | Campos Completos (com Tipo `--strict-config` quando sondado) |
| :--- | :--- | :--- | ---: | :--- |
| `AnalyticsConfigToml` | `[analytics]` | `0x127f2548` | 1 | `enabled` |
| `AsyncCompactionConfigToml` | `[features.async_compaction]` | `0x126e4558` | 2 | `enabled` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `model_async_compact_threshold_percent` (Error: C:\Users\conta\AppData\Local\Temp\reac...) |
| `CodeModeConfigToml` | `[features.code_mode]` | `0x126e46e0` | 6 | `enabled` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `default_exec_yield_time_ms` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `experimental_show_cell_overhead` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `tool_input_schema_max_bytes` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `excluded_tool_namespaces` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `direct_only_tool_namespaces` (Error: C:\Users\conta\AppData\Local\Temp\reac...) |
| `CodeModeToml` | `[code_mode]` | `0x12901918` | 1 | `heartbeat_interval_s` (u32) |
| `FeedbackConfigToml` | `[feedback]` | `0x127f2548` | 1 | `enabled` |
| `GuardianV2ConfigToml` | `[features.guardianv2]` | `0x126e5340` | 21 | `async_elastic_budgeting`; `async_elastic_sections`; `sync_elastic_budgeting`; `sync_elastic_sections`; `transcript_mode`; `async_classifier_mode`; `async_classifier_conversation_token_limit`; `enabled`; `free_guardian`; `thread_context`; `persist_scores`; `classifier_instructions`; `review_threshold`; `max_tool_call_lag`; `reasoning_effort`; `max_action_tokens`; `max_classifier_instruction_tokens`; `reuse_parent_compaction`; `max_parent_compaction_tokens`; `review_scope`; `transcript` |
| `GuardianV3ConfigToml` | `[features.guardianv3]` | `0x126e54f8` | 7 | `shadow_board_limit_mib`; `message_board_in_memory`; `enabled`; `shadow_enabled`; `housekeeper`; `reviewer`; `max_instruction_tokens` |
| `History` | `[history]` | `0x129127d8` | 2 | `persistence`; `max_bytes` |
| `MemoriesToml` | `[memories]` | `0x12912450` | 16 | `version` (`v1` or `v2`); `dual_write` (a boolean); `disable_on_external_context` (a boolean); `no_memories_if_mcp_or_web_search` (a boolean); `generate_memories` (a boolean); `use_memories` (a boolean); `dedicated_tools` (a boolean); `max_raw_memories_for_consolidation` (usize); `max_unused_days` (i64); `max_rollout_age_days` (i64); `max_rollouts_per_startup` (usize); `min_rollout_idle_hours` (i64); `min_rate_limit_remaining_percent` (i64); `extract_model` (string); `consolidation_model` (string); `consolidation_service_tier` (a string) |
| `MultiAgentV2ConfigToml` | `[features.multi_agent_v2]` | `0x126e49e0` | 24 | `enabled`; `max_concurrent_threads_per_session`; `min_wait_timeout_ms`; `max_wait_timeout_ms`; `default_wait_timeout_ms`; `usage_hint_enabled`; `usage_hint_text`; `root_agent_usage_hint_text`; `subagent_usage_hint_text`; `subagent_developer_instructions`; `preserve_fork_prefix`; `multi_agent_mode_hint_text`; `tool_namespace`; `hide_spawn_agent_metadata`; `expose_spawn_agent_environment_ids`; `expose_spawn_agent_model_overrides`; `expose_spawn_agent_service_tier`; `wait_agent_enabled`; `interrupt_at_item_boundary`; `disable_native_tools`; `disable_direct_message`; `message_board_in_memory`; `message_board_remote`; `non_code_mode_only` |
| `NetworkProxyConfigToml` | `[features.network_proxy]` | `0x126e43c8` | 15 | `enabled`; `proxy_url`; `enable_socks5`; `transparent_tcp`; `socks_url`; `enable_socks5_udp`; `allow_upstream_proxy`; `dangerously_allow_non_loopback_proxy`; `dangerously_allow_all_unix_sockets`; `mode`; `domains`; `unix_sockets`; `allow_local_binding`; `credential_broker`; `credentials` |
| `OtelConfigToml` | `[otel]` | `0x129034c0` | 13 | `headers_helper`; `headers_helper_refresh_interval_ms`; `tool_result`; `log_sse_deltas`; `log_user_prompt`; `log_agent_responses`; `log_guardian_assessments`; `environment`; `exporter`; `trace_exporter`; `metrics_exporter`; `span_attributes`; `tracestate` |
| `RolloutBudgetConfigToml` | `[features.rollout_budget]` | `0x126e4c70` | 8 | `enabled`; `use_history_notes_extension`; `context_window_as_tool_output`; `reminder_threshold_tokens`; `reminder_message_template`; `guidance_message`; `auto_compact_fallback_prompt`; `auto_compact_fallback_buffer_tokens` |
| `SandboxWorkspaceWrite` | `[sandbox_workspace_write]` | `0x12759ee0` | 4 | `writable_roots`; `network_access`; `exclude_tmpdir_env_var`; `exclude_slash_tmp` |
| `SendMessageToUserAsyncConfigToml` | `[features.send_message_to_user_async]` | `0x126e4610` | 3 | `root_agent`; `subagents`; `direct_only` |
| `ShellEnvironmentPolicyTomlRaw` | `[shell_environment_policy]` | `0x126ea2b8` | 7 | `inherit` (enum(core, all, none)); `ignore_default_excludes` (a boolean); `exclude` (a sequence); `set` (a map); `include_only` (a sequence); `filters` (a map); `experimental_use_profile` (a boolean) |
| `TokenBudgetConfigToml` | `[features.token_budget]` | `0x126e4c70` | 8 | `enabled`; `use_history_notes_extension`; `context_window_as_tool_output`; `reminder_threshold_tokens`; `reminder_message_template`; `guidance_message`; `auto_compact_fallback_prompt`; `auto_compact_fallback_buffer_tokens` |
| `ToolRegistryConfigToml` | `[features.tool_registry]` | `0x126e45b0` | 2 | `error_on_tool_collisions`; `turn_metadata_includes_tool_info` |
| `ToolsToml` | `[tools]` | `0x129018c8` | 3 | `web_search` (Error: C:\Users\conta\AppData\Local\Temp\reac...); `experimental_request_user_input` (struct ExperimentalRequestUserInput); `update_plan` (struct UpdatePlanToolConfig) |
| `Tui` | `[tui]` | `0x13050440` | 6 | `notifications`; `notification_method`; `notification_condition`; `default`; `server`; `tool` |
| `WindowsToml` | `[windows]` | `0x12912718` | 2 | `sandbox` (enum(elevated, unelevated, mxc)); `allow_mxc` (a boolean) |

### 2.3 Destaque: Chaves de Submodelos Auxiliares (Compactação, Review, Guardian, Memória, Subagentes e Realtime)

| # | Caminho TOML / Struct | Escopo / Struct | Tipo (`--strict-config`) | Papel do Submodelo Auxiliar |
| ---: | :--- | :--- | :--- | :--- |
| 1 | `daybreak` | `root` | `a boolean` | Roteamento experimental Daybreak (`gpt-daybreak-blue/red-latest`) |
| 2 | `review_model` | `root` | `a string` | Modelo dedicado de code review / auto-review de diffs e sessões |
| 3 | `model_auto_compact_token_limit` | `root` | `i64` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 4 | `model_auto_compact_token_limit_scope` | `root` | ``total` or `body_after_prefix`` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 5 | `model_post_turn_compact_threshold_percent` | `root` | `u8` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 6 | `auto_review` | `root` | `struct AutoReviewToml` | Modelo dedicado de code review / auto-review de diffs e sessões |
| 7 | `compact_prompt` | `root` | `string` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 8 | `plan_mode_reasoning_effort` | `root` | `string` | Esforço de raciocínio específico para modo de planejamento |
| 9 | `orchestrator` | `root` | `struct OrchestratorToml` | Roteamento/esforço/modelo de subagentes e papéis `[agents.<role>]` |
| 10 | `experimental_realtime_ws_base_url` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 11 | `experimental_realtime_webrtc_call_base_url` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 12 | `experimental_realtime_ws_model` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 13 | `realtime` | `root` | `struct RealtimeToml` | Modelo de sessão de voz/WebSocket Realtime |
| 14 | `experimental_realtime_ws_backend_prompt` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 15 | `experimental_realtime_ws_startup_context` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 16 | `experimental_realtime_start_instructions` | `root` | `string` | Modelo de sessão de voz/WebSocket Realtime |
| 17 | `agents` | `root` | `struct AgentsToml` | Roteamento/esforço/modelo de subagentes e papéis `[agents.<role>]` |
| 18 | `memories` | `root` | `struct MemoriesToml` | Pipeline de Memórias v2 (extração fase 1 e consolidação fase 2) |
| 19 | `experimental_compact_prompt_file` | `root` | `path string` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 20 | `features.async_compaction.model_async_compact_threshold_percent` | `AsyncCompactionConfigToml` | `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b123_u__y_f6o\sc_probes\reacodex_sc__gud5xiw\config.toml:1:1: data did not match any variant of untagged enum FeatureToml` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 21 | `features.guardianv2.reuse_parent_compaction` | `GuardianV2ConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 22 | `features.guardianv2.max_parent_compaction_tokens` | `GuardianV2ConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 23 | `features.guardianv3.housekeeper` | `GuardianV3ConfigToml` | `—` | Submodelo classificador/revisor de segurança Guardian v2/v3 |
| 24 | `features.guardianv3.reviewer` | `GuardianV3ConfigToml` | `—` | Submodelo classificador/revisor de segurança Guardian v2/v3 |
| 25 | `memories.max_raw_memories_for_consolidation` | `MemoriesToml` | `usize` | Pipeline de Memórias v2 (extração fase 1 e consolidação fase 2) |
| 26 | `memories.extract_model` | `MemoriesToml` | `string` | Pipeline de Memórias v2 (extração fase 1 e consolidação fase 2) |
| 27 | `memories.consolidation_model` | `MemoriesToml` | `string` | Pipeline de Memórias v2 (extração fase 1 e consolidação fase 2) |
| 28 | `memories.consolidation_service_tier` | `MemoriesToml` | `a string` | Pipeline de Memórias v2 (extração fase 1 e consolidação fase 2) |
| 29 | `features.multi_agent_v2.expose_spawn_agent_model_overrides` | `MultiAgentV2ConfigToml` | `—` | Roteamento/esforço/modelo de subagentes e papéis `[agents.<role>]` |
| 30 | `features.rollout_budget.auto_compact_fallback_prompt` | `RolloutBudgetConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 31 | `features.rollout_budget.auto_compact_fallback_buffer_tokens` | `RolloutBudgetConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 32 | `features.token_budget.auto_compact_fallback_prompt` | `TokenBudgetConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |
| 33 | `features.token_budget.auto_compact_fallback_buffer_tokens` | `TokenBudgetConfigToml` | `—` | Compactação síncrona/assíncrona, prompt e limiar de janela (`compact_model_fallback.rs`) |

---

## Bloco 3 — Tabela Integral das `254` Feature Flags (`experimentalFeature/list`) × Auditoria de `gpt_launcher.cs`

- **Distribuição oficial das `254` flags (`experimentalFeature/list`):** `stable = 83`, `beta = 6`, `underDevelopment = 110`, `deprecated = 4`, `removed = 51`.
- **Cobertura atual em `src/launcher/gpt_launcher.cs` (`v1.7.0.0`):** `40` flags manipuladas; `69` flags ainda não utilizadas com potencial de otimização de Tokens, Latência/Startup ou RAM.

### 3.1 Auditoria Completa das Flags `[features]` Atuais em `gpt_launcher.cs` (`v1.7.0.0`)

| # | Feature Flag | `stage` | `defaultEnabled` | Valor `gpt.exe` (Eco) | Aceita `--strict-config`? | Diagnóstico de Auditoria | Locais em `gpt_launcher.cs` |
| ---: | :--- | :--- | :---: | :---: | :---: | :--- | :--- |
| 1 | `app_server_websocket_compression` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1093=True |
| 2 | `apps` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1123=False |
| 3 | `async_compaction` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L832=True, BuildAutonomousEconomicConfigToml:L1097=True, fast.config.toml:L1826=True, mid.config.toml:L1866=True |
| 4 | `chronicle` | `underDevelopment` | `false` | `False` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1125=False |
| 5 | `code_mode_host` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1101=True, fast.config.toml:L1828=True, mid.config.toml:L1868=True, deep.config.toml:L1901=True |
| 6 | `code_mode_host_output_truncation` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1102=True, fast.config.toml:L1829=True, mid.config.toml:L1869=True, deep.config.toml:L1902=True |
| 7 | `code_mode_mcp_result_dedup` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1103=True |
| 8 | `code_mode_prewarm` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L830=True, BuildAutonomousEconomicConfigToml:L1095=True, fast.config.toml:L1824=True, mid.config.toml:L1864=True |
| 9 | `compact_filesystem_context` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1112=True |
| 10 | `compaction_image_budget` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1115=True |
| 11 | `compress_skill_paths` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1110=True |
| 12 | `cwd_relative_turn_diffs` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1113=True |
| 13 | `default_mode_request_user_input` | `underDevelopment` | `false` | `False` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | ReconcileExistingConfigToml:L842=False, BuildAutonomousEconomicConfigToml:L1107=False |
| 14 | `defer_async_user_messaging` | `stable` | `true` | `removed_by_regex` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml(stripped):L847=removed_by_regex |
| 15 | `defer_current_time_tool` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1105=True |
| 16 | `defer_environment_context` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1104=True |
| 17 | `enable_request_compression` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1092=True |
| 18 | `fast_mode` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L828=False, BuildAutonomousEconomicConfigToml:L1099=False, fast.config.toml:L1822=False, mid.config.toml:L1862=False |
| 19 | `guardian_approval` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L843=False, BuildAutonomousEconomicConfigToml:L1128=False, fast.config.toml:L1837=False, mid.config.toml:L1877=False |
| 20 | `hide_model_catalog_in_context` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1114=True |
| 21 | `hooks` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1091=True |
| 22 | `image_generation` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L837=False, BuildAutonomousEconomicConfigToml:L1120=False, fast.config.toml:L1832=False, mid.config.toml:L1872=False, deep.config.toml:L1904=True |
| 23 | `local_thread_store_compression` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L833=True, BuildAutonomousEconomicConfigToml:L1094=True, fast.config.toml:L1827=True, mid.config.toml:L1867=True |
| 24 | `mcp_lazy_stdio_startup` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1117=True |
| 25 | `memories` | `stable` | `false` | `False` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1124=False |
| 26 | `omit_skill_descriptions` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1109=True |
| 27 | `omit_tool_namespace_descriptions` | `underDevelopment` | `false` | `removed_by_regex` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml(stripped):L846=removed_by_regex |
| 28 | `pets` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L844=False, BuildAutonomousEconomicConfigToml:L1126=False, fast.config.toml:L1835=False, mid.config.toml:L1875=False |
| 29 | `pets_creation` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L845=False, BuildAutonomousEconomicConfigToml:L1127=False, fast.config.toml:L1836=False, mid.config.toml:L1876=False |
| 30 | `plugins` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L836=False, BuildAutonomousEconomicConfigToml:L1119=False, fast.config.toml:L1830=False, mid.config.toml:L1870=False, deep.config.toml:L1903=True |
| 31 | `restored_history_prewarm` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L831=True, BuildAutonomousEconomicConfigToml:L1096=True, fast.config.toml:L1825=True, mid.config.toml:L1865=True |
| 32 | `send_message_to_user_async` | `underDevelopment` | `false` | `False` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | ReconcileExistingConfigToml:L841=False, BuildAutonomousEconomicConfigToml:L1106=False |
| 33 | `shell_snapshot` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | ReconcileExistingConfigToml:L834=True, BuildAutonomousEconomicConfigToml:L1098=True |
| 34 | `skip_host_skill_discovery` | `underDevelopment` | `false` | `True` | `true` | `ACTIVE_OVERRIDE` | BuildAutonomousEconomicConfigToml:L1111=True |
| 35 | `sleep_tool` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L840=False, BuildAutonomousEconomicConfigToml:L1108=False, fast.config.toml:L1831=False, mid.config.toml:L1871=False |
| 36 | `tool_call_mcp_elicitation` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L835=False, BuildAutonomousEconomicConfigToml:L1118=False |
| 37 | `tool_suggest` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L839=False, BuildAutonomousEconomicConfigToml:L1122=False, fast.config.toml:L1834=False, mid.config.toml:L1874=False |
| 38 | `ultrafast_mode` | `stable` | `true` | `False` | `true` | `ACTIVE_OVERRIDE` | ReconcileExistingConfigToml:L829=False, BuildAutonomousEconomicConfigToml:L1100=False, fast.config.toml:L1823=False, mid.config.toml:L1863=False |
| 39 | `unified_image_budget` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | BuildAutonomousEconomicConfigToml:L1116=True |
| 40 | `view_image` | `stable` | `true` | `True` | `true` | `IDENTICAL_TO_NATIVE_DEFAULT` | ReconcileExistingConfigToml:L838=True, BuildAutonomousEconomicConfigToml:L1121=True, fast.config.toml:L1833=True, mid.config.toml:L1873=True, deep.config.toml:L1905=True |

### 3.2 Flags Candidatas Ainda Não Usadas pelo `gpt.exe` (`stable` / `beta` / `underDevelopment` — `69` Flags)

| # | Feature Flag | `stage` | `defaultEnabled` | Categorias de Impacto | Descrição / Efeito |
| ---: | :--- | :--- | :---: | :--- | :--- |
| 1 | `analytics_plan_history` | `beta` | `false` | Tokens/Contexto | Preview five-hour and weekly allowance history for consumer accounts in /analytics. |
| 2 | `shell_tool` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 3 | `shell_snapshot_v2` | `underDevelopment` | `false` | Latência/Startup | *(sem descrição pública no RPC)* |
| 4 | `deferred_executor` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 5 | `per_environment_context` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 6 | `untrusted_as_tool_output` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 7 | `executed_tool_call_metadata` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 8 | `connector_tool_result_passthrough` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 9 | `code_mode` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 10 | `code_mode_tool_search` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 11 | `code_mode_interrupt` | `stable` | `true` | Funcional/UX | *(sem descrição pública no RPC)* |
| 12 | `code_mode_all_tools_schema` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 13 | `code_mode_schema_composition` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 14 | `code_mode_only` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 15 | `code_mode_only_strict_3p_tools` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 16 | `prefer_search_mcp` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 17 | `reuse_executor_config_for_mcp` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 18 | `mcp_refresh_reason_telemetry` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 19 | `external_agent_memory_import` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 20 | `background_paginated_rollout_migration` | `underDevelopment` | `false` | Latência/Startup | *(sem descrição pública no RPC)* |
| 21 | `request_permissions_tool` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 22 | `config_tools` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 23 | `model_catalog_in_context` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 24 | `multi_agent_v2_dynamic_tools` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 25 | `subagent_default_context_limits` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 26 | `defer_mailbox_preemption` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 27 | `agent_message_board_mcp` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 28 | `enable_mcp_apps` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 29 | `mcp_2026_07_28` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 30 | `mcp_tool_list_changed` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 31 | `mcp_connection_sharing` | `stable` | `true` | Funcional/UX | *(sem descrição pública no RPC)* |
| 32 | `mcp_shared_repl_cwd` | `stable` | `true` | Funcional/UX | *(sem descrição pública no RPC)* |
| 33 | `multi_environment_mcp` | `underDevelopment` | `false` | Funcional/UX | *(sem descrição pública no RPC)* |
| 34 | `codex_apps_mcp_2026_07_28` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 35 | `mcp_oauth_refresh_coordination` | `stable` | `true` | Funcional/UX | *(sem descrição pública no RPC)* |
| 36 | `deferred_tool_world_state` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 37 | `incremental_tools` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 38 | `incremental_tools_legacy` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 39 | `incremental_tools_legacy_gcp` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 40 | `prediction_preserve_parent_tools` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 41 | `incremental_exec_tools` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 42 | `non_prefixed_mcp_tool_names` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 43 | `recommended_plugins` | `stable` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 44 | `remote_plugin` | `stable` | `true` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 45 | `plugin_sharing` | `stable` | `true` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 46 | `defer_image_generation` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 47 | `image_generation_animation` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 48 | `omit_app_server_notification_media` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 49 | `file_backed_tool_audio` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 50 | `image_resize_notice` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 51 | `safe_image_decoder` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 52 | `skill_mcp_dependency_install` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 53 | `host_skills_read` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 54 | `pathless_host_skills` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 55 | `skill_catalog_deltas` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 56 | `guardian_audio_transcription` | `underDevelopment` | `false` | Tokens/Contexto, RAM/Recursos | *(sem descrição pública no RPC)* |
| 57 | `guardian_include_additional_context` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 58 | `guardian_reuse_parent_compaction` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 59 | `guardian_root_handoff_context` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 60 | `guardian_native_multi_agent_history` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 61 | `guardian_nested_approval_context` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 62 | `guardian_node_repl_transcript_images` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 63 | `guardian_conversation_history_tools` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 64 | `defer_goal_tools` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 65 | `token_budget` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 66 | `context_management` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 67 | `rollout_budget` | `underDevelopment` | `false` | Tokens/Contexto | *(sem descrição pública no RPC)* |
| 68 | `async_compaction_root_only` | `underDevelopment` | `false` | Tokens/Contexto, Latência/Startup | *(sem descrição pública no RPC)* |
| 69 | `retain_client_tool_outputs` | `stable` | `true` | Tokens/Contexto | *(sem descrição pública no RPC)* |

### 3.3 Catálogo Integral de Todas as `254` Feature Flags (`#1` a `#254`)

| # | Feature Flag | `stage` | `defaultEnabled` | No `gpt_launcher.cs`? | Impacto | `displayName` / Descrição |
| ---: | :--- | :--- | :---: | :---: | :--- | :--- |
| 1 | `analytics_plan_history` | `beta` | `false` | Não | Tokens/Contexto | **Analytics plan history:** Preview five-hour and weekly allowance history for consumer accounts in /analytics. |
| 2 | `cli_resume_account_check` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 3 | `statsig_gates` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 4 | `daemon_auto_start` | `stable` | `true` | Não | Funcional/UX | — |
| 5 | `tui_workspace` | `stable` | `true` | Não | Funcional/UX | — |
| 6 | `tui_multi_backend` | `beta` | `false` | Não | Funcional/UX | **Local and Cloud tasks:** Restart locally. /agents shows Cloud if available. |
| 7 | `tui_extensions_statusline` | `stable` | `true` | Não | Funcional/UX | — |
| 8 | `app_server_websocket_compression` | `underDevelopment` | `false` | Sim | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 9 | `transcript_v2` | `removed` | `false` | Não | Funcional/UX | — |
| 10 | `undo` | `removed` | `false` | Não | Funcional/UX | — |
| 11 | `shell_tool` | `stable` | `true` | Não | Tokens/Contexto | — |
| 12 | `view_image` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 13 | `multi_env_copy_file` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 14 | `sleep_tool` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 15 | `chatgpt_account_switching` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 16 | `secret_auth_storage` | `stable` | `true` | Não | Funcional/UX | — |
| 17 | `unified_exec` | `stable` | `true` | Não | Funcional/UX | — |
| 18 | `unified_exec_tty` | `stable` | `true` | Não | Funcional/UX | — |
| 19 | `shell_zsh_fork` | `removed` | `false` | Não | Funcional/UX | — |
| 20 | `unified_exec_zsh_fork` | `removed` | `false` | Não | Funcional/UX | — |
| 21 | `shell_snapshot` | `stable` | `true` | Sim | Latência/Startup | — |
| 22 | `login_shell_package_path` | `beta` | `false` | Não | Tokens/Contexto, Latência/Startup | **Bundled tools in login shells:** Keep bundled tools such as ripgrep available when login shell startup resets PATH. |
| 23 | `powershell_shell_version` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 24 | `shell_snapshot_v2` | `underDevelopment` | `false` | Não | Latência/Startup | — |
| 25 | `deferred_executor` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 26 | `per_environment_context` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 27 | `defer_environment_context` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 28 | `compact_filesystem_context` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 29 | `cwd_relative_turn_diffs` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 30 | `js_repl` | `removed` | `false` | Não | Funcional/UX | — |
| 31 | `content_item_kinds` | `stable` | `true` | Não | Funcional/UX | — |
| 32 | `untrusted_as_tool_output` | `stable` | `true` | Não | Tokens/Contexto | — |
| 33 | `executed_tool_call_metadata` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 34 | `connector_tool_result_passthrough` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 35 | `stable_environment_tools` | `removed` | `false` | Não | Tokens/Contexto | — |
| 36 | `code_mode` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 37 | `code_mode_tool_search` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 38 | `code_mode_mcp_result_dedup` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 39 | `code_mode_buffered_exec` | `removed` | `false` | Não | Funcional/UX | — |
| 40 | `code_mode_host` | `stable` | `true` | Sim | RAM/Recursos | — |
| 41 | `code_mode_host_grpc` | `removed` | `false` | Não | RAM/Recursos | — |
| 42 | `code_mode_host_output_truncation` | `stable` | `true` | Sim | Tokens/Contexto, RAM/Recursos | — |
| 43 | `code_mode_prewarm` | `underDevelopment` | `false` | Sim | Latência/Startup | — |
| 44 | `restored_history_prewarm` | `underDevelopment` | `false` | Sim | Tokens/Contexto, Latência/Startup | — |
| 45 | `code_mode_interrupt` | `stable` | `true` | Não | Funcional/UX | — |
| 46 | `code_mode_tool_description_first` | `removed` | `false` | Não | Tokens/Contexto | — |
| 47 | `code_mode_all_tools_schema` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 48 | `code_mode_schema_composition` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 49 | `instant_interrupt` | `underDevelopment` | `true` | Não | Funcional/UX | — |
| 50 | `interrupt_on_cancel` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 51 | `code_mode_only` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 52 | `code_mode_only_strict_3p_tools` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 53 | `js_repl_tools_only` | `removed` | `false` | Não | Tokens/Contexto | — |
| 54 | `terminal_resize_reflow` | `removed` | `true` | Não | Funcional/UX | — |
| 55 | `web_search_request` | `deprecated` | `false` | Não | Tokens/Contexto | — |
| 56 | `web_search_cached` | `deprecated` | `false` | Não | Tokens/Contexto, Latência/Startup | — |
| 57 | `web_search_indexed_default` | `stable` | `false` | Não | Tokens/Contexto | — |
| 58 | `prefer_search_mcp` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 59 | `standalone_web_search` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 60 | `search_tool` | `removed` | `false` | Não | Tokens/Contexto | — |
| 61 | `codex_git_commit` | `removed` | `false` | Não | Funcional/UX | — |
| 62 | `runtime_metrics` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 63 | `reuse_executor_config_for_mcp` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 64 | `mcp_refresh_reason_telemetry` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 65 | `critical_path_timing` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 66 | `sqlite` | `removed` | `true` | Não | RAM/Recursos | — |
| 67 | `memories` | `stable` | `false` | Sim | Tokens/Contexto | — |
| 68 | `external_agent_memory_import` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 69 | `local_thread_store_compression` | `underDevelopment` | `false` | Sim | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 70 | `local_thread_store_shared_compression` | `removed` | `false` | Não | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 71 | `background_paginated_rollout_migration` | `underDevelopment` | `false` | Não | Latência/Startup | — |
| 72 | `realtime_frames_local` | `underDevelopment` | `false` | Não | RAM/Recursos | — |
| 73 | `chronicle` | `underDevelopment` | `false` | Sim | Funcional/UX | — |
| 74 | `apply_patch_freeform` | `removed` | `false` | Não | Tokens/Contexto | — |
| 75 | `apply_patch_streaming_events` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 76 | `apply_patch_preserve_line_endings` | `removed` | `false` | Não | Tokens/Contexto | — |
| 77 | `exec_permission_approvals` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 78 | `write_stdin_approval` | `stable` | `true` | Não | Tokens/Contexto | — |
| 79 | `hooks` | `stable` | `true` | Sim | Funcional/UX | — |
| 80 | `request_permissions_tool` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 81 | `config_tools` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 82 | `use_linux_sandbox_bwrap` | `removed` | `false` | Não | RAM/Recursos | — |
| 83 | `use_legacy_landlock` | `deprecated` | `false` | Não | Funcional/UX | — |
| 84 | `request_rule` | `removed` | `false` | Não | Funcional/UX | — |
| 85 | `experimental_windows_sandbox` | `removed` | `false` | Não | RAM/Recursos | — |
| 86 | `elevated_windows_sandbox` | `removed` | `false` | Não | RAM/Recursos | — |
| 87 | `windows_sandbox_service` | `underDevelopment` | `false` | Não | RAM/Recursos | — |
| 88 | `prefer_mxc` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 89 | `remote_models` | `removed` | `false` | Não | Funcional/UX | — |
| 90 | `api_key_model_discovery` | `stable` | `true` | Não | Funcional/UX | — |
| 91 | `cli_daybreak` | `stable` | `true` | Não | Funcional/UX | — |
| 92 | `api_key_cyber_access_programs` | `stable` | `true` | Não | RAM/Recursos | — |
| 93 | `daybreak_program_propagation` | `underDevelopment` | `false` | Não | RAM/Recursos | — |
| 94 | `enable_request_compression` | `stable` | `true` | Sim | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 95 | `unbounded_connection_retries` | `stable` | `true` | Não | Funcional/UX | — |
| 96 | `network_proxy` | `beta` | `false` | Não | Tokens/Contexto, RAM/Recursos | **Network proxy:** Apply network proxy restrictions to sandboxed sessions that already have network access. |
| 97 | `credential_masking` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 98 | `worktrees` | `removed` | `true` | Não | Funcional/UX | — |
| 99 | `respect_system_proxy` | `beta` | `false` | Não | Funcional/UX | **System proxy:** Use macOS or Windows system proxy settings for Codex requests. |
| 100 | `system_proxy_fallback` | `stable` | `true` | Não | Funcional/UX | — |
| 101 | `multi_agent` | `deprecated` | `true` | Não | Funcional/UX | — |
| 102 | `multi_agent_v2` | `stable` | `false` | Não | Funcional/UX | — |
| 103 | `hide_model_catalog_in_context` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 104 | `model_catalog_in_context` | `stable` | `true` | Não | Tokens/Contexto | — |
| 105 | `model_catalog_lookup` | `stable` | `true` | Não | Tokens/Contexto | — |
| 106 | `multi_agent_v2_dynamic_tools` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 107 | `subagent_thread_environments` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 108 | `subagent_default_context_limits` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 109 | `defer_mailbox_preemption` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 110 | `wake_on_agent_messages` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 111 | `agent_message_board` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 112 | `agent_message_board_mcp` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 113 | `multi_agent_mode` | `removed` | `false` | Não | Funcional/UX | — |
| 114 | `enable_fanout` | `removed` | `false` | Não | Funcional/UX | — |
| 115 | `apps` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 116 | `catalog_apps_instructions` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 117 | `psp` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 118 | `enable_mcp_apps` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 119 | `mcp_2026_07_28` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 120 | `mcp_tool_list_changed` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 121 | `mcp_connection_sharing` | `stable` | `true` | Não | Funcional/UX | — |
| 122 | `mcp_shared_repl_cwd` | `stable` | `true` | Não | Funcional/UX | — |
| 123 | `mcp_lazy_stdio_startup` | `stable` | `true` | Sim | Latência/Startup, RAM/Recursos | — |
| 124 | `multi_environment_mcp` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 125 | `apps_early_resource_discovery` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 126 | `codex_apps_mcp_2026_07_28` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 127 | `mcp_oauth_refresh_coordination` | `stable` | `true` | Não | Funcional/UX | — |
| 128 | `use_xaa` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 129 | `apps_mcp_path_override` | `removed` | `false` | Não | Tokens/Contexto | — |
| 130 | `tool_search` | `removed` | `false` | Não | Tokens/Contexto | — |
| 131 | `tool_search_always_defer_mcp_tools` | `removed` | `true` | Não | Tokens/Contexto | — |
| 132 | `deferred_tool_world_state` | `stable` | `true` | Não | Tokens/Contexto | — |
| 133 | `omit_tool_namespace_descriptions` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 134 | `command_sessions_world_state` | `stable` | `true` | Não | Funcional/UX | — |
| 135 | `incremental_tools` | `stable` | `true` | Não | Tokens/Contexto | — |
| 136 | `incremental_tools_legacy` | `stable` | `true` | Não | Tokens/Contexto | — |
| 137 | `incremental_tools_legacy_gcp` | `stable` | `true` | Não | Tokens/Contexto | — |
| 138 | `suppress_model_change_announcements` | `stable` | `false` | Não | Funcional/UX | — |
| 139 | `prediction_preserve_parent_tools` | `stable` | `true` | Não | Tokens/Contexto | — |
| 140 | `incremental_exec_tools` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 141 | `non_prefixed_mcp_tool_names` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 142 | `unavailable_dummy_tools` | `removed` | `false` | Não | Tokens/Contexto | — |
| 143 | `tool_suggest` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 144 | `recommended_plugins` | `stable` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 145 | `plugins` | `stable` | `true` | Sim | Tokens/Contexto, RAM/Recursos | — |
| 146 | `simplified_selection_hints` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 147 | `executor_capability_discovery` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 148 | `executor_capability_discovery_v2` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 149 | `skip_host_skill_discovery` | `underDevelopment` | `false` | Sim | Tokens/Contexto, RAM/Recursos | — |
| 150 | `plugin_hooks` | `removed` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 151 | `in_app_browser` | `stable` | `true` | Não | Tokens/Contexto | — |
| 152 | `browser_annotation_api` | `stable` | `true` | Não | Funcional/UX | — |
| 153 | `in_app_chat` | `stable` | `true` | Não | Tokens/Contexto | — |
| 154 | `in_app_dictation` | `stable` | `true` | Não | Tokens/Contexto | — |
| 155 | `in_app_voice` | `stable` | `true` | Não | Tokens/Contexto | — |
| 156 | `pets` | `stable` | `true` | Sim | Tokens/Contexto, RAM/Recursos | — |
| 157 | `pets_creation` | `stable` | `true` | Sim | Tokens/Contexto, RAM/Recursos | — |
| 158 | `in_app_local_automation` | `stable` | `true` | Não | Tokens/Contexto | — |
| 159 | `in_app_updates` | `stable` | `true` | Não | Tokens/Contexto | — |
| 160 | `daemon_updates` | `stable` | `true` | Não | Funcional/UX | — |
| 161 | `browser_use` | `stable` | `true` | Não | Funcional/UX | — |
| 162 | `browser_use_full_cdp_access` | `stable` | `true` | Não | Funcional/UX | — |
| 163 | `browser_use_external` | `stable` | `true` | Não | Funcional/UX | — |
| 164 | `computer_use` | `stable` | `true` | Não | Funcional/UX | — |
| 165 | `remote_plugin` | `stable` | `true` | Não | Tokens/Contexto, RAM/Recursos | — |
| 166 | `plugin_discovery_prefetch` | `removed` | `false` | Não | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 167 | `plugin_sharing` | `stable` | `true` | Não | Tokens/Contexto, RAM/Recursos | — |
| 168 | `external_migration` | `removed` | `false` | Não | Funcional/UX | — |
| 169 | `image_generation` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 170 | `defer_image_generation` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 171 | `image_generation_animation` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 172 | `omit_app_server_notification_media` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 173 | `file_backed_tool_audio` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 174 | `image_resize_notice` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 175 | `unified_image_budget` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 176 | `safe_image_decoder` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 177 | `resize_all_images` | `removed` | `true` | Não | Tokens/Contexto | — |
| 178 | `item_ids` | `removed` | `true` | Não | Funcional/UX | — |
| 179 | `concurrent_reasoning_summaries` | `stable` | `true` | Não | Funcional/UX | — |
| 180 | `output_token_replay` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 181 | `skill_mcp_dependency_install` | `stable` | `true` | Não | Tokens/Contexto | — |
| 182 | `omit_skill_descriptions` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 183 | `compress_skill_paths` | `underDevelopment` | `false` | Sim | Tokens/Contexto, Latência/Startup, RAM/Recursos | — |
| 184 | `host_skills_read` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 185 | `pathless_host_skills` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 186 | `skill_search` | `removed` | `false` | Não | Tokens/Contexto | — |
| 187 | `skill_catalog_deltas` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 188 | `skill_env_var_dependency_prompt` | `removed` | `false` | Não | Tokens/Contexto | — |
| 189 | `mentions_v2` | `stable` | `true` | Não | Funcional/UX | — |
| 190 | `steer` | `removed` | `true` | Não | Funcional/UX | — |
| 191 | `default_mode_request_user_input` | `underDevelopment` | `false` | Sim | Funcional/UX | — |
| 192 | `send_async_message` | `removed` | `false` | Não | Latência/Startup | — |
| 193 | `send_message_to_user_async` | `underDevelopment` | `false` | Sim | Latência/Startup | — |
| 194 | `defer_async_user_messaging` | `stable` | `true` | Sim | Tokens/Contexto, Latência/Startup | — |
| 195 | `terminal_visualization_instructions` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 196 | `guardian_approval` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 197 | `guardian_audio_transcription` | `underDevelopment` | `false` | Não | Tokens/Contexto, RAM/Recursos | — |
| 198 | `guardian_include_additional_context` | `stable` | `true` | Não | Tokens/Contexto | — |
| 199 | `guardian_recorded_items` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 200 | `guardianv2.thread_context` | `removed` | `false` | Não | Tokens/Contexto | — |
| 201 | `guardian_reuse_parent_compaction` | `stable` | `true` | Não | Tokens/Contexto | — |
| 202 | `guardian_root_handoff_context` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 203 | `guardian_native_multi_agent_history` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 204 | `guardian_native_action_framing` | `removed` | `false` | Não | RAM/Recursos | — |
| 205 | `guardian_nested_approval_context` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 206 | `guardian_enhanced_node_repl_transcripts` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 207 | `guardian_node_repl_transcript_images` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 208 | `guardian_trust_orchestrator_connectors` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 209 | `guardian_conversation_history_tools` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 210 | `guardian_denial_reconsideration` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 211 | `guardianv2` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 212 | `guardianv2_decisions_comparison` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 213 | `guardianv3` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 214 | `guardianv3.shadow_enabled` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 215 | `guardian_ext` | `removed` | `false` | Não | Funcional/UX | — |
| 216 | `goals` | `stable` | `true` | Não | Funcional/UX | — |
| 217 | `defer_goal_tools` | `stable` | `true` | Não | Tokens/Contexto | — |
| 218 | `token_budget` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 219 | `context_management` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 220 | `rollout_budget` | `underDevelopment` | `false` | Não | Tokens/Contexto | — |
| 221 | `reasoning_effort_override` | `stable` | `true` | Não | Funcional/UX | — |
| 222 | `tui_dots` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 223 | `current_time_reminder` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 224 | `defer_current_time_tool` | `underDevelopment` | `false` | Sim | Tokens/Contexto | — |
| 225 | `utc_environment_date` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 226 | `nonfatal_clock_read_errors` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 227 | `collaboration_modes` | `removed` | `true` | Não | Funcional/UX | — |
| 228 | `tool_call_mcp_elicitation` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 229 | `auth_elicitation` | `stable` | `true` | Não | Funcional/UX | — |
| 230 | `bedrock_setup_wizard` | `stable` | `true` | Não | Funcional/UX | — |
| 231 | `gcp_setup_wizard` | `stable` | `true` | Não | Funcional/UX | — |
| 232 | `gateway_setup_wizard` | `stable` | `true` | Não | Funcional/UX | — |
| 233 | `personality` | `removed` | `false` | Não | Funcional/UX | — |
| 234 | `artifact` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 235 | `fast_mode` | `stable` | `true` | Sim | Latência/Startup | — |
| 236 | `ultrafast_mode` | `stable` | `true` | Sim | Latência/Startup | — |
| 237 | `step_model_switching` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 238 | `realtime_conversation` | `removed` | `true` | Não | Funcional/UX | — |
| 239 | `remote_control` | `removed` | `false` | Não | Funcional/UX | — |
| 240 | `image_detail_original` | `removed` | `false` | Não | Tokens/Contexto | — |
| 241 | `tui_app_server` | `removed` | `true` | Não | Tokens/Contexto | — |
| 242 | `prevent_idle_sleep` | `beta` | `false` | Não | Tokens/Contexto | **Prevent sleep while running:** Keep your computer awake while Codex is running a thread. |
| 243 | `workspace_owner_usage_nudge` | `removed` | `false` | Não | Funcional/UX | — |
| 244 | `responses_websockets` | `removed` | `false` | Não | Tokens/Contexto, Latência/Startup | — |
| 245 | `responses_websockets_v2` | `removed` | `false` | Não | Tokens/Contexto, Latência/Startup | — |
| 246 | `remote_compaction_v2` | `removed` | `false` | Não | Tokens/Contexto | — |
| 247 | `async_compaction` | `underDevelopment` | `false` | Sim | Tokens/Contexto, Latência/Startup | — |
| 248 | `async_compaction_root_only` | `underDevelopment` | `false` | Não | Tokens/Contexto, Latência/Startup | — |
| 249 | `compaction_image_budget` | `stable` | `true` | Sim | Tokens/Contexto | — |
| 250 | `retain_client_developer_messages` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 251 | `retain_client_tool_outputs` | `stable` | `true` | Não | Tokens/Contexto | — |
| 252 | `use_agent_identity` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 253 | `runtime_agent_instances` | `underDevelopment` | `false` | Não | Funcional/UX | — |
| 254 | `workspace_dependencies` | `stable` | `true` | Não | Funcional/UX | — |

---

## Bloco 4 — Experimentos A/B Offline de Poda de Funções (`[features.code_mode]` + `codex debug prompt-input`) e Client Tools Dinâmicas (`deferLoading: true`)

Todos os experimentos abaixo foram validados em `CODEX_HOME` e `cwd` temporários limpos em dois passos determinísticos: (1) validação `--strict-config` via `codex.exe app-server --strict-config` e (2) renderização de Turno 1 via `codex.exe -C <tmp_cwd> debug prompt-input "ping"` tokenizada em `o200k_base` (`tiktoken`).

### 4.1 Comparativo por Modelo (`codex debug prompt-input "ping"`, `skip_host_skill_discovery = true`)

| Cenário / Modelo | `--strict-config` | Total `input[0..N]` (toks) | `additional_tools` (`input[0]`) | `base/dev` (`input[1]`) | Namespaces Ativos (toks) |
| :--- | :---: | ---: | ---: | ---: | :--- |
| `raw_zero_config_default` | `true` | **11.849** | 5.361 | 3.729 | `functions`=4041, `clock`=134, `collaboration`=1139 |
| `model:gpt-6.3-astra` | `true` | **11.834** | 5.361 | 3.726 | `functions`=4041, `clock`=134, `collaboration`=1139 |
| `model:gpt-6.2-astra` | `true` | **13.490** | 5.361 | 5.370 | `functions`=4041, `clock`=134, `collaboration`=1139 |
| `model:gpt-6.2-sol` | `true` | **13.555** | 5.361 | 5.370 | `functions`=4041, `clock`=134, `collaboration`=1139 |
| `model:gpt-reserve` | `true` | **1.900** | 0 | 321 | *(nenhum — sem code_mode)* |
| `model:gpt-6.1-terra` | `true` | **12.357** | 5.174 | 4.364 | `functions`=3854, `clock`=134, `collaboration`=1139 |
| `model:gpt-6.1-sol` | `true` | **12.439** | 5.175 | 4.437 | `functions`=3854, `clock`=134, `collaboration`=1139 |
| `model:gpt-6-astra` | `true` | **12.350** | 5.175 | 4.366 | `functions`=3854, `clock`=134, `collaboration`=1139 |
| `model:gpt-6-sol` | `true` | **11.899** | 5.175 | 3.905 | `functions`=3854, `clock`=134, `collaboration`=1139 |
| `model:gpt-6-luna` | `true` | **11.710** | 5.173 | 3.723 | `functions`=3854, `clock`=134, `collaboration`=1139 |
| `model:gpt-5.6-sol` | `true` | **11.237** | 4.617 | 3.833 | `functions`=3432, `collaboration`=1139 |
| `model:gpt-5.6-terra` | `true` | **11.252** | 4.619 | 3.835 | `functions`=3432, `collaboration`=1139 |
| `model:gpt-5.6-luna` | `true` | **9.291** | 3.478 | 3.840 | `functions`=3431 |
| `model:codex-auto-review` | `true` | **9.239** | 3.477 | 3.835 | `functions`=3431 |
| `model:gpt-daybreak-blue-latest` | `true` | **11.251** | 4.620 | 3.836 | `functions`=3432, `collaboration`=1139 |
| `model:gpt-daybreak-red-latest` | `true` | **11.230** | 4.615 | 3.833 | `functions`=3432, `collaboration`=1139 |
| `model:gpt-5.5` | `true` | **2.532** | 0 | 313 | *(nenhum — sem code_mode)* |

### 4.2 Host V8 (`code_mode_host = true` vs `false`) e `code_mode = false`

| Experimento | `--strict-config` | Total `input[0..N]` | `additional_tools` | Namespaces | Disponibilidade `exec_command` / `apply_patch` / `view_image` |
| :--- | :---: | ---: | ---: | :--- | :--- |
| `host_v8_true_gpt63` | `true` | **11.861** | 5.365 | `functions`=4041, `clock`=134, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `host_v8_false_gpt63` | `true` | **11.849** | 5.360 | `functions`=4041, `clock`=134, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `code_mode_false_gpt63` | `true` | **11.860** | 5.363 | `functions`=4041, `clock`=134, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `host_v8_true_gpt56sol` | `true` | **11.245** | 4.618 | `functions`=3432, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `host_v8_false_gpt56sol` | `true` | **11.237** | 4.617 | `functions`=3432, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `code_mode_false_gpt56sol` | `true` | **11.251** | 4.618 | `functions`=3432, `collaboration`=1139 | `code_mode_exec` / `code_mode_exec` / `code_mode_exec` |
| `code_mode_false_gpt53codex` | `true` | **1.890** | 0 | — | `absent` / `absent` / `absent` |

### 4.3 Os 6 Campos Reais de `CodeModeConfigToml` (`[features.code_mode]`) + `[code_mode]` Raiz (`CodeModeToml`)

- **Correção forense crítica verificada no binário (`0.178.0-alpha.5`):** A tabela raiz `[code_mode]` (`CodeModeToml`) contém apenas `heartbeat_interval_s`. Os 6 campos de `CodeModeConfigToml` ficam em **`[features.code_mode]`**: `enabled` (default `true`), `default_exec_yield_time_ms` (default `30000`), `experimental_show_cell_overhead` (default `false`), `tool_input_schema_max_bytes` (`NonZeroUsize >= 1`, rejeita `0`, default `4096`), `excluded_tool_namespaces` (default `[]`) e `direct_only_tool_namespaces` (default `[]`). **`direct_only_tools` NÃO existe nesta build** (rejeitado sob `--strict-config`).

| Experimento `[features.code_mode]` | `--strict-config` | Total (toks) | `additional_tools` | Efeito Observado / Diagnóstico |
| :--- | :---: | ---: | ---: | :--- |
| `cm_default` | `true` | 11.859 | 5.364 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_yield_10000` | `true` | 11.849 | 5.360 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_yield_60000` | `true` | 11.864 | 5.363 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_show_overhead_true` | `true` | 11.851 | 5.361 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_show_overhead_false` | `true` | 11.849 | 5.362 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_schema_max_0` | `false` | — | — | Rejeitado: `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b4_0m7w74g_\reacodex_exp_y7jnw476\home\config` |
| `cm_schema_max_128` | `true` | 11.846 | 5.360 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_schema_max_512` | `true` | 11.860 | 5.365 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_schema_max_4096` | `true` | 11.850 | 5.361 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_excl_ns_mcp` | `true` | 11.842 | 5.359 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_excl_ns_collab` | `true` | 11.847 | 5.360 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_excl_ns_clock` | `true` | 11.771 | 5.272 | `functions`(5t)=3951, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_excl_ns_functions` | `true` | 10.287 | 3.808 | `functions`(5t)=2487, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_excl_ns_all_aux` | `true` | 11.768 | 5.269 | `functions`(5t)=3951, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_direct_ns_mcp` | `true` | 11.857 | 5.361 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_direct_ns_functions` | `true` | 11.955 | 5.447 | `functions`(12t)=4125, `clock`(1t)=134, `collaboration`(6t)=1139 |
| `cm_direct_tools_core3` | `false` | — | — | Rejeitado: `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b4_0m7w74g_\reacodex_exp_ac1npj6e\home\config` |
| `cm_direct_tools_mcp_res` | `false` | — | — | Rejeitado: `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b4_0m7w74g_\reacodex_exp_cvc8fdcp\home\config` |
| `cm_direct_tools_write_stdin` | `false` | — | — | Rejeitado: `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b4_0m7w74g_\reacodex_exp_pa2oyvia\home\config` |
| `cm_direct_tools_all_core_plus_ws` | `false` | — | — | Rejeitado: `Error: C:\Users\conta\AppData\Local\Temp\reacodex_b4_0m7w74g_\reacodex_exp_aw4w7sm5\home\config` |
| `cm_root_table_empty` | `true` | 11.840 | 5.358 | `functions`(5t)=4041, `clock`(1t)=134, `collaboration`(6t)=1139 |

### 4.4 Poda Cirúrgica de Tokens Ociosos (Mantendo `exec_command`, `apply_patch` e `view_image` 100% Funcionais)

A decomposição direta em `cm_direct_ns_functions` (`direct_only_tool_namespaces = ["functions"]`) revela o custo exato em `o200k_base` de cada ferramenta do namespace `functions`: `exec = 1.445–1.535`, `wait = 346`, `exec_command = 633`, `write_stdin = 198`, `list_mcp_resources = 142`, `list_mcp_resource_templates = 153`, `read_mcp_resource = 136` (soma dos 3 recursos MCP ociosos = `431` diretos / `~331` em TS dentro do `exec`), `request_user_input_async = 332`, `send_message_to_user_async = 187`, `apply_patch = 284`, `view_image = 91` e `list_agent_models = 66`.

| Cenário de Poda | `--strict-config` | Total (toks) | `tools` (toks) | `exec_command` | `apply_patch` | `view_image` | `write_stdin` | `list/read_mcp_res` | `functions.wait` | `req_user_input_async` |
| :--- | :---: | ---: | ---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `prune_01_v17_economic_baseline` | `true` | **4.775** | 3.935 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_02_v17_plus_fcm_schema_max_0` | `false` | **—** | — | `—` | `—` | `—` | `—` | `—/—` | `—` | `—` |
| `prune_03_v17_plus_fcm_schema_max_128` | `true` | **4.761** | 3.932 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_04_v17_plus_fcm_direct_only_core3` | `false` | **—** | — | `—` | `—` | `—` | `—` | `—/—` | `—` | `—` |
| `prune_05_v17_plus_fcm_excl_mcp_ns` | `true` | **4.750** | 3.931 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_06_v17_plus_fcm_excl_functions_ns` | `true` | **3.205** | 2.377 | `code_mode_exec` | `absent` | `absent` | `absent` | `absent/absent` | `direct` | `direct` |
| `prune_07_v17_plus_fcm_direct_ns_functions` | `true` | **4.858** | 4.019 | `direct` | `direct` | `direct` | `direct` | `direct/direct` | `direct` | `direct` |
| `prune_08_v17_plus_code_mode_false` | `true` | **4.765** | 3.933 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_09_v17_plus_code_mode_host_false` | `true` | **4.773** | 3.934 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_10_v17_plus_unified_exec_false` | `true` | **4.763** | 3.931 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_11_v17_plus_shell_tool_false` | `true` | **3.789** | 2.948 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `absent` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_12_v17_plus_fcm_direct_core3_and_excl_aux` | `false` | **—** | — | `—` | `—` | `—` | `—` | `—/—` | `—` | `—` |
| `prune_13_v17_gpt56sol_baseline` | `true` | **4.233** | 3.413 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `absent` |
| `prune_14_v17_gpt56sol_direct_ns_functions` | `true` | **4.309** | 3.495 | `direct` | `direct` | `direct` | `direct` | `direct/direct` | `direct` | `absent` |
| `prune_15_v17_gpt63_direct_ns_functions_and_schema0` | `false` | **—** | — | `—` | `—` | `—` | `—` | `—/—` | `—` | `—` |
| `prune_16_v17_gpt63_non_code_mode_only_true` | `false` | **4.771** | 3.934 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `prune_17_v17_gpt63_non_code_mode_only_and_unified_exec_false` | `false` | **4.762** | 3.934 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `direct` |
| `v2_optimal_gpt63_astra` | `true` | **4.418** | 3.600 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `absent` |
| `v2_optimal_gpt56_sol` | `true` | **4.176** | 3.415 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `absent` |
| `v2_optimal_gpt63_with_send_msg_inline` | `true` | **4.411** | 3.592 | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec` | `code_mode_exec/code_mode_exec` | `direct` | `absent` |

**Conclusões Cirúrgicas Verificadas (`[Observação]`):**
1. **`request_user_input_async` (`-332` toks/turno):** 100% eliminável em `gpt-6.3-astra` via `[tools.experimental_request_user_input]
enabled = false` (`v2_optimal_gpt63_astra`: cai de `4.775` para **`4.418` tokens**, `strict = true`, preservando `exec_command`, `apply_patch` e `view_image`). Em `gpt-5.6-sol` já nasce ausente (`4.176` tokens).
2. **`send_message_to_user_async` (`187` toks/turno):** em `gpt-6.3-astra` (onde consta em `experimental_supported_tools`), `[features.send_message_to_user_async]` com `direct_only = false` move-o para dentro de `exec` (`-7` toks); em `gpt-5.6-sol` é nativamente ausente (`-187` toks adicionais).
3. **`list_mcp_resources` / `list_mcp_resource_templates` / `read_mcp_resource` (`~331` toks TS / `431` diretos) e `write_stdin` (`198` toks) e `functions.wait` (`346` toks):** Em modelos com `tool_mode = "code_mode_only"` (família GPT-6 e GPT-5.6), o registro em `codex.exe` fixa o bundle `functions` dentro de `code_mode`: `excluded_tool_namespaces = ["functions"]` remove `list/read_mcp_resource` e `write_stdin` (`-1.558` toks), **mas remove junto `apply_patch` e `view_image`**, tornando-o inviável para edição/auditoria; `shell_tool = false` remove `write_stdin` (`-986` toks), mas também remove o executor de shell `exec_command`; e `functions.wait` (`346` toks) é inseparável de `functions.exec` enquanto `code_mode_only` estiver ativo no modelo.

### 4.5 Contrato JSON-RPC Completo para Client Tools Dinâmicas com `deferLoading: true` (0 MCP Externo)

- **Schemas fonte (`499` JSON Schemas):** `ClientRequest.json, DynamicToolCallParams.json, DynamicToolCallResponse.json, ServerNotification.json, ServerRequest.json, codex_app_server_protocol.schemas.json, codex_app_server_protocol.v2.schemas.json, v2/ItemCompletedNotification.json, v2/ItemStartedNotification.json, v2/ReviewStartResponse.json, v2/ThreadForkResponse.json, v2/ThreadItemsListResponse.json, v2/ThreadItemsReadResponse.json, v2/ThreadListResponse.json, v2/ThreadMetadataUpdateResponse.json, v2/ThreadQueueStartResponse.json, v2/ThreadReadResponse.json, v2/ThreadResumeResponse.json, v2/ThreadRevertResponse.json, v2/ThreadSearchPartialNotification.json, v2/ThreadSearchResponse.json, v2/ThreadStartParams.json, v2/ThreadStartResponse.json, v2/ThreadStartedNotification.json, v2/ThreadTimelineListResponse.json, v2/ThreadTurnsListResponse.json, v2/ThreadUnarchiveResponse.json, v2/TurnCompletedNotification.json, v2/TurnStartResponse.json, v2/TurnStartedNotification.json`.
- **Fluxo de 3 Etapas sem Servidor MCP Externo:**
  1. **Registro na abertura da thread (`thread/start` -> `params.dynamicTools`):** O cliente (`gpt.exe v2.0` ou wrapper RPC) declara um array de `DynamicToolSpec` (`oneOf`: `FunctionDynamicToolSpec` ou `NamespaceDynamicToolSpec`). Em `FunctionDynamicToolSpec`, definir **`"deferLoading": true`** instrui o `codex.exe` a manter a ferramenta registrada em `state_5.sqlite` (`thread_dynamic_tools.defer_loading = 1`) e acessível sob demanda via `ALL_TOOLS` / `tool_search` sem inflar o schema JSON completo no Turno 1. Opcionalmente, `outputSchema` habilita retorno tipado `structuredContent` no Code Mode.
  2. **Invocação reversa do servidor para o cliente (`ServerRequest` método `"item/tool/call"`):** Quando o modelo chama a ferramenta dinâmica, `codex.exe app-server` emite um `ServerRequest` JSON-RPC (`id`, `method: "item/tool/call"`, `params: DynamicToolCallParams` com `arguments`, `callId`, `namespace`, `supportedResultFormat: "structuredContent" | null`, `threadId`, `tool`).
  3. **Resposta do cliente (`DynamicToolCallResponse`):** O cliente devolve `{"contentItems": [...], "success": true}` **ou** `{"structuredContent": <json>, "success": true}` **ou** `{"errorMessage": "...", "success": false}` usando o mesmo `id` do `ServerRequest`.

```json
{
  "thread_start_dynamicTools_example": {
    "type": "function",
    "name": "cx_ui_audit",
    "description": "Audita UI responsiva Mobile 390x844 e Desktop 1440x900 localmente.",
    "deferLoading": true,
    "inputSchema": {
      "type": "object",
      "properties": {
        "url": {
          "type": "string"
        }
      },
      "required": [
        "url"
      ]
    },
    "outputSchema": {
      "type": "object",
      "properties": {
        "horizontalOverflowPx": {
          "type": "integer"
        }
      }
    }
  },
  "DynamicToolSpec_schema": {
    "oneOf": [
      {
        "properties": {
          "deferLoading": {
            "type": "boolean"
          },
          "description": {
            "type": "string"
          },
          "inputSchema": true,
          "name": {
            "type": "string"
          },
          "outputSchema": {
            "description": "JSON Schema for the `structuredContent` payload. Supply this for tools that return `structuredContent` on success and `errorMessage` on failure in Code Mode."
          },
          "type": {
            "enum": [
              "function"
            ],
            "title": "FunctionDynamicToolSpecType",
            "type": "string"
          }
        },
        "required": [
          "description",
          "inputSchema",
          "name",
          "type"
        ],
        "title": "FunctionDynamicToolSpec",
        "type": "object"
      },
      {
        "properties": {
          "description": {
            "type": "string"
          },
          "name": {
            "type": "string"
          },
          "tools": {
            "items": {
              "$ref": "#/definitions/DynamicToolNamespaceTool"
            },
            "type": "array"
          },
          "type": {
            "enum": [
              "namespace"
            ],
            "title": "NamespaceDynamicToolSpecType",
            "type": "string"
          }
        },
        "required": [
          "description",
          "name",
          "tools",
          "type"
        ],
        "title": "NamespaceDynamicToolSpec",
        "type": "object"
      }
    ]
  },
  "DynamicToolCallParams_required": [
    "arguments",
    "callId",
    "threadId",
    "tool",
    "turnId"
  ],
  "DynamicToolCallResponse_variants": 3
}
```

---

## Bloco 5 — Matemática Exata de Imagens (`view_image`), Truncamento e Compactação (`codex.exe`)

### 5.1 Fórmula Exata de Redimensionamento e Tokens de Imagens (`utils\image\src\lib.rs` + `view_image.rs`)

- **Evidência Binária Direta (`codex.exe` `.text`/`.rdata`, `[Observação]`):**
  - Função de redimensionamento por patches `32×32`: `0x1503306b0` (`utils\image\src\lib.rs`) usando constantes `.rdata` em `0x1531f1190` (`mask = 31` para resto mod `32`), `0x1531f11a0` (`1024.0 = 32²` pixels/patch), `0x1531f11b0` (`0.03125 = 1/32`) e `0x1531f11d0` (`2048.0` px); encoder em `0x15032f450` usa qualidade JPEG `85` (`0x55`).
  - Tabela de políticas em `.rdata` (`0x1529c7928`–`0x1529c7950`):
    - **`detail = "high"` (`0x1529c7928`):** `max_patches = 2.500`, `max_dimension = 2.048` px (quadrado máximo `1600×1600` = `50×50` patches).
    - **`detail = "original"` (`0x1529c7940`):** `max_patches = 10.000`, `max_dimension = 6.000` px (quadrado máximo `3200×3200` = `100×100` patches; habilitado quando `supports_image_detail_original = true` em `models_cache.json`).
    - **`view_image.detail` (`0x147e94db0`):** o handler valida explicitamente `"view_image.detail only supports 'high' or 'original'"`; omitido (`auto`), escolhe `original` em modelos com `supports_image_detail_original = true` (`gpt-6.*`, `gpt-5.6-*`) e `high` nos demais (`gpt-5.3-codex`).

$$P_{\text{patch}}(w, h) = \left\lceil \frac{w'}{32} \right\rceil \cdot \left\lceil \frac{h'}{32} \right\rceil \le P_{\max}, \qquad \max(w', h') \le D_{\max}$$

onde, se $P_{\text{patch}}(w,h) > P_{\max}$ após ajustar o lado maior para $D_{\max}$, a escala aplicada em `0x15033089f` é $s = \sqrt{\frac{1024 \cdot P_{\max}}{w \cdot h}}$. No modelo clássico de tiles `512×512` (referência API para `detail = "low"` e modelos baseados em tiles):

$$T_{\text{tile,low}} = 85, \qquad T_{\text{tile,high}}(w,h) = 85 + 170 \cdot \left\lceil \frac{w''}{512} \right\rceil \cdot \left\lceil \frac{h''}{512} \right\rceil \quad (\text{fit } 2048 \to \text{lado menor } \le 768)$$

#### Custo Exato em Patches (`32×32`) e Tiles (`512×512`) — Screenshots do `cx-ui.js` e Dimensões de Referência

| Imagem | Entrada (`W×H`) | Saída `high` (`P_max=2500, D=2048`) | Patches `32×32` (`high`, 1×) | Saída `original` (`P_max=10000, D=6000`) | Patches `32×32` (`original`, 1×) | Tiles `512×512` (`low`) | Tiles `512×512` (`high`) |
| :--- | :---: | :---: | ---: | :---: | ---: | ---: | ---: |
| cx-ui.js Mobile (390x844) | `390x844` | `390×844` | **351** (`13×27`) | `390×844` | **351** (`13×27`) | `85` | `425` (`2 tiles`, `390×844`) |
| cx-ui.js Desktop (1440x900) | `1440x900` | `1440×900` | **1.305** (`45×29`) | `1440×900` | **1.305** (`45×29`) | `85` | `1105` (`6 tiles`, `1229×768`) |
| Full HD (1920x1080) | `1920x1080` | `1920×1080` | **2.040** (`60×34`) | `1920×1080` | **2.040** (`60×34`) | `85` | `1105` (`6 tiles`, `1365×768`) |
| Square 2048x2048 (empirical test) | `2048x2048` | `1600×1600` | **2.500** (`50×50`) | `2048×2048` | **4.096** (`64×64`) | `85` | `765` (`4 tiles`, `768×768`) |
| Hi-Res 3000x2000 (empirical test) | `3000x2000` | `1912×1275` | **2.400** (`60×40`) | `3000×2000` | **5.922** (`94×63`) | `85` | `1105` (`6 tiles`, `1152×768`) |
| Ultrawide 4000x1000 (empirical test) | `4000x1000` | `2048×512` | **1.024** (`64×16`) | `4000×1000` | **4.000** (`125×32`) | `85` | `765` (`4 tiles`, `2048×512`) |

- **Impacto direto para `cx-ui.js`:** Tanto Mobile (`390×844` -> **`351` patches `32×32`**) quanto Desktop (`1440×900` -> **`1.305` patches `32×32`**) ficam abaixo do teto de `2.500` patches — totalizando **`1.656` patches (`~1.656` tokens base 1×)** para o par Mobile+Desktop sem qualquer redimensionamento destrutivo. Já screenshots 4K ou `3000×2000` em `detail="original"` consomem **`5.922` patches** vs **`2.400` patches** em `detail="high"` (`-59,5%` de economia forçando `detail: "high"` em telas HiDPI/4K!).

#### Verificação Empírica Offline (`codex debug prompt-input -i <png> -- "ping"`)

| Config / Modelo | `390×844` | `1440×900` | `2048×2048` | `3000×2000` | `4000×1000` | `2500×2500` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `gpt63_default` | `original` `390×844` | `original` `1440×900` | `original` `2048×2048` | `original` `3000×2000` | `original` `4000×1000` | `original` `2500×2500` |
| `gpt63_resize_all` | `original` `390×844` | `original` `1440×900` | `original` `2048×2048` | `original` `3000×2000` | `original` `4000×1000` | `original` `2500×2500` |
| `gpt56sol_default` | `original` `390×844` | `original` `1440×900` | `original` `2048×2048` | `original` `3000×2000` | `original` `4000×1000` | `original` `2500×2500` |
| `gpt55_default` | `original` `390×844` | `original` `1440×900` | `original` `2048×2048` | `original` `3000×2000` | `original` `4000×1000` | `original` `2500×2500` |
| `gpt53codex_default` | `high` `390×844` | `high` `1440×900` | `high` `1600×1600` | `high` `1920×1280` | `high` `2048×512` | `high` `1600×1600` |

### 5.2 Orçamentos de Imagem (`unified_image_budget` e `compaction_image_budget`), Truncamento (`approx_tokens`) e Compactação Assíncrona

| Subsistema | Evidência em `codex.exe` | Fórmula / Limite Exato Verificado |
| :--- | :--- | :--- |
| **`approx_tokens` & Truncamento** | `0x14a1b8400` (`guardian-context\src\truncation.rs`) e `0x148b02680` (`utils\output-truncation\src\lib.rs`) | **`APPROX_BYTES_PER_TOKEN = 4`** (`lea r15, [r9*4]`). `approx_tokens(bytes) = ceil(bytes / 4) = (bytes + 3) >> 2`. Orçamento líquido `avail = max_bytes - marker_len`, dividido em **`50%` head / `50%` tail** (`shr avail, 1`), inserindo `<truncated omitted_approx_tokens="..." />` (ou `tokens truncated` / `chars truncated`). Default de modelo: `10.000` tokens (`40.000` bytes); `gpt.exe v1.7`: `4.940` tokens (`19.760` bytes). |
| **`unified_image_budget`** | `stable`, `defaultEnabled = true`, `core\src\compact_token_budget.rs` (`0x147506a10`, constantes `256, 768, 1600, 2048`) | Controla o orçamento agregado de imagens ativas no histórico de contexto entre `view_image`, anexos do usuário e outputs de tools (evitando explosão quadrática `O(N²)` de imagens em sessões longas; imagens mais antigas fora do orçamento recente são removidas/reduzidas antes de estourar o contexto). |
| **`compaction_image_budget`** | `stable`, `defaultEnabled = true`, `core\src\compact_remote_v2_media.rs` (`0x147728ec0`) | Impõe teto específico de mídia (imagens/áudio) retida durante a compactação remota v2 (`</image></audio>`), descartando imagens antigas excedentes ao gerar `replacement_history` para manter o resumo compactado enxuto. |
| **`model_async_compact_threshold_percent`** | `[features.async_compaction]` (`AsyncCompactionConfigToml`: `enabled`, `model_async_compact_threshold_percent`, `u8` em `1..=100`) | Percentual do `model_auto_compact_token_limit` (ou `context_window * effective_context_window_percent / 100`, default `95%` -> `258.400` tokens em janela `272.000`) no qual a compactação em background (`core\src\session\async_compaction.rs`) dispara sem bloquear o turno atual; se a compactação falhar, o evento `"discarding unsuccessful background compaction"` descarta o resultado sem invalidar o KV-cache da janela atual. |
| **`model_auto_compact_token_limit_scope`** | `ConfigToml` #7 (`AutoCompactTokenLimitScope`: `"total"` \| `"body_after_prefix"`) | Default **`"total"`** (compara o total de tokens do histórico contra `model_auto_compact_token_limit`). Em **`"body_after_prefix"`**, desconta o prefixo fixo estático (`additional_tools + base_instructions`), medindo o teto apenas sobre o corpo conversacional pós-prefixo — ideal para o `gpt.exe v2.0` manter a janela útil constante independente do tamanho do catálogo de tools. |

---

## Bloco 6 — Benchmark Empírico de Desempenho Local (`N = 7`) e Pegada Real de RAM no Windows 11

### 6.1 Latência Local Reproduzível (`N = 7`, `perf_counter_ns`, 0 Chamadas de Rede Paga)

| Cenário de Benchmark (`N = 7`) | Mediana (`ms`) | Mínimo (`ms`) | Máximo (`ms`) | Média (`ms`) | Detalhes (`init` / `rpc` / `exit`) |
| :--- | ---: | ---: | ---: | ---: | :--- |
| `pre_tool_use_guard_no_cache_allow` | **49,92** | 45,85 | 68,28 | 54,08 | exit=`0`, stdout=`0 B` |
| `pre_tool_use_guard_warm_cache_allow` | **51,25** | 47,62 | 55,11 | 51,12 | exit=`0`, stdout=`0 B` |
| `pre_tool_use_guard_no_cache_rewrite` | **50,23** | 47,95 | 54,62 | 50,83 | exit=`0`, stdout=`0 B` |
| `pre_tool_use_guard_warm_cache_rewrite` | **49,43** | 45,49 | 57,92 | 49,58 | exit=`0`, stdout=`0 B` |
| `cx_read_300l_tsx_no_cache` | **58,10** | 53,59 | 64,08 | 58,14 | exit=`0`, stdout=`11214 B` |
| `cx_read_300l_tsx_warm_cache` | **55,54** | 52,71 | 61,91 | 56,50 | exit=`0`, stdout=`11214 B` |
| `cx_read_314l_doc07_warm_cache` | **54,07** | 52,59 | 58,29 | 54,57 | exit=`0`, stdout=`37344 B` |
| `cx_read_outline_2400l_tsx_no_cache` | **60,15** | 54,46 | 71,68 | 61,39 | exit=`0`, stdout=`5603 B` |
| `cx_read_outline_2400l_tsx_warm_cache` | **52,65** | 51,73 | 56,98 | 53,94 | exit=`0`, stdout=`5603 B` |
| `cx_read_outline_2353l_gpt_launcher_cs_warm_cache` | **55,59** | 52,41 | 61,56 | 55,71 | exit=`0`, stdout=`93 B` |
| `cx_slim_fast_path_cmd_git_version` | **107,63** | 104,21 | 121,10 | 109,19 | exit=`0`, stdout=`54 B` |
| `cx_slim_fast_path_cmd_node_version` | **103,75** | 99,11 | 121,61 | 106,42 | exit=`0`, stdout=`34 B` |
| `cx_slim_fallback_powershell_get_location` | **320,44** | 308,98 | 336,42 | 321,82 | exit=`0`, stdout=`68 B` |
| `codex_prompt_input_shell_snapshot_true` | **97,43** | 94,24 | 127,89 | 104,30 | exit=`0`, stdout=`56597 B` |
| `codex_prompt_input_shell_snapshot_false` | **96,05** | 93,70 | 109,34 | 99,78 | exit=`0`, stdout=`56600 B` |
| `codex_app_server_config_read_shell_snapshot_true` | **83,64** | 81,84 | 223,98 | 104,59 | ok=`True`, `init`=78,35 ms, `rpc`=4,51 ms |
| `codex_app_server_config_read_shell_snapshot_false` | **92,57** | 84,57 | 220,26 | 109,32 | ok=`True`, `init`=87,65 ms, `rpc`=4,19 ms |
| `codex_app_server_handshake_hooks_list` | **100,93** | 91,94 | 256,17 | 121,38 | ok=`True`, `init`=93,17 ms, `rpc`=7,84 ms |
| `codex_app_server_handshake_rate_limits_read_conta2` | **358,08** | 331,45 | 762,48 | 413,97 | ok=`True`, `init`=111,09 ms, `rpc`=241,97 ms |

**Principais Achados de Latência (`N = 7`):**
- **`PreToolUse` (`codex_token_guard.js`):** Mediana `49,43–51,25 ms` (sem diferença prática entre `NODE_COMPILE_CACHE` off `49,92 ms` e warm `51,25 ms` para scripts de ~111 linhas, pois o piso de cold-spawn do processo `node.exe` no Windows 11 domina ~46 ms). Para `cx-read.js --outline` em arquivos >2.000 linhas, `NODE_COMPILE_CACHE` reduz a mediana de **`60,15 ms` para `52,65 ms` (`-12,5%`)** e reduz o pico máximo de `71,68 ms` para `56,98 ms`.
- **`cx-slim.js` fast-path vs fallback:** `cmd.exe /d /s /c` (`103,75–107,63 ms`) é **`3,0×` mais rápido** que `powershell.exe -NoProfile -EncodedCommand` (`320,44 ms`), economizando **`~215 ms`** em cada comando CLI direto.
- **`features.shell_snapshot = true` vs `false`:** Em startup offline `app-server` (`initialize` + `config/read`), `shell_snapshot = true` teve mediana **`83,64 ms`** vs `92,57 ms` com `false` (`-9,6%`); em `debug prompt-input`, ambos empataram na casa de `96–97 ms`.
- **Orçamento de Boot para `gpt.exe --quota` / `--auto`:** Handshake `initialize -> hooks/list` leva **`100,93 ms`** (`93,17 ms` boot + `7,84 ms` RPC); handshake `initialize -> account/rateLimits/read` na `conta2` leva **`358,08 ms`** (`111,09 ms` boot + `241,97 ms` RPC), viabilizando consulta de cota e auto-seleção de perfil/modelo em **< 0,4 s** no `gpt.exe v2.0`!

### 6.2 Perfil Real Somente-Leitura de RAM no Windows 11 (`Get-Process` + `Win32_Process`)

- **Total observado no host (`2026-12-17T07:37:44.537899+00:00`):** **`54` processos** ativos do ecossistema Codex somando **`2.794,06 MiB`** de `WorkingSet64` e **`5.382,56 MiB`** de `PrivateMemorySize64`.

#### Agregação por Instância (Impacto Empírico das 3 Flags Chromium de Background/Occlusion)

| Instância | Processos | `WorkingSet64` Total (`MiB`) | `PrivateMemorySize64` Total (`MiB`) | Flags Chromium `--disable-renderer-backgrounding` / `timer-throttling` / `CalculateNativeWinOcclusion` |
| :--- | ---: | ---: | ---: | :--- |
| `system_service` | 1 | **9,64** | **3,38** | Ausentes (padrão nativo Owl/Chromium) |
| `primary_or_shared` | 24 | **652,28** | **1.900,50** | Ausentes (padrão nativo Owl/Chromium) |
| `isolated:conta2` | 29 | **2.132,14** | **3.478,68** | **ATIVAS (via `gpt.exe v1.7`)** |

#### Discriminação por Tipo / Papel de Processo (Todas as Instâncias)

| Papel do Processo | Qtd | `WorkingSet64` (`MiB`) | `PrivateMemorySize64` (`MiB`) | Média `WS` / Processo (`MiB`) |
| :--- | ---: | ---: | ---: | ---: |
| `ChatGPT.exe Renderer (webview.asar)` | 18 | **1.491,40** | 2.905,96 | 82,86 |
| `ChatGPT.exe Main (Electron Browser)` | 2 | **416,98** | 856,36 | 208,49 |
| `codex.exe (app-server)` | 4 | **242,49** | 250,80 | 60,62 |
| `ChatGPT.exe Utility (node.mojom.NodeService)` | 6 | **214,09** | 811,28 | 35,68 |
| `ChatGPT.exe GPU Process` | 2 | **208,79** | 386,66 | 104,39 |
| `ChatGPT.exe Utility (network.mojom.NetworkService)` | 2 | **60,17** | 36,01 | 30,09 |
| `codex.exe (CLI/daemon)` | 2 | **48,83** | 16,23 | 24,41 |
| `node_repl.exe (CUA/Node REPL)` | 7 | **38,70** | 36,02 | 5,53 |
| `codex-code-mode-host.exe (V8 Isolate Host)` | 1 | **22,97** | 14,56 | 22,97 |
| `ChatGPT.exe Utility (audio.mojom.AudioService)` | 1 | **13,81** | 9,10 | 13,81 |
| `ChatGPT.exe Utility (storage.mojom.StorageService)` | 2 | **12,70** | 18,79 | 6,35 |
| `codex-windows-sandbox-service.exe (WFP Sandbox)` | 1 | **9,64** | 3,38 | 9,64 |
| `ChatGPT.exe (crashpad-handler)` | 4 | **9,07** | 9,91 | 2,27 |
| `codex-computer-use-swift.exe` | 2 | **4,42** | 27,50 | 2,21 |

#### Discriminação por Instância × Papel

| Instância | Papel do Processo | Qtd | `WorkingSet64` (`MiB`) | `PrivateMemorySize64` (`MiB`) |
| :--- | :--- | ---: | ---: | ---: |
| `system_service` | `codex-windows-sandbox-service.exe (WFP Sandbox)` | 1 | 9,64 | 3,38 |
| `primary_or_shared` | `ChatGPT.exe Renderer (webview.asar)` | 7 | 250,62 | 764,28 |
| `primary_or_shared` | `ChatGPT.exe Main (Electron Browser)` | 1 | 164,62 | 414,86 |
| `primary_or_shared` | `codex.exe (app-server)` | 3 | 96,45 | 143,18 |
| `primary_or_shared` | `ChatGPT.exe Utility (node.mojom.NodeService)` | 3 | 65,18 | 396,70 |
| `primary_or_shared` | `ChatGPT.exe Utility (network.mojom.NetworkService)` | 1 | 26,84 | 16,80 |
| `primary_or_shared` | `codex.exe (CLI/daemon)` | 1 | 16,00 | 7,64 |
| `primary_or_shared` | `ChatGPT.exe GPU Process` | 1 | 14,48 | 114,03 |
| `primary_or_shared` | `node_repl.exe (CUA/Node REPL)` | 3 | 6,99 | 15,19 |
| `primary_or_shared` | `ChatGPT.exe Utility (storage.mojom.StorageService)` | 1 | 5,02 | 9,27 |
| `primary_or_shared` | `ChatGPT.exe (crashpad-handler)` | 2 | 3,28 | 5,00 |
| `primary_or_shared` | `codex-computer-use-swift.exe` | 1 | 2,80 | 13,55 |
| `isolated:conta2` | `ChatGPT.exe Renderer (webview.asar)` | 11 | 1.240,78 | 2.141,68 |
| `isolated:conta2` | `ChatGPT.exe Main (Electron Browser)` | 1 | 252,36 | 441,50 |
| `isolated:conta2` | `ChatGPT.exe GPU Process` | 1 | 194,31 | 272,63 |
| `isolated:conta2` | `ChatGPT.exe Utility (node.mojom.NodeService)` | 3 | 148,91 | 414,58 |
| `isolated:conta2` | `codex.exe (app-server)` | 1 | 146,04 | 107,62 |
| `isolated:conta2` | `ChatGPT.exe Utility (network.mojom.NetworkService)` | 1 | 33,33 | 19,21 |
| `isolated:conta2` | `codex.exe (CLI/daemon)` | 1 | 32,83 | 8,59 |
| `isolated:conta2` | `node_repl.exe (CUA/Node REPL)` | 4 | 31,71 | 20,83 |
| `isolated:conta2` | `codex-code-mode-host.exe (V8 Isolate Host)` | 1 | 22,97 | 14,56 |
| `isolated:conta2` | `ChatGPT.exe Utility (audio.mojom.AudioService)` | 1 | 13,81 | 9,10 |
| `isolated:conta2` | `ChatGPT.exe Utility (storage.mojom.StorageService)` | 1 | 7,68 | 9,52 |
| `isolated:conta2` | `ChatGPT.exe (crashpad-handler)` | 2 | 5,79 | 4,91 |
| `isolated:conta2` | `codex-computer-use-swift.exe` | 1 | 1,62 | 13,95 |

**Quantificação Exata do Impacto das 3 Flags Chromium no `gpt_launcher.cs` (`BuildArguments`):**
- A instância `isolated:conta2` (lançada com `--disable-renderer-backgrounding`, `--disable-background-timer-throttling` e `--disable-features=CalculateNativeWinOcclusion`) retém **`2.132,14 MiB` de `WorkingSet64`** (`3.478,68 MiB` de `PrivateMemory`) contra apenas **`652,28 MiB` de `WorkingSet64`** (`1.900,50 MiB` de `PrivateMemory`) da instância padrão sem essas flags — uma sobrecarga medida de **`+1.479,86 MiB` (`3,27×` mais `WorkingSet` residente em RAM física!)** e **`+1.578,18 MiB` (`1,83×` mais commit privado)**.
- **Causa mecânica no Chromium/Owl:** `--disable-renderer-backgrounding` impede o Windows de rebaixar a prioridade de memória (`PROCESS_MEMORY_PRIORITY_VERY_LOW`) e bloqueia o *trim* de `WorkingSet` / purge do `PartitionAlloc` + GC agressivo do V8 quando minimizado; `--disable-features=CalculateNativeWinOcclusion` impede o Chromium de detectar janelas totalmente cobertas por outros aplicativos, mantendo o compositor GPU e o renderer `webview.asar` pintando frames e retendo superfícies D3D11/RAM ativas; `--disable-background-timer-throttling` mantém timers JS a 100% em segundo plano. Remover essas 3 flags por padrão no `gpt.exe v2.0` (deixando-as opt-in via `--no-throttle` apenas para sessões em tela dividida) devolve **~1,0–1,5 GiB de RAM física** ao sistema Windows 11.

---

## 7. Síntese Direta de Arquitetura para o `gpt.exe v2.0`

1. **Corte Imediato de `-357` Tokens/Turno no `config.toml` v2.0 (`--strict-config` 100% limpo):**
   - Adicionar `[tools.experimental_request_user_input]
enabled = false` (remove `functions.request_user_input_async`, `-332` tokens/turno, 100% compatível com `exec_command`, `apply_patch` e `view_image`).
   - Migrar configurações avançadas de Code Mode e Async Compaction para os caminhos validados em `FeatureToml`: `[features.code_mode]` (`enabled = true`, `default_exec_yield_time_ms = 30000`) e `[features.async_compaction]` (`enabled = true`, `model_async_compact_threshold_percent = 80`), além de `model_auto_compact_token_limit_scope = "body_after_prefix"`.
   - Limpar da lista de escrita estática em `gpt_launcher.cs` as flags redundantes cujo default nativo já é idêntico (mantendo em `ReconcileExistingConfigToml` apenas as defesas ativas contra re-inflação do Electron, como `plugins = false`, `fast_mode = false`, `ultrafast_mode = false`, `pets = false`, `sleep_tool = false`, `tool_suggest = false`, `guardian_approval = false`).
2. **Novos Modos CLI no `gpt.exe v2.0` (`--quota`, `--auto`, `--eco-ram`):**
   - **`gpt --quota`:** Consulta `account/rateLimits/read` em `~358 ms` (`0` tokens LLM) e exibe `primary` (`5h`), `secondary` (`7d`) e horários locais de reset de todos os perfis em `~/.codex-profiles/*`.
   - **`gpt --auto`:** Usa o saldo `primary.usedPercent` + estimativa empírica (`~72,7k` tokens totais ou `~10,4k` tokens não-cacheados por `1%` na janela 5h) para alternar automaticamente entre `gpt-6.3-astra` (prefixo v2.0 `4.418` toks) e `gpt-5.6-sol` (prefixo v2.0 `4.176` toks) ou rotear para outro perfil com menor uso.
   - **Modo Eco-RAM por padrão (opt-in `--keep-hot`):** Remover `--disable-renderer-backgrounding`, `--disable-background-timer-throttling` e `--disable-features=CalculateNativeWinOcclusion` do `BuildArguments`, recuperando `~1,48 GiB` de `WorkingSet64` no Windows 11.
3. **Eliminação de Latência de Hook (`50 ms -> <3 ms`) e Client Tools Dinâmicas (`deferLoading: true`):**
   - Compilar o guardrail `PreToolUse` como executável nativo enxuto (ou helper C#/.NET AOT / Rust) para derrubar o piso de `~50 ms` do spawn `node.exe` por comando.
   - Em integrações via `app-server`, registrar `cx-read`, `cx-ui` e `cx-slim` como `FunctionDynamicToolSpec` com **`deferLoading: true`** e `outputSchema` em `thread/start`, atendendo callbacks `item/tool/call` com zero servidor MCP externo e zero custo de schema no Turno 1.
4. **Política de Imagens `cx-ui.js`:** Manter Mobile `390×844` (`351` patches) e Desktop `1440×900` (`1.305` patches) em `deviceScaleFactor: 1`; em capturas HiDPI/4K (`>2.500` patches), instruir `view_image({ path, detail: "high" })` para economizar até **`-59,5%`** de tokens visuais frente a `detail: "original"`.
