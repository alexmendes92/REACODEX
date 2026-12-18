#!/usr/bin/env node
// gpt-launcher-version: 2.6.1.0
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

function splitTopLevelStatements(s) {
  // Divide em ';' e quebras de linha no nivel raiz, respeitando aspas, here-strings @'...'@/@"..."@, () e {}
  const items = [];
  let cur = "", q = null, hereEnd = null, braceDepth = 0, parenDepth = 0;
  for (let i = 0; i < s.length; i++) {
    const ch = s[i];
    if (hereEnd) {
      cur += ch;
      if (ch === "\n" || i === s.length - 1) {
        const tail = cur.replace(/\r?\n$/, "");
        const lastLine = tail.slice(tail.lastIndexOf("\n") + 1);
        if (lastLine === hereEnd) hereEnd = null;
      }
      continue;
    }
    if (q) {
      cur += ch;
      if (ch === q && (q === "'" || s[i - 1] !== "`")) q = null;
      continue;
    }
    if ((ch === "@" && (s[i + 1] === "'" || s[i + 1] === "\"")) && (s[i + 2] === "\n" || (s[i + 2] === "\r" && s[i + 3] === "\n"))) {
      hereEnd = s[i + 1] + "@";
      cur += ch;
      continue;
    }
    if (ch === "'" || ch === "\"") {
      q = ch;
      cur += ch;
      continue;
    }
    if (ch === "{") { braceDepth++; cur += ch; continue; }
    if (ch === "}") { braceDepth = Math.max(0, braceDepth - 1); cur += ch; continue; }
    if (ch === "(") { parenDepth++; cur += ch; continue; }
    if (ch === ")") { parenDepth = Math.max(0, parenDepth - 1); cur += ch; continue; }

    if (braceDepth === 0 && parenDepth === 0 && (ch === ";" || ch === "\n")) {
      const sep = ch === ";" ? "; " : "\n";
      items.push({ text: cur.replace(/\r$/, ""), sep });
      cur = "";
      continue;
    }
    cur += ch;
  }
  if (cur.length > 0) items.push({ text: cur.replace(/\r$/, ""), sep: "" });
  return items;
}

function extractSetLocation(seg, baseCwd, varMap) {
  const m = seg.trim().match(/^(?:Set-Location|sl|cd)\s+(?:-(?:LiteralPath|Path)\s+)?['"]?([^'"|;\r\n]+?)['"]?\s*$/i);
  if (!m) return null;
  return resolveCandidatePath(m[1].trim(), baseCwd, varMap);
}

function extractSimpleVarAssign(seg, varMap) {
  const m = seg.trim().match(/^\$([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?:'([^'\r\n]*)'|"([^"\r\n]*)")\s*$/);
  if (!m) return false;
  const name = m[1].toLowerCase();
  if (name === "erroractionpreference" || name === "progresspreference") return false;
  let val = m[2] !== undefined ? m[2] : m[3];
  if (m[3] !== undefined && varMap) {
    val = val.replace(/\$(?:\{([A-Za-z_][A-Za-z0-9_]*)\}|([A-Za-z_][A-Za-z0-9_]*))/g, (full, b1, b2) => {
      const k = (b1 || b2).toLowerCase();
      return Object.prototype.hasOwnProperty.call(varMap, k) ? varMap[k] : full;
    });
  }
  if (varMap) varMap[name] = val;
  return true;
}

function resolveCandidatePath(rawPath, cwd, varMap) {
  let p = String(rawPath || "").trim();
  if (varMap && p.includes("$")) {
    p = p.replace(/\$(?:\{([A-Za-z_][A-Za-z0-9_]*)\}|([A-Za-z_][A-Za-z0-9_]*))/g, (full, b1, b2) => {
      const k = (b1 || b2).toLowerCase();
      return Object.prototype.hasOwnProperty.call(varMap, k) ? varMap[k] : full;
    });
  }
  return path.isAbsolute(p) ? p : path.resolve(cwd || process.cwd(), p);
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

function inspectSingleCommand(cmd, cwd, varMap) {
  if (!cmd || cmd.includes("cx-slim") || cmd.includes("cx-read") || cmd.includes("cx-ui")) return null;
  // Nao reescreve blocos de controle complexos ({ ... }) nem comentarios
  if (cmd.startsWith("#") || /[{}]/.test(cmd)) return null;

  // 2. Anti-Fatiamento inteligente sem perda de offset (TSX/JSX/Vue/Svelte/Astro/CSS/HTML/JSON/MD/CS/PY):
  const extPat = "(?:tsx|ts|jsx|js|mjs|cjs|css|scss|less|html|vue|svelte|astro|svg|json|md|mdx|py|cs|rs|go|sh|ps1)";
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
      const candidate = resolveCandidatePath(rawTarget, cwd, varMap);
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
    const jsonCandidate = resolveCandidatePath(rawJsonMatch[1], cwd, varMap);
    try {
      const jst = fs.statSync(jsonCandidate);
      if (jst.isFile() && jst.size > 18432) {
        return { type: "rewrite", cmd: `node "${READ_JS}" --json-query "${jsonCandidate}"` };
      }
    } catch (_) {}
  }

  // 2c. Auto-rewrite 0-retry-turn: leitura bruta integral de codigo/markdown/config volumoso (> 18 KiB) -> cx-read.js (AST outline + dedup)
  const largeCodeExt = "(?:tsx|ts|jsx|js|mjs|cjs|css|scss|less|html|vue|svelte|astro|md|mdx|py|cs|rs|go|sh|bash|ps1|sql|yaml|yml|toml)";
  const rawLargeCodeMatch = cmd.match(new RegExp(`^\\s*(?:Get-Content|gc|cat|type)\\s+(?:-(?:LiteralPath|Path|Raw)\\s+)*['"]?([^'"|;\\r\\n]+?\\.${largeCodeExt})['"]?(?:\\s+-Raw)?\\s*$`, "i"));
  if (rawLargeCodeMatch && !/node_modules|package-lock|pnpm-lock|yarn\.lock|bun\.lock|\.min\./i.test(rawLargeCodeMatch[1])) {
    const codeCandidate = resolveCandidatePath(rawLargeCodeMatch[1], cwd, varMap);
    try {
      const cst = fs.statSync(codeCandidate);
      if (cst.isFile() && cst.size > 18432) {
        return { type: "rewrite", cmd: `node "${READ_JS}" "${codeCandidate}"` };
      }
    } catch (_) {}
  }

  // 2d. Auto-rewrite 0-retry-turn: bypass `rg -n '^' <arquivo>` (despejo integral numerado via ripgrep)
  const rgCaretRaw = cmd.match(new RegExp(`^\\s*rg\\b[^|;\\r\\n]*\\s['"]\\^['"]\\s+['"]?([^'"|;\\r\\n]+?\\.${largeCodeExt})['"]?\\s*$`, "i"));
  if (rgCaretRaw && !/node_modules|package-lock|pnpm-lock|yarn\.lock|bun\.lock|\.min\./i.test(rgCaretRaw[1])) {
    const rgCandidate = resolveCandidatePath(rgCaretRaw[1], cwd, varMap);
    try {
      const rst = fs.statSync(rgCandidate);
      if (rst.isFile() && (rst.size > 8192 || countLinesFast(fs.readFileSync(rgCandidate)) > 200)) {
        return { type: "rewrite", cmd: `node "${READ_JS}" "${rgCandidate}"` };
      }
    } catch (_) {}
  }
  const rgCaretPipe = !rgCaretRaw ? cmd.match(new RegExp(`^\\s*rg\\b[^|;\\r\\n]*\\s['"]\\^['"]\\s+['"]?([^'"|;\\r\\n]+?\\.${largeCodeExt})['"]?\\s*\\|\\s*rg\\s+['"]\\^[^'"|;\\r\\n]*:['"]\\s*$`, "i")) : null;
  if (rgCaretPipe && !/node_modules|package-lock|pnpm-lock|yarn\.lock|bun\.lock|\.min\./i.test(rgCaretPipe[1])) {
    const rgCandidate = resolveCandidatePath(rgCaretPipe[1], cwd, varMap);
    try {
      const rst = fs.statSync(rgCandidate);
      if (rst.isFile() && rst.size <= 18432 && countLinesFast(fs.readFileSync(rgCandidate)) <= 350) {
        return { type: "rewrite", cmd: `node "${READ_JS}" "${rgCandidate}"` };
      }
    } catch (_) {}
  }

  // 2e. Auto-rewrite 0-retry-turn: despejo direto via [System.IO.File]::ReadAllText('arq') > 18 KiB
  const dotNetReadMatch = cmd.match(/^\s*\[(?:System\.)?IO\.File\]::ReadAllText\(\s*['"]([^'"\r\n]+)['"]\s*\)\s*$/i);
  if (dotNetReadMatch && !/node_modules|\.min\./i.test(dotNetReadMatch[1])) {
    const dnCandidate = resolveCandidatePath(dotNetReadMatch[1], cwd, varMap);
    try {
      const dst = fs.statSync(dnCandidate);
      if (dst.isFile() && dst.size > 18432) {
        const flag = /\.json$/i.test(dnCandidate) ? "--json-query " : "";
        return { type: "rewrite", cmd: `node "${READ_JS}" ${flag}"${dnCandidate}"` };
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

  if (!cmd.includes(";") && !/[\r\n]/.test(cmd)) {
    return inspectSingleCommand(cmd, cwd, {});
  }

  // Suporte a comandos encadeados com ';' E scripts multi-linha PowerShell ('\n') com expansao de $var
  const items = splitTopLevelStatements(cmd);
  let curCwd = cwd || process.cwd();
  const varMap = {};
  let changed = false;
  let rebuilt = "";
  for (let idx = 0; idx < items.length; idx++) {
    const { text, sep } = items[idx];
    const trimmed = text.trim();
    if (!trimmed) {
      if (sep === "\n" && rebuilt.length > 0 && !rebuilt.endsWith("\n")) rebuilt += "\n";
      continue;
    }
    const nextDir = extractSetLocation(trimmed, curCwd, varMap);
    if (nextDir) {
      curCwd = nextDir;
      rebuilt += trimmed + sep;
      continue;
    }
    if (extractSimpleVarAssign(trimmed, varMap)) {
      rebuilt += trimmed + sep;
      continue;
    }
    const act = inspectSingleCommand(trimmed, curCwd, varMap);
    if (act && act.type === "rewrite") {
      changed = true;
      rebuilt += act.cmd + sep;
    } else {
      rebuilt += trimmed + sep;
    }
  }
  return changed ? { type: "rewrite", cmd: rebuilt.trim() } : null;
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
