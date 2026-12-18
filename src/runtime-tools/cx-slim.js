#!/usr/bin/env node
// gpt-launcher-version: 2.6.1.0
"use strict";
const { spawnSync } = require("child_process");
const ANSI_RE = /\x1B\[[0-9;?]*[ -/]*[@-~]/g;
const CLIXML_RE = /^#< CLIXML\r?\n<Objs[\s\S]*?<\/Objs>\s*/i;
const DIAG_RE = /(?:^diff --git\s|^@@\s+-\d+|\b(?:error(?:\[E\d+\])?|erro|fail|failed|falha|exception|fatal|panic|warn|warning|critical|traceback|ts\d{4}:|syntaxerror|typeerror|referenceerror|assertionerror)\b|^E\s{2,})/i;
const STACK_RE = /^(?:\s+(?:at\s+\S+|File\s+"[^"]+",\s+line\s+\d+|-->\s+\S+:\d+|\d*\s*\|\s*.*|\^+|~+|in\s+\S+)|E\s{2,}.+|>\s+.+|---\s+\S+|\+\+\+\s+\S+)/;

function unwrap(s) {
  const t = String(s || "").trim();
  return (t.length >= 2 && ((t[0] === "\"" && t[t.length - 1] === "\"") || (t[0] === "'" && t[t.length - 1] === "'"))) ? t.slice(1, -1) : t;
}

function parseRaw(raw) {
  let s = String(raw || "").trim(), maxLines = 40, forceStdin = false, b64 = null;
  while (s.length > 0) {
    let m = s.match(/^(?:--max-lines|-MaxLines|-n)\s+(\d+)\b\s*/i);
    if (m) { maxLines = Math.max(5, parseInt(m[1], 10) || 40); s = s.slice(m[0].length); continue; }
    m = s.match(/^--max-lines=(\d+)\b\s*/i);
    if (m) { maxLines = Math.max(5, parseInt(m[1], 10) || 40); s = s.slice(m[0].length); continue; }
    m = s.match(/^(?:--stdin|-Stdin)\b\s*/i);
    if (m) { forceStdin = true; s = s.slice(m[0].length); continue; }
    m = s.match(/^(?:--b64|-EncodedCommand)\s+(\S+)\s*/i);
    if (m) { b64 = unwrap(m[1]); s = s.slice(m[0].length); continue; }
    m = s.match(/^(?:--command|-Command|-c)\s+/i);
    if (m) { s = s.slice(m[0].length); break; }
    break;
  }
  return { maxLines, forceStdin, command: b64 ? Buffer.from(b64, "base64").toString("utf16le") : unwrap(s) };
}

function parseAv(av) {
  let maxLines = 40, forceStdin = false, b64 = null;
  const rest = [];
  for (let i = 0; i < av.length; i++) {
    const a = av[i];
    if ((a === "--max-lines" || a === "-n" || /^-maxlines$/i.test(a)) && i + 1 < av.length) maxLines = Math.max(5, parseInt(av[++i], 10) || 40);
    else if (/^--max-lines=\d+$/i.test(a)) maxLines = Math.max(5, parseInt(a.split("=")[1], 10) || 40);
    else if (a === "--stdin" || /^-stdin$/i.test(a)) forceStdin = true;
    else if ((a === "--b64" || /^-encodedcommand$/i.test(a)) && i + 1 < av.length) b64 = av[++i];
    else if (a === "--command" || a === "-c" || /^-command$/i.test(a)) continue;
    else rest.push(a);
  }
  return { maxLines, forceStdin, command: b64 ? Buffer.from(b64, "base64").toString("utf16le") : rest.join(" ").trim() };
}

function compress(txt, max) {
  const raw = String(txt || "").replace(CLIXML_RE, "").replace(ANSI_RE, "").split(/\r?\n/);
  const ded = [];
  let prev = null, rep = 0;
  for (const l of raw) {
    const t = l.replace(/\s+$/, "");
    if (!t) continue;
    if (t === prev) { rep++; continue; }
    if (rep > 0) { ded.push(`  [... repetido ${rep}x ...]`); rep = 0; }
    ded.push(t);
    prev = t;
  }
  if (rep > 0) ded.push(`  [... repetido ${rep}x ...]`);
  if (ded.length <= max) return { lines: ded, total: ded.length };
  const h = Math.max(5, Math.floor(max * 0.35)), tl = h, bud = Math.max(3, max - h - tl), dg = [];
  let stackFollow = 0;
  for (let i = h; i < ded.length - tl && dg.length < bud; i++) {
    if (DIAG_RE.test(ded[i])) {
      dg.push(`L${i + 1}: ${ded[i]}`);
      stackFollow = 4;
    } else if (stackFollow > 0 && STACK_RE.test(ded[i])) {
      dg.push(`L${i + 1}: ${ded[i]}`);
      stackFollow--;
    } else {
      stackFollow = 0;
    }
  }
  return {
    lines: [...ded.slice(0, h), `--- [cx-slim: ${ded.length - h - tl} linhas omitidas (${dg.length} alertas retidos)] ---`, ...dg, ...ded.slice(ded.length - tl)],
    total: ded.length
  };
}

const rawEnv = process.env.CX_SLIM_RAW_ARGS;
const { maxLines, forceStdin, command } = (typeof rawEnv === "string" && rawEnv.trim().length > 0) ? parseRaw(rawEnv) : parseAv(process.argv.slice(2));
if (forceStdin || (!command && !process.stdin.isTTY)) {
  const ch = [];
  process.stdin.setEncoding("utf8");
  process.stdin.on("data", (c) => ch.push(c));
  const finish = () => {
    const r = compress(ch.join(""), maxLines);
    if (r.lines.length) process.stdout.write(r.lines.join("\n") + "\n");
    process.stdout.write(`[cx-slim exit=0 lines=${r.total} source=stdin]\n`);
    process.exit(0);
  };
  process.stdin.on("end", finish);
  process.stdin.on("error", finish);
  process.stdin.resume();
} else if (!command) {
  process.stderr.write("Uso: cx-slim [--max-lines N] \"<comando>\" ou <cmd> 2>&1 | cx-slim -n N\n");
  process.exit(2);
} else {
  const env = Object.assign({}, process.env);
  delete env.CX_SLIM_RAW_ARGS;
  const isDirectCli = /^(?:git|npm|pnpm|yarn|bun|deno|npx|node|tsc|vite|next|astro|eslint|biome|playwright|pytest|py\.test|python|cargo|dotnet|rg)\b/i.test(command) &&
                      !/[;'\$\r\n]/.test(command) &&
                      !/\b(?:Select-Object|Where-Object|ForEach-Object|Get-|Set-|Out-)\b/i.test(command);
  let res;
  if (isDirectCli) {
    res = spawnSync("cmd.exe", ["/d", "/s", "/c", command], { encoding: "utf8", env, maxBuffer: 16 * 1024 * 1024 });
  } else {
    const enc = Buffer.from("$ProgressPreference = 'SilentlyContinue'; " + command, "utf16le").toString("base64");
    res = spawnSync("powershell.exe", ["-NoProfile", "-NonInteractive", "-OutputFormat", "Text", "-EncodedCommand", enc], { encoding: "utf8", env, maxBuffer: 16 * 1024 * 1024 });
  }
  const r = compress([res.stdout || "", res.stderr || ""].filter(Boolean).join("\n"), maxLines);
  if (r.lines.length) process.stdout.write(r.lines.join("\n") + "\n");
  const code = typeof res.status === "number" ? res.status : 1;
  process.stdout.write(`[cx-slim exit=${code} lines=${r.total}]\n`);
  process.exit(code);
}
