# REACODEX

Laboratório de engenharia reversa, análise de protocolo e otimização extrema de tokens e desempenho do **OpenAI Codex / ChatGPT Desktop** no Windows, integrado ao **REA Forensics Kit** (`rea-forensics-kit`) e ao **ai-memory** (`workspace = "default"`, `project = "reacodex"`).

## Conteúdo do Repositório

- **[AGENTS.md](./AGENTS.md) & [GEMINI.md](./GEMINI.md):** regras operacionais, proteção somente-leitura da Conta 1 e roteamento canônico do `ai-memory`.
- **[.ai-memory.toml](./.ai-memory.toml) & [.agents/skills/](./.agents/skills/):** escopo `default/reacodex` e Agent Skills gerenciadas do `ai-memory`.
- **[mcp.json](./mcp.json):** configuração dos servidores MCP `rea` (`rea-forensics-kit`) e `ai-memory`.
- **[docs/01-mapa-arquivos-conta1-vs-isolado.md](./docs/01-mapa-arquivos-conta1-vs-isolado.md):** referência completa dos arquivos originais intocados da Conta 1 vs perfis isolados.
- **[docs/02-dossie-reducao-90pct-tokens-codex.md](./docs/02-dossie-reducao-90pct-tokens-codex.md):** dossiê técnico auditado (`26` fontes `T1/T2`).
- **[docs/03-relatorio-teste-profundo-wire.md](./docs/03-relatorio-teste-profundo-wire.md):** benchmarks E2E no fio HTTP `/responses`.
- **[docs/04-rea-codex-internals-forensics.md](./docs/04-rea-codex-internals-forensics.md):** engenharia reversa de `ChatGPT.exe`, `app.asar` e `codex.exe`.
- **[docs/05-ranking-consumo-tools-codex.md](./docs/05-ranking-consumo-tools-codex.md):** ranking exato (`o200k_base`) de consumo fixo e acumulado `O(N^2)` das tools.
- **[docs/06-engenharia-reversa-codex-desktop.md](./docs/06-engenharia-reversa-codex-desktop.md):** dissecação completa do Codex Desktop (`26.1212.4238.0` / runtime `"Owl"`), fuses em `chrome.dll`, `10` workers, `5` preloads, `8` addons `.node`, `20` tabelas SQLite, `137` métodos JSON-RPC do `app-server` e `webview.asar`.
- **[docs/07-dissecacao-v8-sqlite-sandbox-cua.md](./docs/07-dissecacao-v8-sqlite-sandbox-cua.md):** dissecação profunda do V8 Host (`codex-code-mode-host.exe`, `// @exec`, `store`/`load` RAM zero-token), `state_5.sqlite` (`39` migrations), `thread/startAeon` vs `thread/start`, `async_compaction` KV-cache, schema `account/rateLimits/read`, `CodexSandboxService` (WFP + Starlark) e `cua_node` (`@oai/sky` + Swift Win64).
- **[docs/08-internos-avancados-codex-desktop.md](./docs/08-internos-avancados-codex-desktop.md):** engenharia reversa avançada das camadas 8–11: assinatura efêmera Azure Trusted Signing (72 h), hardware físico `"Codex Micro"` (`VID 0x303A`, `PID 0x8360`), `35` módulos WebAssembly (`Walnut` .NET Office-to-Protobuf e `orbit-characters`), `261` classes `RpcTarget` (`capnweb`), Live Design Overlay (contrato Zod), `Guardian v2/v3`, `Memories v2`, headers `/responses`, `codex-portals` + Noise relay e `Remote Control`.
- **[docs/09-auditoria-completa-primaria-wasm-nativos-ghidra.md](./docs/09-auditoria-completa-primaria-wasm-nativos-ghidra.md):** fechamento completo (`/rea-orchestrator`) de `CodexPrimaryRuntime` (`17.576` arquivos), verificação `RSA_PKCS1_SHA256` dos `9` plugins, `webview.asar` (`Walnut` Webcil + SwiftWasm + ausência de 3D CAD), `8` workers + `4` preloads + `.owl-cjs-cache`, descompilação Ghidra de todos os nativos prioritários e `codex-computer-use.exe`, fechamento de `U1–U3` + `masque-proxy-origins.txt`, `499` JSON Schemas do `app-server`, `11` RPCs gRPC de `codex-code-mode-host.exe` e Unknowns Ledger REA (`3` incógnitas residuais).
- **[src/launcher/gpt_launcher.cs](./src/launcher/gpt_launcher.cs) & [src/launcher/build.ps1](./src/launcher/build.ps1):** código-fonte C# (`v1.7.0.0`) e build/deploy automatizado.
- **[src/runtime-tools/](./src/runtime-tools/):** `cx-read.js`, `cx-ui.js`, `cx-slim.js` e `codex_token_guard.js`.
- **[forensics/targets-manifest.json](./forensics/targets-manifest.json):** hashes SHA-256 e `evidence_id`s REA verificados.
- **[scripts/rea-inspect-codex.ps1](./scripts/rea-inspect-codex.ps1):** script de auditoria somente-leitura.
