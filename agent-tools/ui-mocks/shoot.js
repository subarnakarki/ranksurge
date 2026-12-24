#!/usr/bin/env node
// Photographs the built mocks and checks them: console errors, text under 13 px, tap targets under 44 px, text wider than its box.
//   node shoot.js <build-dir> <out-dir> [scale]      a file name like Breach+Swap.jpg is the screen after tapping that button
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const AFTER = { Main: ['Bram', 'Turn right', 'Narae', 'Step back', 'Rooftop'], Breach: ['Bring Narae', 'No healing'], Map: ['Subway Line 9', 'Back to Kaelport', 'Old Market', 'Make this home', 'Back to Kaelport', 'Harbor 7', 'Back to Kaelport', 'Red Spire', 'Normal'], Today: ['Light all 4'], Hunters: ['Not met'], Haru: ['Turn left', 'Zoom', '+1', 'Art'] };
(async () => {
  const [dir, out, scale = 2] = process.argv.slice(2); if (!out) throw new Error('usage: node shoot.js <build-dir> <out-dir> [scale]');
  fs.mkdirSync(out, { recursive: true }); const b = await chromium.launch(); const c = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: +scale });
  await Promise.all(fs.readdirSync(dir).filter(f => f.endsWith('.dc.html')).map(async f => {
    const p = await c.newPage(), name = f.replace('.dc.html', ''); p.on('requestfailed', r => /%7B%7B|\{\{/.test(r.url()) || console.log(name, 'missing', r.url())); p.on('console', m => m.type() === 'error' && !/ERR_FILE_NOT_FOUND/.test(m.text()) && console.log(name, m.text())); p.on('pageerror', e => console.log(name, e.message));
    await p.goto('file://' + path.resolve(dir, f)); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(300);
    const shot = n => p.screenshot({ path: `${out}/${n}.jpg`, type: 'jpeg', quality: 86 }); await shot(name);
    const bad = await p.evaluate(() => { const r = []; for (const e of document.querySelectorAll('x-dc *')) { const own = [...e.childNodes].some(n => n.nodeType === 3 && n.data.trim()), q = e.getBoundingClientRect(), t = e.textContent.trim().slice(0, 30);
      if (own && parseFloat(getComputedStyle(e).fontSize) < 13) r.push('small text: ' + t); if (/^(A|BUTTON)$/.test(e.tagName) && (q.height < 44 || q.width < 44)) r.push(`small target ${q.width | 0}x${q.height | 0}: ` + t);
      if (own && (q.right > 391 || q.left < -1 || q.bottom > 845)) r.push('off screen: ' + t); } return r; });
    bad.forEach(x => console.log(name, x));
    for (const t of AFTER[name] || []) { await p.getByRole('button', { name: t }).first().click({ timeout: 3000 }); await shot(`${name}+${t.replace(/ /g, '')}`); }
  })); await b.close();
})();
