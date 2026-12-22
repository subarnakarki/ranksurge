#!/usr/bin/env node
// Builds the interactive 3D monster viewer into a folder that can be published as a web page or served locally.
// The monsters and props are the M and PROPS lists in monster-viewer/index.html.   node build-monster-viewer.js <out-dir>
const fs = require('fs'), path = require('path');
const { HERE, REPO, MODELS, run } = require('./lib');
const { convert } = require('./fbx-to-glb');
run(async () => {
  const out = process.argv[2]; if (!out) throw new Error('usage: node build-monster-viewer.js <out-dir>');
  const html = fs.readFileSync(path.join(HERE, 'monster-viewer/index.html'), 'utf8');
  const keys = [...html.matchAll(/^ \['([\w-]+)',/gm)].map(m => m[1]), props = [...html.matchAll(/\{f:'([\w-]+)'/g)].map(m => m[1]);
  const src = [...keys.map(k => path.join(MODELS, 'Monsters', k, k)), ...props.map(p => path.join(MODELS, 'Weapons', p))];
  await convert(out, src.map(s => s + '.fbx'));
  for (const s of src) fs.copyFileSync(s + '-base.jpg', path.join(out, path.basename(s) + '-base.jpg'));
  for (const k of keys) fs.copyFileSync(path.join(REPO, 'unity/Assets/Resources/Art/monster-' + k + '.png'), path.join(out, 'monster-' + k + '.png'));
  fs.writeFileSync(path.join(out, 'index.html'), html);
  console.log('built ' + keys.length + ' monsters and ' + props.length + ' props in ' + out);
});
