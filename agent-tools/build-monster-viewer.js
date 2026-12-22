#!/usr/bin/env node
// Builds the interactive 3D monster viewer into a folder that can be published as a web page or served locally.
// The monsters and props are the M and PROPS lists in monster-viewer/index.html.   node build-monster-viewer.js <out-dir> [key ...]
// With keys, only those models are converted again ("none": only the page), to refresh a folder built before.
const fs = require('fs'), path = require('path');
const { HERE, REPO, MODELS, run } = require('./lib');
const { convert } = require('./fbx-to-glb');
run(async () => {
  const out = process.argv[2]; if (!out) throw new Error('usage: node build-monster-viewer.js <out-dir>');
  const html = fs.readFileSync(path.join(HERE, 'monster-viewer/index.html'), 'utf8');
  const keys = [...html.matchAll(/^ \['([\w-]+)',/gm)].map(m => m[1]), props = [...html.matchAll(/\{f:'([\w-]+)'/g)].map(m => m[1]);
  const src = [...keys.map(k => path.join(MODELS, 'Monsters', k, k)), ...props.map(p => path.join(MODELS, 'Weapons', p))];
  const only = process.argv.slice(3), need = src.filter(s => !only.length || only.includes(path.basename(s))).map(s => s + '.fbx');
  if (need.length) await Promise.all([0, 1, 2].map(i => convert(out, need.filter((_, n) => n % 3 === i))));
  for (const s of src) fs.copyFileSync(s + '-base.jpg', path.join(out, path.basename(s) + '-base.jpg'));
  for (const k of keys) {     // card art: bosses have their own, the hive soldier is the "ant", the wolf only has boss art
    const art = [k.startsWith('boss-') && k.slice(5) + '-boss', 'monster-' + (k === 'hive-soldier' ? 'ant' : k), k + '-boss'].filter(Boolean)
      .map(n => path.join(REPO, 'unity/Assets/Resources/Art', n + '.png')).find(f => fs.existsSync(f));
    fs.copyFileSync(art, path.join(out, 'monster-' + k + '.png'));
  }
  fs.writeFileSync(path.join(out, 'index.html'), html);
  fs.copyFileSync(path.join(HERE, 'monster-viewer/fx.js'), path.join(out, 'fx.js'));
  // the game's own tables: death effect cues, and each monster's basic and skill effect keys
  const cs = f => fs.readFileSync(path.join(REPO, 'unity/Assets/Ranksurge/Scripts', f), 'utf8'), deaths = {}, kit = {}, glow = {}, data = cs('Core/GameData.cs');
  for (const m of cs('Game/SkillFx.Deaths.cs').matchAll(/\["([\w-]+)"\] = ((?:"[^"]*"[\s+]*)+),/g)) deaths[m[1]] = [...m[2].matchAll(/"([^"]*)"/g)].map(q => q[1]).join('');
  for (const k of keys) {
    const at = data.indexOf('["' + (k === 'hive-soldier' ? 'ant' : k.replace('boss-', '')) + '"] = new MonsterData'), line = data.slice(at, data.indexOf('} }', at));
    kit[k] = [...line.matchAll(/SkillKind\.\w+, "([\w-]+)"/g)].map(q => q[1]);
    glow[k] = line.match(/glow = "([^"]+)"/)[1];
    kit[k][1] ||= kit[k][0];        // some have only a basic
    if (!deaths[k] || !kit[k][0]) throw new Error('no effects data for ' + k);
  }
  fs.writeFileSync(path.join(out, 'data.js'), 'const FXDATA=' + JSON.stringify({ deaths, kit, glow }, null, 1) + ';\n');
  console.log('built ' + keys.length + ' monsters and ' + props.length + ' props in ' + out);
});
