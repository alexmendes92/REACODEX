# Ranking Empírico de Consumo de Tokens das Tools do Codex (`o200k_base`)

Medição exata realizada diretamente em `codex.exe 0.178.0-alpha.5` (`debug prompt-input`) e sobre 9 rollouts reais de produção (`309` chamadas de ferramentas).

## 1. Peso Fixo de Schema por Turno (`additional_tools`)

| Pos. | Ferramenta / Grupo | Tokens / Turno | Bytes JSON | Estado no `gpt.exe v1.7.0.0` |
| :---: | :--- | ---: | ---: | :--- |
| 1º | `unified-computer-use` / `cua_repl` + `browser` | `~1.855` | `~7.900` | Desativado no base (`--cua` / `-p deep` sob demanda) |
| 2º | `functions.js` + `functions.js_reset` (`node_repl` MCP) | `1.817` | `7.750` | Desativado e removido de `config.toml` |
| 3º | `functions.exec` (cabeçalho/runtime V8 JS) | `1.244` | `5.067` | Ativo (núcleo `code_mode`) |
| 4º | Suíte Multi-Agente (`spawn_agent` e 6 auxiliares) | `1.175` | `5.007` | Desativado no base (`[agents] enabled = false`) |
| 5º | `tools.image_gen__imagegen` | `1.015` | `4.948` | Desativado (`image_generation = false`) |
| 6º | `request_user_input_async` + `send_message_to_user_async` | `519` | `2.458` | Ativo em `gpt-6.3-astra` / `0` em `--lite` (`gpt-5.6-sol`) |
| 7º | `tools.clock__curr_time` | `505` | `2.379` | Adiado (`defer_current_time_tool = true`) |
| 8º | `tools.exec_command` | `490` | `2.253` | Ativo (essencial) |
| 9º | `tools.web__run` | `455–940` | `1.768+` | Desativado (`web_search = "disabled"`) |
| 10º | `functions.wait` | `346` | `1.391` | Ativo |
| 11º | `list_mcp_resource_templates` + `read_mcp_resource` + `list_mcp_resources` | `331` | `1.488` | Ativo (interno ao `exec`) |
| 12º | `tools.environment_info` | `276` | `1.288` | Adiado (`defer_environment_context = true`) |
| 13º | `tools.write_stdin` | `237` | `1.032` | Ativo |
| 14º | `tools.apply_patch` | `229` | `1.113` | Ativo (edição cirúrgica) |
| 15º | `functions.sleep` | `106` | `446` | Desativado (`sleep_tool = false`) |
| 16º | `tools.view_image` | `76` (`+104` líq.) | `315` | Ativo (visão multimodal UI/UX) |

## 2. Consumo Real Acumulado (`O(N^2)`) em Sessões Reais e Contramedidas `v1.7.0.0`

1. **Leitura fatiada de arquivos (`Get-Content` em pedaços de 15–40 linhas):** `3.345.171` tokens reenviados (`105` chamadas) → mitigado por `cx-read.js` (`<= 494` linhas integrais + `--css-for` + preservação de offset `:ini-fim` em arquivos `> 494` linhas no `codex_token_guard.js`).
2. **Builds, `tsc` e Playwright ad-hoc:** `2.372.168` tokens reenviados (`86` chamadas) → mitigado por `cx-slim.js` (fast-path `cmd.exe` `82,5 ms`) e `cx-ui.js` (Playwright Mobile `390x844` + Desktop `1440x900` em paralelo com JPEGs de `14–60 KB`).
3. **Invalidação precoce de Prompt Cache:** mitigada por `model_auto_compact_token_limit = 58000` + `async_compaction = true`.
