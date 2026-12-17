#!/usr/bin/env node
// gpt-launcher-version: 1.7.0.0
"use strict";
const fs = require("fs");
const path = require("path");
function loadLines(p) {
  const raw = fs.readFileSync(p, "utf8").replace(/^\uFEFF/, "");
  return raw.split(/\r?\n/);
}
function buildOutline(filePath, lines) {
  const ext = path.extname(filePath).toLowerCase();
  const items = [];
  if (ext === ".md") {
    for (let i = 0; i < lines.length; i++) {
      if (/^#{1,4}\s+/.test(lines[i])) items.push(`  L${i + 1}: ${lines[i].trim().slice(0, 95)}`);
    }
    return items;
  }
  if (ext === ".css" || ext === ".scss") {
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
            if (blockHead.startsWith("@") || blockHead.startsWith(":root") || (i + 1 - blockStart) >= 6 || items.length < 45) {
              items.push(`  L${blockStart}-L${i + 1}: ${blockHead}`);
            }
            blockStart = -1;
          }
        }
      }
    }
    return items.slice(0, 80);
  }
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i], t = l.trim();
    if (!t || t.startsWith("//")) continue;
    if (/^(?:export\s+)?(?:default\s+)?(?:async\s+)?(?:function|class|interface|type|enum)\s+[A-Za-z0-9_]+/.test(t) ||
        /^(?:export\s+)?const\s+[A-Za-z0-9_]+\s*=\s*(?:async\s*)?(?:\([^)]*\)|[A-Za-z0-9_]+)\s*=>/.test(t) ||
        /^(?:export\s+)?const\s+[A-Z][A-Za-z0-9_]*\s*[:=]/.test(t) ||
        /<(?:header|nav|main|section|aside|footer|dialog|form)\b/i.test(t)) {
      items.push(`  L${i + 1}: ${t.slice(0, 95)}`);
    }
  }
  return items.slice(0, 85);
}
function extractCssFor(compPath, cssPaths) {
  const compTxt = fs.readFileSync(compPath, "utf8");
  const compTokens = new Set();
  const prefixes = [];
  for (const m of compTxt.matchAll(/([a-zA-Z][a-zA-Z0-9_-]{1,50})\$\{/g)) prefixes.push(m[1]);
  for (const m of compTxt.matchAll(/[a-zA-Z][a-zA-Z0-9_-]{2,55}/g)) compTokens.add(m[0]);
  const out = [`=== CSS MATCHED FOR ${compPath} ===`];
  for (const cp of cssPaths) {
    if (!fs.existsSync(cp)) { out.push(`[ausente] ${cp}`); continue; }
    const lines = loadLines(cp);
    out.push(`--- ${cp} (${lines.length} linhas totais) ---`);
    const matchedLines = new Set();
    function selectorMatches(sel) {
      if (/:root\b|\[data-theme/i.test(sel)) return true;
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
        let innerHits = [];
        let k = mediaStart + 1;
        while (k < mediaEnd) {
          const kt = lines[k].trim();
          if (kt && !kt.startsWith("/*") && kt.includes("{")) {
            let sel = kt.split("{")[0];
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
    if (sorted.length > 286) out.push(`  [+${sorted.length - 286} linhas CSS omitidas; leia intervalos especificos com cx-read.js ${cp}:ini-fim]`);
  }
  return out.join("\n");
}
function parseTarget(spec) {
  const m = spec.match(/^(.*?):(\d+-\d+(?:,\d+-\d+)*)$/);
  if (!m) return { file: spec, ranges: null };
  const ranges = m[2].split(",").map((r) => { const [a, b] = r.split("-").map(Number); return [Math.max(1, a), Math.max(a, b)]; });
  return { file: m[1], ranges };
}
const av = process.argv.slice(2);
let outlineOnly = false, cssForMode = false, maxFull = 494; const targets = [];
for (let i = 0; i < av.length; i++) {
  if (av[i] === "--outline") outlineOnly = true;
  else if (av[i] === "--css-for") cssForMode = true;
  else if (av[i] === "--max-full" && i + 1 < av.length) maxFull = parseInt(av[++i], 10) || 494;
  else targets.push(av[i]);
}
if (cssForMode && targets.length >= 2) {
  process.stdout.write(extractCssFor(targets[0], targets.slice(1)) + "\n");
  process.exit(0);
}
for (const rawSpec of targets) {
  const { file, ranges } = parseTarget(rawSpec);
  if (!fs.existsSync(file)) { process.stdout.write(`=== [NAO ENCONTRADO] ${file} ===\n`); continue; }
  const lines = loadLines(file);
  if (outlineOnly) {
    process.stdout.write(`=== OUTLINE ${file} (${lines.length} linhas) ===\n` + buildOutline(file, lines).join("\n") + "\n");
  } else if (ranges) {
    process.stdout.write(`=== ${file} (${lines.length} linhas | trechos ${ranges.map((r) => r.join("-")).join(",")}) ===\n`);
    for (const [s, e] of ranges) {
      const end = Math.min(lines.length, e);
      for (let k = s; k <= end; k++) process.stdout.write(`${k}| ${lines[k - 1].replace(/\s+$/, "")}\n`);
    }
  } else if (lines.length <= maxFull) {
    process.stdout.write(`=== ${file} (1-${lines.length} COMPLETO — nao releia em fatias) ===\n`);
    for (let k = 0; k < lines.length; k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\s+$/, "")}\n`);
  } else {
    process.stdout.write(`=== ${file} (${lines.length} linhas > ${maxFull} — TOPO 1-85 + MAPA ESTRUTURAL; leia blocos exatos com ${file}:ini-fim) ===\n`);
    for (let k = 0; k < Math.min(85, lines.length); k++) process.stdout.write(`${k + 1}| ${lines[k].replace(/\s+$/, "")}\n`);
    process.stdout.write(`--- MAPA ESTRUTURAL (${file}) ---\n` + buildOutline(file, lines).join("\n") + "\n");
  }
}
