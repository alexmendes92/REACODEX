# Instruções Antigravity — REACODEX

Siga integralmente [AGENTS.md](./AGENTS.md) e `.ai-memory.toml` (`workspace = "default"`, `project = "reacodex"`).

- **REA Forensics Kit (`rea-forensics-kit_rea`):** em análises de `ChatGPT.exe`, `app.asar`, `codex.exe` (`Rust PE32+`), `codex-code-mode-host.exe` (`V8`) ou `gpt.exe` (`.NET PE32+`), aplique `/rea-orchestrator` (`detail: "summary"`, `inspect_analysis_view` sob demanda, registrando `SHA-256` e `evidence_id`).
- **ai-memory (cliente MCP estático):** passe sempre `workspace: "default"` e `project: "reacodex"` nas chamadas project-scoped (`memory_query`, `memory_read_page`, `memory_write_page`, `memory_patch_page`, `memory_status`).
- **Preservação da Conta 1:** jamais modifique `C:/Users/conta/.codex/*` ou `C:/Users/conta/AppData/Roaming/Codex/*` durante experimentos; todos os testes de runtime devem usar perfis isolados em `C:/Users/conta/.codex-profiles/<perfil>` ou diretórios temporários com `CODEX_HOME` isolado.
