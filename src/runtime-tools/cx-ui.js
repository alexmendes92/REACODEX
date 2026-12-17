#!/usr/bin/env node
// gpt-launcher-version: 1.7.0.0
"use strict";
const fs = require("fs");
const os = require("os");
const path = require("path");
function resolvePlaywright() {
  const roots = [];
  let cur = process.cwd();
  for (let d = 0; d < 8 && cur; d++) {
    roots.push(path.join(cur, "node_modules", "playwright"));
    const parent = path.dirname(cur); if (parent === cur) break; cur = parent;
  }
  roots.push("D:\\DESENVOLVIMENTO\\npm-global\\node_modules\\playwright");
  if (process.env.APPDATA) roots.push(path.join(process.env.APPDATA, "npm", "node_modules", "playwright"));
  for (const candidate of roots) { if (fs.existsSync(candidate)) return require(candidate); }
  return require("playwright");
}
async function launchChromium(pw) {
  for (const opts of [{ headless: true }, { headless: true, channel: "chrome" }, { headless: true, channel: "msedge" }]) {
    try { return await pw.chromium.launch(opts); } catch (_) {}
  }
  throw new Error("Nao foi possivel iniciar Chromium/Chrome/Edge via Playwright.");
}
(async () => {
  const av = process.argv.slice(2);
  let url = "", selector = "", clickSel = "", outDir = os.tmpdir(), waitMs = 700, mode = "both";
  for (let i = 0; i < av.length; i++) {
    const a = av[i];
    if (a === "--selector" && i + 1 < av.length) selector = av[++i];
    else if (a === "--click" && i + 1 < av.length) clickSel = av[++i];
    else if (a === "--out-dir" && i + 1 < av.length) outDir = av[++i];
    else if (a === "--wait" && i + 1 < av.length) waitMs = parseInt(av[++i], 10) || 700;
    else if (a === "--mobile-only") mode = "mobile";
    else if (a === "--desktop-only") mode = "desktop";
    else if (!url) url = a;
  }
  if (!url) { process.stderr.write("Uso: node cx-ui.js <url> [--selector css] [--click css] [--wait ms]\n"); process.exit(2); }
  fs.mkdirSync(outDir, { recursive: true });
  const pw = resolvePlaywright();
  const browser = await launchChromium(pw);
  const profiles = [];
  if (mode !== "desktop") profiles.push({ name: "mobile", viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  if (mode !== "mobile") profiles.push({ name: "desktop", viewport: { width: 1440, height: 900 }, isMobile: false, hasTouch: false });
  const report = { url, viewports: {} };
  await Promise.all(profiles.map(async (prof) => {
    const ctx = await browser.newContext({ viewport: prof.viewport, isMobile: prof.isMobile, hasTouch: prof.hasTouch, deviceScaleFactor: 1 });
    const page = await ctx.newPage();
    const consoleErrors = [], httpErrors = [];
    page.on("console", (m) => { if (m.type() === "error") consoleErrors.push(m.text().slice(0, 160)); });
    page.on("pageerror", (e) => consoleErrors.push(String(e.message || e).slice(0, 160)));
    page.on("response", (r) => { if (r.status() >= 400) httpErrors.push(`${r.status()} ${r.url().slice(0, 110)}`); });
    await page.goto(url, { waitUntil: "domcontentloaded", timeout: 25000 });
    if (clickSel) { try { await page.locator(clickSel).first().click({ timeout: 4000 }); } catch (e) { consoleErrors.push(`click(${clickSel}): ${e.message}`); } }
    await page.waitForTimeout(waitMs);
    try { await page.evaluate(() => document.fonts && document.fonts.ready); } catch (_) {}
    const shotPath = path.join(outDir, `cx-ui-${prof.name}.jpg`);
    await page.screenshot({ path: shotPath, type: "jpeg", quality: 78, fullPage: false });
    const audit = await page.evaluate(({ isMob, sel, expW }) => {
      const vw = Math.min(window.innerWidth || expW, expW);
      const docW = Math.max(document.documentElement.scrollWidth || 0, document.body ? document.body.scrollWidth : 0);
      const overflowCulprits = [];
      if (docW > vw + 1) {
        for (const el of document.querySelectorAll("body *")) {
          const r = el.getBoundingClientRect();
          if (r.width > 0 && (r.right > vw + 2 || el.scrollWidth > vw + 2)) {
            overflowCulprits.push({ el: `${el.tagName.toLowerCase()}${el.id ? '#' + el.id : ''}${el.className && typeof el.className === 'string' ? '.' + el.className.trim().split(/\s+/).slice(0, 2).join('.') : ''}`, rightPx: Math.round(Math.max(r.right, el.scrollWidth)), widthPx: Math.round(Math.max(r.width, el.scrollWidth)) });
            if (overflowCulprits.length >= 5) break;
          }
        }
      }
      const smallTapTargets = [];
      const unlabeled = [];
      for (const el of document.querySelectorAll("button, a[href], input, select, [role='button']")) {
        const st = getComputedStyle(el), r = el.getBoundingClientRect();
        if (st.display === "none" || st.visibility === "hidden" || r.width === 0 || r.height === 0) continue;
        if (isMob && (r.width < 36 || r.height < 36) && smallTapTargets.length < 6) {
          smallTapTargets.push({ text: (el.innerText || el.getAttribute("aria-label") || el.tagName).trim().slice(0, 35), w: Math.round(r.width), h: Math.round(r.height) });
        }
        const label = (el.innerText || el.getAttribute("aria-label") || el.getAttribute("title") || el.getAttribute("placeholder") || el.value || "").trim();
        if (!label && !el.querySelector("img[alt], svg[aria-label]") && unlabeled.length < 5) unlabeled.push(el.outerHTML.slice(0, 90));
      }
      const brokenImages = [];
      for (const img of document.querySelectorAll("img")) {
        if (!img.complete || img.naturalWidth === 0) brokenImages.push((img.currentSrc || img.src || "").slice(0, 90));
      }
      let inspected = null;
      const target = sel ? document.querySelector(sel) : (document.querySelector("h1, [class*='hero'], main button, button") || document.body);
      if (target) {
        const cs = getComputedStyle(target), tr = target.getBoundingClientRect();
        inspected = { selector: sel || target.tagName.toLowerCase(), box: { x: Math.round(tr.x), y: Math.round(tr.y), w: Math.round(tr.width), h: Math.round(tr.height) }, font: `${cs.fontWeight} ${cs.fontSize}/${cs.lineHeight}`, color: cs.color, bg: cs.backgroundColor, pad: cs.padding, gap: cs.gap, radius: cs.borderRadius };
      }
      return { title: document.title, horizontalOverflowPx: Math.max(0, Math.round(docW - vw)), overflowCulprits, smallTapTargets, brokenImages: brokenImages.slice(0, 5), unlabeledControls: unlabeled, inspected };
    }, { isMob: prof.isMobile, sel: selector, expW: prof.viewport.width });
    report.viewports[prof.name] = Object.assign({ screenshot: shotPath, screenshotKB: Math.round(fs.statSync(shotPath).size / 1024), consoleErrors: consoleErrors.slice(0, 5), httpErrors: httpErrors.slice(0, 5) }, audit);
    await ctx.close();
  }));
  await browser.close();
  process.stdout.write(JSON.stringify(report, null, 2) + "\n");
})().catch((err) => { process.stderr.write("cx-ui error: " + (err && err.message ? err.message : String(err)) + "\n"); process.exit(1); });
