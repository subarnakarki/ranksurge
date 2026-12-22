#!/usr/bin/env node
// Measures what a bone-mounted prop needs: the skin around a bone and which way the body's left/up/forward
// point, all in that bone's own axes (lengths in FBX units, centimetres for our models).
//   node bone-axes.js <model.fbx> [bone] [Clip,Clip]     (no bone: lists the bone names)
const path = require('path');
const { withThree, run } = require('./lib');
run(async () => {
  const [file, bone, clips = 'Idle,CombatIdle,Attack'] = process.argv.slice(2);
  if (!file) throw new Error('usage: node bone-axes.js <model.fbx> [bone] [Clip,Clip]');
  const out = await withThree(page => page.evaluate(async ([url, bone, clips]) => {
    const g = await new THREE.FBXLoader().loadAsync(url); g.updateMatrixWorld(true);
    let sk; g.traverse(m => { if (m.isSkinnedMesh) sk = m; });
    if (!sk) return { error: 'no skinned mesh in this file' };
    const B = sk.skeleton.bones, i = B.findIndex(b => b.name === bone), b = B[i];
    if (!b) return { bones: B.map(b => b.name) };
    const f = v => v.toArray().map(x => +x.toFixed(2)), scale = b.getWorldScale(new THREE.Vector3()).x;
    const box = new THREE.Box3(), v = new THREE.Vector3(), A = sk.geometry.attributes;
    for (let k = 0; k < A.position.count; k++) {
      let w = 0; for (let j = 0; j < 4; j++) if (A.skinIndex.array[k * 4 + j] === i) w += A.skinWeight.array[k * 4 + j];
      if (w > .7) box.expandByPoint(v.fromBufferAttribute(A.position, k).applyMatrix4(sk.bindMatrix).applyMatrix4(sk.skeleton.boneInverses[i]).multiplyScalar(scale));
    }
    const res = { bone, children: b.children.filter(c => c.isBone).map(c => [c.name, f(c.position.clone().multiplyScalar(scale))]), skinMin: f(box.min), skinMax: f(box.max), poses: {} };
    const mx = new THREE.AnimationMixer(g);
    for (const c of clips.split(',')) {
      const clip = g.animations.find(a => a.name.split('|').pop() === c); if (!clip) { res.poses[c] = 'missing'; continue; }
      mx.stopAllAction(); const a = mx.clipAction(clip); a.play();
      for (const t of [0, clip.duration / 3]) {
        a.time = t; mx.update(0); g.updateMatrixWorld(true);
        const q = b.getWorldQuaternion(new THREE.Quaternion()).invert(), d = (x, y, z) => f(new THREE.Vector3(x, y, z).applyQuaternion(q));
        res.poses[c + '@' + t.toFixed(2)] = { left: d(1, 0, 0), up: d(0, 1, 0), forward: d(0, 0, 1) };
      }
    }
    return res;
  }, ['/fs' + path.resolve(file), bone, clips]));
  console.log(JSON.stringify(out, null, 1).replace(/\[\s+([^\[\]{}]*?)\s+\]/g, (_, s) => '[' + s.replace(/\s+/g, ' ') + ']'));
});
