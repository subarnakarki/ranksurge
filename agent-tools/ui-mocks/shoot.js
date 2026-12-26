#!/usr/bin/env node
// Photographs the built mocks and checks them: console errors, text under 13 px, tap targets under 44 px, text off screen (lists that scroll excepted).
//   node shoot.js <build-dir> <out-dir> [scale]      a file name like Breach+Swap.jpg is the screen after tapping that button
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const AFTER = { ReportRepeat: ['Next fight', 'Damage', 'Previous fight'], Report: ['Damage', 'Healing', 'Shields', 'Effects', 'All', 'Haru', 'Next', 'Back to the report'], Main: ['Bram', 'Turn right', 'Narae', 'Step back', 'Rooftop'], Breach: ['Swap Bram out', 'No healing'], Map: ['Subway Line 9', 'Back to Kaelport', 'Old Market', 'Make this home', 'Back to Kaelport', 'Harbor 7', 'Back to Kaelport', 'Red Spire', 'Normal'], Today: ['Collect all 4'], Hunters: ['Level', 'Not met'], Defeat: ['Bring a healer'], Team: ['Take out Gunho', 'Yuna', 'Narae', 'Undo'], TeamFull: ['Replace Bram'], Gear: ['Wear better gear', 'Wear these', 'Undo', 'Weapon:', 'Take off', 'Back to all gear', 'Next teammate', 'Next teammate', 'Previous teammate', 'Previous teammate', 'Previous teammate'], GearPick: ['Wear', 'Undo'], GearMove: ['Move to Haru'], Item: ['380 gold', 'Off'], Stash: ['Speed', 'Ring', 'rank'], Sell: ['See what goes', 'Back to choices', 'Sell rank B and below', 'Speed', 'Sell 3', 'Undo'], Haru: ['Turn left', 'Zoom', '+1', 'Art'] };
(async () => {
  const [dir, out, scale = 2] = process.argv.slice(2); if (!out) throw new Error('usage: node shoot.js <build-dir> <out-dir> [scale]');
  fs.mkdirSync(out, { recursive: true }); const b = await chromium.launch(); const c = await b.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: +scale });
  await Promise.all(fs.readdirSync(dir).filter(f => f.endsWith('.dc.html')).map(async f => {
    const p = await c.newPage(), name = f.replace('.dc.html', ''); p.on('requestfailed', r => /%7B%7B|\{\{/.test(r.url()) || console.log(name, 'missing', r.url())); p.on('console', m => m.type() === 'error' && !/ERR_FILE_NOT_FOUND/.test(m.text()) && console.log(name, m.text())); p.on('pageerror', e => console.log(name, e.message));
    await p.goto('file://' + path.resolve(dir, f)); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(300);
    const shot = n => p.screenshot({ path: `${out}/${n}.jpg`, type: 'jpeg', quality: 86 }); await shot(name);
    const bad = await p.evaluate(() => { const r = []; for (const e of document.querySelectorAll('x-dc *')) { const own = [...e.childNodes].some(n => n.nodeType === 3 && n.data.trim()), q = e.getBoundingClientRect(), t = e.textContent.trim().slice(0, 30);
      if (own && parseFloat(getComputedStyle(e).fontSize) < 13) r.push('small text: ' + t); if (/^(A|BUTTON)$/.test(e.tagName) && (q.height < 44 || q.width < 44)) r.push(`small target ${q.width | 0}x${q.height | 0}: ` + t);
      if (own && (q.right > 391 || q.left < -1 || q.bottom > 845 && ![...function*(n) { while (n = n.parentElement) yield n; }(e)].some(n => n.style.overflowY === 'auto'))) r.push('off screen: ' + t); } return r; });
    bad.forEach(x => console.log(name, x));
    for (const t of AFTER[name] || []) { await p.getByRole('button', { name: t }).first().click({ timeout: 3000 }).catch(() => console.log(name, 'no button: ' + t)); await shot(`${name}+${t.replace(/ /g, '')}`); }
  })); await b.close();
})();
