// node slim.mjs src dst clips.json|- ids...  smaller GLBs: quantized, and only the listed clips kept
import {NodeIO} from '@gltf-transform/core';import {KHRONOS_EXTENSIONS} from '@gltf-transform/extensions';import {resample,quantize,dedup,weld,prune} from '@gltf-transform/functions';import fs from 'fs';
const [,,src,dst,cl,...ns]=process.argv,keep=cl==='-'?null:JSON.parse(fs.readFileSync(cl));const io=new NodeIO().registerExtensions(KHRONOS_EXTENSIONS);
for(const n of ns){const d=await io.read(`${src}/${n}.glb`);if(keep)for(const a of d.getRoot().listAnimations())if(!keep[n].includes(a.getName())){a.listChannels().forEach(c=>c.dispose());a.listSamplers().forEach(c=>c.dispose());a.dispose()}
await d.transform(weld(),resample({tolerance:3e-4}),dedup(),prune({keepLeaves:true,keepAttributes:true}),quantize({quantizePosition:14,quantizeNormal:8,quantizeTexcoord:12}));await io.write(`${dst}/${n}.glb`,d)}
