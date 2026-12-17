#!/usr/bin/env node
// gpt-launcher-version: 1.7.0.0
"use strict";
const fs = require("fs");
const path = require("path");
const SLIM_JS = "C:\\Users\\conta\\.codex-profiles\\conta2\\codex-home\\tools\\cx-slim.js";
const READ_JS = "C:\\Users\\conta\\.codex-profiles\\conta2\\codex-home\\tools\\cx-read.js";
function block(reason) { process.stdout.write(JSON.stringify({ decision: "block", reason })); process.exit(0); }
function rewrite(newCmd, inputKey) {
  const upd = {}; upd[inputKey || "command"] = newCmd;
  process.stdout.write(JSON.stringify({
    hookSpecificOutput: { hookEventName: "PreToolUse", permissionDecision: "allow", updatedInput: upd }
  }));
  process.exit(0);
}
function allow() { process.exit(0); }
function wrapSlim(cmd, maxLines) {
  const b64 = Buffer.from(cmd, "utf16le").toString("base64");
  return `node "${SLIM_JS}" --max-lines ${maxLines} --b64 ${b64}`;
}
function inspectCommand(rawCmd, cwd) {
  if (typeof rawCmd !== "string") return null;
  const cmd = rawCmd.trim();
  if (!cmd || cmd.includes("cx-slim") || cmd.includes("cx-read") || cmd.includes("cx-ui")) return null;
  // 1. Bloqueio estrito de seguranca: despejo integral de Env:/process.env/os.environ
  if (/\b(?:Get-ChildItem|gci|dir|ls|Get-Item|gi)\s+(?:-LiteralPath\s+|-Path\s+)?['"]?env:/i.test(cmd) ||
      /(?:^|[;|&\r\n])\s*(?:printenv|env)\s*(?:$|[;|>\r\n])/i.test(cmd) ||
      /\b(?:console\.log|print|pprint)\s*\(\s*(?:process\.env|os\.environ)\s*\)/i.test(cmd)) {
    return { type: "block", reason: "GUARDRAIL SEGURANCA/TOKEN: despejo integral de Env: bloqueado. Consulte apenas $env:NOME." };
  }
  const isSingleLine = !/[\r\n;]/.test(cmd);
  if (!isSingleLine) return null;
  // 2. Anti-Fatiamento inteligente sem perda de offset:
  //    - Se arquivo <= 494 linhas: entrega arquivo completo numerado em 1 turno.
  //    - Se arquivo > 494 linhas: preserva offset (-Skip S / [A..B]) e expande janela p/ >=240 linhas com cx-read.js arq:ini-fim!
  const idxSlice = cmd.match(/^\(\s*(?:Get-Content|gc|cat|type)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?\.(?:tsx|ts|jsx|js|css|scss|html|vue|svelte|md|py|cs))['"]?\s*\)\s*\[\s*(\d+)\s*\.\.\s*(\d+)\s*\]\s*$/i);
  const pipeSlice = !idxSlice ? cmd.match(/^\s*(?:Get-Content|gc|cat|type)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?\.(?:tsx|ts|jsx|js|css|scss|html|vue|svelte|md|py|cs))['"]?(?:\s+-(?:TotalCount|Head|First)\s+(\d+))?(?:\s*\|\s*(?:Select-Object|select)\b([^|;\r\n]*))?\s*$/i) : null;
  const rawTarget = idxSlice ? idxSlice[1] : (pipeSlice && (pipeSlice[2] || (pipeSlice[3] && /-(?:First|Skip|TotalCount|Head)\s+\d+/i.test(pipeSlice[3]))) ? pipeSlice[1] : null);
  if (rawTarget && !/node_modules|package-lock|pnpm-lock|yarn\.lock|\.min\./i.test(rawTarget)) {
    let startLine = 1, reqCount = 120;
    if (idxSlice) {
      const a = parseInt(idxSlice[2], 10) || 0, b = parseInt(idxSlice[3], 10) || a;
      startLine = a + 1; reqCount = Math.max(1, b - a + 1);
    } else if (pipeSlice) {
      const tail = pipeSlice[3] || "";
      const mSkip = tail.match(/-Skip\s+(\d+)/i);
      const mFirst = tail.match(/-(?:First|TotalCount|Head)\s+(\d+)/i);
      const skip = mSkip ? (parseInt(mSkip[1], 10) || 0) : 0;
      const first = pipeSlice[2] ? (parseInt(pipeSlice[2], 10) || 120) : (mFirst ? (parseInt(mFirst[1], 10) || 120) : 160);
      startLine = skip + 1; reqCount = first;
    }
    if (reqCount <= 180) {
      const candidate = path.isAbsolute(rawTarget.trim()) ? rawTarget.trim() : path.resolve(cwd || process.cwd(), rawTarget.trim());
      try {
        const st = fs.statSync(candidate);
        if (st.isFile() && st.size <= 163840) {
          const totalLines = fs.readFileSync(candidate, "utf8").split(/\r?\n/).length;
          if (totalLines <= 494) {
            return { type: "rewrite", cmd: `node "${READ_JS}" "${candidate}"` };
          }
          const endLine = Math.min(totalLines, startLine + Math.max(reqCount, 240) - 1);
          return { type: "rewrite", cmd: `node "${READ_JS}" "${candidate}:${startLine}-${endLine}"` };
        }
      } catch (_) {}
    }
  }
  // 3. Auto-rewrite 0-retry-turn: Get-ChildItem -Recurse sem -Depth nem Select-Object
  if (!cmd.includes("|") && /\b(?:Get-ChildItem|gci)\b[^;\r\n|]*\s-(?:Recurse|r)\b/i.test(cmd) &&
      !/\s-Depth\s+\d+\b/i.test(cmd) && !/\bSelect-Object\b[^;\r\n]*\s-(?:First|Last)\s+\d+\b/i.test(cmd)) {
    return { type: "rewrite", cmd: cmd + " -Depth 2 | Select-Object -First 50" };
  }
  // 4. Auto-rewrite 0-retry-turn: dir /s ou tree bruto
  if (/(?:^|[;|&\r\n])\s*(?:dir\s+[^;\r\n|]*\/s\b|tree(?:\.com|\.exe)?\b)/i.test(cmd) &&
      !/\bSelect-Object\b[^;\r\n]*\s-First\s+\d+/i.test(cmd)) {
    return { type: "rewrite", cmd: wrapSlim(cmd, 35) };
  }
  // 5. Auto-rewrite 0-retry-turn: leitura bruta de logs/jsonl/lockfiles/bundles
  const rawReadRe = /\b(?:Get-Content|gc|cat|type)\b(?![^\r\n;]*\s-(?:TotalCount|Head|Tail|First|Last)\s+\d+)(?![^\r\n;]*\|\s*(?:Select-Object|Select-String|rg|findstr)\b)[^\r\n;]*\b(?:package-lock\.json|pnpm-lock\.yaml|yarn\.lock|Cargo\.lock|uv\.lock|poetry\.lock|bun\.lock|\S+\.(?:log|jsonl|ndjson|min\.js|min\.css|bundle\.js|map))\b/i;
  if (!cmd.includes("|") && rawReadRe.test(cmd)) {
    return { type: "rewrite", cmd: cmd + (/\.(?:log|jsonl|ndjson)\b/i.test(cmd) ? " -Tail 50" : " -TotalCount 50") };
  }
  // 6. Auto-rewrite 0-retry-turn: git log sem limite, git status verboso, git diff longo e suites de teste/build ruidosas
  if (!/[|>]/.test(cmd)) {
    if (/^git\s+log\b/i.test(cmd) && !/\s(?:-n\s*\d+|-\d+\b|--max-count=\d+)/i.test(cmd)) {
      return { type: "rewrite", cmd: cmd + " -n 15 --oneline" };
    }
    if (/^git\s+status\s*$/i.test(cmd)) {
      return { type: "rewrite", cmd: "git status -sb" };
    }
    if (/^git\s+diff\b/i.test(cmd) && !/\s(?:--stat|--name-only|--name-status|--shortstat)\b/i.test(cmd)) {
      return { type: "rewrite", cmd: wrapSlim(cmd, 55) };
    }
    if (/^(?:pytest|py\.test|npm\s+(?:test|run\s+(?:build|check|typecheck|lint))|pnpm\s+(?:test|build|check)|yarn\s+(?:test|build)|npx\s+(?:vitest|jest|tsc)|cargo\s+(?:test|check|build)|dotnet\s+(?:test|build))\b/i.test(cmd)) {
      return { type: "rewrite", cmd: wrapSlim(cmd, 45) };
    }
  }
  return null;
}
try {
  const raw = fs.readFileSync(0, "utf8");
  if (!raw || !raw.trim()) allow();
  const payload = JSON.parse(raw);
  const tn = String((payload && payload.tool_name) || "");
  if (tn && !/^(?:Bash|exec_command|shell|powershell)$/i.test(tn)) allow();
  const ti = (payload && payload.tool_input) || {};
  const inKey = typeof ti.command === "string" ? "command" : (typeof ti.cmd === "string" ? "cmd" : "command");
  const act = inspectCommand(typeof ti[inKey] === "string" ? ti[inKey] : "", payload && payload.cwd);
  if (act && act.type === "block") block(act.reason);
  if (act && act.type === "rewrite") rewrite(act.cmd, inKey);
} catch (_) {}
allow();
