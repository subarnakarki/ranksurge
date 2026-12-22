#!/usr/bin/env node
// Film strips from a built viewer (build-monster-viewer.js), effects included, at exact times: the page's clock is driven by hand,
// so a slow machine gives the same pictures.   node viewer-strip.js <viewer-dir> <out-dir> <monster[,monster]> <Clip> <seconds[,seconds]>
// Writes <monster>-<Clip>.jpg, one strip each. Like shoot-monsters.js these are WebGL previews, not in-engine captures.
const fs = require('fs'), path = require('path');
const { HERE, serve, launch, run } = require('./lib');
run(async () => {
  const [dir, out, monsters, clip, times] = process.argv.slice(2);
  if (!times) throw new Error('usage: node viewer-strip.js <viewer-dir> <out-dir> <monster[,monster]> <Clip> <seconds[,seconds]>');
  fs.mkdirSync(out, { recursive: true });
  const srv = await serve({ '/': path.resolve(dir) }), browser = await launch(), queue = monsters.split(',');
  let bad = 0;
  const work = async () => {
    for (let k; (k = queue.shift());) {
      const page = await browser.newPage({ viewport: { width: 460, height: 640 } });
      page.on('pageerror', e => { bad++; console.error(k + ': ' + e.message); });
      await page.addInitScript(() => {
        let now = 0, calls = []; performance.now = () => now; window.requestAnimationFrame = f => { calls.push(f); return calls.length };
        window.tick = (ms, n) => { for (let i = 0; i < n; i++) { now += ms; const c = calls; calls = []; c.forEach(f => f(now)); } };
      });
      await page.route('https://cdn.jsdelivr.net/npm/three@0.147.0/**', r => r.fulfill({ path: path.join(HERE, 'node_modules/three', r.request().url().split('0.147.0/')[1]) }));
      await page.goto(srv.url + '/');
      for (const g of await page.$$eval('[data-g]', l => l.map(b => b.dataset.g))) { if (await page.$(`#pick [data-k="${k}"]`)) break; await page.click(`#groups [data-g="${g}"]`); }
      await page.evaluate(k => document.querySelector(`#pick [data-k="${k}"]`).click(), k);
      await page.waitForFunction(() => document.getElementById('load').textContent === '', null, { timeout: 50000, polling: 200 });
      await page.evaluate(c => { tick(33, 2); document.querySelector(`[data-c="${c}"]`).click(); }, clip);
      const shots = []; let t = 0;
      for (const x of times.split(',').map(Number)) {
        await page.evaluate(n => tick(40, n), Math.round((x - t) / .04)); t = x;
        shots.push((await page.screenshot({ clip: { x: 0, y: 0, width: 460, height: 400 } })).toString('base64'));
      }
      await page.close();
      const sheet = await browser.newPage({ viewport: { width: 330 * shots.length, height: 287 } });
      await sheet.setContent('<body style="margin:0;display:flex">' + shots.map(b => `<img width=330 height=287 src="data:image/png;base64,${b}">`).join(''));
      await sheet.screenshot({ path: path.join(out, k + '-' + clip + '.jpg'), type: 'jpeg', quality: 82 });
      await sheet.close();
    }
  };
  try { await Promise.all([work(), work(), work()]); } finally { await browser.close(); srv.close(); }
  if (bad) throw new Error(bad + ' page errors');
});
