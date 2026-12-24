#!/usr/bin/env node
// Cut-out pictures of hunters for screens and mocks: transparent, weapon in hand, lit the way the game's Hunter shader lights them.
//   node hunter-shots.js <out-dir> <hunter id>[:<weapon prop>|:-] ...      e.g. node hunter-shots.js out haru kai-d noelle:noelle-sickles
// YAW=20 turns them (0 faces you, 180 shows the back), HEIGHT=1100 sets the pixels for a 3 m tall frame (feet 5% up), CLIP=Idle@0.5 the pose,
// RIM=ff7f45 adds coloured light from behind. TURN=24 makes one sheet of that many angles, 6 a row, each frame 2.4 m wide.
// Reads the shipped FBX, textures, painted faces and grips (tools/models/author_clips.py --grips-json). Previews, not in-engine screenshots.
const path = require('path'), fs = require('fs'), { withThree, run } = require('./lib'), { hunterItem } = require('./game-items');
run(async () => {
  const [out, ...ids] = process.argv.slice(2); if (!ids.length) throw new Error('usage: node hunter-shots.js <out-dir> <hunter id>[:<prop>|:-] ...');
  fs.mkdirSync(out, { recursive: true });
  const [clip, at] = (process.env.CLIP || 'Idle@0.5').split('@'), yaw = +(process.env.YAW || 0), H = +(process.env.HEIGHT || 1100), rim = parseInt(process.env.RIM || '0', 16), turns = +(process.env.TURN || 0);
  const items = ids.map(hunterItem);
  await withThree(async (page, base) => { await page.addScriptTag({ path: path.join(__dirname, 'game-look.js') }); for (const it of items) {
    const url = await page.evaluate(async ({ it, base, clip, at, yaw, H, rim, turns }) => {
      const scene = new THREE.Scene(), { turn } = await gameActor({ it, base, clip, at, height: 1.9, rim }); scene.add(turn); turn.rotation.y = yaw * Math.PI / 180;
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
