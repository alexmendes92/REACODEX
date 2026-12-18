#!/usr/bin/env node
// gpt-launcher-version: 2.1.0.0
"use strict";
const fs = require("fs");
const path = require("path");

const CODE_EXT_RE = /\.(?:tsx|ts|jsx|js|mjs|cjs|vue|svelte|astro|html|css|scss|less|md|mdx|json|cs|py)$/i;
const SKIP_DIR_RE = /^(?:node_modules|\.git|\.next|dist|build|out|coverage|\.turbo|\.vercel|\.cache|__pycache__|\.venv)$/i;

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
  // 1. Atributos className / class / id estaticos ou dinamicos
  for (const m of compTxt.matchAll(/\b(?:className|class|id)\s*=\s*(?:"([^"]*)"|'([^']*)'|\{([\s\S]*?)\})/g)) {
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
  const out = [`=== CSS MATCHED FOR ${compPath} ===`];
  for (const cp of cssPaths) {
    if (!fs.existsSync(cp)) { out.push(`[ausente] ${cp}`); continue; }
    const lines = loadLines(cp);
    out.push(`--- ${cp} (${lines.length} linhas totais) ---`);
    const matchedLines = new Set();
    function selectorMatches(sel) {
      if (/:root\b|\[data-theme|@theme\b/i.test(sel)) return true;
      for (const cm of sel.matchAll(/[.#]([a-zA-Z][a-zA-Z0-9_-]{1,55})/g)) {
        const cls = cm[1];
        if (compTokens.has(cls) || prefixes.some((p) => cls.startsWith(p))) return true;
      }
      return false;
    }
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
          matchedLines.add(mediaStart);
          for (const h of innerHits) matchedLines.add(h);
          matchedLines.add(mediaEnd);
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
        if (selectorMatches(fullSel)) { for (let x = selStart; x <= rEnd; x++) matchedLines.add(x); }
        i = rEnd + 1;
      } else i++;
    }
    const sorted = Array.from(matchedLines).sort((a, b) => a - b);
    let prev = -2;
    for (const ln of sorted.slice(0, 286)) {
      if (prev >= 0 && ln > prev + 1) out.push("  ...");
      out.push(`${ln + 1}| ${lines[ln].replace(/\s+$/, "")}`);
      prev = ln;
    }
    if (sorted.length > 286) out.push(`  [+${sorted.length - 286} linhas CSS omitidas; leia intervalos com cx-read.js ${cp}:ini-fim]`);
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
  if (!m) return { file: spec, ranges: null };
  const ranges = m[2].split(",").map((r) => {
    const [a, b] = r.split("-").map(Number);
    return [Math.max(1, a), Math.max(a, b)];
  });
  return { file: m[1], ranges };
}

const av = process.argv.slice(2);
let outlineOnly = false, cssForMode = false, tokensMode = false, uxScanMode = false, maxFull = 350;
const MAX_FULL_BYTES = 18432;
const targets = [];
for (let i = 0; i < av.length; i++) {
  if (av[i] === "--outline") outlineOnly = true;
  else if (av[i] === "--css-for") cssForMode = true;
  else if (av[i] === "--tokens") tokensMode = true;
  else if (av[i] === "--ux-scan") uxScanMode = true;
  else if (av[i] === "--max-full" && i + 1 < av.length) maxFull = parseInt(av[++i], 10) || 350;
  else targets.push(av[i]);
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
  const { file, ranges } = parseTarget(rawSpec);
  if (!fs.existsSync(file)) {
    process.stdout.write(`=== [NAO ENCONTRADO] ${file} ===\n`);
    continue;
  }
  const fileBytes = fs.statSync(file).size;
  const lines = loadLines(file);
  if (outlineOnly) {
    process.stdout.write(`=== OUTLINE ${file} (${lines.length} linhas) ===\n` + buildOutline(file, lines).join("\n") + "\n");
  } else if (ranges) {
    process.stdout.write(`=== ${file} (${lines.length} linhas | trechos ${ranges.map((r) => r.join("-")).join(",")}) ===\n`);
    for (const [s, e] of ranges) {
      const end = Math.min(lines.length, e);
      for (let k = s; k <= end; k++) process.stdout.write(`${k}| ${lines[k - 1].replace(/\s+$/, "")}\n`);
    }
  } else if (lines.length <= maxFull && fileBytes <= MAX_FULL_BYTES) {
    process.stdout.write(`=== ${file} (1-${lines.length} COMPLETO — nao releia em fatias) ===\n`);
    for (let k = 0; k < lines.length; k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\s+$/, "")}\n`);
  } else {
    process.stdout.write(`=== ${file} (${lines.length}L / ${fileBytes}B > ${maxFull}L ou ${MAX_FULL_BYTES}B — TOPO 1-85 + MAPA ESTRUTURAL; leia blocos exatos com ${file}:ini-fim) ===\n`);
    for (let k = 0; k < Math.min(85, lines.length); k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\s+$/, "")}\n`);
    process.stdout.write(`--- MAPA ESTRUTURAL (${file}) ---\n` + buildOutline(file, lines).join("\n") + "\n");
  }
}
