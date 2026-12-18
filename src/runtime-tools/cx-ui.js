#!/usr/bin/env node
// gpt-launcher-version: 2.0.0.0
"use strict";
const fs = require("fs");
const os = require("os");
const path = require("path");

function resolvePlaywright() {
  const roots = [];
  let cur = process.cwd();
  for (let d = 0; d < 8 && cur; d++) {
    roots.push(path.join(cur, "node_modules", "playwright"));
    const parent = path.dirname(cur);
    if (parent === cur) break;
    cur = parent;
  }
  roots.push("D:\\DESENVOLVIMENTO\\npm-global\\node_modules\\playwright");
  if (process.env.APPDATA) roots.push(path.join(process.env.APPDATA, "npm", "node_modules", "playwright"));
  for (const candidate of roots) {
    if (fs.existsSync(candidate)) return require(candidate);
  }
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
  let url = "", selector = "", clickSel = "", hoverSel = "", focusSel = "";
  let outDir = os.tmpdir(), waitMs = 700, mode = "both", includeTablet = false, colorScheme = "light", fullPage = false;
  let customViewport = null;

  for (let i = 0; i < av.length; i++) {
    const a = av[i];
    if (a === "--selector" && i + 1 < av.length) selector = av[++i];
    else if (a === "--click" && i + 1 < av.length) clickSel = av[++i];
    else if (a === "--hover" && i + 1 < av.length) hoverSel = av[++i];
    else if (a === "--focus" && i + 1 < av.length) focusSel = av[++i];
    else if (a === "--out-dir" && i + 1 < av.length) outDir = av[++i];
    else if (a === "--wait" && i + 1 < av.length) waitMs = parseInt(av[++i], 10) || 700;
    else if (a === "--theme" && i + 1 < av.length) colorScheme = av[++i].toLowerCase() === "dark" ? "dark" : "light";
    else if (a === "--dark") colorScheme = "dark";
    else if (a === "--tablet" || a === "--all-viewports") includeTablet = true;
    else if (a === "--full-page") fullPage = true;
    else if (a === "--viewport" && i + 1 < av.length) {
      const m = av[++i].match(/^(\d+)x(\d+)$/i);
      if (m) customViewport = { width: parseInt(m[1], 10), height: parseInt(m[2], 10) };
    }
    else if (a === "--mobile-only") mode = "mobile";
    else if (a === "--desktop-only") mode = "desktop";
    else if (!url) url = a;
  }

  if (!url) {
    process.stderr.write("Uso: node cx-ui.js <url> [--selector css] [--click css] [--hover css] [--focus css] [--dark|--theme dark] [--tablet] [--viewport WxH] [--wait ms]\n");
    process.exit(2);
  }

  fs.mkdirSync(outDir, { recursive: true });
  const pw = resolvePlaywright();
  const browser = await launchChromium(pw);
  const profiles = [];
  if (customViewport) {
    const isMob = customViewport.width <= 600;
    profiles.push({ name: `custom-${customViewport.width}x${customViewport.height}`, viewport: customViewport, isMobile: isMob, hasTouch: isMob });
  } else {
    if (mode !== "desktop") profiles.push({ name: "mobile", viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
    if (includeTablet) profiles.push({ name: "tablet", viewport: { width: 768, height: 1024 }, isMobile: true, hasTouch: true });
    if (mode !== "mobile") profiles.push({ name: "desktop", viewport: { width: 1440, height: 900 }, isMobile: false, hasTouch: false });
  }

  const report = {
    url,
    colorScheme,
    viewImageHint: "Inspecione os JPEGs com tools.view_image({ path, detail: 'high' }) (economiza ate 59.5% em patches 32x32).",
    viewports: {}
  };

  await Promise.all(profiles.map(async (prof) => {
    const ctx = await browser.newContext({
      viewport: prof.viewport,
      isMobile: prof.isMobile,
      hasTouch: prof.hasTouch,
      deviceScaleFactor: 1,
      colorScheme
    });
    const page = await ctx.newPage();
    const consoleErrors = [], httpErrors = [];
    page.on("console", (m) => { if (m.type() === "error") consoleErrors.push(m.text().slice(0, 160)); });
    page.on("pageerror", (e) => consoleErrors.push(String(e.message || e).slice(0, 160)));
    page.on("response", (r) => { if (r.status() >= 400) httpErrors.push(`${r.status()} ${r.url().slice(0, 110)}`); });

    await page.goto(url, { waitUntil: "domcontentloaded", timeout: 25000 });
    if (clickSel) {
      try { await page.locator(clickSel).first().click({ timeout: 4000 }); }
      catch (e) { consoleErrors.push(`click(${clickSel}): ${e.message}`); }
    }
    if (hoverSel) {
      try { await page.locator(hoverSel).first().hover({ timeout: 3000 }); }
      catch (e) { consoleErrors.push(`hover(${hoverSel}): ${e.message}`); }
    }
    if (focusSel) {
      try { await page.locator(focusSel).first().focus({ timeout: 3000 }); }
      catch (e) { consoleErrors.push(`focus(${focusSel}): ${e.message}`); }
    }
    await page.waitForTimeout(waitMs);
    try { await page.evaluate(() => document.fonts && document.fonts.ready); } catch (_) {}

    const shotPath = path.join(outDir, `cx-ui-${prof.name}${colorScheme === "dark" ? "-dark" : ""}.jpg`);
    await page.screenshot({ path: shotPath, type: "jpeg", quality: 78, fullPage });

    const audit = await page.evaluate(({ isMob, sel, expW, expH }) => {
      function parseRgba(str) {
        if (!str) return [0, 0, 0, 0];
        const m = str.match(/rgba?\(\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)(?:\s*[,/]\s*([\d.]+))?\s*\)/i);
        if (!m) return [0, 0, 0, 0];
        return [parseFloat(m[1]), parseFloat(m[2]), parseFloat(m[3]), m[4] !== undefined ? parseFloat(m[4]) : 1];
      }
      function blend(fg, bg) {
        const a = fg[3] + bg[3] * (1 - fg[3]);
        if (a <= 0) return [255, 255, 255, 1];
        return [
          (fg[0] * fg[3] + bg[0] * bg[3] * (1 - fg[3])) / a,
          (fg[1] * fg[3] + bg[1] * bg[3] * (1 - fg[3])) / a,
          (fg[2] * fg[3] + bg[2] * bg[3] * (1 - fg[3])) / a,
          a
        ];
      }
      function effectiveBg(el) {
        const layers = [];
        let cur = el;
        while (cur && cur.nodeType === 1) {
          const c = parseRgba(getComputedStyle(cur).backgroundColor);
          if (c[3] > 0) layers.push(c);
          if (c[3] >= 0.99) break;
          cur = cur.parentElement;
        }
        const darkPref = window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches;
        let base = darkPref ? [15, 17, 21, 1] : [255, 255, 255, 1];
        for (let i = layers.length - 1; i >= 0; i--) base = blend(layers[i], base);
        return base;
      }
      function luminance(rgb) {
        const ch = [rgb[0], rgb[1], rgb[2]].map((v) => {
          const s = v / 255;
          return s <= 0.03928 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4);
        });
        return 0.2126 * ch[0] + 0.7152 * ch[1] + 0.0722 * ch[2];
      }
      function contrastRatio(fgRgba, bgRgb) {
        const compFg = fgRgba[3] < 1 ? blend(fgRgba, bgRgb) : fgRgba;
        const l1 = luminance(compFg), l2 = luminance(bgRgb);
        return (Math.max(l1, l2) + 0.05) / (Math.min(l1, l2) + 0.05);
      }
      function shortId(el) {
        const cls = el.className && typeof el.className === "string" ? "." + el.className.trim().split(/\s+/).filter(Boolean).slice(0, 2).join(".") : "";
        return `${el.tagName.toLowerCase()}${el.id ? "#" + el.id : ""}${cls}`;
      }

      const vw = Math.min(window.innerWidth || expW, expW);
      const docW = Math.max(document.documentElement.scrollWidth || 0, document.body ? document.body.scrollWidth : 0);
      const overflowCulprits = [];
      const clippedTexts = [];
      if (docW > vw + 1) {
        for (const el of document.querySelectorAll("body *")) {
          const r = el.getBoundingClientRect();
          if (r.width > 0 && (r.right > vw + 2 || el.scrollWidth > vw + 2)) {
            overflowCulprits.push({ el: shortId(el), rightPx: Math.round(Math.max(r.right, el.scrollWidth)), widthPx: Math.round(Math.max(r.width, el.scrollWidth)) });
            if (overflowCulprits.length >= 5) break;
          }
        }
      }

      const smallTapTargets = [];
      const wcagTargetViolations = [];
      const unlabeled = [];
      const aboveFoldCtas = [];
      for (const el of document.querySelectorAll("button, a[href], input, select, textarea, [role='button']")) {
        const st = getComputedStyle(el), r = el.getBoundingClientRect();
        if (st.display === "none" || st.visibility === "hidden" || parseFloat(st.opacity) === 0 || r.width === 0 || r.height === 0) continue;
        const label = (el.innerText || el.getAttribute("aria-label") || el.getAttribute("title") || el.getAttribute("placeholder") || el.value || "").trim();
        const w = Math.round(r.width), h = Math.round(r.height);
        if ((w < 24 || h < 24) && wcagTargetViolations.length < 5) {
          wcagTargetViolations.push({ el: shortId(el), text: label.slice(0, 30), w, h });
        } else if (isMob && (w < 44 || h < 36) && smallTapTargets.length < 6) {
          smallTapTargets.push({ el: shortId(el), text: label.slice(0, 30), w, h });
        }
        const hasAriaLabelledBy = el.getAttribute("aria-labelledby") && document.getElementById(el.getAttribute("aria-labelledby"));
        const hasAssocLabel = el.id && document.querySelector(`label[for="${CSS.escape(el.id)}"]`);
        if (!label && !hasAriaLabelledBy && !hasAssocLabel && !el.closest("label") && !el.querySelector("img[alt], svg[aria-label], title") && unlabeled.length < 5) {
          unlabeled.push(el.outerHTML.slice(0, 90));
        }
        if ((el.tagName === "BUTTON" || el.getAttribute("role") === "button" || (el.tagName === "A" && /btn|button|cta/i.test(el.className || ""))) &&
            r.top >= 0 && r.bottom <= expH && aboveFoldCtas.length < 6) {
          const bg = effectiveBg(el);
          const cr = contrastRatio(parseRgba(st.color), bg);
          aboveFoldCtas.push({ text: label.slice(0, 35), box: { y: Math.round(r.y), w, h }, contrast: Number(cr.toFixed(2)) });
        }
      }

      // WCAG 2.2 AA contrast audit on visible text leaf nodes
      const lowContrast = [];
      const textCandidates = document.querySelectorAll("h1, h2, h3, h4, p, span, a, button, label, li, th, td");
      let checkedText = 0;
      for (const el of textCandidates) {
        if (checkedText >= 180 || lowContrast.length >= 6) break;
        if (el.children.length > 2) continue;
        const txt = (el.innerText || "").trim();
        if (!txt || txt.length < 2) continue;
        const st = getComputedStyle(el), r = el.getBoundingClientRect();
        if (st.display === "none" || st.visibility === "hidden" || parseFloat(st.opacity) < 0.2 || r.width === 0 || r.height === 0) continue;
        checkedText++;
        const fsPx = parseFloat(st.fontSize) || 16;
        const fw = parseInt(st.fontWeight, 10) || 400;
        const isLarge = fsPx >= 24 || (fsPx >= 18.66 && fw >= 700);
        const minRatio = isLarge ? 3.0 : 4.5;
        const bg = effectiveBg(el);
        const cr = contrastRatio(parseRgba(st.color), bg);
        if (cr < minRatio) {
          lowContrast.push({ el: shortId(el), text: txt.slice(0, 32), ratio: Number(cr.toFixed(2)), required: minRatio, fontPx: Math.round(fsPx) });
        }
        if (st.overflowX === "hidden" && st.textOverflow !== "ellipsis" && el.scrollWidth > el.clientWidth + 4 && clippedTexts.length < 4) {
          clippedTexts.push({ el: shortId(el), text: txt.slice(0, 30), scrollW: el.scrollWidth, clientW: el.clientWidth });
        }
      }

      // Landmarks, lang & heading hierarchy
      const headings = Array.from(document.querySelectorAll("h1, h2, h3, h4, h5, h6")).filter((h) => {
        const r = h.getBoundingClientRect();
        return r.width > 0 && r.height > 0;
      });
      const headingLevels = headings.map((h) => parseInt(h.tagName.slice(1), 10));
      let headingSkip = null;
      for (let i = 1; i < headingLevels.length; i++) {
        if (headingLevels[i] > headingLevels[i - 1] + 1) {
          headingSkip = `h${headingLevels[i - 1]} -> h${headingLevels[i]}`;
          break;
        }
      }
      const typeScale = {};
      for (const tag of ["h1", "h2", "h3", "p"]) {
        const node = document.querySelector(tag);
        if (node) {
          const cs = getComputedStyle(node);
          typeScale[tag] = `${cs.fontWeight} ${cs.fontSize}/${cs.lineHeight}`;
        }
      }

      const brokenImages = [];
      for (const img of document.querySelectorAll("img")) {
        if (!img.complete || img.naturalWidth === 0) brokenImages.push((img.currentSrc || img.src || "").slice(0, 90));
      }

      let inspected = null;
      const target = sel ? document.querySelector(sel) : (document.querySelector("h1, [class*='hero'], main button, button") || document.body);
      if (target) {
        const cs = getComputedStyle(target), tr = target.getBoundingClientRect();
        inspected = {
          selector: sel || shortId(target),
          box: { x: Math.round(tr.x), y: Math.round(tr.y), w: Math.round(tr.width), h: Math.round(tr.height) },
          font: `${cs.fontWeight} ${cs.fontSize}/${cs.lineHeight}`,
          color: cs.color,
          bg: cs.backgroundColor,
          pad: cs.padding,
          gap: cs.gap,
          radius: cs.borderRadius
        };
      }

      return {
        title: document.title,
        htmlLang: document.documentElement.getAttribute("lang") || null,
        landmarks: ["header", "nav", "main", "footer"].filter((t) => Boolean(document.querySelector(`${t}, [role='${t === "header" ? "banner" : (t === "footer" ? "contentinfo" : t)}']`))),
        h1Count: headingLevels.filter((x) => x === 1).length,
        headingSkip,
        typeScale,
        horizontalOverflowPx: Math.max(0, Math.round(docW - vw)),
        overflowCulprits,
        clippedTexts,
        lowContrastWcagAA: lowContrast,
        wcagTargetUnder24px: wcagTargetViolations,
        smallTapTargetsMobile: smallTapTargets,
        aboveFoldCtas,
        brokenImages: brokenImages.slice(0, 5),
        unlabeledControls: unlabeled,
        inspected
      };
    }, { isMob: prof.isMobile, sel: selector, expW: prof.viewport.width, expH: prof.viewport.height });

    const patches32 = Math.ceil(prof.viewport.width / 32) * Math.ceil(prof.viewport.height / 32);
    report.viewports[prof.name] = Object.assign({
      screenshot: shotPath,
      screenshotKB: Math.round(fs.statSync(shotPath).size / 1024),
      patches32x32: patches32,
      consoleErrors: consoleErrors.slice(0, 5),
      httpErrors: httpErrors.slice(0, 5)
    }, audit);
    await ctx.close();
  }));

  await browser.close();
  process.stdout.write(JSON.stringify(report, null, 2) + "\n");
})().catch((err) => {
  process.stderr.write("cx-ui error: " + (err && err.message ? err.message : String(err)) + "\n");
  process.exit(1);
});
