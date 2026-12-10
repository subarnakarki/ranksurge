// CI smoke test: loads the built client in headless Chrome, runs a short benchmark,
// and fails on any page error or if the battle never renders a cut-in.
// Frame rates here are meaningless (software GPU); real numbers come from phones.
import { chromium } from 'playwright-core';
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
import path from 'node:path';

const viteBin = path.join(path.dirname(createRequire(import.meta.url).resolve('vite/package.json')), 'bin/vite.js');

const chrome = process.env.CHROME_PATH || '/usr/bin/google-chrome';
// Run vite directly (not through npx) so killing the server really stops it.
const server = spawn(process.execPath, [viteBin, 'preview', '--port', '4173', '--strictPort'], { stdio: 'inherit' });
await new Promise((r) => setTimeout(r, 3000));
const browser = await chromium.launch({ executablePath: chrome, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const errors = [];
let bench = null;
try {
  const page = await browser.newPage({ viewport: { width: 405, height: 720 } });
  page.on('pageerror', (e) => errors.push(e.message));
  page.on('console', (m) => { if (m.text().startsWith('[bench]')) bench = JSON.parse(m.text().slice(8)); });
  await page.goto('http://localhost:4173/?bench=1&secs=15');
  await page.waitForFunction(() => window.localStorage.getItem('ranksurge.lastBench'), null, { timeout: 60000 });
} finally {
  await browser.close();
  server.kill();
}
console.log('bench', bench);
if (errors.length) { console.error('Page errors:', errors); process.exit(1); }
if (!bench || bench.cutIns < 1 || bench.frames < 10) { console.error('Battle did not run'); process.exit(1); }
console.log('Smoke test passed');
