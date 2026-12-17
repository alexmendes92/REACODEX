# Mapa Canônico de Caminhos: Conta 1 (Original Intocada) vs Perfis Isolados (`gpt.exe`)

## 1. Conta 1 — Instalação Original Intocada (Somente-Leitura para Estudos)

Estes arquivos pertencem à instalação principal do usuário e **nunca** são alterados pelo `gpt.exe` nem copiados com dados sensíveis para o repositório:

| Papel | Caminho Absoluto |
| :--- | :--- |
| **Pasta principal da Conta 1 (`CODEX_HOME` padrão)** | `C:/Users/conta/.codex` |
| **Configuração original (`config.toml`)** | `C:/Users/conta/.codex/config.toml` |
| **Instruções globinais originais (`AGENTS.md`)** | `C:/Users/conta/.codex/AGENTS.md` |
| **Estado UI original (`.codex-global-state.sqlite`)** | `C:/Users/conta/.codex/.codex-global-state.sqlite` |
| **Dados Electron (`user-data`) da Conta 1** | `C:/Users/conta/AppData/Roaming/Codex` |
| **Alias oficial Windows (Menu Iniciar)** | `C:/Users/conta/AppData/Local/Microsoft/WindowsApps/chatgpt-desktop.exe` |
| **Binário Electron original (Microsoft Store)** | `C:/Program Files/WindowsApps/OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0/app/ChatGPT.exe` |
| **Bundle ASAR do Electron** | `C:/Program Files/WindowsApps/OpenAI.Codex_26.1212.4238.0_x64__2p2nqsd0c76g0/app/resources/app.asar` |
| **Motor Rust CLI (`codex.exe 0.178.0-alpha.5`)** | `C:/Users/conta/AppData/Local/OpenAI/Codex/bin/fda7808cfaebb6d9/codex.exe` |
| **Host V8 (`code_mode`)** | `C:/Users/conta/AppData/Local/OpenAI/Codex/bin/fda7808cfaebb6d9/codex-code-mode-host.exe` |

---

## 2. Perfis Isolados Gerenciados pelo `gpt.exe` (`v1.7.0.0`)

Cada perfil roda em `C:/Users/conta/.codex-profiles/<perfil>` (padrão: `conta2`) com isolamento triplo de sessão, SQLite e Chromium `user-data`:

| Papel | Caminho no Perfil Isolado (`conta2`) |
| :--- | :--- |
| **`CODEX_HOME` isolado** | `C:/Users/conta/.codex-profiles/conta2/codex-home` |
| **`CODEX_SQLITE_HOME` isolado** | `C:/Users/conta/.codex-profiles/conta2/sqlite` |
| **`--user-data-dir` Electron isolado** | `C:/Users/conta/.codex-profiles/conta2/user-data` |
| **Configuração base / fast / mid / deep** | `config.toml`, `fast.config.toml`, `mid.config.toml`, `deep.config.toml` |
| **Prompt enxuto especialista em UI/UX** | `model_instructions.md` |
| **Cache nativo de bytecode V8 (Node 24)** | `.node-compile-cache/` |
| **Ferramentas zero-MCP de runtime** | `tools/cx-read.js`, `tools/cx-ui.js`, `tools/cx-slim.js`, `tools/codex_token_guard.js` |
