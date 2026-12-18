#!/usr/bin/env node
// gpt-launcher-version: 2.6.1.0
"use strict";
const crypto = require("crypto");
const { spawnSync } = require("child_process");
const fs = require("fs");
const os = require("os");
const path = require("path");

const CODE_EXT_RE = /\.(?:tsx|ts|jsx|js|mjs|cjs|vue|svelte|astro|html|css|scss|less|md|mdx|json|cs|py|rs|go)$/i;
const SKIP_DIR_RE = /^(?:node_modules|\.git|\.next|dist|build|out|coverage|\.turbo|\.vercel|\.cache|__pycache__|\.venv)$/i;
const SESSION_TTL_MS = 45 * 60 * 1000;
const AST_CACHE_TTL_MS = 24 * 60 * 60 * 1000;
const AST_CACHE_MAX_FILES = 250;
const LEANTOKEN_AST_EXT_RE = /\.(?:ts|tsx|js|jsx|mjs|cjs|py|cs|rs|go|java|cpp|cc|cxx|c|h|hpp|rb|php|css|scss|html|md|mdx)$/i;

let _cachedLeanToken = undefined;

function resolveLeanTokenBin() {
  if (_cachedLeanToken !== undefined) return _cachedLeanToken;
  const envBin = process.env.LEANTOKEN_BIN;
  if (envBin && fs.existsSync(envBin)) {
    _cachedLeanToken = { cmd: envBin, prefixArgs: [], isNative: true };
    return _cachedLeanToken;
  }
  const npmRoots = [
    "D:\\DESENVOLVIMENTO\\npm-global\\node_modules\\leantoken",
    process.env.APPDATA ? path.join(process.env.APPDATA, "npm", "node_modules", "leantoken") : null,
  ].filter(Boolean);

  const platTarget = process.platform === "win32"
    ? (process.arch === "arm64" ? "aarch64-pc-windows-msvc" : "x86_64-pc-windows-msvc")
    : (process.platform === "darwin"
      ? (process.arch === "arm64" ? "aarch64-apple-darwin" : "x86_64-apple-darwin")
      : (process.arch === "arm64" ? "aarch64-unknown-linux-gnu" : "x86_64-unknown-linux-gnu"));
  const binName = process.platform === "win32" ? "leantoken.exe" : "leantoken";

  for (const root of npmRoots) {
    const nativeExe = path.join(root, "bin", "native", platTarget, binName);
    if (fs.existsSync(nativeExe)) {
      _cachedLeanToken = { cmd: nativeExe, prefixArgs: [], isNative: true };
      return _cachedLeanToken;
    }
    const cjs = path.join(root, "bin", "leantoken.cjs");
    if (fs.existsSync(cjs)) {
      _cachedLeanToken = { cmd: process.execPath, prefixArgs: [cjs], isNative: false };
      return _cachedLeanToken;
    }
  }
  _cachedLeanToken = null;
  return null;
}

function findGitRoot(startPath) {
  try {
    let cur = path.resolve(startPath || process.cwd());
    if (fs.existsSync(cur) && fs.statSync(cur).isFile()) cur = path.dirname(cur);
    const home = path.resolve(os.homedir());
    for (let depth = 0; depth < 18; depth++) {
      if (!cur || cur === home) return null;
      const parent = path.dirname(cur);
      if (parent === cur) return null;
      if (fs.existsSync(path.join(cur, ".git"))) return cur;
      cur = parent;
    }
  } catch (_) {}
  return null;
}

function runLeanToken(args, timeoutMs) {
  const lt = resolveLeanTokenBin();
  if (!lt) return null;
  try {
    const res = spawnSync(lt.cmd, lt.prefixArgs.concat(args), {
      encoding: "utf8",
      timeout: timeoutMs || 2500,
      windowsHide: true,
      maxBuffer: 4 * 1024 * 1024,
    });
    if (res.error) return null;
    return res;
  } catch (_) {
    return null;
  }
}

function getSessionReceiptStorePath() {
  if (process.env.CX_READ_RECEIPT_STORE) return process.env.CX_READ_RECEIPT_STORE;
  if (process.env.CODEX_HOME) {
    return path.join(process.env.CODEX_HOME, ".tmp", "cx-read-receipts.json");
  }
  const sessTag = process.env.CX_SESSION_ID || ("ppid-" + String(process.ppid || 0));
  return path.join(os.tmpdir(), "reacodex-cx-read", sessTag + ".json");
}

function getAstCachePath() {
  if (process.env.CX_READ_AST_CACHE) return process.env.CX_READ_AST_CACHE;
  if (process.env.CODEX_HOME) {
    return path.join(process.env.CODEX_HOME, ".tmp", "cx-ast-cache.json");
  }
  return path.join(os.tmpdir(), "reacodex-cx-read", "ast-cache.json");
}

function loadAstCache(cachePath, now) {
  const fresh = { version: 1, files: {} };
  try {
    if (!fs.existsSync(cachePath)) return fresh;
    const parsed = JSON.parse(fs.readFileSync(cachePath, "utf8"));
    if (parsed && parsed.files && typeof parsed.files === "object") {
      for (const [k, v] of Object.entries(parsed.files)) {
        if (v && typeof v.ts === "number" && (now - v.ts) <= AST_CACHE_TTL_MS && Array.isArray(v.symbols)) {
          fresh.files[k] = v;
        }
      }
    }
  } catch (_) {}
  return fresh;
}

function saveAstCache(cachePath, cache) {
  try {
    const entries = Object.entries(cache.files || {});
    if (entries.length > AST_CACHE_MAX_FILES) {
      entries.sort((a, b) => (b[1].ts || 0) - (a[1].ts || 0));
      cache.files = Object.fromEntries(entries.slice(0, AST_CACHE_MAX_FILES));
    }
    fs.mkdirSync(path.dirname(cachePath), { recursive: true });
    fs.writeFileSync(cachePath, JSON.stringify(cache), "utf8");
  } catch (_) {}
}

function refineSymbolBodyEnd(filePath, lines, startLine1, rawEndLine1) {
  const total = lines.length;
  const sIdx = Math.max(0, (Number(startLine1) || 1) - 1);
  if (rawEndLine1 && rawEndLine1 > startLine1 + 1) {
    return Math.min(total, rawEndLine1);
  }
  const ext = path.extname(filePath).toLowerCase();
  const limit = Math.min(total - 1, sIdx + 320);
  if (ext === ".py") {
    const baseIndent = (lines[sIdx] || "").match(/^(\s*)/)[1].length;
    let end = sIdx;
    for (let j = sIdx + 1; j <= limit; j++) {
      const t = lines[j].trim();
      if (!t || t.startsWith("#")) { end = j; continue; }
      const ind = lines[j].match(/^(\s*)/)[1].length;
      if (ind <= baseIndent) break;
      end = j;
    }
    return end + 1;
  }
  let depth = 0, seenBrace = false, end = Math.min(total - 1, sIdx + 80);
  for (let j = sIdx; j <= limit; j++) {
    const row = lines[j];
    for (let c = 0; c < row.length; c++) {
      const ch = row[c];
      if (ch === "{") { depth++; seenBrace = true; }
      else if (ch === "}") depth--;
    }
    if (seenBrace && depth <= 0) { end = j; break; }
  }
  return seenBrace ? (end + 1) : Math.min(total, Math.max(startLine1, rawEndLine1 || startLine1));
}

function parseLeanTokenOutlineSymbols(filePath, lines, rawStdout) {
  try {
    const data = JSON.parse(rawStdout);
    const out = [];
    const filesArr = Array.isArray(data.files) ? data.files : (data.file ? [data.file] : (Array.isArray(data.outlines) ? data.outlines : [data]));
    for (const fObj of filesArr) {
      const syms = (fObj && (fObj.signatures || fObj.symbols || fObj.items || fObj.entries)) || [];
      for (const s of syms) {
        if (!s || out.length >= 100) break;
        const sl = Number(s.start_line || (s.line_range && s.line_range.start) || (s.range && s.range.start_line) || s.line || 0);
        const el = Number(s.end_line || (s.line_range && s.line_range.end) || (s.range && s.range.end_line) || sl);
        const kind = String(s.kind || s.symbol_kind || "");
        const name = String(s.name || s.qualified_name || "").trim();
        const label = String(s.signature || s.qualified_name || s.name || "").replace(/\s+/g, " ").trim().slice(0, 95);
        if (sl > 0 && label) {
          out.push({
            name,
            kind,
            startLine: sl,
            endLine: Math.max(sl, el),
            bodyEndLine: refineSymbolBodyEnd(filePath, lines, sl, el),
            label
          });
        }
      }
    }
    return out.length > 0 ? out : null;
  } catch (_) {
    return null;
  }
}

function getOrBuildAstSymbols(filePath, rawBytes, lines, allowAutoIndex) {
  const absPath = path.resolve(filePath);
  if (!LEANTOKEN_AST_EXT_RE.test(absPath)) return null;
  const digest16 = fileSha16(rawBytes);
  const now = Date.now();
  const cachePath = getAstCachePath();
  const cache = loadAstCache(cachePath, now);
  const hit = cache.files[absPath];
  if (hit && hit.sha256 === digest16 && Array.isArray(hit.symbols) && hit.symbols.length > 0) {
    return hit.symbols;
  }

  const gitRoot = findGitRoot(absPath);
  if (!gitRoot || !resolveLeanTokenBin()) return null;
  const relPath = path.relative(gitRoot, absPath).replace(/\\/g, "/");
  if (!relPath || relPath.startsWith("..")) return null;

  const mkArgs = (consistency) => [
    "--root", gitRoot, "--tokenizer", "o200k_base", "--json", "outline",
    "--consistency", consistency, "--projection", "signatures", "--max-results", "100", relPath
  ];

  let res = runLeanToken(mkArgs("indexed_generation"), 2500);
  let symbols = (res && res.status === 0 && res.stdout && res.stdout.trim())
    ? parseLeanTokenOutlineSymbols(filePath, lines, res.stdout)
    : null;

  if (!symbols) {
    res = runLeanToken(mkArgs("reconcile_working_tree"), 3000);
    symbols = (res && res.status === 0 && res.stdout && res.stdout.trim())
      ? parseLeanTokenOutlineSymbols(filePath, lines, res.stdout)
      : null;
  }
  if (!symbols && allowAutoIndex) {
    const idx = runLeanToken(["--root", gitRoot, "--tokenizer", "o200k_base", "index"], 5000);
    if (idx && idx.status === 0) {
      res = runLeanToken(mkArgs("indexed_generation"), 2500);
      symbols = (res && res.status === 0 && res.stdout && res.stdout.trim())
        ? parseLeanTokenOutlineSymbols(filePath, lines, res.stdout)
        : null;
    }
  }
  if (symbols && symbols.length > 0) {
    cache.files[absPath] = { sha256: digest16, ts: now, symbols };
    saveAstCache(cachePath, cache);
    return symbols;
  }
  return null;
}

function loadReceiptStore(storePath, now) {
  const fresh = { version: 2, files: {}, contexts: {}, ranges: {} };
  try {
    if (!fs.existsSync(storePath)) return fresh;
    const parsed = JSON.parse(fs.readFileSync(storePath, "utf8"));
    if (parsed && typeof parsed === "object") {
      if (parsed.files && typeof parsed.files === "object") {
        for (const [k, v] of Object.entries(parsed.files)) {
          if (v && typeof v.ts === "number" && (now - v.ts) <= SESSION_TTL_MS) fresh.files[k] = v;
        }
      }
      if (parsed.contexts && typeof parsed.contexts === "object") {
        for (const [k, v] of Object.entries(parsed.contexts)) {
          if (v && typeof v.ts === "number" && (now - v.ts) <= SESSION_TTL_MS) fresh.contexts[k] = v;
        }
      }
      if (parsed.ranges && typeof parsed.ranges === "object") {
        for (const [k, v] of Object.entries(parsed.ranges)) {
          if (v && typeof v.ts === "number" && (now - v.ts) <= SESSION_TTL_MS && Array.isArray(v.spans)) {
            fresh.ranges[k] = v;
          }
        }
      }
    }
  } catch (_) {}
  return fresh;
}

function saveReceiptStore(storePath, store) {
  try {
    fs.mkdirSync(path.dirname(storePath), { recursive: true });
    fs.writeFileSync(storePath, JSON.stringify(store), "utf8");
  } catch (_) {}
}

function fileSha16(rawBytes) {
  return crypto.createHash("sha256").update(rawBytes).digest("hex").slice(0, 16);
}

function mergeSpans(spans) {
  if (!spans || spans.length === 0) return [];
  const sorted = spans.slice().sort((a, b) => a[0] - b[0]);
  const out = [[sorted[0][0], sorted[0][1]]];
  for (let i = 1; i < sorted.length; i++) {
    const [s, e] = sorted[i];
    const last = out[out.length - 1];
    if (s <= last[1] + 1) last[1] = Math.max(last[1], e);
    else out.push([s, e]);
  }
  return out;
}

function recordDeliveredRange(store, absPath, digest16, startLine, endLine, now) {
  const s = Math.max(1, Number(startLine) || 1);
  const e = Math.max(s, Number(endLine) || s);
  const prev = store.ranges[absPath];
  const existing = (prev && prev.sha256 === digest16 && (now - prev.ts) <= SESSION_TTL_MS) ? prev.spans : [];
  store.ranges[absPath] = { sha256: digest16, spans: mergeSpans(existing.concat([[s, e]])), ts: now };
}

function isRangeCovered(store, absPath, digest16, startLine, endLine, now) {
  const full = store.files[absPath];
  if (full && full.sha256 === digest16 && (now - full.ts) <= SESSION_TTL_MS) return true;
  const r = store.ranges[absPath];
  if (!r || r.sha256 !== digest16 || (now - r.ts) > SESSION_TTL_MS) return false;
  for (const [s, e] of r.spans) {
    if (s <= startLine && e >= endLine) return true;
  }
  return false;
}

function formatCodeLines(linesArr, startLine1, numbered) {
  const out = [];
  for (let i = 0; i < linesArr.length; i++) {
    const clean = linesArr[i].replace(/\s+$/, "");
    out.push(numbered ? `${startLine1 + i}| ${clean}` : clean);
  }
  return out;
}

function emitFullOrDeltaRead(filePath, rawBytes, lines, forceRead, noDedup, numbered) {
  const absPath = path.resolve(filePath);
  const digest = fileSha16(rawBytes);
  const now = Date.now();
  const storePath = getSessionReceiptStorePath();
  const store = noDedup ? { version: 2, files: {}, contexts: {}, ranges: {} } : loadReceiptStore(storePath, now);

  if (!forceRead && !noDedup) {
    const prev = store.files[absPath];
    if (prev && prev.sha256 === digest && (now - prev.ts) <= SESSION_TTL_MS) {
      return `[UNCHANGED sha256=${digest.slice(0, 12)} ${filePath} L1-${lines.length} — use --force]`;
    }
  }

  const prevRangeObj = (!forceRead && !noDedup) ? store.ranges[absPath] : null;
  const deliveredSpans = (prevRangeObj && prevRangeObj.sha256 === digest && (now - prevRangeObj.ts) <= SESSION_TTL_MS)
    ? prevRangeObj.spans.filter(([s, e]) => (e - s + 1) >= 12)
    : [];

  if (!noDedup) {
    store.files[absPath] = { sha256: digest, lines: lines.length, bytes: rawBytes.length, ts: now };
    recordDeliveredRange(store, absPath, digest, 1, lines.length, now);
    saveReceiptStore(storePath, store);
  }

  if (deliveredSpans.length === 0) {
    const body = formatCodeLines(lines, 1, numbered).join("\n");
    return `=== ${filePath} (L1-${lines.length} COMPLETO) ===\n${body}`;
  }

  // Delta-Read: colapsa blocos >= 12 linhas ja entregues anteriormente na sessao (ex.: via --context ou --symbol)
  const out = [`=== ${filePath} (L1-${lines.length} COMPLETO | delta-dedup) ===`];
  let cursor = 1;
  for (const [s, e] of deliveredSpans) {
    const cs = Math.max(cursor, s);
    const ce = Math.min(lines.length, e);
    if (cs > cursor) {
      out.push(...formatCodeLines(lines.slice(cursor - 1, cs - 1), cursor, numbered));
    }
    if (ce >= cs) {
      out.push(`/* [OMITTED L${cs}-${ce} (${ce - cs + 1}L ja entregues nesta sessao sha=${digest.slice(0, 8)}; --force p/ completo)] */`);
      cursor = ce + 1;
    }
  }
  if (cursor <= lines.length) {
    out.push(...formatCodeLines(lines.slice(cursor - 1), cursor, numbered));
  }
  return out.join("\n");
}

function extractSymbolFallback(lines, symName) {
  const esc = symName.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  const declRe = new RegExp(`(?:\\b(?:function|class|def|async\\s+function|const|let|var|public|private|internal|protected)\\b[^\\r\\n]*\\b${esc}\\b|^\\s*${esc}\\s*\\()`, "i");
  for (let i = 0; i < lines.length; i++) {
    if (!declRe.test(lines[i])) continue;
    let depth = 0, seenBrace = false, end = Math.min(lines.length - 1, i + 80);
    for (let j = i; j < Math.min(lines.length, i + 260); j++) {
      for (const ch of lines[j]) {
        if (ch === "{") { depth++; seenBrace = true; }
        else if (ch === "}") depth--;
      }
      if (seenBrace && depth <= 0) { end = j; break; }
    }
    return { startLine: i + 1, endLine: end + 1, content: lines.slice(i, end + 1).join("\n") };
  }
  return null;
}

function runSymbolMode(symbolSpec, scopeTargets, forceRead, noDedup, numbered) {
  const symbols = String(symbolSpec || "").split(",").map((s) => s.trim()).filter(Boolean);
  if (symbols.length === 0 || scopeTargets.length === 0) {
    return "=== [USO] cx-read.js --symbol <simbolo1[,simbolo2]> <arquivo> ===";
  }
  const filePath = scopeTargets[0];
  if (!fs.existsSync(filePath)) return `=== [NAO ENCONTRADO] ${filePath} ===`;
  const absPath = path.resolve(filePath);
  const rawBytes = fs.readFileSync(absPath);
  const digest = fileSha16(rawBytes);
  const rawText = rawBytes.toString("utf8").replace(/^\uFEFF/, "").replace(/\r?\n$/, "");
  const lines = rawText.length === 0 ? [] : rawText.split(/\r?\n/);
  const gitRoot = findGitRoot(absPath);
  const relPath = gitRoot ? path.relative(gitRoot, absPath).replace(/\\/g, "/") : null;
  const now = Date.now();
  const storePath = getSessionReceiptStorePath();
  const store = noDedup ? { version: 2, files: {}, contexts: {}, ranges: {} } : loadReceiptStore(storePath, now);
  // 1 unica consulta ao cache AST SHA-256 fora do loop (evita N spawns de leantoken.exe)
  const astSyms = getOrBuildAstSymbols(filePath, rawBytes, lines, false);
  const out = [];

  for (const sym of symbols) {
    let sLine = 0, eLine = 0, content = null;
    if (Array.isArray(astSyms)) {
      const esc = sym.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
      const sigRe = new RegExp(`(?:^|[^A-Za-z0-9_.])${esc}(?:\\s*\\(|\\b)`);
      const match = astSyms.find((s) => s.name === sym || s.name.endsWith("." + sym))
        || astSyms.find((s) => sigRe.test(s.label));
      if (match && match.startLine >= 1 && match.bodyEndLine >= match.startLine) {
        sLine = match.startLine;
        eLine = Math.min(lines.length, match.bodyEndLine);
        content = lines.slice(sLine - 1, eLine).join("\n");
      }
    }
    if (content === null && gitRoot && relPath && !relPath.startsWith("..") && resolveLeanTokenBin()) {
      const res = runLeanToken(["--root", gitRoot, "--tokenizer", "o200k_base", "--json", "read", "--consistency", "indexed_generation", "--symbol", sym, relPath], 2500);
      if (res && res.status === 0 && res.stdout && res.stdout.trim()) {
        try {
          const data = JSON.parse(res.stdout);
          if (typeof data.content === "string" && data.content.length > 0) {
            sLine = data.returned_start_line || data.target_start_line || 1;
            eLine = data.returned_end_line || data.target_end_line || sLine;
            content = data.content.replace(/\r?\n$/, "");
          }
        } catch (_) {}
      }
    }
    if (content === null) {
      const fb = extractSymbolFallback(lines, sym);
      if (fb) { sLine = fb.startLine; eLine = fb.endLine; content = fb.content; }
    }
    if (content === null) {
      out.push(`=== [SIMBOLO NAO ENCONTRADO] ${filePath}#${sym} ===`);
      continue;
    }
    if (!forceRead && !noDedup && isRangeCovered(store, absPath, digest, sLine, eLine, now)) {
      out.push(`[UNCHANGED sha256=${digest.slice(0, 12)} ${filePath}#${sym} L${sLine}-${eLine}]`);
      continue;
    }
    if (!noDedup) recordDeliveredRange(store, absPath, digest, sLine, eLine, now);
    const symLines = content.split(/\r?\n/);
    out.push(`=== ${filePath}#${sym} (L${sLine}-${eLine}) ===`);
    out.push(...formatCodeLines(symLines, sLine, numbered));
  }
  if (!noDedup) saveReceiptStore(storePath, store);
  return out.join("\n");
}

function tryLeanTokenOutline(filePath, rawBytes, lines, allowAutoIndex) {
  const syms = getOrBuildAstSymbols(filePath, rawBytes, lines, allowAutoIndex);
  if (!syms || syms.length === 0) return null;
  const items = [];
  for (let i = 0; i < Math.min(syms.length, 95); i++) {
    const s = syms[i];
    const loc = s.endLine && s.endLine !== s.startLine ? `L${s.startLine}-L${s.endLine}` : `L${s.startLine}`;
    items.push(`  ${loc}: ${s.kind ? "[" + s.kind + "] " : ""}${s.label}`);
  }
  return items.length > 0 ? items : null;
}

function runContextMode(task, budget, scopeTargets, forceRead, noDedup, numbered) {
  const rootHint = scopeTargets.length > 0 ? scopeTargets[0] : process.cwd();
  const gitRoot = findGitRoot(rootHint);
  const storePath = getSessionReceiptStorePath();
  const now = Date.now();
  const store = noDedup ? { version: 2, files: {}, contexts: {}, ranges: {} } : loadReceiptStore(storePath, now);
  const taskWantsNoise = /\b(?:doc|docs|readme|markdown|bench|result|ledger|hotspot|forensic|manifest|json)\b/i.test(String(task || ""));

  if (gitRoot && resolveLeanTokenBin()) {
    const ltBudget = Math.max(280, Math.round(budget * 0.68));
    const ctxArgs = ["--root", gitRoot, "--tokenizer", "o200k_base", "--json", "context", "--task", task, "--budget", String(ltBudget), "--max-fragments", "6"];
    if (scopeTargets.length === 0 && !taskWantsNoise && fs.existsSync(path.join(gitRoot, "src"))) {
      ctxArgs.push("--focus", "src/**");
    }
    let res = runLeanToken(ctxArgs, 6000);
    if (!res || res.status !== 0) {
      const idx = runLeanToken(["--root", gitRoot, "--tokenizer", "o200k_base", "index"], 6000);
      if (idx && idx.status === 0) res = runLeanToken(ctxArgs, 6000);
    }
    if (res && res.status === 0 && res.stdout && res.stdout.trim()) {
      try {
        const data = JSON.parse(res.stdout);
        const rawFrags = data.fragments || data.results || data.items || [];
        const noiseRe = /(?:^|\/)(?:bench_.*|.*_results|.*-ledger|.*-hotspots|package-lock)\.json$/i;
        const frags = taskWantsNoise ? rawFrags : rawFrags.filter((f) => !noiseRe.test(String(f.path || f.file || "")));
        const kept = frags.length > 0 ? frags : rawFrags;
        const receiptId = String((data.meta && data.meta.receipt_id) || data.receipt_id || crypto.createHash("sha256").update(res.stdout).digest("hex")).slice(0, 14);
        const out = [`=== LEANTOKEN CONTEXT (budget=${budget} | receipt=${receiptId} | frags=${kept.length}) ===`];
        let unchangedCount = 0;
        let emittedChars = 0;
        const charCap = Math.max(1200, Math.round(budget * 3.6));
        for (const f of kept) {
          const fPath = f.path || f.file || "unknown";
          const sLine = f.start_line || (f.line_range && f.line_range.start) || 1;
          const eLine = f.end_line || (f.line_range && f.line_range.end) || sLine;
          const body = String(f.content || f.text || f.source || f.snippet || "").replace(/\r?\n$/, "");
          const fragHash = String(f.content_hash || f.hash || crypto.createHash("sha256").update(`${fPath}:${sLine}-${eLine}\n${body}`).digest("hex")).slice(0, 12);
          const key = `frag:${gitRoot}:${fPath}:${sLine}-${eLine}`;
          const prev = store.contexts[key];
          if (!forceRead && !noDedup && prev && prev.sha256 === fragHash && (now - prev.ts) <= SESSION_TTL_MS) {
            unchangedCount++;
            out.push(`[UNCHANGED ${fragHash} ${fPath}:L${sLine}-${eLine}]`);
            continue;
          }
          store.contexts[key] = { sha256: fragHash, receiptId, ts: now };
          const absFrag = path.resolve(gitRoot, fPath);
          try {
            if (!noDedup && fs.existsSync(absFrag) && fs.statSync(absFrag).isFile()) {
              recordDeliveredRange(store, absFrag, fileSha16(fs.readFileSync(absFrag)), sLine, eLine, now);
            }
          } catch (_) {}
          out.push(`@ ${fPath}:L${sLine}-${eLine}`);
          const lines = body ? body.split(/\r?\n/) : [];
          for (let i = 0; i < lines.length; i++) {
            if (emittedChars > charCap) {
              out.push("  [... truncado ao budget]");
              break;
            }
            const clean = lines[i].replace(/\s+$/, "");
            const row = numbered ? `${sLine + i}| ${clean}` : clean;
            out.push(row);
            emittedChars += row.length + 1;
          }
        }
        if (!noDedup) saveReceiptStore(storePath, store);
        if (kept.length > 0 && unchangedCount === kept.length) {
          return `[UNCHANGED_CONTEXT ${receiptId} | ${kept.length} frags — use --force]`;
        }
        return out.join("\n");
      } catch (_) {}
    }
  }

  // Fallback lexical deterministico fora de repositorio Git ou sem leantoken
  const terms = String(task || "").toLowerCase().split(/[^a-z0-9_]+/).filter((w) => w.length >= 3);
  const files = [];
  walkFiles(rootHint, 120, files);
  const hits = [];
  for (const f of files) {
    try {
      const txt = fs.readFileSync(f, "utf8");
      const low = txt.toLowerCase();
      let score = 0;
      for (const t of terms) { if (low.includes(t)) score++; }
      if (score > 0) hits.push({ f, score });
    } catch (_) {}
  }
  hits.sort((a, b) => b.score - a.score);
  const out = [`=== CONTEXT FALLBACK (${hits.length} arquivos | budget=${budget}) ===`];
  for (const h of hits.slice(0, 8)) {
    out.push(`  [${h.score}] ${path.relative(process.cwd(), h.f) || h.f}`);
  }
  return out.join("\n");
}

function abbreviateLongTokens(node, depth) {
  if (depth > 8) return node;
  if (typeof node === "string") {
    if (node.length >= 40 && /^(?:ev_|sha256:)?[0-9a-fA-F_-]{32,}$/.test(node)) {
      return node.slice(0, 10) + "…" + node.slice(-6);
    }
    return node;
  }
  if (Array.isArray(node)) return node.map((x) => abbreviateLongTokens(x, depth + 1));
  if (node && typeof node === "object") {
    const out = {};
    for (const [k, v] of Object.entries(node)) out[k] = abbreviateLongTokens(v, depth + 1);
    return out;
  }
  return node;
}

function summarizeJsonValue(val, depth) {
  if (val === null || typeof val !== "object") return JSON.stringify(val);
  if (Array.isArray(val)) {
    if (depth >= 2) return `[Array(${val.length})]`;
    const sample = val.slice(0, 2).map((x) => summarizeJsonValue(x, depth + 1));
    return `[Array(${val.length}): ${sample.join(", ")}${val.length > 2 ? ", ..." : ""}]`;
  }
  const ks = Object.keys(val);
  if (depth >= 2) return `{Object(${ks.length} keys: ${ks.slice(0, 4).join(", ")}${ks.length > 4 ? ", ..." : ""})}`;
  const parts = ks.slice(0, 8).map((k) => `${k}: ${summarizeJsonValue(val[k], depth + 1)}`);
  return `{ ${parts.join(", ")}${ks.length > 8 ? `, ... +${ks.length - 8} keys` : ""} }`;
}

function collapseJsonV8(node, depth) {
  if (node === null || typeof node !== "object") return abbreviateLongTokens(node, depth);
  if (Array.isArray(node)) {
    if (node.length === 0) return [];
    if (depth >= 2) return `[Array(${node.length})]`;
    const sample = collapseJsonV8(node[0], depth + 1);
    return node.length > 1 ? [sample, `... +${node.length - 1} items`] : [sample];
  }
  const entries = Object.entries(node);
  if (depth >= 3) {
    return `{Object(${entries.length} keys: ${entries.slice(0, 4).map(([k]) => k).join(", ")}${entries.length > 4 ? ", ..." : ""})}`;
  }
  const out = {};
  const maxKeys = depth === 0 ? 20 : 10;
  for (let i = 0; i < Math.min(entries.length, maxKeys); i++) {
    const [k, v] = entries[i];
    out[k] = collapseJsonV8(v, depth + 1);
  }
  if (entries.length > maxKeys) out._moreKeys = `+${entries.length - maxKeys}`;
  return out;
}

function buildJsonSchemaV8(node, depth) {
  if (node === null) return "null";
  if (Array.isArray(node)) {
    if (node.length === 0) return "array(0)";
    return depth >= 2 ? `array(${node.length})` : [buildJsonSchemaV8(node[0], depth + 1), `len=${node.length}`];
  }
  if (typeof node === "object") {
    const ks = Object.keys(node);
    if (depth >= 2) return `object(${ks.length} keys)`;
    const out = {};
    for (const k of ks.slice(0, 24)) out[k] = buildJsonSchemaV8(node[k], depth + 1);
    return out;
  }
  return typeof node;
}

function isComplexJmesPath(q) {
  return Boolean(q) && /[\?\*\|\(\)@`<>!=]/.test(q);
}

function runJsonQueryMode(filePath, queryStr, forceRead, noDedup) {
  if (!filePath || !fs.existsSync(filePath)) return `=== [NAO ENCONTRADO] ${filePath || "(vazio)"} ===`;
  const absPath = path.resolve(filePath);
  const st = fs.statSync(absPath);
  const q = (queryStr || "").trim();
  const rawBytes = fs.readFileSync(absPath);
  const digest = fileSha16(rawBytes);
  const now = Date.now();
  const storePath = getSessionReceiptStorePath();
  const store = noDedup ? { version: 2, files: {}, contexts: {}, ranges: {} } : loadReceiptStore(storePath, now);
  const cacheKey = `json:${absPath}:${q}`;
  const prev = store.contexts[cacheKey];
  if (!forceRead && !noDedup && prev && prev.sha256 === digest && (now - prev.ts) <= SESSION_TTL_MS) {
    return `[UNCHANGED_JSON sha256=${digest.slice(0, 12)} ${filePath}${q ? " q=" + q : ""} — use --force]`;
  }

  const saveAndReturn = (textOut) => {
    if (!noDedup) {
      store.contexts[cacheKey] = { sha256: digest, ts: now };
      saveReceiptStore(storePath, store);
    }
    return textOut;
  };

  // Fast-path nativo V8 (< 1 ms parse, 0 spawns leantoken.exe) para JSONs <= 4 MiB sem JMESPath complexo
  if (st.size <= 4 * 1024 * 1024 && !isComplexJmesPath(q)) {
    try {
      const parsed = JSON.parse(rawBytes.toString("utf8").replace(/^\uFEFF/, ""));
      let payload;
      if (!q) {
        payload = collapseJsonV8(parsed, 0);
      } else if (q === "keys") {
        payload = (parsed && typeof parsed === "object")
          ? (Array.isArray(parsed) ? { type: "array", length: parsed.length } : Object.keys(parsed).slice(0, 120))
          : typeof parsed;
      } else if (q === "schema") {
        payload = buildJsonSchemaV8(parsed, 0);
      } else {
        const parts = q.startsWith("/")
          ? q.slice(1).split("/").map((p) => p.replace(/~1/g, "/").replace(/~0/g, "~")).filter(Boolean)
          : q.split(/[.\[\]]+/).filter(Boolean);
        let cur = parsed;
        let ok = true;
        for (const p of parts) {
          if (cur !== null && typeof cur === "object" && Object.prototype.hasOwnProperty.call(cur, p)) {
            cur = cur[p];
          } else {
            ok = false;
            break;
          }
        }
        if (ok) {
          payload = cur;
        } else {
          const lowQ = q.toLowerCase();
          const matches = [];
          const walkMatch = (node, pfx) => {
            if (matches.length >= 25) return;
            if (node === null || typeof node !== "object") {
              if (String(node).toLowerCase().includes(lowQ)) matches.push(`  ${pfx} = ${JSON.stringify(node).slice(0, 120)}`);
              return;
            }
            if (Array.isArray(node)) {
              for (let i = 0; i < node.length && matches.length < 25; i++) walkMatch(node[i], `${pfx}[${i}]`);
            } else {
              for (const [k, v] of Object.entries(node)) {
                if (matches.length >= 25) break;
                if (k.toLowerCase().includes(lowQ)) matches.push(`  ${pfx}.${k} = ${summarizeJsonValue(v, 1).slice(0, 120)}`);
                else walkMatch(v, pfx ? `${pfx}.${k}` : k);
              }
            }
          };
          walkMatch(parsed, "$");
          return saveAndReturn(`=== JSON QUERY (${filePath} | ${st.size}B | search="${q}" | ${matches.length} hits) ===\n` + (matches.length ? matches.join("\n") : "  Nenhum match encontrado."));
        }
      }
      const ser = JSON.stringify(payload);
      const capped = ser.length > 4800 ? (ser.slice(0, 4800) + "... [truncado; refine com /pointer ou jmespath]") : ser;
      return saveAndReturn(`=== JSON QUERY (${filePath} | ${st.size}B${q ? " | q=" + q : ""}) ===\n${capped}`);
    } catch (_) {}
  }

  // Caminho leantoken.exe (JMESPath complexo ou JSON > 4 MiB)
  const gitRoot = findGitRoot(absPath);
  if (gitRoot && resolveLeanTokenBin()) {
    const relPath = path.relative(gitRoot, absPath).replace(/\\/g, "/");
    if (relPath && !relPath.startsWith("..")) {
      const ltArgs = ["--root", gitRoot, "--tokenizer", "o200k_base", "--json", "json", "query"];
      if (!q) {
        ltArgs.push("--projection", "collapsed", "--array-sample-size", "1", "--max-tokens", "420");
      } else if (q === "keys") {
        ltArgs.push("--projection", "keys", "--max-tokens", "900");
      } else if (q === "schema") {
        ltArgs.push("--projection", "schema", "--max-tokens", "900");
      } else if (q.startsWith("/")) {
        ltArgs.push("--pointer", q, "--max-tokens", "1200");
      } else {
        ltArgs.push("--jmespath", q, "--max-tokens", "1200");
      }
      ltArgs.push(relPath);
      const res = runLeanToken(ltArgs, 2500);
      if (res && res.status === 0 && res.stdout && res.stdout.trim()) {
        try {
          const ltObj = JSON.parse(res.stdout);
          let payload = Object.prototype.hasOwnProperty.call(ltObj, "value")
            ? ltObj.value
            : (Object.prototype.hasOwnProperty.call(ltObj, "keys") ? ltObj.keys : (Object.prototype.hasOwnProperty.call(ltObj, "schema") ? ltObj.schema : ltObj));
          if (!q) payload = abbreviateLongTokens(payload, 0);
          const ser = JSON.stringify(payload);
          const capped = ser.length > 4800 ? (ser.slice(0, 4800) + "... [truncado; refine com /pointer ou jmespath]") : ser;
          return saveAndReturn(`=== JSON QUERY (${filePath} | ${st.size}B${q ? " | q=" + q : ""}) ===\n${capped}`);
        } catch (_) {}
      }
    }
  }
  return `=== [ERRO JSON] ${filePath}: falha ao consultar JSON ===`;
}

function loadLines(p) {
  const raw = fs.readFileSync(p, "utf8").replace(/^\uFEFF/, "").replace(/\r?\n$/, "");
  return raw.length === 0 ? [] : raw.split(/\r?\n/);
}

function walkFiles(targetPath, maxFiles, acc) {
  const list = acc || [];
  if (list.length >= maxFiles || !fs.existsSync(targetPath)) return list;
  const st = fs.statSync(targetPath);
  if (st.isFile()) {
    list.push(targetPath);
    return list;
  }
  if (!st.isDirectory()) return list;
  for (const ent of fs.readdirSync(targetPath, { withFileTypes: true })) {
    if (list.length >= maxFiles) break;
    if (ent.isDirectory()) {
      if (!SKIP_DIR_RE.test(ent.name)) walkFiles(path.join(targetPath, ent.name), maxFiles, list);
    } else if (ent.isFile() && CODE_EXT_RE.test(ent.name) && !/package-lock|pnpm-lock|yarn\.lock|\.min\./i.test(ent.name)) {
      list.push(path.join(targetPath, ent.name));
    }
  }
  return list;
}

function buildOutline(filePath, lines) {
  const ext = path.extname(filePath).toLowerCase();
  const items = [];
  if (ext === ".md" || ext === ".mdx") {
    for (let i = 0; i < lines.length; i++) {
      if (/^#{1,4}\s+/.test(lines[i])) items.push(`  L${i + 1}: ${lines[i].trim().slice(0, 95)}`);
    }
    return items.slice(0, 90);
  }
  if (ext === ".css" || ext === ".scss" || ext === ".less") {
    let depth = 0, blockStart = -1, blockHead = "";
    for (let i = 0; i < lines.length; i++) {
      const t = lines[i].trim();
      if (depth === 0 && t && !t.startsWith("/*") && !t.startsWith("*") && t.includes("{")) {
        blockStart = i + 1;
        blockHead = t.split("{")[0].trim().slice(0, 85);
      }
      for (const ch of t) {
        if (ch === "{") depth++;
        else if (ch === "}") {
          depth = Math.max(0, depth - 1);
          if (depth === 0 && blockStart > 0) {
            if (blockHead.startsWith("@") || blockHead.startsWith(":root") || blockHead.includes("data-theme") || (i + 1 - blockStart) >= 6 || items.length < 45) {
              items.push(`  L${blockStart}-L${i + 1}: ${blockHead}`);
            }
            blockStart = -1;
          }
        }
      }
    }
    return items.slice(0, 85);
  }
  for (let i = 0; i < lines.length; i++) {
    const t = lines[i].trim();
    if (!t || t.startsWith("//") || t.startsWith("#")) continue;
    if (/^(?:export\s+)?(?:default\s+)?(?:async\s+)?(?:function|class|interface|type|enum)\s+[A-Za-z0-9_]+/.test(t) ||
        /^(?:export\s+)?const\s+[A-Za-z0-9_]+\s*=\s*(?:async\s*)?(?:\([^)]*\)|[A-Za-z0-9_]+)\s*=>/.test(t) ||
        /^(?:export\s+)?const\s+[A-Z][A-Za-z0-9_]*\s*[:=]/.test(t) ||
        /^(?:async\s+)?def\s+[A-Za-z0-9_]+\s*\(/.test(t) ||
        /^(?:public|private|internal|protected)\s+(?:static\s+)?(?:async\s+)?(?:partial\s+|sealed\s+|abstract\s+|override\s+|virtual\s+)*(?:class|struct|interface|enum|record|[A-Za-z0-9_<>,\[\]?]+)\s+[A-Za-z0-9_]+/.test(t) ||
        /^namespace\s+[A-Za-z0-9_.]+/.test(t) ||
        /^<(?:script|template|style)\b/i.test(t) ||
        /<(?:header|nav|main|section|aside|footer|dialog|form)\b/i.test(t)) {
      items.push(`  L${i + 1}: ${t.slice(0, 95)}`);
    }
  }
  return items.slice(0, 90);
}

function extractCssFor(compPath, cssPaths) {
  if (!fs.existsSync(compPath)) return `=== [NAO ENCONTRADO] ${compPath} ===`;
  const rawCompTxt = fs.readFileSync(compPath, "utf8");
  const compTxt = rawCompTxt.replace(/\/\*[\s\S]*?\*\//g, " ").replace(/(^|[^:])\/\/[^\r\n]*/g, "$1");
  const compTokens = new Set();
  const prefixes = [];
  function addClassTokens(str) {
    for (const m of String(str || "").matchAll(/([a-zA-Z][a-zA-Z0-9_-]{1,50})\$\{/g)) prefixes.push(m[1]);
    for (const m of String(str || "").matchAll(/[a-zA-Z][a-zA-Z0-9_-]{1,55}/g)) compTokens.add(m[0]);
  }
  // 1. Atributos className / class / id estaticos ou dinamicos (suporta ${...} aninhado em template literals JSX)
  for (const m of compTxt.matchAll(/\b(?:className|class|id)\s*=\s*(?:"([^"]*)"|'([^']*)'|\{((?:[^{}]|\{[^{}]*\})*)\})/g)) {
    const body = m[1] || m[2] || "";
    if (body) {
      addClassTokens(body);
    } else if (m[3]) {
      for (const sm of m[3].matchAll(/(?:"([^"]*)"|'([^']*)'|`([^`]*)`)/g)) addClassTokens(sm[1] || sm[2] || sm[3]);
      for (const pm of m[3].matchAll(/\b(?:styles?|css|classes|s)\.([a-zA-Z][a-zA-Z0-9_-]{1,55})\b/g)) compTokens.add(pm[1]);
    }
  }
  // 2. CSS Modules (styles.foo / css.foo / s.foo / *Styles.foo / styles['foo']), classList.*, clsx/cn/classNames/twMerge
  for (const m of compTxt.matchAll(/\b(?:[a-zA-Z0-9_]*[Ss]tyles?|css|classes|s)\.([a-zA-Z][a-zA-Z0-9_-]{1,55})\b|\b(?:[a-zA-Z0-9_]*[Ss]tyles?|css|classes|s)\[\s*['"]([^'"]+)['"]\s*\]/g)) {
    compTokens.add(m[1] || m[2]);
  }
  for (const m of compTxt.matchAll(/\b(?:classList\.(?:add|remove|toggle|contains)|clsx|cn|classNames|twMerge|cva)\s*\(([\s\S]{1,400}?)\)/g)) {
    for (const sm of m[1].matchAll(/(?:"([^"]*)"|'([^']*)'|`([^`]*)`)/g)) addClassTokens(sm[1] || sm[2] || sm[3]);
  }
  // 2b. Variaveis dedicadas a classes (const btnClass = "...", variantClasses = { ... })
  for (const m of compTxt.matchAll(/\b[a-zA-Z0-9_]*(?:Class|Classes|ClassName|Cls)\b\s*[:=]\s*(?:"([^"]*)"|'([^']*)'|`([^`]*)`)/g)) {
    addClassTokens(m[1] || m[2] || m[3]);
  }
  // 3. Fallback conservador: literais string contendo hifen/underscore se nenhum atributo de classe foi encontrado
  if (compTokens.size === 0 && prefixes.length === 0) {
    for (const sm of compTxt.matchAll(/(?:"([^"]*)"|'([^']*)'|`([^`]*)`)/g)) {
      const val = sm[1] || sm[2] || sm[3] || "";
      if (/[_-]/.test(val)) addClassTokens(val);
    }
  }
  const uniqPrefixes = Array.from(new Set(prefixes));
  const prefixRe = uniqPrefixes.length > 0
    ? new RegExp("^(?:" + uniqPrefixes.map((p) => p.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")).join("|") + ")")
    : null;
  function selectorMatches(sel) {
    if (/:root\b|\[data-theme|@theme\b/i.test(sel)) return true;
    for (const cm of sel.matchAll(/[.#]([a-zA-Z][a-zA-Z0-9_-]{1,55})/g)) {
      const cls = cm[1];
      if (compTokens.has(cls) || (prefixRe !== null && prefixRe.test(cls))) return true;
    }
    return false;
  }
  const out = [`=== CSS MATCHED FOR ${compPath} ===`];
  for (const cp of cssPaths) {
    if (!fs.existsSync(cp)) { out.push(`[ausente] ${cp}`); continue; }
    const lines = loadLines(cp);
    out.push(`--- ${cp} (${lines.length} linhas totais) ---`);
    const matchedMask = new Uint8Array(lines.length);
    let i = 0;
    while (i < lines.length) {
      const t = lines[i].trim();
      if (t.startsWith("@media") || t.startsWith("@container") || t.startsWith("@supports")) {
        const mediaStart = i; let depth = 0, mediaEnd = i;
        for (let j = i; j < lines.length; j++) {
          for (const ch of lines[j]) { if (ch === "{") depth++; else if (ch === "}") depth--; }
          if (depth <= 0 && lines[j].includes("}")) { mediaEnd = j; break; }
        }
        const innerHits = [];
        let k = mediaStart + 1;
        while (k < mediaEnd) {
          const kt = lines[k].trim();
          if (kt && !kt.startsWith("/*") && kt.includes("{")) {
            const sel = kt.split("{")[0];
            let rStart = k, rDepth = 0, rEnd = k;
            for (let r = k; r <= mediaEnd; r++) {
              for (const ch of lines[r]) { if (ch === "{") rDepth++; else if (ch === "}") rDepth--; }
              if (rDepth <= 0 && lines[r].includes("}")) { rEnd = r; break; }
            }
            if (selectorMatches(sel)) { for (let x = rStart; x <= rEnd; x++) innerHits.push(x); }
            k = rEnd + 1;
          } else k++;
        }
        if (innerHits.length > 0) {
          matchedMask[mediaStart] = 1;
          for (const h of innerHits) matchedMask[h] = 1;
          matchedMask[mediaEnd] = 1;
        }
        i = mediaEnd + 1;
      } else if (t && !t.startsWith("/*") && t.includes("{")) {
        let selStart = i;
        while (selStart > 0 && lines[selStart - 1].trim().endsWith(",")) selStart--;
        const fullSel = lines.slice(selStart, i + 1).join(" ").split("{")[0];
        let depth = 0, rEnd = i;
        for (let j = i; j < lines.length; j++) {
          for (const ch of lines[j]) { if (ch === "{") depth++; else if (ch === "}") depth--; }
          if (depth <= 0 && lines[j].includes("}")) { rEnd = j; break; }
        }
        if (selectorMatches(fullSel)) { for (let x = selStart; x <= rEnd; x++) matchedMask[x] = 1; }
        i = rEnd + 1;
      } else i++;
    }
    let prev = -2;
    let emitted = 0;
    let totalMatched = 0;
    for (let ln = 0; ln < lines.length; ln++) {
      if (matchedMask[ln] === 0) continue;
      totalMatched++;
      if (emitted < 286) {
        if (prev >= 0 && ln > prev + 1) out.push("  ...");
        out.push(`${ln + 1}| ${lines[ln].replace(/\s+$/, "")}`);
        prev = ln;
        emitted++;
      }
    }
    if (totalMatched > 286) out.push(`  [+${totalMatched - 286} linhas CSS omitidas; leia intervalos com cx-read.js ${cp}:ini-fim]`);
  }
  return out.join("\n");
}

function extractDesignTokens(rootTargets) {
  const roots = rootTargets.length > 0 ? rootTargets : [process.cwd()];
  const files = [];
  for (const r of roots) walkFiles(r, 180, files);
  const cssVars = [];
  const twHits = [];
  const dtcgFiles = [];
  for (const f of files) {
    const base = path.basename(f).toLowerCase();
    const ext = path.extname(f).toLowerCase();
    if (ext === ".css" || ext === ".scss" || ext === ".less") {
      const lines = loadLines(f);
      for (let i = 0; i < lines.length; i++) {
        const m = lines[i].match(/^\s*(--[a-zA-Z0-9_-]+)\s*:\s*([^;]+);/);
        if (m && cssVars.length < 130) {
          cssVars.push(`  ${path.relative(process.cwd(), f) || base}:${i + 1} | ${m[1]}: ${m[2].trim().slice(0, 75)}`);
        }
      }
    } else if (/^tailwind\.config\./i.test(base)) {
      const lines = loadLines(f);
      twHits.push(`--- ${path.relative(process.cwd(), f) || base} (${lines.length}L) ---`);
      for (let i = 0; i < Math.min(lines.length, 75); i++) {
        const t = lines[i].trim();
        if (t && !t.startsWith("//")) twHits.push(`  ${i + 1}| ${lines[i].slice(0, 95)}`);
      }
    } else if (/(?:tokens|theme|palette|design-system)\.(?:json|ts|js)$/i.test(base)) {
      dtcgFiles.push(`  ${path.relative(process.cwd(), f) || base} (${fs.statSync(f).size}B)`);
    }
  }
  const out = [`=== DESIGN TOKENS DIGEST (${cssVars.length} CSS vars | ${twHits.length > 0 ? "Tailwind config detectado" : "0 tailwind.config"} | ${dtcgFiles.length} arquivos theme/tokens) ===`];
  if (dtcgFiles.length > 0) out.push("Arquivos de tema/tokens:", ...dtcgFiles.slice(0, 15));
  if (cssVars.length > 0) out.push("Variaveis CSS (--*):", ...cssVars);
  if (twHits.length > 0) out.push(...twHits.slice(0, 50));
  if (cssVars.length === 0 && twHits.length === 0 && dtcgFiles.length === 0) {
    out.push("  Nenhum token :root/--* ou tailwind.config encontrado no escopo informado.");
  }
  return out.join("\n");
}

function runStaticUxScan(rootTargets) {
  const roots = rootTargets.length > 0 ? rootTargets : [process.cwd()];
  const files = [];
  for (const r of roots) walkFiles(r, 150, files);
  const findings = [];
  for (const f of files) {
    const ext = path.extname(f).toLowerCase();
    if (!/\.(?:tsx|jsx|vue|svelte|astro|html|css|scss)$/i.test(ext)) continue;
    const rel = path.relative(process.cwd(), f) || path.basename(f);
    const raw = fs.readFileSync(f, "utf8");
    const lines = raw.split(/\r?\n/);
    const isCss = ext === ".css" || ext === ".scss";
    let hasKeyframesOrAnim = false;
    const hasReducedMotion = /prefers-reduced-motion/i.test(raw);
    const hasFocusVisible = /:focus-visible|focus-visible:/i.test(raw);

    for (let i = 0; i < lines.length && findings.length < 90; i++) {
      const l = lines[i];
      if (!isCss) {
        let tagBuf = l;
        if (/<(?:div|span|li|img|button)\b/i.test(l) && !l.includes(">")) {
          for (let j = i + 1; j < Math.min(lines.length, i + 6); j++) {
            tagBuf += " " + lines[j].trim();
            if (lines[j].includes(">")) break;
          }
        }
        if (/<(?:div|span|li)\b[^>]*\bonClick=/i.test(tagBuf) && !/\b(?:role=|tabIndex=|onKeyDown=|onKeyUp=)/i.test(tagBuf)) {
          findings.push(`  [A11Y-CLICK] ${rel}:${i + 1} -> Elemento nao-interativo com onClick sem role/teclado: ${l.trim().slice(0, 85)}`);
        }
        if (/<img\b(?![^>]*\balt=)/i.test(tagBuf) && tagBuf.includes(">")) {
          findings.push(`  [A11Y-ALT] ${rel}:${i + 1} -> <img> sem atributo alt: ${l.trim().slice(0, 85)}`);
        }
        if (/<button\b(?![^>]*\btype=)/i.test(tagBuf) && tagBuf.includes(">")) {
          findings.push(`  [HTML-BTN] ${rel}:${i + 1} -> <button> sem type explicito (risco de submit acidental): ${l.trim().slice(0, 85)}`);
        }
      } else {
        if (/\boutline\s*:\s*(?:none|0)\b/i.test(l) && !hasFocusVisible) {
          findings.push(`  [A11Y-FOCUS] ${rel}:${i + 1} -> outline:none sem substituto :focus-visible no arquivo: ${l.trim().slice(0, 85)}`);
        }
        const wm = l.match(/(?:^|[;\s{])width\s*:\s*([4-9]\d{2}|\d{4,})px\b/i);
        if (wm) {
          findings.push(`  [MOBILE-OVERFLOW] ${rel}:${i + 1} -> width fixa ${wm[1]}px (>390px viewport mobile; prefira max-width/100%): ${l.trim().slice(0, 80)}`);
        }
        if (/@keyframes\b|\banimation\s*:/i.test(l)) hasKeyframesOrAnim = true;
      }
    }
    if (isCss && hasKeyframesOrAnim && !hasReducedMotion && findings.length < 90) {
      findings.push(`  [MOTION-A11Y] ${rel} -> Contem animacoes/@keyframes sem @media (prefers-reduced-motion: reduce).`);
    }
  }
  const head = `=== UX/UI/FRONTEND STATIC SCAN (${files.length} arquivos varridos | ${findings.length} alertas) ===`;
  return findings.length > 0 ? (head + "\n" + findings.join("\n")) : (head + "\n  0 violacoes estaticas detectadas.");
}

function parseTarget(spec) {
  const m = spec.match(/^(.*?):(\d+-\d+(?:,\d+-\d+)*)$/);
  if (!m) return { file: spec, ranges: null, rangeLabel: "" };
  const labels = [];
  const ranges = m[2].split(",").map((r) => {
    const [a, b] = r.split("-").map(Number);
    const s = Math.max(1, a), e = Math.max(a, b);
    labels.push(`${s}-${e}`);
    return [s, e];
  });
  return { file: m[1], ranges, rangeLabel: labels.join(",") };
}

const av = process.argv.slice(2);
let outlineOnly = false, astOutlineOnly = false, cssForMode = false, tokensMode = false, uxScanMode = false, jsonQueryMode = false;
let contextTask = null, symbolSpec = null, budget = 1600, maxFull = 350, forceRead = false, noDedup = false, numberedMode = false;
const MAX_FULL_BYTES = 18432;
const targets = [];
for (let i = 0; i < av.length; i++) {
  if (av[i] === "--outline") outlineOnly = true;
  else if (av[i] === "--ast-outline") astOutlineOnly = true;
  else if (av[i] === "--css-for") cssForMode = true;
  else if (av[i] === "--tokens") tokensMode = true;
  else if (av[i] === "--ux-scan") uxScanMode = true;
  else if (av[i] === "--json-query") jsonQueryMode = true;
  else if (av[i] === "--force") forceRead = true;
  else if (av[i] === "--no-dedup") noDedup = true;
  else if (av[i] === "--numbered") numberedMode = true;
  else if (av[i] === "--symbol" && i + 1 < av.length) symbolSpec = symbolSpec ? (symbolSpec + "," + av[++i]) : av[++i];
  else if (av[i] === "--context" && i + 1 < av.length) contextTask = av[++i];
  else if (av[i] === "--budget" && i + 1 < av.length) budget = parseInt(av[++i], 10) || 1600;
  else if (av[i] === "--max-full" && i + 1 < av.length) maxFull = parseInt(av[++i], 10) || 350;
  else targets.push(av[i]);
}

if (contextTask !== null) {
  process.stdout.write(runContextMode(contextTask, budget, targets, forceRead, noDedup, numberedMode) + "\n");
  process.exit(0);
}
if (symbolSpec !== null) {
  process.stdout.write(runSymbolMode(symbolSpec, targets, forceRead, noDedup, numberedMode) + "\n");
  process.exit(0);
}
if (jsonQueryMode && targets.length >= 1) {
  process.stdout.write(runJsonQueryMode(targets[0], targets.slice(1).join(" "), forceRead, noDedup) + "\n");
  process.exit(0);
}
if (tokensMode) {
  process.stdout.write(extractDesignTokens(targets) + "\n");
  process.exit(0);
}
if (uxScanMode) {
  process.stdout.write(runStaticUxScan(targets) + "\n");
  process.exit(0);
}
if (cssForMode && targets.length >= 2) {
  process.stdout.write(extractCssFor(targets[0], targets.slice(1)) + "\n");
  process.exit(0);
}

for (const rawSpec of targets) {
  const { file, ranges, rangeLabel } = parseTarget(rawSpec);
  if (!fs.existsSync(file)) {
    process.stdout.write(`=== [NAO ENCONTRADO] ${file} ===\n`);
    continue;
  }
  const rawBytes = fs.readFileSync(file);
  const fileBytes = rawBytes.length;
  const rawText = rawBytes.toString("utf8").replace(/^\uFEFF/, "").replace(/\r?\n$/, "");
  const lines = rawText.length === 0 ? [] : rawText.split(/\r?\n/);

  if (astOutlineOnly || outlineOnly) {
    const astItems = tryLeanTokenOutline(file, rawBytes, lines, astOutlineOnly);
    const outlineLines = astItems || buildOutline(file, lines);
    const engineTag = astItems ? "AST/Tree-sitter" : "regex";
    process.stdout.write(`=== OUTLINE [${engineTag}] ${file} (${lines.length} linhas) ===\n` + outlineLines.join("\n") + "\n");
  } else if (ranges) {
    const absPath = path.resolve(file);
    const digest = fileSha16(rawBytes);
    const now = Date.now();
    const storePath = getSessionReceiptStorePath();
    const store = noDedup ? null : loadReceiptStore(storePath, now);
    process.stdout.write(`=== ${file} (${lines.length}L | L${rangeLabel}) ===\n`);
    for (const [s, e] of ranges) {
      const end = Math.min(lines.length, e);
      if (store) recordDeliveredRange(store, absPath, digest, s, end, now);
      process.stdout.write(formatCodeLines(lines.slice(s - 1, end), s, numberedMode).join("\n") + "\n");
    }
    if (store) saveReceiptStore(storePath, store);
  } else if (lines.length <= maxFull && fileBytes <= MAX_FULL_BYTES) {
    process.stdout.write(emitFullOrDeltaRead(file, rawBytes, lines, forceRead, noDedup, numberedMode) + "\n");
  } else {
    const astItems = tryLeanTokenOutline(file, rawBytes, lines, false);
    const outlineLines = astItems || buildOutline(file, lines);
    const engineTag = astItems ? "AST/Tree-sitter" : "regex";
    process.stdout.write(`=== ${file} (${lines.length}L / ${fileBytes}B — TOPO L1-85 + MAPA [${engineTag}]; use --symbol <fn> ou ${file}:ini-fim) ===\n`);
    process.stdout.write(formatCodeLines(lines.slice(0, Math.min(85, lines.length)), 1, numberedMode).join("\n") + "\n");
    process.stdout.write(`--- MAPA (${file}) ---\n` + outlineLines.join("\n") + "\n");
  }
}
