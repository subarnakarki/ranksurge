// Library, no command line. Finds the files of a hunter ("haru", "noelle:noelle-sickles", "kai-d:-" for no weapon) or a monster ("boss-ant") for game-look.js.
const path = require('path'), fs = require('fs'), { execFileSync } = require('child_process'), { MODELS, REPO } = require('./lib');
const WORN = { toma: { R: { pos: [0, 0, 0], q: [0, 0, 0, 1] }, L: { pos: [0, 0, 0], q: [0, 0, 0, 1] } }, hollis: { R: { pos: [0, 0, 0], q: [0, 0, 0, 1] } },
  mags: { Spine2: { pos: [0, 0, -.16], q: [0, 0, -.1045, .9945] } }, juno: { one: { bone: 'Spine2', pos: [-.45, .55, -.05], q: [0, .3827, 0, .9239] }, two: { bone: 'Spine2', pos: [.45, .55, -.05], q: [0, .3827, 0, .9239] } } };
const has = f => fs.existsSync(f) ? f : null, W = path.join(MODELS, 'Weapons');
let table; const gripTable = () => table = table || JSON.parse(execFileSync('python3', [path.join(REPO, 'tools/models/author_clips.py'), '--grips-json'], { maxBuffer: 1e8 }));
function hunterItem(a) { const grips = gripTable(); let [id, prop] = a.split(':'); const d = path.join(MODELS, 'Hunters', id, id);
    if (!prop) prop = id.startsWith('kai-') ? id.replace('kai-', 'kai-blade-') : (fs.readdirSync(W).find(f => f.startsWith(id + '-') && f.endsWith('.fbx')) || '-').replace('.fbx', '');
    const g = WORN[id] || grips[id]; if (prop !== '-' && !g) console.log(id + ': no grip for ' + prop + ', drawn without it');
    return { id, fbx: d + '.fbx', tex: d + '-base.jpg', normal: has(d + '-normal.png'), ms: has(d + '-metallic-smoothness.png'), face: has(d + '-face.png'),
      prop: prop !== '-' && g ? { fbx: path.join(W, prop + '.fbx'), tex: path.join(W, prop + '-base.jpg'), glow: /blade/.test(prop) ? .5 : 0, grips: g } : null }; }
function monsterItem(id) { const d = path.join(MODELS, 'Monsters', id, id);
  return { id, fbx: d + '.fbx', tex: d + '-base.jpg', normal: has(d + '-normal.png'), ms: has(d + '-metallic-smoothness.png'), face: null, prop: null }; }
module.exports = { hunterItem, monsterItem };
