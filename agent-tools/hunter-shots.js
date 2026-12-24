#!/usr/bin/env node
// Cut-out pictures of hunters for screens and mocks: transparent, weapon in hand, lit the way the game's Hunter shader lights them.
//   node hunter-shots.js <out-dir> <hunter id>[:<weapon prop>|:-] ...      e.g. node hunter-shots.js out haru kai-d noelle:noelle-sickles
// YAW=20 turns them (0 faces you, 180 shows the back), HEIGHT=1100 sets the pixels for a 3 m tall frame (feet 5% up), CLIP=Idle@0.5 the pose,
// RIM=ff7f45 adds coloured light from behind. TURN=24 makes one sheet of that many angles, 6 a row, each frame 2.4 m wide.
// Reads the shipped FBX, textures, painted faces and grips (tools/models/author_clips.py --grips-json). Previews, not in-engine screenshots.
const path = require('path'), fs = require('fs'), { execFileSync } = require('child_process');
const { withThree, run, MODELS, REPO } = require('./lib');
const WORN = { toma: { R: { pos: [0, 0, 0], q: [0, 0, 0, 1] }, L: { pos: [0, 0, 0], q: [0, 0, 0, 1] } }, hollis: { R: { pos: [0, 0, 0], q: [0, 0, 0, 1] } },
  mags: { Spine2: { pos: [0, 0, -.16], q: [0, 0, -.1045, .9945] } }, juno: { one: { bone: 'Spine2', pos: [-.45, .55, -.05], q: [0, .3827, 0, .9239] }, two: { bone: 'Spine2', pos: [.45, .55, -.05], q: [0, .3827, 0, .9239] } } };
run(async () => {
  const [out, ...ids] = process.argv.slice(2); if (!ids.length) throw new Error('usage: node hunter-shots.js <out-dir> <hunter id>[:<prop>|:-] ...');
  fs.mkdirSync(out, { recursive: true });
  const grips = JSON.parse(execFileSync('python3', [path.join(REPO, 'tools/models/author_clips.py'), '--grips-json'], { maxBuffer: 1e8 }));
  const has = f => fs.existsSync(f) ? f : null, W = path.join(MODELS, 'Weapons');
  const [clip, at] = (process.env.CLIP || 'Idle@0.5').split('@'), yaw = +(process.env.YAW || 0), H = +(process.env.HEIGHT || 1100), rim = parseInt(process.env.RIM || '0', 16), turns = +(process.env.TURN || 0);
  const items = ids.map(a => { let [id, prop] = a.split(':'); const d = path.join(MODELS, 'Hunters', id, id);
    if (!prop) prop = id.startsWith('kai-') ? id.replace('kai-', 'kai-blade-') : (fs.readdirSync(W).find(f => f.startsWith(id + '-') && f.endsWith('.fbx')) || '-').replace('.fbx', '');
    const g = WORN[id] || grips[id]; if (prop !== '-' && !g) console.log(id + ': no grip for ' + prop + ', drawn without it');
    return { id, fbx: d + '.fbx', tex: d + '-base.jpg', normal: has(d + '-normal.png'), ms: has(d + '-metallic-smoothness.png'), face: has(d + '-face.png'),
      prop: prop !== '-' && g ? { fbx: path.join(W, prop + '.fbx'), tex: path.join(W, prop + '-base.jpg'), glow: /blade/.test(prop) ? .5 : 0, grips: g } : null }; });
  await withThree(async (page, base) => { for (const it of items) {
    const url = await page.evaluate(async ({ it, base, clip, at, yaw, H, rim, turns }) => {
      const fs_ = f => base + '/fs' + f, load = async f => { const t = await new THREE.TextureLoader().loadAsync(fs_(f)); t.anisotropy = 8; return t; };
      const blank = new THREE.DataTexture(new Uint8Array([0, 0, 0, 0]), 1, 1); blank.needsUpdate = true;
      const mat = (o) => new THREE.ShaderMaterial({ side: THREE.DoubleSide, uniforms: Object.fromEntries(Object.entries({ map: o.map, nmap: o.normal || blank, ms: o.ms || blank, face: o.face || blank, maps: o.normal && o.ms ? 1 : 0, useFace: o.face ? 1 : 0, glow: o.glow || 0, gloss: o.gloss || 0, rim: new THREE.Color(rim) }).map(([k, value]) => [k, { value }])),
        vertexShader: `${o.face ? 'attribute vec2 uv2;' : ''} varying vec2 vUv, vUv2; varying vec3 vN, vW;
          #include <common>
          #include <skinning_pars_vertex>
          void main() { vUv = uv; vUv2 = ${o.face ? 'uv2' : 'vec2(0.)'};
          #include <beginnormal_vertex>
          #include <skinbase_vertex>
          #include <skinnormal_vertex>
          #include <begin_vertex>
          #include <skinning_vertex>
          vN = mat3(modelMatrix) * objectNormal; vec4 w = modelMatrix * vec4(transformed, 1.); vW = w.xyz; gl_Position = projectionMatrix * viewMatrix * w; }`,
        // The body of Ranksurge/Hunter (unity/Assets/Resources/Shaders/Hunter.shader) without arena lamps, rim and dissolve.
        fragmentShader: `uniform sampler2D map, nmap, ms, face; uniform vec3 rim; uniform float maps, useFace, glow, gloss; varying vec2 vUv, vUv2; varying vec3 vN, vW;
          vec3 lin(vec3 c) { return pow(c, vec3(2.2)); }
          void main() { vec3 tex = lin(texture2D(map, vUv).rgb); float fa = 0.; if (useFace > 0.) { vec4 f = texture2D(face, vUv2); fa = f.a; tex = mix(tex, lin(f.rgb), fa); }
          vec3 V = normalize(cameraPosition - vW), n = normalize(vN); if (!gl_FrontFacing) n = -n;
          if (maps > 0.) { vec3 tn = texture2D(nmap, vUv).xyz * 2. - 1.; vec3 dx = dFdx(vW), dy = dFdy(vW); vec2 ux = dFdx(vUv), uy = dFdy(vUv);
            vec3 T = dx * uy.y - dy * ux.y, B = dy * ux.x - dx * uy.x; float m = inversesqrt(max(max(dot(T, T), dot(B, B)), 1e-20)); float s = sign(ux.x * uy.y - ux.y * uy.x);
            n = normalize(mix(n, normalize(tn.x * T * m * s + tn.y * B * m * s + tn.z * n), .7 - .5 * fa)); }
          vec3 R = normalize(cross(vec3(0., 1., 0.), V)), L = normalize(V + vec3(0., .9, 0.) + R * .35), h = normalize(L + V);
          vec3 col = tex * (.42 + .68 * clamp(dot(n, L) * .6 + .4, 0., 1.) + n.y * .08);
          if (maps > 0.) { vec4 g = texture2D(ms, vUv); col += pow(clamp(dot(n, h), 0., 1.), 8. + g.a * 56.) * g.a * .22 * mix(vec3(1.), tex, g.r); }
          else col += pow(clamp(dot(n, h), 0., 1.), 24.) * gloss * mix(vec3(.5), tex, .5);
          col += tex * glow + rim * pow(1. - clamp(dot(n, V), 0., 1.), 4.5) * (.6 + .4 * n.y) * 1.3; gl_FragColor = vec4(pow(col, vec3(1. / 2.2)), 1.); }`, extensions: { derivatives: true } });
      const scene = new THREE.Scene(), m = await new THREE.FBXLoader().loadAsync(fs_(it.fbx)), turn = new THREE.Group(); turn.add(m); scene.add(turn);
      const body = mat({ map: await load(it.tex), normal: it.normal && await load(it.normal), ms: it.ms && await load(it.ms), face: it.face && await load(it.face) });
      const meshes = []; m.traverse(o => { if (o.isMesh) { o.material = body; o.frustumCulled = false; meshes.push(o); } }); turn.updateMatrixWorld(true);
      const bind = new THREE.Box3(); for (const o of meshes) { o.geometry.computeBoundingBox(); bind.union(o.geometry.boundingBox.clone().applyMatrix4(o.matrixWorld)); }
      const native = bind.max.y - bind.min.y, c = m.animations.find(c => c.name.split('|').pop() === clip); if (!c) throw new Error(it.id + ' has no clip ' + clip);
      const mix = new THREE.AnimationMixer(m); mix.clipAction(c).play(); mix.setTime(+at); turn.updateMatrixWorld(true);
      if (it.prop) {
        const src = await new THREE.FBXLoader().loadAsync(fs_(it.prop.fbx)), wm = mat({ map: await load(it.prop.tex), glow: it.prop.glow, gloss: .25 }); let geo; src.traverse(o => { if (o.isMesh) geo = o.geometry; });
        // The props are stored with their length on Z; the game has it on Y.
        for (const k of ['position', 'normal']) { const a = geo.attributes[k]; for (let i = 0; i < a.count; i++) a.setXYZ(i, a.getX(i), a.getZ(i), -a.getY(i)); }
        for (const [side, g] of Object.entries(it.prop.grips)) {
          const want = { R: 'RightHand', L: 'LeftHand' }[side] || g.bone || side; let bone; m.traverse(o => { if (o.isBone && !bone && o.name.replace(/^mixamorig:?/, '') === want) bone = o; }); if (!bone) throw new Error('no bone ' + want);
          const p = new THREE.Vector3(), q = new THREE.Quaternion(), s = new THREE.Vector3(), u = native / 3.3; bone.matrixWorld.decompose(p, q, s);
          const w = new THREE.Mesh(geo, wm); w.quaternion.copy(q).multiply(new THREE.Quaternion(...g.q)); w.position.copy(new THREE.Vector3(...g.pos).multiplyScalar(u).applyQuaternion(q).add(p)); w.scale.set(g.flip ? -u : u, u, u); turn.add(w);
        } }
      const k = 1.9 / native; turn.scale.setScalar(k); turn.position.y = -bind.min.y * k; turn.rotation.y = yaw * Math.PI / 180;
      const cam = new THREE.PerspectiveCamera(2 * Math.atan(1.5 / 9) * 180 / Math.PI, 1.4, .1, 50); cam.position.set(0, 1.35, 9); cam.lookAt(0, 1.35, 0);
      const r = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true }); r.setSize(Math.round(H * (turns ? .8 : 1.4)), H); cam.aspect = turns ? .8 : 1.4; cam.updateProjectionMatrix();
      let pic = r.domElement; if (!turns) r.render(scene, cam);
      else { pic = document.createElement('canvas'); const w = r.domElement.width; pic.width = w * 6; pic.height = H * Math.ceil(turns / 6); const g = pic.getContext('2d');
        for (let i = 0; i < turns; i++) { turn.rotation.y = (yaw + i * 360 / turns) * Math.PI / 180; r.render(scene, cam); g.drawImage(r.domElement, i % 6 * w, Math.floor(i / 6) * H); } }
      const url = pic.toDataURL('image/png'); r.dispose(); r.forceContextLoss(); return url;
    }, { it, base, clip, at, yaw, H, rim, turns });
    fs.writeFileSync(path.join(out, it.id + '.png'), Buffer.from(url.split(',')[1], 'base64')); console.log(it.id);
  } });
});
