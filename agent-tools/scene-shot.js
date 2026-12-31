#!/usr/bin/env node
// Draws the lines of an illustrated story scene the way CutsceneScreen stages them: the district's backdrop, the monster on it, the two portraits, the subtitle box and the black bars.
//   node scene-shot.js <scene> <out.jpg> [--kai kai-d] [--cols 4]      scene: prologue, or open- or end- and the district, such as open-old-market or end-hollow-sun
// Numbers come from Game/CutsceneScreen.cs, SubtitleBox.cs and ArenaField.cs (StoryCamPos and below); keep them in step. Particles, flashes and the sky that is drawn in code are left out. Previews, not in-engine screenshots.
const fs = require('fs'), path = require('path'), { withThree, run, REPO } = require('./lib'), { monsterItem } = require('./game-items');
const read = f => fs.readFileSync(path.join(REPO, 'unity/Assets/Ranksurge/Scripts', f), 'utf8'), ART = path.join(REPO, 'unity/Assets/Resources/Art/');
run(async () => {
  const args = process.argv.slice(2), opt = (n, d) => { const i = args.indexOf(n); return i < 0 ? d : args.splice(i, 2)[1]; }, kai = opt('--kai', 'kai'), cols = +opt('--cols', 4), [scene, out] = args;
  if (!out) throw new Error('usage: node scene-shot.js <scene> <out.jpg> [--kai kai-d] [--cols 4]');
  const story = read('Core/Story.cs'), art = read('Game/Art.cs'), field = read('Game/ArenaField.cs');
  const id = { 'prologue': 'PrologueId', 'open-old-market': 'OpeningId(0)', 'end-old-market': 'EndingId(0)', 'open-harbor-7': 'OpeningId(1)', 'end-harbor-7': 'EndingId(1)', ...Object.fromEntries(['subway-9', 'skyline', 'red-spire', 'rift-core', 'hollow-sun'].flatMap((d, n) => [['open-' + d, `OpeningId(${n + 2})`], ['end-' + d, `EndingId(${n + 2})`]])) }[scene]; if (!id) throw new Error('unknown scene ' + scene);
  const body = story.split('id = ' + id)[1].split('}},')[0], speaker = s => { const m = story.match(new RegExp('id = "' + s + '", name = "([^"]+)", hex = "(#\\w{6})"')); return m ? { name: m[1], hex: m[2] } : { name: s, hex: '#F5C451' }; };
  const lines = [...body.matchAll(/^\s*([SB])\((.*)\),?\s*$/gm)].map(([, k, a]) => { const v = [...a.matchAll(/"((?:[^"\\]|\\.)*)"|null/g)].map(m => m[1]);
    return k === 'B' ? { boss: v[1], text: v[2], left: 'kai', right: 'm:' + v[0], bg: 'arena', cam: 'push', fx: '', show: v[0] } : { speaker: v[0], text: v[1], left: v[2], right: v[3], bg: v[4] || 'arena', cam: v[5] || 'still', fx: v[6] || '', show: v[7] }; });
  const vec = n => field.match(new RegExp(n + ' = new Vector3\\((-?[\\d.]+)f?, (-?[\\d.]+)f?, (-?[\\d.]+)f?\\)')).slice(1).map(Number);
  const stage = (scene.replace(/^(open|end)-|^prologue$/, '') || 'old-market') + '-' + (scene.startsWith('end') ? 4 : 1), floor = +art.match(new RegExp('"' + stage + '"\\] = (0\\.\\d+)f'))[1];
  const cutin = p => ART + (p === 'kai' ? kai : p.startsWith('m:') ? p.slice(2) + '-boss' : p) + '-cutin.png', model = s => fs.existsSync(monsterItem('boss-' + s).fbx) ? 'boss-' + s : s;
  const data = { cols, floor, stage: ART + 'Backdrops/backdrop-' + stage + '.jpg', cam: vec('StoryCamPos'), look: vec('StoryCamLook'), feet: [0, 0, 10.6],
    lines: lines.map(l => ({ ...l, item: l.show && monsterItem(model(l.show)), l: l.left && cutin(l.left), r: l.right && cutin(l.right), who: l.boss ? { name: l.boss, hex: '#F87171' } : speaker(l.speaker), talk: l.boss ? 2 : l.speaker === l.left ? 1 : l.speaker === l.right ? 2 : 0 })) };
  for (const l of data.lines) for (const f of [l.l, l.r]) if (f && !fs.existsSync(f)) throw new Error('missing ' + f);
  const url = await withThree(async (page, base) => { await page.addScriptTag({ path: path.join(__dirname, 'game-look.js') });
    return page.evaluate(async ({ d, base, fonts }) => {
      for (const [n, f] of Object.entries(fonts)) document.fonts.add(await new FontFace(n, `url("${base}/fs${f}")`).load());
      const W = 1080, H = 2340, Z = .5, sheet = document.createElement('canvas'), n = d.lines.length; sheet.width = d.cols * (W * Z + 12); sheet.height = Math.ceil(n / d.cols) * (H * Z + 12); const S = sheet.getContext('2d'); S.fillStyle = '#333'; S.fillRect(0, 0, sheet.width, sheet.height);
      const img = f => new THREE.ImageLoader().loadAsync(base + '/fs' + f), bg = await img(d.stage), V = ([x, y, z]) => new THREE.Vector3(x, y, -z), feet = V(d.feet);
      for (let i = 0; i < n; i++) { const l = d.lines[i], c = document.createElement('canvas'); c.width = W; c.height = H; const g = c.getContext('2d'); g.fillStyle = '#07060D'; g.fillRect(0, 0, W, H);
        if (l.bg === 'arena') {
          // PoseCamera in the middle of the move, CameraBackdrop.Place with ShakeRoom and Closer
          const near = l.cam === 'push' || l.cam === 'rise' ? 1.06 : 1.025, cam = new THREE.PerspectiveCamera(2 * Math.atan(Math.tan(21.5 * Math.PI / 180) * H / W) * 180 / Math.PI, W / H, .1, 300), p0 = V(d.cam);
          cam.position.copy(feet).add(p0.clone().sub(feet).divideScalar(near)); cam.lookAt(cam.position.clone().add(V(d.look).sub(p0))); cam.updateMatrixWorld(true);
          const px = p => { const q = p.clone().project(cam); return [(q.x / 2 + .5) * W, (.5 - q.y / 2) * H]; }, target = 1 - px(feet)[1] / H + .025, below = 1 - d.floor;
          let h = Math.max(1, W / H / (bg.width / bg.height), Math.min((target - .15) / below, 1.5)), bottom = Math.min(Math.max((1 - h) / 2, target - h * below, 1 - h), .15); const line = bottom + h * below; h *= 1.03 * near; bottom = line - h * below;
          const bh = h * H, bw = bh * bg.width / bg.height, by = H - bottom * H - bh; g.drawImage(bg, (W - bw) / 2, by, bw, bh);
          if (bottom > 0) { g.save(); g.translate(0, 2 * (by + bh)); g.scale(1, -1); g.drawImage(bg, (W - bw) / 2, by, bw, bh); g.restore(); }
          if (l.item) { const o = await gameActor({ it: l.item, base, clip: 'CombatIdle', at: .5, height: 5.3, rim: 0 }), sc = new THREE.Scene(); sc.add(o.turn); o.turn.position.copy(feet); const [x, y] = px(feet), s = 260;
            g.save(); g.translate(x, y); g.scale(1, .3); const q = g.createRadialGradient(0, 0, 0, 0, 0, s); q.addColorStop(0, 'rgba(0,0,0,.8)'); q.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = q; g.fillRect(-s, -s, 2 * s, 2 * s); g.restore();
            const r = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true }); r.setSize(W, H); r.render(sc, cam); g.drawImage(r.domElement, 0, 0); r.dispose(); r.forceContextLoss(); } }
        g.fillStyle = '#000'; g.fillRect(0, 0, W, 170); g.fillRect(0, H - 300, W, 300);
        if (/dark/.test(l.fx)) { g.fillStyle = 'rgba(0,0,0,.3)'; g.fillRect(0, 0, W, H); }
        for (const [f, x, flip, on] of [[l.l, 260, 1, l.talk === 1], [l.r, W - 260, -1, l.talk === 2]]) if (f) { const m = await img(f), k = Math.min(640 / m.width, 900 / m.height) * (on ? 1.04 : 1);
          const t = document.createElement('canvas'); t.width = m.width; t.height = m.height; const u = t.getContext('2d'); u.drawImage(m, 0, 0); if (!on) { u.globalCompositeOperation = 'source-atop'; u.fillStyle = 'rgba(0,0,0,.45)'; u.fillRect(0, 0, m.width, m.height); }
          g.save(); g.translate(x, H - 520); g.scale(flip, 1); g.drawImage(t, -m.width * k / 2, -m.height * k, m.width * k, m.height * k); g.restore(); }
        const bx = 40, by = H - 456 - 250; g.fillStyle = 'rgba(11,9,18,.95)'; g.beginPath(); g.roundRect(bx, by, 1000, 250, 14); g.fill();
        g.fillStyle = l.who.hex; g.beginPath(); g.roundRect(bx + 32, by - 34, 380, 68, 10); g.fill(); g.fillStyle = '#0B0912'; g.textAlign = 'center'; let size = 48; do { g.font = size + 'px head'; size--; } while (g.measureText(l.who.name).width > 334); g.textBaseline = 'middle'; g.fillText(l.who.name, bx + 222, by + 2);
        g.textAlign = 'left'; g.textBaseline = 'top'; g.fillStyle = '#F5F0E8'; g.font = '40px words'; let row = '', y = by + 50; for (const w of l.text.split(' ')) { if (g.measureText(row + w).width > 928) { g.fillText(row, bx + 36, y); y += 54; row = ''; } row += w + ' '; } g.fillText(row, bx + 36, y);
        g.fillStyle = 'rgba(35,31,49,.95)'; g.beginPath(); g.roundRect(W - 224, 40, 200, 70, 14); g.fill(); g.fillStyle = '#F5F0E8'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.font = '40px words'; g.fillText('Skip', W - 124, 76);
        S.drawImage(c, (i % d.cols) * (W * Z + 12) + 6, Math.floor(i / d.cols) * (H * Z + 12) + 6, W * Z, H * Z); }
      return sheet.toDataURL('image/jpeg', .86);
    }, { d: data, base, fonts: { head: path.join(REPO, 'unity/Assets/Resources/Fonts/BigShoulders-Bold.ttf'), words: path.join(REPO, 'unity/Assets/Resources/Fonts/NunitoSans-SemiBold.ttf') } }); });
  fs.writeFileSync(out, Buffer.from(url.split(',')[1], 'base64')); console.log(out, lines.length + ' lines');
});
