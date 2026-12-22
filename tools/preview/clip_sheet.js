// node sheet.js outdir ids [clipfilter] [fracs e.g. 0.2f,0.45f,0.7f,0.45b] [cell w] [zoomY,zoomDist]
const {chromium}=require('playwright'),fs=require('fs');const S=process.cwd();const [,,out,idl,filt,fr,cw,zoom]=process.argv;
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:900,height:700}});
p.on('pageerror',e=>console.log('ERR',e.message));
await p.route('**/npm/three@0.147.0/**',r=>r.fulfill({path:S+'/node_modules/three/'+r.request().url().split('three@0.147.0/')[1],contentType:'text/javascript'}));await p.route('**googleapis**',r=>r.abort());
const port=process.env.PORT||8123;await p.goto(`http://localhost:${port}/index.html#`+idl.split(',')[0]);await p.waitForFunction(()=>window.__v?.cur?.name,null,{timeout:90000});
await p.evaluate(()=>document.getElementById('play').click());
for(const id of idl.split(',')){
const url=await p.evaluate(async([id,filt,fr,cw,zoom])=>{const h=__v.roster.find(h=>h.models.some(m=>m.m==id)),m=h.models.find(x=>x.m==id);await __v.load(h,m);
const {R,scene,cam,THREE,FX}=__r;FX.on=false;FX.group.visible=false;const c=__v.cur;const used=['Idle',...m.idles,...m.slots.map(s=>s[0]),'HitReaction','Dead','Running','Walking','Victory'];
let clips=[...new Set([...used,...Object.keys(c.clips).sort()])].filter(x=>c.clips[x]&&x!='BindPose');if(filt=="slots")clips=["Idle","CombatIdle",...m.slots.map(s=>s[0])];else if(filt)clips=clips.filter(x=>filt.split(",").includes(x));
const fs=(fr||'0.2f,0.45f,0.7f,0.45b').split(',');const W=+cw||195,Hh=Math.round(W*1.08);const per=Math.max(1,Math.floor(1580/(W*fs.length)));
const cv=document.createElement('canvas');cv.width=W*fs.length*per;cv.height=Hh*Math.ceil(clips.length/per);const g=cv.getContext('2d');g.font='13px sans-serif';
R.setPixelRatio(1);R.setSize(W,Hh,false);cam.aspect=W/Hh;cam.updateProjectionMatrix();const [zy,zd]=(zoom||'1.55,8').split(',').map(Number);if(!zd)throw Error('zoom is height,distance');
clips.forEach((n,i)=>{__v.clip(n);fs.forEach((f,j)=>{const sl=m.slots.find(s=>s[0]==n);c.t=f[0]=='i'?Math.min(c.dur,Math.max(0,(sl?sl[1]:c.dur/2)+parseFloat(f.slice(1)||0)*(sl?Math.min(1.6,Math.max(1,sl[1]/.5)):c.dur*.8))):parseFloat(f)*c.dur;__r.pose();const v=k=>c.bones[k].getWorldPosition(new THREE.Vector3());const hp=v('Hips'),l=v('LeftUpLeg').sub(v('RightUpLeg'));
let a=0;const d={f:-.6,b:Math.PI+.35,l:Math.PI/2,r:-Math.PI/2,F:0}[f.slice(-1)];a+=d;
cam.position.set(hp.x+Math.sin(a)*zd,zy+.6,hp.z+Math.cos(a)*zd);cam.lookAt(hp.x,zy,hp.z);cam.updateMatrixWorld();FX.group.visible=false;R.render(scene,cam);
const x=((i%per)*fs.length+j)*W,y=Math.floor(i/per)*Hh;g.drawImage(R.domElement,x,y);g.fillStyle='#fff';if(!j)g.fillText((used.includes(n)?'* ':'')+n,x+4,y+14);else g.fillText(f,x+4,y+14);})
g.strokeStyle='#000';g.strokeRect((i%per)*fs.length*W,Math.floor(i/per)*Hh,W*fs.length,Hh)});
return cv.toDataURL('image/jpeg',.88)},[id,filt,fr,cw,zoom]);
fs.mkdirSync(S+'/'+out,{recursive:true});fs.writeFileSync(`${S}/${out}/${id}.jpg`,Buffer.from(url.split(',')[1],'base64'));console.log(id)}
await b.close()})()
