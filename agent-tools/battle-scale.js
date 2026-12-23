#!/usr/bin/env node
// Draws models side by side at their battle heights, posed from their own clips, on one ground line.
//   node battle-scale.js <out.png> <fbx>|<texture>|<height in metres>|<Clip@seconds>|<label> ...
// Yaw and picture height can be set:  YAW=35 HEIGHT=700 node battle-scale.js ...   CROP=0.7,1 shows only that part of the height.
// WebGL previews with plain light, not the in-engine captures CLAUDE.md requires before a merge.
const path = require('path'), fs = require('fs');
const { withThree, run } = require('./lib');
run(async () => {
  const [out, ...specs] = process.argv.slice(2);
  if (!specs.length) throw new Error('usage: node battle-scale.js <out.png> <fbx>|<texture>|<height>|<Clip@seconds>|<label> ...');
  const items = specs.map(s => { const [fbx, tex, h, clip, label] = s.split('|'); const [name, at = 0.5] = clip.split('@');
    return { fbx: path.resolve(fbx), tex: path.resolve(tex), h: +h, name, at: +at, label }; });
  const yaw = +(process.env.YAW || 35), H = +(process.env.HEIGHT || 700), crop = (process.env.CROP || '0,1.12').split(',').map(Number);
  const url = await withThree((page, base) => page.evaluate(async ({ items, base, yaw, H, crop }) => {
    const scene = new THREE.Scene(); scene.background = new THREE.Color(0x2a2a3a);
    scene.add(new THREE.HemisphereLight(0xffffff, 0x666677, 0.9));
    const key = new THREE.DirectionalLight(0xffffff, 0.7); key.position.set(3, 6, 8); scene.add(key);
    let x = 0, top = 0; const labels = [];
    for (const it of items) {
      const m = await new THREE.FBXLoader().loadAsync(base + '/fs' + it.fbx);
      const map = await new THREE.TextureLoader().loadAsync(base + '/fs' + it.tex);
      map.encoding = THREE.sRGBEncoding; map.anisotropy = 8;
      m.traverse(o => { if (o.isMesh) { o.material = new THREE.MeshStandardMaterial({ map, roughness: 0.85 }); o.frustumCulled = false; } });
      const holder = new THREE.Group(); holder.add(m); scene.add(holder); holder.updateMatrixWorld(true);
      // Sized from the mesh as imported, before any clip plays: the way MonsterModel3D sizes it.
      const bind = new THREE.Box3(); m.traverse(o => { if (o.isMesh) { o.geometry.computeBoundingBox(); bind.union(o.geometry.boundingBox.clone().applyMatrix4(o.matrixWorld)); } });
      const clip = m.animations.find(c => c.name.split('|').pop() === it.name);
      if (!clip) throw new Error(it.fbx + ' has no clip ' + it.name);
      const mix = new THREE.AnimationMixer(m); mix.clipAction(clip).play(); mix.setTime(it.at);
      holder.scale.setScalar(it.h / (bind.max.y - bind.min.y)); holder.rotation.y = yaw * Math.PI / 180; holder.updateMatrixWorld(true);
      const box = new THREE.Box3(), v = new THREE.Vector3();
      m.traverse(o => { if (!o.isSkinnedMesh) return; o.skeleton.update(); const p = o.geometry.attributes.position;
        for (let i = 0; i < p.count; i += 3) { v.fromBufferAttribute(p, i); o.boneTransform(i, v); box.expandByPoint(v.applyMatrix4(o.matrixWorld)); } });
      holder.position.x = x - box.min.x; holder.position.z = -(box.min.z + box.max.z) / 2; holder.position.y = -bind.min.y * holder.scale.x;
      const w = box.max.x - box.min.x; labels.push([x + w / 2, it.label]); x += w + 0.6; top = Math.max(top, it.h);
    }
    const W = x - 0.6, lo = top * crop[0], hi = top * crop[1], pad = 0.4, k = H / (hi - lo);
    const cam = new THREE.OrthographicCamera(-pad, W + pad, hi, lo, 0.1, 200); cam.position.set(0, 0, 60);
    const r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    r.outputEncoding = THREE.sRGBEncoding; r.setSize(Math.round((W + 2 * pad) * k), H); r.render(scene, cam);
    const c = document.createElement('canvas'); c.width = r.domElement.width; c.height = H + 44; const g = c.getContext('2d');
    g.fillStyle = '#15151f'; g.fillRect(0, 0, c.width, c.height); g.drawImage(r.domElement, 0, 0);
    g.fillStyle = '#fff'; g.font = '20px sans-serif'; g.textAlign = 'center';
    for (const [cx, t] of labels) g.fillText(t, (cx + pad) * k, H + 29);
    return c.toDataURL('image/png');
  }, { items, base, yaw, H, crop }));
  fs.writeFileSync(out, Buffer.from(url.split(',')[1], 'base64'));
});
