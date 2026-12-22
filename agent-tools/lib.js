// Shared by the Node tools here: a local file server plus a headless Chromium page with three.js loaded.
const http = require('http'), fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const HERE = __dirname, REPO = path.resolve(HERE, '..');
const MODELS = path.join(REPO, 'unity/Assets/Ranksurge/Models');
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.jpg': 'image/jpeg', '.png': 'image/png' };

/** Serves each {prefix: directory} on a free local port. */
function serve(roots) {
  const srv = http.createServer((q, r) => {
    const u = decodeURIComponent(q.url.split('?')[0]);
    if (u === '/blank') { r.setHeader('content-type', 'text/html'); return r.end('<body></body>'); }
    const p = Object.keys(roots).sort((a, b) => b.length - a.length).find(p => u.startsWith(p));
    const f = p && path.join(roots[p], u.slice(p.length) || 'index.html');
    fs.readFile(f || '', (e, b) => {
      if (e) { r.statusCode = 404; return r.end(); }
      r.setHeader('content-type', TYPES[path.extname(f)] || 'application/octet-stream');
      r.end(b);
    });
  });
  return new Promise(ok => srv.listen(0, '127.0.0.1', () => ok({ url: 'http://127.0.0.1:' + srv.address().port, close: () => srv.close() })));
}

const launch = () => chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader'] });

/** Runs fn(page, url) on a page with THREE, FBXLoader, GLTFExporter and BufferGeometryUtils. Absolute paths load from url + '/fs' + path. */
async function withThree(fn) {
  const three = path.join(HERE, 'node_modules/three/');
  if (!fs.existsSync(three)) throw new Error('three is not installed: run "npm install" in agent-tools first');
  const srv = await serve({ '/three/': three, '/fs/': '/' });
  const browser = await launch();
  try {
    const page = await browser.newPage();
    page.on('pageerror', e => console.error('page error:', e.message));
    await page.goto(srv.url + '/blank');
    for (const s of ['build/three.min.js', 'examples/js/libs/fflate.min.js', 'examples/js/curves/NURBSUtils.js', 'examples/js/curves/NURBSCurve.js',
      'examples/js/loaders/FBXLoader.js', 'examples/js/exporters/GLTFExporter.js', 'examples/js/utils/BufferGeometryUtils.js'])
      await page.addScriptTag({ url: srv.url + '/three/' + s });
    return await fn(page, srv.url);
  } finally { await browser.close(); srv.close(); }
}

const run = main => main().catch(e => { console.error(e.message); process.exit(1); });
module.exports = { HERE, REPO, MODELS, serve, launch, withThree, run };
