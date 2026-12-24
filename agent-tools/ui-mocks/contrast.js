#!/usr/bin/env node
// Finds words in the built mocks that are hard to read against the picture really behind them: under 4.5:1, or 3:1 for 24 px and up. Outlined words are skipped.
//   node contrast.js <build-dir> [Screen,Screen]      build-dir comes from build.py without urls.json; sizes and tap areas are shoot.js's job
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
(async () => {
  if (!process.argv[2]) throw new Error('usage: node contrast.js <build-dir> [Screen,Screen]');
  const dir = path.resolve(process.argv[2]), only = (process.argv[3] || '').split(',').filter(Boolean), files = fs.readdirSync(dir).filter(f => f.endsWith('.dc.html') && (!only.length || only.includes(f.split('.')[0])));
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 390, height: 844 } }); let bad = 0;
  for (const f of files) {
    await p.goto('file://' + path.join(dir, f)); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(300);
    const text = await p.evaluate(() => { const out = [], w = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
      while (w.nextNode()) { const e = w.currentNode.parentElement, t = w.currentNode.data.trim(); if (!t || /^(SCRIPT|STYLE)$/.test(e.tagName)) continue;
        const c = getComputedStyle(e), g = document.createRange(); g.selectNode(w.currentNode); const r = g.getBoundingClientRect(); if (r.width < 2 || parseFloat(c.webkitTextStrokeWidth) || r.top < 0 || r.left < 0 || r.bottom > 844 || r.right > 390) continue;
        let hid = false; for (let n = e; n; n = n.parentElement) if (/auto|scroll/.test(getComputedStyle(n).overflowY)) { const q = n.getBoundingClientRect(); hid = hid || r.bottom > q.bottom || r.top < q.top; }
        if (!hid) out.push({ t: t.slice(0, 34), z: parseFloat(c.fontSize), c: c.color.match(/[\d.]+/g).map(Number), r: [r.left, r.top, r.width, r.height].map(Math.round) }); } return out; });
    await p.addStyleTag({ content: '*{color:transparent!important;text-shadow:none!important}' }); await p.waitForTimeout(60);
    const low = await p.evaluate(async ({ shot, text }) => { const i = new Image(); i.src = 'data:image/png;base64,' + shot; await i.decode(); const k = document.createElement('canvas'); k.width = 390; k.height = 844; const x = k.getContext('2d'); x.drawImage(i, 0, 0);
      const L = c => c.slice(0, 3).map(v => (v /= 255) <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4).reduce((a, v, n) => a + v * [.2126, .7152, .0722][n], 0);
      return text.map(q => { const d = x.getImageData(...q.r).data, l = L(q.c), all = []; for (let n = 0; n < d.length; n += 16) { const m = L([d[n], d[n + 1], d[n + 2]]); all.push((Math.max(l, m) + .05) / (Math.min(l, m) + .05)); }
        const c = all.sort((a, b) => a - b)[Math.floor(all.length * .1)]; return c < (q.z >= 24 ? 3 : 4.5) ? `${q.t}  ${c.toFixed(1)}:1` : ''; }).filter(Boolean); }, { shot: (await p.screenshot()).toString('base64'), text });   // the worst tenth of what is behind the words
    bad += low.length; low.forEach(t => console.log(f.split('.')[0], t));
  }
  console.log(`${files.length} screens, ${bad} hard to read`); await b.close();
})();
