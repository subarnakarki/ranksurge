#!/usr/bin/env node
// Draws what Program.cs wrote as pictures, and says which words don't fit their place.
//   node draw.js <out-dir> [folder with front-<hunter>.webp from hunter-shots.js] [scale, 1 = 1080 wide]
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const paint = async ({ d, imgs, who, scale }) => {
  let cv = document.createElement('canvas'); cv.width = 1080 * scale; cv.height = Math.round(d.h * scale); let g = cv.getContext('2d'); g.scale(scale, scale); const notes = [];
  const load = async u => { const i = new Image(); i.src = u; await i.decode(); return i; }; const got = {}; for (const [k, u] of Object.entries(imgs)) got[k] = await load(u);
  if (d.body) { const all = d.body.who;
    if (d.body.back && got[d.body.back]) { // About as CameraBackdrop hangs it: the painted floor starts just above the farthest feet.
      const b = got[d.body.back], want = Math.min(d.h, ...all.map(w => w.feet)) - d.h * 0.025; let k = Math.max(1080 / b.width, d.h / b.height), k0 = k, y = 0;
      for (; k <= k0 * 1.5; k *= 1.01) { y = want - d.body.floor * b.height * k; if (y <= 0 && y + b.height * k >= d.h * 0.85) break; } y = Math.min(0, Math.max(y, d.h - b.height * k)); g.drawImage(b, (1080 - b.width * k) / 2, y, b.width * k, b.height * k); }
    for (const w of all) { if (w.pic && got[w.pic]) { const p = got[w.pic], k = (w.feet - w.head) / p.height; g.drawImage(p, w.x - p.width * k / 2, w.head, p.width * k, p.height * k); continue; } if (!who[w.who]) continue; const p = await load(who[w.who]), k = (w.feet - w.head) / 1.9 * 3 / p.height; /* hunter-shots.js: a 3 m frame, a 1.9 m hunter, feet 5% up */ g.drawImage(p, w.x - p.width * k / 2, w.feet - p.height * k * 0.95, p.width * k, p.height * k); } }
  const tints = {}; const tint = (i, key, col) => { const id = key + col; if (tints[id]) return tints[id]; const c = new OffscreenCanvas(i.width, i.height), x = c.getContext('2d'); const solid = col.replace(/,[^,]*\)$/, ',1)'); x.drawImage(i, 0, 0); if (solid !== 'rgba(255,255,255,1)') { x.globalCompositeOperation = 'multiply'; x.fillStyle = solid; x.fillRect(0, 0, i.width, i.height); x.globalCompositeOperation = 'destination-in'; x.drawImage(i, 0, 0); } return tints[id] = c; };
  const alpha = c => +c.match(/([\d.]+)\)$/)[1];
  const picture = (i, col, dx, dy) => { const src = tint(got[i.src], i.src, col), [u, v, w, h] = i.uv; g.globalAlpha = alpha(col); g.save(); g.translate(dx, dy);
    if (i.fill !== undefined && i.fill < 1) { g.beginPath(); if (i.round) { g.moveTo(i.x + i.w / 2, i.y + i.h / 2); g.arc(i.x + i.w / 2, i.y + i.h / 2, i.w, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2 * i.fill); } else g.rect(i.x, i.y, i.w * i.fill, i.h); g.clip(); }
    if (i.flip) { g.translate(2 * i.x + i.w, 0); g.scale(-1, 1); }
    if (i.over) { g.translate(0, 2 * i.y + i.h); g.scale(1, -1); }
    if (i.cut) { let [l, t, r, b] = i.cut.map(x => x * i.k); const kx = Math.min(1, i.w / (l + r)), ky = Math.min(1, i.h / (t + b)); l *= kx; r *= kx; t *= ky; b *= ky; const [cl, ct, cr, cb] = i.cut, X = [0, l, i.w - r, i.w], Y = [0, t, i.h - b, i.h], U = [0, cl, w - cr, w], V = [0, ct, h - cb, h];
      for (let a = 0; a < 3; a++) for (let c = 0; c < 3; c++) if (X[a + 1] - X[a] > 0.01 && Y[c + 1] - Y[c] > 0.01 && U[a + 1] > U[a] && V[c + 1] > V[c]) g.drawImage(src, u + U[a], v + V[c], U[a + 1] - U[a], V[c + 1] - V[c], i.x + X[a], i.y + Y[c], X[a + 1] - X[a] + (a < 2 ? 0.4 : 0), Y[c + 1] - Y[c] + (c < 2 ? 0.4 : 0)); }
    else g.drawImage(src, u, v, w, h, i.x, i.y, i.w, i.h); g.restore(); g.globalAlpha = 1; };
  // Text the way Unity's old Text lays it out: words wrap at the width, best fit takes the largest size that fits.
  const runs = (text, col, size) => { const out = []; const st = [{ col, k: 1 }]; for (const p of text.split(/(<\/?(?:color|size|b|i)(?:=[^>]*)?>)/)) { const m = p.match(/^<(\/?)(\w+)(?:=([^>]*))?>$/); if (!m) { if (p) out.push({ ...st[st.length - 1], text: p }); } else if (m[1]) st.pop(); else st.push({ ...st[st.length - 1], ...(m[2] === 'color' ? { col: m[3].replace(/"/g, '') } : m[2] === 'size' ? { px: +m[3] } : {}) }); } return out; };
  const lay = (i, size) => { const lines = [[]]; let x = 0; const f = s => { g.font = `${s}px "${i.font}"`; }; for (const r of runs(i.text, i.col, size)) for (const w of r.text.split(/(\n| )/)) { if (w === '') continue; if (w === '\n') { lines.push([]); x = 0; continue; } const px = r.px || size; f(px); const wd = g.measureText(w).width; if (i.wrap && w !== ' ' && x > 0 && x + wd > i.w + 0.5) { const L = lines[lines.length - 1]; while (L.length && L[L.length - 1].w === ' ') x -= L.pop().wd; lines.push([]); x = 0; } if (w === ' ' && x === 0) continue; lines[lines.length - 1].push({ w, wd, col: r.col, px }); x += wd; }
    f(size); const m = g.measureText('X'), up = m.fontBoundingBoxAscent, tall = (up + m.fontBoundingBoxDescent); const wide = lines.map(l => l.reduce((s, e) => s + e.wd, 0)); return { lines, up, step: tall * i.line, tall: tall * i.line * (lines.length - 1) + tall, wide }; };
  const words = i => { let size = i.size, L; if (i.min) { for (size = Math.max(i.min, i.max || i.size); size > i.min; size--) { L = lay(i, size); if (L.tall <= i.h + 0.5 && Math.max(...L.wide) <= i.w + 0.5) break; } } L = lay(i, size); const plain = i.text.replace(/<[^>]*>/g, '').replace(/\n/g, ' / ').slice(0, 60);
    if (Math.max(...L.wide) > i.w + 1 && i.w > 0) notes.push(`too wide by ${Math.round(Math.max(...L.wide) - i.w)}: "${plain}"`); else if (L.tall > i.h + 6 + (i.over ? size * 0.35 : 0)) notes.push(`too tall by ${Math.round(L.tall - i.h)} at ${size}px: "${plain}"`); if (size * i.s < 26) notes.push(`small, ${Math.round(size * i.s)}px: "${plain}"`);
    const row = Math.floor(i.al / 3), side = i.al % 3, y0 = row === 0 ? 0 : row === 1 ? (i.h - L.tall) / 2 : i.h - L.tall; const go = (dx, dy, one) => { g.save(); g.translate(i.x + dx, i.y + dy); g.scale(i.s, i.s); L.lines.forEach((l, n) => { let x = side === 0 ? 0 : side === 1 ? (i.w - L.wide[n]) / 2 : i.w - L.wide[n]; for (const e of l) { g.font = `${e.px}px "${i.font}"`; g.fillStyle = one || e.col; g.fillText(e.w, x, y0 + L.up + n * L.step); x += e.wd; } }); g.restore(); };
    for (const f of i.fx) for (const [a, b] of f.line ? [[1, 1], [1, -1], [-1, 1], [-1, -1]] : [[1, 1]]) go(f.dx * a, f.dy * b, f.c); go(0, 0); };
  const under = [];
  for (const i of d.items) {
    if (i.t === 'mask') { under.push([g, i.by]); const c = document.createElement('canvas'); c.width = cv.width; c.height = cv.height; g = c.getContext('2d'); g.scale(scale, scale); continue; }
    if (i.t === 'unmask') { const [back, by] = under.pop(); g.globalCompositeOperation = 'destination-in'; const c = document.createElement('canvas'), top = g; c.width = cv.width; c.height = cv.height; g = c.getContext('2d'); g.scale(scale, scale); picture(by, by.col, 0, 0); top.setTransform(1, 0, 0, 1, 0, 0); top.drawImage(c, 0, 0); back.save(); back.setTransform(1, 0, 0, 1, 0, 0); back.drawImage(top.canvas, 0, 0); back.restore(); g = back; continue; }
    g.save(); if (i.clip) { g.beginPath(); g.rect(i.clip[0], i.clip[1], i.clip[2] - i.clip[0], i.clip[3] - i.clip[1]); g.clip(); } if (i.t === 'rect') { g.fillStyle = i.col; g.fillRect(i.x, i.y, i.w, i.h); } else if (i.t === 'img') { for (const f of i.fx) picture(i, f.c, f.dx, f.dy); picture(i, i.col, 0, 0); } else words(i); g.restore(); }
  return { url: cv.toDataURL('image/jpeg', 0.92), notes };
};
(async () => {
  const [dir, bodies, scale = 1] = process.argv.slice(2); if (!dir) throw new Error('usage: node draw.js <out-dir> [pictures of hunters] [scale]');
  const b = await chromium.launch(), page = await b.newPage(); const mime = f => /\.png$/.test(f) ? 'image/png' : /\.webp$/.test(f) ? 'image/webp' : /\.ttf$/.test(f) ? 'font/ttf' : 'image/jpeg', url = f => `data:${mime(f)};base64,${fs.readFileSync(f).toString('base64')}`; let fonts = false;
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.json'))) {
    const d = JSON.parse(fs.readFileSync(path.join(dir, f))), name = f.replace('.json', '');
    if (!fonts) { await page.evaluate(async list => { for (const [n, u] of list) { const x = new FontFace(n, `url(${u})`); await x.load(); document.fonts.add(x); } }, fs.readdirSync(d.fonts).filter(x => x.endsWith('.ttf')).map(x => [x.replace('.ttf', ''), url(path.join(d.fonts, x))])); fonts = true; }
    const imgs = {}; for (const i of d.items) if (i.src) imgs[i.src] ||= url(i.src); if (d.body?.back) imgs[d.body.back] = url(d.body.back); for (const w of d.body?.who || []) if (w.pic) imgs[w.pic] = url(w.pic);
    for (const i of d.items) if (i.by?.src) imgs[i.by.src] ||= url(i.by.src);
    const who = {}; for (const w of (d.body?.who || []).filter(w => !w.pic)) { const f = bodies && [w.who, w.who + '-d'].map(k => path.join(bodies, `front-${k}.webp`)).find(fs.existsSync); if (f) who[w.who] = url(f); else console.log(`${name}: no picture of ${w.who}`); }
    const r = await page.evaluate(paint, { d, imgs, who, scale: +scale });
    fs.writeFileSync(path.join(dir, name + '.jpg'), Buffer.from(r.url.split(',')[1], 'base64')); for (const n of new Set(r.notes)) console.log(`${name}: ${n}`);
  }
  await b.close();
})();
