import {NodeIO} from '@gltf-transform/core';import {KHRONOS_EXTENSIONS} from '@gltf-transform/extensions';import {resample,quantize,dedup,weld} from '@gltf-transform/functions';import fs from 'fs';
const [,,src,dst,...ns]=process.argv;const io=new NodeIO().registerExtensions(KHRONOS_EXTENSIONS);
for(const n of ns){const d=await io.read(`${src}/${n}.glb`);await d.transform(weld(),resample({tolerance:1e-4}),dedup(),quantize({quantizePosition:16,quantizeNormal:10,quantizeTexcoord:14}));await io.write(`${dst}/${n}.glb`,d)}
