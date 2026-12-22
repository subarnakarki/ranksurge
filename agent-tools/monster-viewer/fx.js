// Effects for the monster viewer. Death cues come from the game's own table (SkillFx.Deaths.cs, put in data.js by the builder);
// attack and skill cues here imitate the game's SkillFx choreography for the same effect key, aimed at an empty spot in front.
class Effects {
  constructor(scene, cam) {
    this.scene = scene; this.cam = cam; this.cues = []; this.fades = []; this.trauma = 0; this.dark = 0; this.freeze = 0;
    const tex = (w, h, f) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'), d = x.createImageData(w, h);
      for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { d.data.fill(255, (j * w + i) * 4, (j * w + i) * 4 + 3); d.data[(j * w + i) * 4 + 3] = 255 * Math.max(0, Math.min(1, f((i + .5) / w * 2 - 1, (j + .5) / h * 2 - 1))) }
      x.putImageData(d, 0, 0); return new THREE.CanvasTexture(c) };
    const r = Math.hypot, cl = v => Math.max(0, v);
    this.tex = { glow: tex(128, 128, (x, y) => cl(1 - r(x, y)) ** 2.6), dot: tex(64, 64, (x, y) => cl(1 - r(x, y)) ** 1.7 * 1.5), ring: tex(256, 256, (x, y) => Math.exp(-(((r(x, y) - .85) / .03) ** 2)) + .18 * Math.exp(-(((r(x, y) - .8) / .16) ** 2))),
      spark: tex(64, 64, (x, y) => Math.exp(-y * y * 90) * cl(1 - x * x)), smoke: tex(128, 128, (x, y) => cl(1 - r(x, y)) ** 1.3 * (.75 + .25 * Math.sin(x * 9 + 3 * Math.sin(y * 7)))),
      shard: tex(64, 64, (x, y) => (1 - Math.abs(x) * 2.2 - Math.abs(y)) * 12), slash: tex(256, 256, (x, y) => { const d = r(x, y + .55); return Math.exp(-(((d - 1) / (.09 * cl(1 - x * x) + .004)) ** 2)) * (y > 0 ? cl(1 - x * x) : 0) }) };
    // kind: texture, gravity, drag, size over life, additive
    this.kinds = { spark: ['spark', -3.4, 3.5, k => 1 - k, 1, 1], glow: ['glow', 0, 2.5, k => k < .15 ? .4 + 4 * k : 1.18 * (1 - k), 1], ember: ['dot', 1.2, .8, k => 1 - k * k, 1], smoke: ['smoke', .5, 2, k => .5 + .9 * k, 0],
      debris: ['shard', -9.8, .5, k => 1 - .4 * k, 0], frost: ['shard', -5, 1.2, k => 1 - k, 1], petal: ['dot', -3.5, 1.5, k => 1 - .6 * k, 1] };
    this.pools = {};
    for (const [k, [t, , , , add]] of Object.entries(this.kinds)) {
      const n = 900, g = new THREE.BufferGeometry(), a = { position: 3, tint: 4, look: 2 };
      for (const q in a) g.setAttribute(q, new THREE.BufferAttribute(new Float32Array(n * a[q]), a[q]));
      const m = new THREE.ShaderMaterial({ uniforms: { map: { value: this.tex[t] }, px: { value: 800 }, gain: { value: add ? 1.7 : 1 } }, transparent: true, depthWrite: false,
        ...(add ? Effects.ADD : {}),
        vertexShader: 'attribute vec4 tint;attribute vec2 look;varying vec4 c;varying float a;uniform float px;void main(){c=tint;a=look.y;vec4 p=modelViewMatrix*vec4(position,1.);gl_Position=projectionMatrix*p;gl_PointSize=min(700.,look.x*px*projectionMatrix[1][1]/-p.z);}',
        fragmentShader: 'uniform sampler2D map;uniform float gain;varying vec4 c;varying float a;void main(){vec2 q=gl_PointCoord-.5;float s=sin(a),k=cos(a);q=vec2(k*q.x-s*q.y,s*q.x+k*q.y);if(max(abs(q.x),abs(q.y))>.5)discard;vec4 t=texture2D(map,q+.5);gl_FragColor=vec4(c.rgb*gain,c.a*t.a);\n#include <encodings_fragment>\n}' });
      const o = new THREE.Points(g, m); o.frustumCulled = false; o.renderOrder = add ? 6 : 5; scene.add(o); this.pools[k] = { o, live: [], n };
    }
  }
  clear() { this.cues = []; for (const f of this.fades) this.drop(f); this.fades = []; for (const p of Object.values(this.pools)) p.live = []; this.trauma = this.dark = this.freeze = 0; this.night = null }
  drop(f) { this.scene.remove(f.o); f.o.material.dispose(); f.o.geometry.dispose() }
  color(s, glow) { return { c: [glow, 1], w: ['#ffffff', 1], k: ['#17141a', .65], d: ['#8b7c69', .5] }[s] || [s, 1] }
  /** line: cue text. at(name) gives a world position. h: body height. rate: clip frames per second. */
  start(line, at, h, glow, rate) {
    this.cues = line.split('|').map(p => { const w = p.trim().split(/\s+/), place = w[w.length - 1][0] === '@' ? w.pop().slice(1) : '', f = w[0].split('-').map(Number), plain = /shake|stop|dark/.test(w[1]);
      return { a: f[0], b: f[f.length - 1], verb: w[1], col: plain ? null : this.color(w[2], glow), n: w.slice(plain ? 2 : 3).map(Number), place, owed: 0 } });
    this.at = at; this.h = h; this.rate = rate; this.frame = 0;
  }
  put(kind, p, v, size, life, col) { const q = this.pools[kind]; if (q.live.length < q.n) q.live.push({ p, v, size, life, age: 0, c: new THREE.Color(col[0]).convertSRGBToLinear(), a: col[1], r: Math.random() * 6.3, spin: (Math.random() - .5) * 9 }) }
  flat(tex, p, col, from, to, life, set) {
    const m = new THREE.MeshBasicMaterial({ map: this.tex[tex], color: new THREE.Color(col[0]).convertSRGBToLinear().multiplyScalar(tex === 'glow' ? 1.15 : 1.4), transparent: true, depthWrite: false, side: THREE.DoubleSide, ...Effects.ADD });
    const o = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), m); o.position.copy(p); o.renderOrder = 7; this.scene.add(o);
    const f = { o, age: 0, life, step: k => { const e = 1 - (1 - k) ** 3; o.scale.setScalar(from + (to - from) * e); m.opacity = k < .15 ? 1 : 1 - (k - .15) / .85; if (tex !== 'wave' && !f.fixed) o.quaternion.copy(this.cam.quaternion); if (f.turn) o.rotateZ(f.turn) } };
    if (set) set(f, o); f.step(0); this.fades.push(f); return f;
  }
  bolt(a, b, col, width, life) {
    const side = b.clone().sub(a).cross(this.cam.getWorldDirection(new THREE.Vector3())).normalize(), N = 9, pos = [], len = a.distanceTo(b);
    const P = [...Array(N + 1)].map((_, i) => a.clone().lerp(b, i / N).addScaledVector(side, i && i < N ? (Math.random() - .5) * len * .3 : 0));
    for (const [w] of [[width]]) for (let i = 0; i < N; i++) { const u = side.clone().multiplyScalar(w * (1 - .6 * i / N)), v = side.clone().multiplyScalar(w * (1 - .6 * (i + 1) / N)), A = P[i], B = P[i + 1];
      for (const q of [A.clone().add(u), A.clone().sub(u), B.clone().add(v), B.clone().add(v), A.clone().sub(u), B.clone().sub(v)]) pos.push(q.x, q.y, q.z) }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
    const m = new THREE.MeshBasicMaterial({ color: new THREE.Color(col[0]).lerp(new THREE.Color('#fff'), .55), transparent: true, depthWrite: false, side: THREE.DoubleSide, ...Effects.ADD }), o = new THREE.Mesh(g, m);
    o.frustumCulled = false; o.renderOrder = 8; this.scene.add(o); this.fades.push({ o, age: 0, life, step: k => { m.opacity = (1 - k) * (.6 + .4 * Math.random()) } });
    this.flat('glow', a, [col[0], .5], .1 * this.h, .35 * this.h, life);
  }
  fire(c, n) {
    const h = this.h, p = this.at(c.place), N = c.n, rnd = Math.random, right = new THREE.Vector3().setFromMatrixColumn(this.cam.matrixWorld, 0), ball = () => new THREE.Vector3().randomDirection();
    switch (c.verb) {
      case 'in': for (let i = 0; i < n; i++) { const r = N[1] * h * (.6 + .4 * rnd()), d = ball(); this.put('ember', p.clone().addScaledVector(d, r), d.multiplyScalar(-r / .36), N[2] * h, .4, c.col) } break;
      case 'arc': for (let i = 0; i < n; i++) this.bolt(p, p.clone().addScaledVector(ball(), N[1] * h * (.6 + .5 * rnd())), c.col, .012 * h, .16); break;
      case 'ring': this.flat('ring', p, c.col, N[0] * h * .12, N[0] * h, N[1]); break;
      case 'flash': this.flat('glow', p, c.col, N[0] * h * .4, N[0] * h, N[1]); break;
      case 'slash': this.flat('slash', p, c.col, N[0] * h * .5, N[0] * h, N[1], f => { f.turn = N[2] * Math.PI / 180 }); break;
      case 'wave': this.flat('ring', p.clone().setY(p.y + .02 * h), c.col, N[0] * h * .12, N[0] * h, N[1], (f, o) => { f.fixed = 1; o.rotation.x = -Math.PI / 2 }); break;
      case 'pillar': { const [w, H, life] = N, m = new THREE.MeshBasicMaterial({ color: new THREE.Color(c.col[0]).convertSRGBToLinear().multiplyScalar(1.5), alphaMap: this.beam ??= (() => { const q = document.createElement('canvas'); q.width = 64; q.height = 64; const x = q.getContext('2d'), d = x.createImageData(64, 64); for (let j = 0; j < 64; j++) for (let i = 0; i < 64; i++) { const u = i / 32 - 1, v = 255 * Math.exp(-u * u * 7) * (j / 63); d.data.set([v, v, v, 255], (j * 64 + i) * 4) } x.putImageData(d, 0, 0); return new THREE.CanvasTexture(q) })(), transparent: true, depthWrite: false, side: THREE.DoubleSide, ...Effects.ADD });
        const o = new THREE.Mesh(new THREE.PlaneGeometry(1, 1).translate(0, .5, 0), m); o.position.copy(p); o.renderOrder = 7; this.scene.add(o); this.fades.push({ o, age: 0, life, step: k => { o.scale.set(w * h * 1.6, H * h * Math.min(1, .05 + k * 4), 1); m.opacity = 1 - k; o.rotation.y = Math.atan2(this.cam.position.x - o.position.x, this.cam.position.z - o.position.z) } }); break }
      case 'shot': { const to = this.at('far'), N2 = 16; for (let i = 0; i < N2; i++) this.fades.push({ o: new THREE.Mesh(new THREE.BufferGeometry(), new THREE.MeshBasicMaterial()), age: -i / N2 * N[1], life: .01, step: () => { }, end: () => { const q = p.clone().lerp(to, i / N2); q.y += Math.sin(i / N2 * Math.PI) * .25 * h; this.flat('glow', q, c.col, N[0] * h, N[0] * h * .4, .14); for (let j = 0; j < 4; j++) this.put('ember', q.clone(), ball().multiplyScalar(.3 * h), .07 * h, .4, c.col) } }); break }
      case 'beam': { for (let i = 0; i < 3; i++) this.bolt(p, this.at('far'), c.col, .009 * h, N[1]); break }
      case 'dark': this.night = { peak: N[0], hold: N[1], age: 0 }; break;
      case 'shake': this.trauma = Math.min(1.2, this.trauma + N[0]); break;
      case 'stop': this.freeze = .09; break;
      default: { const [, speed, size, life, spread = 360] = N, s = spread / 360;
        for (let i = 0; i < n; i++) { const d = ball(); if (s < 1) { const t = (rnd() * spread / 2) * Math.PI / 180, a = rnd() * 6.283; d.set(Math.sin(t) * Math.cos(a), Math.cos(t), Math.sin(t) * Math.sin(a)) }
          this.put(c.verb, p.clone().addScaledVector(ball(), .1 * h * rnd()), d.multiplyScalar(speed * h * (.5 + rnd())), size * h * (.6 + .7 * rnd()), life * (.7 + .6 * rnd()), c.col) } }
    }
  }
  /** Returns the time step the animation should use (0 during a frozen instant). */
  step(dt, px) {
    if (this.freeze > 0) { this.freeze -= dt; dt *= .03 }
    this.frame += dt * (this.rate || 30);
    for (const c of this.cues) { if (c.done || this.frame < c.a) continue;
      if (c.b <= c.a) { c.done = 1; this.fire(c, c.n[0]); continue } if (this.frame > c.b) { c.done = 1; continue }
      if (c.verb === 'shake') { this.trauma = Math.min(1.2, this.trauma + c.n[0] * dt * 30); continue }
      c.owed += c.n[0] * dt; const n = Math.floor(c.owed); c.owed -= n; if (n) this.fire(c, n) }
    for (const f of [...this.fades]) { f.age += dt; if (f.age >= f.life) { f.end?.(); this.drop(f); this.fades.splice(this.fades.indexOf(f), 1) } else if (f.age >= 0) f.step(f.age / f.life) }
    const R = new THREE.Vector3().setFromMatrixColumn(this.cam.matrixWorld, 0), U = new THREE.Vector3().setFromMatrixColumn(this.cam.matrixWorld, 1);
    for (const [k, q] of Object.entries(this.pools)) { const [, g, drag, curve, , along] = this.kinds[k], A = q.o.geometry.attributes; let i = 0; q.o.material.uniforms.px.value = px / 2;
      q.live = q.live.filter(e => (e.age += dt) < e.life);
      for (const e of q.live) { const t = e.age / e.life; e.v.multiplyScalar(Math.max(0, 1 - drag * dt)); e.v.y += g * dt * .5; e.p.addScaledVector(e.v, dt); if (g < 0 && e.p.y < .02) { e.p.y = .02; e.v.y *= -.3; e.v.x *= .6; e.v.z *= .6 }
        A.position.setXYZ(i, e.p.x, e.p.y, e.p.z); A.tint.setXYZW(i, e.c.r, e.c.g, e.c.b, e.a * (t < .6 ? 1 : 1 - (t - .6) / .4)); A.look.setXY(i, e.size * curve(t) * (along ? 2.6 : 1.05), along ? Math.atan2(e.v.dot(U), e.v.dot(R)) : e.r + e.spin * e.age); i++ }
      q.o.geometry.setDrawRange(0, i); for (const a of Object.values(A)) a.needsUpdate = true }
    this.trauma = Math.max(0, this.trauma - dt * 1.8);
    if (this.night) { const n = this.night; n.age += dt; this.dark = n.peak * Math.min(1, n.age / .3) * Math.max(0, 1 - Math.max(0, n.age - n.hold) / .6) } else this.dark = 0;
    return dt;
  }
}
Effects.ADD = { blending: THREE.CustomBlending, blendEquation: THREE.AddEquation, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneFactor, blendSrcAlpha: THREE.ZeroFactor, blendDstAlpha: THREE.OneFactor };

// What each effect key does, in frames from the hit (h: hits an enemy at "front", or "far" after a flight).
const HIT = (p, s = 1) => `0 flash c ${1.1 * s} .28 @${p}|0 ring c ${1.2 * s} .35 @${p}|0 spark w ${Math.round(16 * s)} ${2.6 * s} .1 .35 @${p}|0 glow c ${Math.round(8 * s)} .8 .2 .45 @${p}`;
const KIT = {
  claw: s => `-2 slash c ${1.1 * s} .3 25 @front|0 slash c ${1.1 * s} .3 40 @front|2 slash w ${s} .3 55 @front|` + HIT('front', s), slash: s => `-1 slash w ${1.5 * s} .3 35 @front|1 slash c ${1.7 * s} .35 30 @front|` + HIT('front', s),
  slam: s => `0 wave c ${2.6 * s} .6 @floor|0 debris #8d8780 ${16 * s} 1.8 .09 .8 150 @floor|0 smoke d ${10 * s} .8 .45 .9 170 @floor|0 shake ${.45 * s}|` + HIT('front', s),
  acid: s => `-16--8 in c 90 .5 .06 @Head|-9 shot c ${.35 * s} .3 @Head|0 glow c ${22 * s} 1.3 .14 .7 @far|0 smoke c ${7 * s} .4 .4 .9 120 @far|` + HIT('far', s), spark: s => `-14--3 in c 120 .7 .07|-10--1 arc c 16 .5|0 beam c 0 .3|0 shake .25|3 beam c 0 .25|` + HIT('far', 1.2 * s),
  spirit: s => `-14--4 in c 100 .8 .08|-9 shot c ${.4 * s} .3|0 ring c ${1.8 * s} .6 @far|0 smoke k ${7 * s} .4 .4 .9 @far|` + HIT('far', s), blizzard: s => `-12--2 in w 80 .9 .06|-6-14 frost c ${170 * s} 1.8 .09 .8 @front|0 ring w ${2 * s} .5 @front|4 wave c ${2.4 * s} .6 @floor|` + HIT('front', s),
  hell: s => `-10--2 in c 130 .9 .08|0 ember c ${60 * s} 2.2 .12 .9 40 @floor|0 smoke k ${10 * s} .9 .5 1 50 @floor|0 pillar c ${.7 * s} 2.2 .6 @floor|0 shake .5|` + HIT('front', s), fireball: s => `-16--8 in c 110 .6 .08 @Head|-9 shot c ${.5 * s} .3 @Head|0 ember c ${50 * s} 2.4 .13 1 @far|0 smoke k ${10 * s} .8 .5 1.1 @far|0 shake .45|` + HIT('far', 1.4 * s) };
KIT.verdict = KIT.spark; KIT.punch = KIT.slam;
/** The cue text of a clip for a monster, or ''. */
function cueFor(key, clip) {
  const [basic, skill] = FXDATA.kit[key], hit = { Attack: [basic, 1, 32], DoubleCombo: [skill, 1, 19], TripleCombo: [skill, 1.5, 23], Skill1: [skill, 1.2, 28], Skill2: [skill, 1.4, 54] }[clip];
  if (clip === 'Dead') return FXDATA.deaths[key];
  if (hit) { const [k, s, f] = hit; return (KIT[k] || KIT.slash)(s).split('|').map(q => { const [, a, b, rest] = q.match(/^(-?[\d.]+)(?:-(-?[\d.]+))?( .*)$/); return Math.max(0, +a + f) + (b ? '-' + (+b + f) : '') + rest }).map(q => q.replace(/ (\d+\.\d+)(?= )/, (m, n) => ' ' + (+n).toFixed(2))).join('|') + (clip === 'TripleCombo' ? `|0-${f} in c 90 1.1 .08|4 ring c 2 .5|${f} shake .5` : '') }
  return { HitReaction: '1 flash w 1 .22|1 spark w 18 2.6 .1 .35|1 ring c 1.1 .3|1 shake .2', RegularJump: '10 smoke d 8 .6 .3 .6 180 @feet|34 smoke d 10 .7 .35 .7 180 @feet|34 wave d 1.5 .4 @feet', Victory: '6-70 ember c 40 .6 .07 1.2 50|20 ring c 2 .6|20 pillar c .7 2.4 1 @feet' }[clip] || '';
}
