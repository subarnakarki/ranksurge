#!/usr/bin/env node
// Converts game FBX files to GLB for web viewing (mesh, skeleton, all clips; textures stay separate) and prints
// each one's meshes, clips and bind-pose size.   node fbx-to-glb.js <out-dir> <file.fbx>...
const fs = require('fs'), path = require('path');
const { withThree, run } = require('./lib');

function convert(outDir, files) {
  fs.mkdirSync(outDir, { recursive: true });
  return withThree(async page => {
    const infos = [];
    for (const f of files) {
      const r = await page.evaluate(async url => {
        const g = await new THREE.FBXLoader().loadAsync(url), meshes = [];
        g.traverse(m => {
          if (!m.isMesh) return;
          m.geometry = THREE.BufferGeometryUtils.mergeVertices(m.geometry, 1e-4);
          m.material = new THREE.MeshStandardMaterial({ roughness: .75, metalness: 0 });
          meshes.push({ name: m.name, skinned: !!m.isSkinnedMesh, vertices: m.geometry.attributes.position.count, tris: m.geometry.index.count / 3 });
        });
        const size = new THREE.Box3().setFromObject(g).getSize(new THREE.Vector3()).toArray().map(v => +v.toFixed(2));
        const u = new Uint8Array(await new THREE.GLTFExporter().parseAsync(g, { binary: true, animations: g.animations, onlyVisible: false }));
        let s = ''; for (let i = 0; i < u.length; i += 32768) s += String.fromCharCode.apply(null, u.subarray(i, i + 32768));
        return { b64: btoa(s), info: { size, meshes, clips: g.animations.map(a => a.name.split('|').pop() + ' ' + a.duration.toFixed(2) + 's') } };
      }, '/fs' + path.resolve(f));
      fs.writeFileSync(path.join(outDir, path.basename(f, path.extname(f)) + '.glb'), Buffer.from(r.b64, 'base64'));
      infos.push({ file: path.basename(f), ...r.info });
    }
    return infos;
  });
}
module.exports = { convert };
if (require.main === module) run(async () => {
  const [out, ...files] = process.argv.slice(2);
  if (!files.length) throw new Error('usage: node fbx-to-glb.js <out-dir> <file.fbx>...');
  for (const i of await convert(out, files)) console.log(JSON.stringify(i));
});
