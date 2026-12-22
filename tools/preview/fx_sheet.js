// node fxsheet.js out.jpg id:slot,... [seconds after the hit, comma list] [cell width]
const {chromium}=require('playwright'),fs=require('fs');const S=process.cwd();const [,,out,list,ts='0.05,0.25,0.6',cw='400']=process.argv;
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:900,height:700}});
p.on('pageerror',e=>console.log('ERR',e.message));p.on('console',m=>m.type()=='error'&&!/ERR_FAILED/.test(m.text())&&console.log('C',m.text().slice(0,600)));
await p.route('**/npm/three@0.147.0/**',r=>r.fulfill({path:S+'/node_modules/three/'+r.request().url().split('three@0.147.0/')[1],contentType:'text/javascript'}));await p.route('**googleapis**',r=>r.abort());
await p.goto(`http://localhost:${process.env.PORT||8124}/index.html#`+list.split(':')[0]);await p.waitForFunction(()=>window.__v?.cur?.name,null,{timeout:90000});await p.evaluate(()=>document.getElementById('play').click());
const url=await p.evaluate(async([list,ts,W])=>{const L=list.split(',').map(x=>x.split(':')),T=ts.split(',').map(Number),Hh=Math.round(W*.7),per=Math.max(1,Math.floor(2400/(W*T.length))),cv=document.createElement('canvas');cv.width=W*T.length*per;cv.height=Hh*Math.ceil(L.length/per);const g=cv.getContext('2d');g.font='14px sans-serif';g.fillStyle='#fff';
const {R,cam,FX}=__r;R.setPixelRatio(1);R.setSize(W,Hh,false);cam.aspect=W/Hh;cam.updateProjectionMatrix();let now='';
for(const[i,[id,sl]]of L.entries()){const h=__v.roster.find(h=>h.models.some(m=>m.m==id)),m=h.models.find(x=>x.m==id);if(now!==id)await __v.load(h,m);now=id;const c=__v.cur;__v.clip(m.slots[sl][0],+sl);__v.look(window.VIEW||'battle');
 T.forEach((t,j)=>{const hit=(m.slots[sl][1]-c.a)/c.sp;c.t=Math.min(c.dur,c.a+(hit+t)*c.sp);__r.pose();if(c.t>=c.dur-1e-3)FX.seek(hit+t);R.setSize(W,Hh,false);__r.render();const x=((i%per)*T.length+j)*W,y=Math.floor(i/per)*Hh;g.drawImage(R.domElement,x,y);g.fillText(j?t:id+' '+h.fx.skills[sl].fx+' ('+h.fx.skills[sl].kind+')',x+5,y+16)})}
return cv.toDataURL('image/jpeg',.88)},[list,ts,+cw]);fs.writeFileSync(S+'/'+out,Buffer.from(url.split(',')[1],'base64'));await b.close()})()
