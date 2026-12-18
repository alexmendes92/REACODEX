#!/usr/bin/env node
// gpt-launcher-version: 2.5.0.0
"use strict";
const fs = require("fs");
const path = require("path");
const SLIM_JS = path.join(__dirname, "cx-slim.js");
const READ_JS = path.join(__dirname, "cx-read.js");

function block(reason) {
  process.stdout.write(JSON.stringify({ decision: "block", reason }));
  process.exit(0);
}

function rewrite(newCmd, inputKey) {
  const upd = {};
  upd[inputKey || "command"] = newCmd;
  process.stdout.write(JSON.stringify({
    hookSpecificOutput: { hookEventName: "PreToolUse", permissionDecision: "allow", updatedInput: upd }
  }));
  process.exit(0);
}

function allow() {
  process.exit(0);
}

function wrapSlim(cmd, maxLines) {
  const b64 = Buffer.from(cmd, "utf16le").toString("base64");
  return `node "${SLIM_JS}" --max-lines ${maxLines} --b64 ${b64}`;
}

function splitTopLevelSemicolons(s) {
  const parts = [];
  let cur = "", q = null;
  for (let i = 0; i < s.length; i++) {
    const ch = s[i];
    if (q) {
      cur += ch;
      if (ch === q && (q === "'" || s[i - 1] !== "`")) q = null;
    } else if (ch === "'" || ch === "\"") {
      q = ch;
      cur += ch;
    } else if (ch === ";") {
      parts.push(cur);
      cur = "";
    } else {
      cur += ch;
    }
  }
  if (cur.length > 0) parts.push(cur);
  return parts;
}

function extractSetLocation(seg, baseCwd) {
  const m = seg.trim().match(/^(?:Set-Location|sl|cd)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?)['"]?\s*$/i);
  if (!m) return null;
  const target = m[1].trim();
  return path.isAbsolute(target) ? target : path.resolve(baseCwd || process.cwd(), target);
}

function countLinesFast(buf) {
  if (!buf || buf.length === 0) return 0;
  let lines = 1;
  const end = buf[buf.length - 1] === 10 ? buf.length - 1 : buf.length;
  for (let i = 0; i < end; i++) {
    if (buf[i] === 10) lines++;
  }
  return lines;
}

function inspectSingleCommand(cmd, cwd) {
  if (!cmd || cmd.includes("cx-slim") || cmd.includes("cx-read") || cmd.includes("cx-ui")) return null;

  // 2. Anti-Fatiamento inteligente sem perda de offset (TSX/JSX/Vue/Svelte/Astro/CSS/HTML/JSON/MD/CS/PY):
  //    - Se arquivo <= 494 linhas: entrega arquivo completo numerado em 1 turno.
  //    - Se arquivo > 494 linhas: preserva offset (-Skip S / [A..B]) e expande janela p/ >=240 linhas com cx-read.js arq:ini-fim.
  const extPat = "(?:tsx|ts|jsx|js|mjs|cjs|css|scss|less|html|vue|svelte|astro|svg|json|md|mdx|py|cs)";
  const idxSlice = cmd.match(new RegExp(`^\\(\\s*(?:Get-Content|gc|cat|type)\\s+(?:-(?:LiteralPath|Path)\\s+)?['"]?([^'"|;\\r\\n]+?\\.${extPat})['"]?\\s*\\)\\s*\\[\\s*(\\d+)\\s*\\.\\.\\s*(\\d+)\\s*\\]\\s*$`, "i"));
  const pipeSlice = !idxSlice ? cmd.match(new RegExp(`^\\s*(?:Get-Content|gc|cat|type)\\s+(?:-(?:LiteralPath|Path)\\s+)?['"]?([^'"|;\\r\\n]+?\\.${extPat})['"]?(?:\\s+-(?:TotalCount|Head|First)\\s+(\\d+))?(?:\\s*\\|\\s*(?:Select-Object|select)\\b([^|;\\r\\n]*))?\\s*$`, "i")) : null;
  const rawTarget = idxSlice ? idxSlice[1] : (pipeSlice && (pipeSlice[2] || (pipeSlice[3] && /-(?:First|Skip|TotalCount|Head)\s+\d+/i.test(pipeSlice[3]))) ? pipeSlice[1] : null);
  if (rawTarget && !/node_modules|package-lock|pnpm-lock|yarn\.lock|bun\.lock|\.min\./i.test(rawTarget)) {
    let startLine = 1, reqCount = 120;
    if (idxSlice) {
      const a = parseInt(idxSlice[2], 10) || 0, b = parseInt(idxSlice[3], 10) || a;
      startLine = a + 1;
      reqCount = Math.max(1, b - a + 1);
    } else if (pipeSlice) {
      const tail = pipeSlice[3] || "";
      const mSkip = tail.match(/-Skip\s+(\d+)/i);
      const mFirst = tail.match(/-(?:First|TotalCount|Head)\s+(\d+)/i);
      const skip = mSkip ? (parseInt(mSkip[1], 10) || 0) : 0;
      const first = pipeSlice[2] ? (parseInt(pipeSlice[2], 10) || 120) : (mFirst ? (parseInt(mFirst[1], 10) || 120) : 160);
      startLine = skip + 1;
      reqCount = first;
    }
    if (reqCount <= 180) {
      const candidate = path.isAbsolute(rawTarget.trim()) ? rawTarget.trim() : path.resolve(cwd || process.cwd(), rawTarget.trim());
      try {
        const st = fs.statSync(candidate);
        if (st.isFile() && st.size <= 163840) {
          const totalLines = countLinesFast(fs.readFileSync(candidate));
          if (totalLines <= 350 && st.size <= 18432) {
            return { type: "rewrite", cmd: `node "${READ_JS}" "${candidate}"` };
          }
          const isMd = /\.(?:md|mdx)$/i.test(candidate);
          const minWin = isMd ? 120 : 240;
          const endLine = Math.min(totalLines, startLine + Math.max(reqCount, minWin) - 1);
          return { type: "rewrite", cmd: `node "${READ_JS}" "${candidate}:${startLine}-${endLine}"` };
        }
      } catch (_) {}
    }
  }

  // 2b. Auto-rewrite 0-retry-turn: leitura bruta de .json volumoso (> 18 KiB, exceto lockfiles)
  const rawJsonMatch = cmd.match(/^\s*(?:Get-Content|gc|cat|type)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?\.json)['"]?(?:\s+-Raw)?\s*$/i);
  if (rawJsonMatch && !/(?:package-lock|pnpm-lock|yarn\.lock|bun\.lock|composer\.lock)\.json$/i.test(rawJsonMatch[1])) {
    const jsonCandidate = path.isAbsolute(rawJsonMatch[1].trim()) ? rawJsonMatch[1].trim() : path.resolve(cwd || process.cwd(), rawJsonMatch[1].trim());
    try {
      const jst = fs.statSync(jsonCandidate);
      if (jst.isFile() && jst.size > 18432) {
        return { type: "rewrite", cmd: `node "${READ_JS}" --json-query "${jsonCandidate}"` };
      }
    } catch (_) {}
  }

  // 2c. Auto-rewrite 0-retry-turn: leitura bruta integral de codigo/markdown volumoso (> 18 KiB) -> cx-read.js (AST outline + dedup)
  const rawLargeCodeMatch = cmd.match(/^\s*(?:Get-Content|gc|cat|type)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?\.(?:tsx|ts|jsx|js|mjs|cjs|css|scss|less|html|vue|svelte|astro|md|mdx|py|cs|rs|go))['"]?(?:\s+-Raw)?\s*$/i);
  if (rawLargeCodeMatch && !/node_modules|package-lock|pnpm-lock|yarn\.lock|bun\.lock|\.min\./i.test(rawLargeCodeMatch[1])) {
    const codeCandidate = path.isAbsolute(rawLargeCodeMatch[1].trim()) ? rawLargeCodeMatch[1].trim() : path.resolve(cwd || process.cwd(), rawLargeCodeMatch[1].trim());
    try {
      const cst = fs.statSync(codeCandidate);
      if (cst.isFile() && cst.size > 18432) {
        return { type: "rewrite", cmd: `node "${READ_JS}" "${codeCandidate}"` };
      }
    } catch (_) {}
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
  const rawReadRe = /\b(?:Get-Content|gc|cat|type)\b(?![^\r\n;]*\s-(?:TotalCount|Head|Tail|First|Last)\s+\d+)(?![^\r\n;]*\|\s*(?:Select-Object|Select-String|rg|findstr)\b)[^\r\n;]*\b(?:package-lock\.json|pnpm-lock\.yaml|yarn\.lock|Cargo\.lock|uv\.lock|poetry\.lock|bun\.lockb?|\S+\.(?:log|jsonl|ndjson|min\.js|min\.css|bundle\.js|map))\b/i;
  if (!cmd.includes("|") && rawReadRe.test(cmd)) {
    return { type: "rewrite", cmd: cmd + (/\.(?:log|jsonl|ndjson)\b/i.test(cmd) ? " -Tail 50" : " -TotalCount 50") };
  }

  // 6. Auto-rewrite 0-retry-turn: git log/status/diff e suites Frontend/Backend ruidosas (Next/Vite/Astro/Playwright/Biome/ESLint/TSC/Vitest)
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
    if (/^(?:pytest|py\.test|(?:npm|pnpm|yarn|bun)\s+(?:test|build|check|typecheck|lint|run\s+(?:build|check|typecheck|lint|test(?::\S+)?))|npx\s+(?:vitest|jest|tsc|next|vite|astro|eslint|biome|stylelint|playwright\s+test)|cargo\s+(?:test|check|build)|dotnet\s+(?:test|build))\b/i.test(cmd)) {
      return { type: "rewrite", cmd: wrapSlim(cmd, 55) };
    }
  }
  return null;
}

function inspectCommand(rawCmd, cwd) {
  if (typeof rawCmd !== "string") return null;
  const cmd = rawCmd.trim();
  if (!cmd) return null;

  // 1. Bloqueio estrito de seguranca: despejo integral de Env:/process.env/os.environ (incl. bypasses PS/.NET/Node/cmd)
  if (/\b(?:Get-ChildItem|gci|dir|ls|Get-Item|gi)\b[^\r\n;|]*\b['"]?env:/i.test(cmd) ||
      /(?:^|[;|&\r\n])\s*(?:printenv|env|set)\s*(?:$|[;|>\r\n])/i.test(cmd) ||
      /\bcmd(?:\.exe)?\s+\/c\s+["']?set\s*["']?(?:$|[;|&\r\n])/i.test(cmd) ||
      /\[(?:System\.)?Environment\]::GetEnvironmentVariables\s*\(/i.test(cmd) ||
      /\b(?:console\.log|print|pprint|JSON\.stringify|Object\.(?:keys|entries|values)|dir)\s*\(\s*(?:process\.env|os\.environ)\b/i.test(cmd)) {
    return { type: "block", reason: "GUARDRAIL SEGURANCA/TOKEN: despejo integral de Env: bloqueado. Consulte apenas $env:NOME." };
  }

  // 1b. Bloqueio estrito de protecao a Conta 1 / Zero-MCP: wizards 'setup' globais
  if (/\b(?:leantoken|flameox|gitcontribute|internalcot|jacobian|rea-agents)\b[^\r\n;|&]*\bsetup\b/i.test(cmd)) {
    return { type: "block", reason: "GUARDRAIL CONTA 1 / ZERO-MCP: wizards 'setup' modificam ~/.codex/config.toml global e sao proibidos no REACODEX." };
  }

  // 1c. Bloqueio estrito de protecao a Conta 1: escrita/mutacao direta em C:\Users\conta\.codex ou AppData\Roaming\Codex
  const touchesConta1 = /(?:[cC]:[\\/]+Users[\\/]+conta|~|\$HOME|\$env:USERPROFILE)[\\/]+\.codex(?![-_]profiles)(?:[\\/]|['"\s;|&>]|$)|AppData[\\/]+Roaming[\\/]+Codex(?:[\\/]|['"\s;|&>]|$)/i.test(cmd);
  const mutatesPath = /\b(?:Set-Content|Add-Content|Clear-Content|Out-File|Tee-Object|Remove-Item|Copy-Item|Move-Item|New-Item|Rename-Item|sc|ac|ri|rm|del|erase|cp|mv|ni|writeFileSync|writeFile|appendFileSync|write_text|write_bytes|unlink|rmtree|sqlite3)\b|>>?/i.test(cmd);
  if (touchesConta1 && mutatesPath) {
    return { type: "block", reason: "GUARDRAIL CONTA 1 INTOCADA: escrita ou mutacao direta em C:\\Users\\conta\\.codex ou AppData\\Roaming\\Codex bloqueada." };
  }

  if (/[\r\n]/.test(cmd)) return null;

  if (!cmd.includes(";")) {
    return inspectSingleCommand(cmd, cwd);
  }

  // Suporte a comandos encadeados com ';' (padrao PowerShell 5.1: Set-Location ...; <cmd>; $LASTEXITCODE)
  const parts = splitTopLevelSemicolons(cmd);
  let curCwd = cwd || process.cwd();
  let changed = false;
  const outParts = [];
  for (const part of parts) {
    const trimmed = part.trim();
    if (!trimmed) continue;
    const nextDir = extractSetLocation(trimmed, curCwd);
    if (nextDir) {
      curCwd = nextDir;
      outParts.push(trimmed);
      continue;
    }
    const act = inspectSingleCommand(trimmed, curCwd);
    if (act && act.type === "rewrite") {
      changed = true;
      outParts.push(act.cmd);
    } else {
      outParts.push(trimmed);
    }
  }
  return changed ? { type: "rewrite", cmd: outParts.join("; ") } : null;
}

try {
  const raw = fs.readFileSync(0, "utf8");
  if (!raw || !raw.trim()) allow();
  const payload = JSON.parse(raw);
  const tn = String((payload && payload.tool_name) || "");
  if (tn && !/^(?:Bash|exec_command|shell|shell_command|powershell)$/i.test(tn)) allow();
  const ti = (payload && payload.tool_input) || {};
  const inKey = typeof ti.command === "string" ? "command" : (typeof ti.cmd === "string" ? "cmd" : "command");
  const act = inspectCommand(typeof ti[inKey] === "string" ? ti[inKey] : "", payload && payload.cwd);
  if (act && act.type === "block") block(act.reason);
  if (act && act.type === "rewrite") rewrite(act.cmd, inKey);
} catch (_) {}
allow();
