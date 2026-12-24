#!/usr/bin/env node
// Draws moments of a fight the way the battle screen stages them: shipped models at battle size, the game's slots, camera fit and backdrop placement. No HUD.
//   node battle-shot.js <moments.json> <out-dir> [moment ...]      writes <moment>.jpg (780x1688) and <moment>.json (feet and head of everyone on a 390x844 screen)
// moments.json: { "name": { "backdrop": "subway-9-4", "team": [four hunters: front-left, front-right, back-left, back-right], "foes": [biggest first],
//   "pose": { "haru": { "clip": "Attack@1.07", "lunge": "wolf", "gone": false, "mark": "#ff7f45" } }, "fx": [ { "on": "wolf", "kind": "glow|ring|embers|smoke|slash", "color": "#ff6b35", "size": 3 } ] } }
// Numbers come from Core/BattleLayout.cs, Game/Arena.cs and Game/BattleFraming.cs; keep them in step. Effects are stand-ins for the game's particles. Previews, not in-engine screenshots.
const fs = require('fs'), path = require('path'), { withThree, run, REPO } = require('./lib'), { hunterItem, monsterItem } = require('./game-items');
const ALLY = [[-2.6, -1.6], [-1.52, -3.58], [-3.3, 3.9], [-1.19, 1.13]], ADD = [[1.97, -3.53], [1.3, -1.6], [3.06, -1.18], [1.44, 2.11], [2.86, 3.12]], BOSS = [2.4, .4];
// Heights come from the game's own table, so a preview can't show last week's sizes.
const LAYOUT = fs.readFileSync(path.join(REPO, 'unity/Assets/Ranksurge/Scripts/Core/BattleLayout.cs'), 'utf8'), num = n => +LAYOUT.match(new RegExp(n + ' = ([\\d.]+)f'))[1];
const scales = n => Object.fromEntries([...LAYOUT.match(new RegExp(n + ' = new[^;]*?\\};', 's'))[0].matchAll(/\["(\w+)"\] = ([\d.]+)f/g)].map(m => [m[1], +m[2]])), MINIONS = scales('MinionScale'), BOSSES = scales('BossScale');
const heightOf = id => id.startsWith('boss-') ? num('BossHeight') * (BOSSES[id.slice(5)] || 1) : num('EnemyHeight') * (MINIONS[id === 'hive-soldier' ? 'ant' : id] || 1);
run(async () => {
  const [file, out, ...only] = process.argv.slice(2); if (!out) throw new Error('usage: node battle-shot.js <moments.json> <out-dir> [moment ...]');
  const all = JSON.parse(fs.readFileSync(file, 'utf8')); fs.mkdirSync(out, { recursive: true });
  const floors = Object.fromEntries([...fs.readFileSync(path.join(REPO, 'unity/Assets/Ranksurge/Scripts/Game/Art.cs'), 'utf8').matchAll(/\["([\w-]+)"\] = (0?\.\d+)f/g)].map(m => [m[1], +m[2]]));
  for (const name of only.length ? only : Object.keys(all)) {
    const m = all[name], units = [...m.team.map((a, i) => ({ id: a.split(':')[0], ally: true, height: 3.9 * (i > 1 ? .9 : 1), home: ALLY[i], it: hunterItem(a) })), ...m.foes.map(id => ({ id, height: heightOf(id), it: monsterItem(id) }))];
    units.forEach(u => Object.assign(u, { clip: u.ally ? 'CombatIdle@0.6' : 'CombatIdle@0.5' }, (m.pose || {})[u.id]));
    const res = await withThree(async (page, base) => { await page.addScriptTag({ path: path.join(__dirname, 'game-look.js') });
      return page.evaluate(async ({ units, m, base, floor, art, ADD, BOSS }) => {
        const W = 780, H = 1688, V = (x, y, z) => new THREE.Vector3(x, y, -z), r2 = Math.SQRT1_2;       // Unity's z points the other way
        const side = V(r2, 0, r2), away = V(-r2, 0, r2), ground = ([s, a]) => V(0, 0, 5).addScaledVector(side, s).addScaledVector(away, a);
        const camPos = V(7.6, 5.7, -2.3), look0 = V(-.45, 2.5, 5.7), scene = new THREE.Scene();
        for (const u of units) { const [clip, at] = u.clip.split('@'); const o = await gameActor({ it: u.it, base, clip, at: +at, height: u.height, rim: 0 }); u.turn = o.turn; scene.add(u.turn);
          const b = o.size(), foot = Math.min(Math.max((b.max.x - b.min.x) / 2, (b.max.z - b.min.z) / 2, .35), u.height * .9); u.core = Math.max(.3, Math.min(foot, .25 * u.height)); }
        // BattleLayout.PackEnemies
        const taken = units.filter(u => u.ally).map(u => ({ at: u.home, r: u.core })), free = ADD.slice(), clear = (p, r) => taken.every(t => Math.hypot(p[0] - t.at[0], p[1] - t.at[1]) >= r + t.r + .3);
        const [big, ...rest] = units.filter(u => !u.ally).sort((a, b) => b.core - a.core); [big, ...rest.sort((a, b) => a.core - b.core)].filter(Boolean).forEach((u, k) => { let p;
          if (!k) p = [BOSS[0], BOSS[1] + Math.max(0, u.core - 1)];
          else { const i = free.findIndex(q => clear(q, u.core)); if (i >= 0) p = free.splice(i, 1)[0]; else { p = (free.shift() || BOSS).slice(); for (let s = 0; s < 24 && !clear(p, u.core); s++) p = [p[0] + .0875, p[1] - .35]; } }
          u.home = p; taken.push({ at: p, r: u.core }); });
        for (const u of units) { u.feet = ground(u.home); const toward = side.clone().multiplyScalar(u.ally ? 1 : -1), toCam = camPos.clone().sub(u.feet).setY(0).normalize();      // Arena.StanceFacing: 30 degrees toward the camera
          const a = Math.atan2(toward.x, toward.z), d = Math.atan2(toCam.x, toCam.z) - a, w = Math.atan2(Math.sin(d), Math.cos(d)); u.yaw = a + Math.sign(w) * Math.min(Math.abs(w), Math.PI / 6); u.pos = u.feet.clone(); }
        for (const u of units.filter(u => u.lunge)) { const t = units.find(t => t.id === u.lunge), d = t.feet.clone().sub(u.feet), n = d.length(), stop = Math.max(3.2, t.core + u.core + .6);
          u.pos.addScaledVector(d.normalize(), Math.max(0, Math.min(n - stop, 4))); u.yaw = Math.atan2(d.x, d.z); }
        // BattleFraming.Fit
        const cam = new THREE.PerspectiveCamera(2 * Math.atan(Math.tan(22.5 * Math.PI / 180) / (W / H)) * 180 / Math.PI, W / H, .1, 200), dir = camPos.clone().sub(look0), d0 = dir.length(); dir.normalize(); let dist = d0; const look = look0.clone();
        const place = () => { cam.position.copy(look).addScaledVector(dir, dist); cam.lookAt(look); cam.updateMatrixWorld(true); }, view = p => { const q = p.clone().project(cam); return [q.x / 2 + .5, q.y / 2 + .5]; };
        for (let i = 0; i < 12; i++) { place(); const right = new THREE.Vector3(1, 0, 0).applyQuaternion(cam.quaternion).setY(0).normalize(); let l = 9, r = -9, f = 9, t = -9;
          for (const u of units) for (let k = 0; k < 4; k++) { const p = u.feet.clone().addScaledVector(right, k % 2 ? u.core : -u.core); if (k > 1) p.y += u.height; const v = view(p); l = Math.min(l, v[0]); r = Math.max(r, v[0]); if (k < 2) f = Math.min(f, v[1]); else t = Math.max(t, v[1]); }
          const s = Math.max((r - l) / .94, (t - f) / .62), dx = .5 - (l + r) / 2, dy = t > .83 ? Math.max(.83 - t, Math.min(0, .21 - f)) : f < .21 ? Math.min(.21 - f, Math.max(0, .83 - t)) : 0;
          if ((s <= 1.002 || dist >= d0 * 1.15 - .001) && Math.abs(dx) < .002 && Math.abs(dy) < .002) break; if (s > 1.002) dist = Math.min(dist * s, d0 * 1.15);
          const h = 2 * dist * Math.tan(cam.fov * Math.PI / 360); look.addScaledVector(new THREE.Vector3(1, 0, 0).applyQuaternion(cam.quaternion), -dx * h * cam.aspect).addScaledVector(new THREE.Vector3(0, 1, 0).applyQuaternion(cam.quaternion), -dy * h); }
        place();
        const px = p => { const v = view(p); return [v[0] * W, (1 - v[1]) * H]; }, scale = p => { const a = px(p), b = px(p.clone().add(new THREE.Vector3(0, 1, 0))); return Math.hypot(a[0] - b[0], a[1] - b[1]); };
        const c = document.createElement('canvas'); c.width = W; c.height = H; const g = c.getContext('2d');
        // CameraBackdrop.Place, with the mirrored strip and its fade
        const bg = await new THREE.ImageLoader().loadAsync(base + '/fs' + art), feetY = Math.max(...units.map(u => view(u.feet)[1])), target = feetY + .025, below = 1 - floor, cover = Math.max(1, (W / H) / (bg.width / bg.height));
        const h = Math.max(cover, Math.min((target - .15) / below, 1.5)), bottom = Math.min(Math.max((1 - h) / 2, target - h * below, 1 - h), .15), bh = h * H, bw = bh * bg.width / bg.height, by = H - bottom * H - bh;
        g.drawImage(bg, (W - bw) / 2, by, bw, bh); if (bottom > 0) { g.save(); g.translate(0, 2 * (by + bh)); g.scale(1, -1); g.drawImage(bg, (W - bw) / 2, by, bw, bh); g.restore(); const f = g.createLinearGradient(0, by + bh * .97, 0, H); f.addColorStop(0, 'rgba(5,5,10,0)'); f.addColorStop(.3, 'rgba(5,5,10,.85)'); g.fillStyle = f; g.fillRect(0, by + bh * .97, W, H); }
        const blob = (x, y, rx, ry, col, a) => { g.save(); g.translate(x, y); g.scale(1, ry / rx); const q = g.createRadialGradient(0, 0, 0, 0, 0, rx); for (let i = 0; i <= 8; i++) q.addColorStop(i / 8, col + Math.round(255 * a * Math.pow(1 - i / 8, 2.2)).toString(16).padStart(2, '0')); g.fillStyle = q; g.fillRect(-rx, -rx, 2 * rx, 2 * rx); g.restore(); };
        const live = units.filter(u => !u.gone); for (const u of units) { u.turn.visible = !u.gone; u.turn.position.copy(u.pos); u.turn.rotation.y = u.yaw; }
        for (const u of live) { const [x, y] = px(u.pos), k = scale(u.pos); blob(x, y, u.core * 2.1 * k, u.core * .9 * k, '#000000', .85); }
        for (const u of live.filter(u => u.mark)) { const [x, y] = px(u.pos), w = u.core * 1.5 * scale(u.pos); g.save(); g.strokeStyle = u.mark; for (const [t, a] of [[14, .3], [5, 1]]) { g.globalAlpha = a; g.lineWidth = t; g.beginPath(); g.ellipse(x, y, w, w * .42, 0, 0, 7); g.stroke(); } g.restore(); }
        const r = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true }); r.setSize(W, H); r.render(scene, cam); g.drawImage(r.domElement, 0, 0);
        let seed = 7; const rnd = () => (seed = seed * 16807 % 2147483647) / 2147483647;
        for (const e of m.fx || []) { const u = units.find(u => u.id === e.on), at = u.pos.clone(); at.y += u.height * .5; const [x, y] = px(at), k = scale(at), s = e.size * k / 2, col = e.color || '#ffffff'; g.save(); g.globalCompositeOperation = e.kind === 'smoke' ? 'source-over' : 'lighter';
          if (e.kind === 'glow') blob(x, y, s, s, col, e.alpha || .9);
          if (e.kind === 'smoke') for (let i = 0; i < 12; i++) { const a = rnd() * 6.3, d = rnd() * s; blob(x + Math.cos(a) * d, y + Math.sin(a) * d * .7, s * .5, s * .5, '#2e1f1a', .5); }
          if (e.kind === 'ring') { g.strokeStyle = col; for (const [w, a] of [[.2, .25], [.09, .6], [.03, 1]]) { g.globalAlpha = a; g.lineWidth = s * w; g.beginPath(); g.ellipse(x, y, s, s * .8, 0, 0, 7); g.stroke(); } }
          if (e.kind === 'embers') for (let i = 0; i < 90; i++) { const a = rnd() * 6.3, d = s * Math.sqrt(rnd()), z = 2 + rnd() * 7; blob(x + Math.cos(a) * d, y + Math.sin(a) * d, z * 2.2, z * 2.2, col, 1); blob(x + Math.cos(a) * d, y + Math.sin(a) * d, z, z, '#fff0c8', 1); }
          if (e.kind === 'slash') { g.translate(x, y); g.rotate((e.angle || -35) * Math.PI / 180); for (const [w, c2, a] of [[.34, col, .55], [.2, col, .9], [.09, '#fff6dc', 1]]) { g.globalAlpha = a; g.fillStyle = c2; g.beginPath(); g.moveTo(-s, 0); g.quadraticCurveTo(0, -s * (.5 + w), s, 0); g.quadraticCurveTo(0, -s * (.5 - w), -s, 0); g.fill(); } }
          g.restore(); }
        const spots = Object.fromEntries(units.map(u => { const f = px(u.pos), q = px(u.pos.clone().setY(u.height)); return [u.id, { x: Math.round(q[0] / 2), head: Math.round(q[1] / 2), feet: Math.round(f[1] / 2), feetX: Math.round(f[0] / 2) }]; }));
        r.dispose(); r.forceContextLoss(); return { url: c.toDataURL('image/jpeg', .9), spots, zoom: +h.toFixed(2) };
      }, { units, m, base, floor: floors[m.backdrop] || .62, art: path.join(REPO, 'unity/Assets/Resources/Art/Backdrops/backdrop-' + m.backdrop + '.jpg'), ADD, BOSS }); });
    fs.writeFileSync(path.join(out, name + '.jpg'), Buffer.from(res.url.split(',')[1], 'base64')); fs.writeFileSync(path.join(out, name + '.json'), JSON.stringify(res.spots)); console.log(name, 'painting x' + res.zoom, JSON.stringify(res.spots));
  }
});
