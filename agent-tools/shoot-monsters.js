#!/usr/bin/env node
// Screenshots poses from a built viewer (build-monster-viewer.js), four monsters at a time.
//   node shoot-monsters.js <viewer-dir> <out-dir> <monster[,monster]> [Clip,Clip]
// These are WebGL previews, not the in-engine captures CLAUDE.md requires before a merge.
const fs = require('fs'), path = require('path');
const { HERE, serve, launch, run } = require('./lib');
run(async () => {
  const [dir, out, monsters, clips = 'Idle,CombatIdle,Attack,DoubleCombo,HitReaction,Dead'] = process.argv.slice(2);
  if (!monsters) throw new Error('usage: node shoot-monsters.js <viewer-dir> <out-dir> <monster[,monster]> [Clip,Clip]');
  fs.mkdirSync(out, { recursive: true });
  const srv = await serve({ '/': path.resolve(dir) }), browser = await launch(), queue = monsters.split(',');
  let bad = 0;
  const work = async () => {
    for (let k; (k = queue.shift());) {
      const page = await browser.newPage({ viewport: { width: 700, height: 800 } });
      page.on('pageerror', e => { bad++; console.error(k + ': ' + e.message); });
      await page.route('https://cdn.jsdelivr.net/npm/three@0.147.0/**', r => r.fulfill({ path: path.join(HERE, 'node_modules/three', r.request().url().split('0.147.0/')[1]) }));
      await page.goto(srv.url + '/');
      await page.click(`[data-k="${k}"]`);
      await page.waitForFunction(() => document.getElementById('load').textContent === '', null, { timeout: 50000 });
      for (const c of clips.split(',')) {
        await page.click(`[data-c="${c}"]`); await page.waitForTimeout(900);
        await page.locator('#stage').screenshot({ path: path.join(out, k + '-' + c + '.png') });
      }
      await page.close();
    }
  };
  try { await Promise.all([work(), work(), work(), work()]); } finally { await browser.close(); srv.close(); }
  if (bad) throw new Error(bad + ' page errors');
});
