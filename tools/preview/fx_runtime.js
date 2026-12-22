// Plays the game's skill effects in the preview page. fx_game.js holds the effects themselves, made from
// the C# by fx_port.mjs; this file stands in for the parts of Unity they call: Fx.cs (particles, glowing
// sprites, lines, shake, hit-stop), Tween.cs, the painted effect textures of Art.cs, and coroutines.
// Everything runs in the game's own arena coordinates; toView() takes a point into the viewer.
window.RankFx=function(THREE,makeGame,o){
const AH=3.9,EH=3.3,K=o.height/AH;
// ---------- Unity's value types ----------
class Vector3{constructor(x=0,y=0,z=0){this.x=x;this.y=y;this.z=z}
 get sqrMagnitude(){return this.x*this.x+this.y*this.y+this.z*this.z}get magnitude(){return Math.sqrt(this.sqrMagnitude)}get normalized(){const m=this.magnitude;return m>1e-5?scale(this,1/m):new Vector3()}
 static Lerp(a,b,k){return Vector3.LerpUnclamped(a,b,c01(k))}static LerpUnclamped(a,b,k){return new Vector3(a.x+(b.x-a.x)*k,a.y+(b.y-a.y)*k,a.z+(b.z-a.z)*k)}}
Object.assign(Vector3,{up:new Vector3(0,1,0),right:new Vector3(1,0,0),forward:new Vector3(0,0,1),zero:new Vector3(),one:new Vector3(1,1,1)});
class Color{constructor(r,g,b,a=1){this.r=r;this.g=g;this.b=b;this.a=a}WithA(a){return new Color(this.r,this.g,this.b,a)}
 static Lerp(a,b,k){k=c01(k);return new Color(a.r+(b.r-a.r)*k,a.g+(b.g-a.g)*k,a.b+(b.b-a.b)*k,a.a+(b.a-a.a)*k)}}
Color.white=new Color(1,1,1);
class Quaternion{constructor(m){this.m=m}static Euler(x,y,z){const cy=Math.cos(y*D),sy=Math.sin(y*D),cz=Math.cos(z*D),sz=Math.sin(z*D);return new Quaternion(v=>{const a=v.x*cz-v.y*sz,b=v.x*sz+v.y*cz;return new Vector3(a*cy+v.z*sy,b,-a*sy+v.z*cy)})}}
const D=Math.PI/180,c01=x=>x<0?0:x>1?1:x,scale=(v,k)=>new Vector3(v.x*k,v.y*k,v.z*k);
const $add=(a,b)=>typeof a==='number'?a+b:new Vector3(a.x+b.x,a.y+b.y,a.z+b.z),$sub=(a,b)=>typeof a==='number'?a-b:new Vector3(a.x-b.x,a.y-b.y,a.z-b.z),
 $mul=(a,b)=>a instanceof Quaternion?a.m(b):typeof a==='number'?typeof b==='number'?a*b:$mul(b,a):a instanceof Color?new Color(a.r*b,a.g*b,a.b*b,a.a*b):scale(a,b),$div=(a,b)=>typeof a==='number'?a/b:scale(a,1/b),$by=f=>(a,b)=>f(a)-f(b);
const Mathf={PI:Math.PI,Deg2Rad:D,Sin:Math.sin,Cos:Math.cos,Min:Math.min,Max:Math.max,Lerp:(a,b,k)=>a+(b-a)*c01(k)};
// The same effect every time, so scrubbing back shows the same frame.
let seed=1;const rnd=()=>{seed=seed+0x6D2B79F5|0;let t=Math.imul(seed^seed>>>15,1|seed);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const Random={Range:(a,b)=>a+(b-a)*rnd(),get value(){return rnd()},get insideUnitCircle(){const a=rnd()*Math.PI*2,r=Math.sqrt(rnd());return new Vector3(Math.cos(a)*r,Math.sin(a)*r,0)}};
const Time={deltaTime:0};
const Ease={Linear:t=>t,OutQuad:t=>1-(1-t)*(1-t),InQuad:t=>t*t,OutCubic:t=>1-(1-t)**3,InCubic:t=>t**3,OutExpo:t=>t>=1?1:1-2**(-10*t),OutBack:t=>1+2.70158*(t-1)**3+1.70158*(t-1)**2};
const Palette={Hex:h=>new Color(...[1,3,5].map(i=>parseInt(h.substr(i,2),16)/255))};Object.assign(Palette,{SurgeGold:Palette.Hex('#F5B83D'),SurgeCore:Palette.Hex('#FFF1C2'),Ember:Palette.Hex('#A8432F'),Parchment:Palette.Hex('#E8E1D4')});
const Sfx={Play(){}};

// ---------- coroutines ----------
class WaitForSeconds{constructor(s){this.s=s}}
let co=[];
function go(c){for(;;){const g=c.stack[c.stack.length-1];if(!g){c.done=true;return}const r=g.next();if(r.done){c.stack.pop();continue}const v=r.value;if(v==null)return;if(v instanceof WaitForSeconds){c.wait=v.s;return}c.stack.push(v)}}
function start(g){const c={stack:[g],wait:0,done:false};co.push(c);go(c);return c}
const App={I:{StartCoroutine:start,Cam:{transform:{position:new Vector3(7.6,5.7,-2.3),forward:new Vector3(-.859,-.432,.854).normalized}}}};
const Tween={*Value(d,step,ease=Ease.OutCubic){let t=0;step(ease(0));while(t<d){yield null;t+=Time.deltaTime;step(ease(c01(t/d)))}step(ease(1))},
 *Move(tr,to,d,ease){const from=tr.position;yield Tween.Value(d,k=>{tr.position=Vector3.LerpUnclamped(from,to,k)},ease)},
 *Fade(s,to,d){const c=s.color;yield Tween.Value(d,k=>{s.color=c.WithA(c.a+(to-c.a)*k)})}};

// ---------- Art.cs: the painted effect textures ----------
const len=Math.hypot,inv=(a,b,x)=>c01((x-a)/(b-a)),ss=(a,b,t)=>{t=c01(t);return a+(b-a)*t*t*(3-2*t)};
const hash=(x,y)=>{let h=Math.imul(x,374761393)+Math.imul(y,668265263)|0;h=Math.imul(h^h>>13,1274126177);return((h^h>>16)&0xFFFFFF)/0xFFFFFF};
const noise=(x,y)=>{const i=Math.floor(x),j=Math.floor(y),f=x-i,g=y-j,u=f*f*(3-2*f),v=g*g*(3-2*g),m=(a,b,k)=>a+(b-a)*k;return m(m(hash(i,j),hash(i+1,j),u),m(hash(i,j+1),hash(i+1,j+1),u),v)};
const paint={GlowTex:[128,128,(x,y)=>c01(1-len(x,y))**2.2],SoftDotTex:[64,64,(x,y)=>ss(1,0,inv(.55,1,len(x,y)))],RingTex:[256,256,(x,y)=>Math.exp(-(((len(x,y)-.82)/.07)**2))],
 SparkTex:[128,32,(x,y)=>Math.exp(-y*y*9)*c01(1-Math.abs(x))**1.5],BeamTex:[32,64,(x,y)=>Math.exp(-y*y*6)+.6*Math.exp(-y*y*60)],ShardTex:[64,64,(x,y)=>c01((1-(Math.abs(x)*2.2+Math.abs(y)))*4)],
 PetalTex:[64,64,(x,y)=>c01((1-(x*x/.8+y*y/.25))*3)],PlusTex:[64,64,(x,y)=>Math.abs(x)<.22&&Math.abs(y)<.8||Math.abs(y)<.22&&Math.abs(x)<.8?1:0],
 SmokeTex:[128,128,(x,y)=>c01(1-len(x,y))**1.4*(.55+.45*noise(x*3.1+7,y*3.1+3))],
 SlashTex:[256,256,(x,y)=>{const t=inv(-2.4,1.2,Math.atan2(y,x));if(t<=0||t>=1)return 0;return Math.exp(-(((len(x,y)-.72)/(.02+.16*Math.sin(t*Math.PI)))**2))*t**.7}],
 HexTex:[256,256,(x,y)=>{const r=len(x,y);if(r>1)return 0;let best=9;for(let i=-2;i<=2;i++)for(let j=-2;j<=2;j++){const a=Math.abs(x-(i+(j&1)*.5)*.42),b=Math.abs(y-j*.364);best=Math.min(best,Math.abs(Math.max(a*.866025+b*.5,b)-.21))}return c01(Math.exp(-best*best*4000)*.9+Math.exp(-(((r-.95)/.05)**2))+.12)*ss(0,1,(1-r)*8)}],
 ChainTex:[64,32,(x,y)=>Math.max(Math.abs(len((x+.45)/.55,y/.75)-1)<.22?1:0,Math.abs(x-.55)<.38&&Math.abs(y)<.18?.85:0)]};
const Art={},made={};for(const n in paint)Art[n]=n;
function texture(n){if(made[n])return made[n];const[w,h,f]=paint[n],d=new Uint8Array(w*h*4);for(let y=0,i=0;y<h;y++)for(let x=0;x<w;x++,i+=4){d[i]=d[i+1]=d[i+2]=255;d[i+3]=255*c01(f((x+.5)/w*2-1,(y+.5)/h*2-1))}
 const t=new THREE.DataTexture(d,w,h,THREE.RGBAFormat);t.minFilter=t.magFilter=THREE.LinearFilter;if(n==='ChainTex')t.wrapS=THREE.RepeatWrapping;t.needsUpdate=true;return made[n]=t}

// ---------- Fx.cs ----------
let sprites=[],lines=[],parts=[],trauma=0,stop=0,clock=0;
const smooth=(a,b)=>t=>ss(a,b,t),line=(a,b)=>t=>a+(b-a)*t;
const KIND={Spark:{t:'SparkTex',stretch:1,drag:3.5,g:.35,i:3},Glow:{t:'GlowTex',drag:2.5,i:2.2,size:t=>t<.15?ss(.4,1,t/.15):ss(1,0,(t-.15)/.85)},Ember:{t:'SoftDotTex',drag:.8,g:-.12,i:3},Smoke:{t:'SmokeTex',alpha:1,drag:2,g:-.05,i:1,size:smooth(.5,1.4)},
 Debris:{t:'ShardTex',g:2.2,drag:.5,i:1.6,size:line(1,.6)},Petal:{t:'PetalTex',g:.15,drag:1.5,i:1.4,size:line(1,.4)},Plus:{t:'PlusTex',g:-.25,drag:1,i:2.2},Frost:{t:'ShardTex',g:.6,drag:1.2,i:2.4}};
const drop=x=>{x.dead=true};
const Fx={Kind:Object.fromEntries(Object.keys(KIND).map(k=>[k,k])),OrderBack:-50,OrderFx:60,HitStopMin:.06,HitStopMax:.09,
 Burst(kind,pos,color,count,speed,size,life,dir=90,spread=360,radius=.05,jitter=.5,spin=0){for(let i=0;i<count;i++){const a=(dir+Random.Range(-spread,spread)*.5)*D,off=Random.insideUnitCircle,s=speed*Random.Range(1-jitter,1+jitter);
  parts.push({k:KIND[kind],x:pos.x+off.x*radius,y:pos.y+off.y*radius,z:pos.z,vx:Math.cos(a)*s,vy:Math.sin(a)*s,size:size*Random.Range(.6,1.3),life:life*Random.Range(.7,1.3),t:0,c:color,r:rnd()*360,w:spin*Random.Range(-1,1)})}},
 GlowSprite(tex,pos,color,size,rotation=0,intensity=2.5){const s={tex,color,intensity,transform:{position:pos,localScale:new Vector3(size,size,1),turn:rotation,set rotation(q){const v=q.m(Vector3.right);this.turn=Math.atan2(v.y,v.x)/D},Rotate(x,y,z){this.turn+=z}}};s.gameObject=s;sprites.push(s);return s},
 Flash(tex,pos,color,from,to,d,rotation=0,intensity=2.5,order,ease=Ease.OutCubic,hold=.15){const s=Fx.GlowSprite(tex,pos,color,from,rotation,intensity);start(function*(){yield Tween.Value(d,k=>{const z=from+(to-from)*k;s.transform.localScale=new Vector3(z,z,1);s.color=color.WithA(color.a*(k<hold?1:1-(k-hold)/(1-hold)))},ease);drop(s)}());return s},
 Line(tex,color,width,points,intensity=2.5,tile=false,per=1){const l={tex,startColor:color,widthMultiplier:width,intensity,tile:tile?per:0,p:Array(points).fill(null),SetPosition(i,v){this.p[i]=v}};l.gameObject=l;lines.push(l);return l},
 *Bolt(a,b,color,width=.35,d=.35,seg=12,jag=.35){const l=Fx.Line('BeamTex',color,width,seg+1,4),c=Fx.Line('BeamTex',Color.white,width*.35,seg+1,5),v=$sub(b,a),n=new Vector3(v.y,-v.x,0).normalized;
  for(let t=0;t<d;t+=.04){for(let i=0;i<=seg;i++){const k=i/seg,p=$add(Vector3.Lerp(a,b,k),scale(n,i&&i<seg?Random.Range(-jag,jag)*Math.sin(k*Math.PI):0));l.p[i]=c.p[i]=p}l.startColor=color.WithA(1-t/d);c.startColor=Color.white.WithA(1-t/d);yield new WaitForSeconds(.04)}drop(l);drop(c)},
 *Projectile(a,b,color,size,d,arc=.6,trail='Ember',head='GlowTex'){const core=Fx.GlowSprite(head,a,color,size,0,3),hot=Fx.GlowSprite('GlowTex',a,Color.white,size*.45,0,3);let prev=a;
  for(let t=0;t<d;){t+=Time.deltaTime;const k=c01(t/d),p=$add(Vector3.Lerp(a,b,k),scale(Vector3.up,Math.sin(k*Math.PI)*arc)),v=$sub(p,prev);core.transform.position=hot.transform.position=p;if(v.sqrMagnitude>1e-4)core.transform.turn=Math.atan2(v.y,v.x)/D;Fx.Burst(trail,p,color,2,.6,size*.45,.35,0,360,size*.2);prev=p;yield null}drop(core);drop(hot)},
 Impact(p,c,power=1){Fx.Flash('GlowTex',p,c,.6*power,2.6*power,.28,0,3);Fx.Flash('RingTex',p,c,.4*power,2.8*power,.35,0,2.5);Fx.Burst('Spark',p,Color.Lerp(c,Color.white,.4),Math.trunc(14*power),9*power,.32,.35);Fx.Burst('Glow',p,c,Math.trunc(6*power),2.5,.6*power,.45)},
 Shake(a){trauma=Math.min(1.2,trauma+a)},
 *HitStop(s){stop=Math.max(stop,Math.min(.09,Math.max(.06,s)));yield null}};

const Game=makeGame({Vector3,Color,Quaternion,WaitForSeconds,Mathf,Random,Time,Ease,Palette,Sfx,App,Tween,Art,Fx,Object:{Destroy:drop},Still:()=>true,$add,$sub,$mul,$div,$by});

// ---------- the field: Arena.cs slots, seen with the hunter at the viewer's centre facing its target ----------
const spread=(s,a)=>new Vector3(.7071*s-.7071*a,0,5+.7071*s+.7071*a);
const ALLY=[spread(-2.6,-1.6),spread(-1.52,-3.58),spread(-1.19,1.13)],ENEMY=[spread(3.06,-1.18),spread(1.97,-3.53),spread(1.44,2.11)];
const home=ALLY[0],to=$sub(ENEMY[0],home).normalized,phi=-Math.atan2(-to.x,to.z),cp=Math.cos(phi),sp=Math.sin(phi);
const toView=(x,y,z,v)=>{x=-(x-home.x)*K;z=(z-home.z)*K;return v.set(x*cp+z*sp,y*K,-x*sp+z*cp)};
const group=new THREE.Group(),dummies=[];group.visible=false;
function dummy(at,enemy){const h=(enemy?EH:AH)*K,m=new THREE.MeshStandardMaterial({color:enemy?0x4a1512:0x12304a,roughness:.85}),g=new THREE.Group();
 const body=new THREE.Mesh(new THREE.LatheGeometry([[0,0],[.12,0],[.125,.015],[.03,.03],[.03,.3],[.075,.42],[.07,.55],[.105,.74],[.1,.79],[.035,.83],[.03,.86]].map(p=>new THREE.Vector2(p[0]*h,p[1]*h)),24),m),head=new THREE.Mesh(new THREE.SphereGeometry(.062*h,20,14),m);head.position.y=.92*h;g.add(body,head);group.add(g);
 const u={g,m,flash:0,knock:0,IsEnemy:enemy,h:enemy?EH:AH,home:at,Body:{position:at,localScale:Vector3.one},get Feet(){return this.Body.position},get Center(){return $add(this.Body.position,scale(Vector3.up,this.h*.48))},get Top(){return $add(this.Body.position,scale(Vector3.up,this.h))}};dummies.push(u);return u}
const foes=ENEMY.map(p=>dummy(p,true)),mates=[ALLY[1],ALLY[2]].map(p=>dummy(p,false));
const me={IsEnemy:false,Body:{position:home,localScale:Vector3.one},get Feet(){return this.Body.position},get Center(){return $add(this.Body.position,scale(Vector3.up,AH*.48))},get Top(){return $add(this.Body.position,scale(Vector3.up,AH))}};

// ---------- one attack ----------
let act=null;
function clear(){sprites=[];lines=[];parts=[];co=[];trauma=stop=clock=0;seed=7;act&&(act.main=null,act.end=0);for(const u of[...dummies,me]){u.Body.position=u.home||home;u.flash=u.knock=0}}
/** spec: {fx, kind, glow, melee, ult}; hit: seconds from the start of the action to the contact frame. */
function set(spec,hit){act=null;clear();group.visible=!!spec;if(!spec)return;
 const help=spec.kind==='Heal'||spec.kind==='Shield',ts=help?[me,...mates]:spec.kind==='All'?[foes[1],foes[0],foes[2]]:[foes[0]];
 foes.forEach(u=>u.g.visible=help?spec.fx==='longest-dawn':ts.includes(u));mates.forEach(u=>u.g.visible=help||spec.fx==='full-beam');
 act={...spec,hit,ts,help,end:0,main:null,color:Palette.Hex(spec.glow),reach:Math.max(0,Math.min(ENEMY[0]&&$sub(ENEMY[0],home).magnitude-3.2,4))}}
/** How far the hunter has stepped toward the enemy, in game units: Lunge() and ReturnHome() in the battle screen. */
function stepped(){const a=act,t=clock,back=a.melee?.25:.15,lean=Math.min(.12,a.hit*.4),far=a.melee?a.reach:-back;
 if(t<lean)return-back*Ease.OutQuad(t/lean);if(t<a.hit)return a.melee?-back+(far+back)*Ease.InCubic((t-lean)/(a.hit-lean)):-back;return a.end?far*(1-Ease.OutCubic(c01((t-a.end)/.3))):far}
function sim(dt){clock+=dt;Time.deltaTime=dt;me.Body.position=$add(home,scale(to,stepped()));
 if(!act.main&&clock>=act.hit){Game.setField(()=>[me,...dummies.filter(u=>u.g.visible)]);
  act.main=start(Game.Play(act.fx,act.kind,!!act.ult,me,act.ts,act.color,i=>{const u=act.ts[i];if(u&&u.g){u.flash=1;if(!act.help)u.knock=1}if(!act.help)stop=Math.max(stop,act.ult?.09:.075)}))}
 else{const live=co;co=[];for(const c of live){if(c.wait>0){c.wait-=dt;if(c.wait>0){co.push(c);continue}}const n=co.length;go(c);if(!c.done)co.splice(n,0,c)}}
 if(act.main?.done&&!act.end)act.end=clock;
 for(const p of parts){p.t+=dt;p.vy-=9.81*(p.k.g||0)*dt;const f=Math.max(0,1-(p.k.drag||0)*dt);p.vx*=f;p.vy*=f;p.x+=p.vx*dt;p.y+=p.vy*dt;p.r+=p.w*dt}
 parts=parts.filter(p=>p.t<p.life);sprites=sprites.filter(s=>!s.dead);lines=lines.filter(s=>!s.dead);
 for(const u of dummies){u.flash=Math.max(0,u.flash-dt*4);u.knock=Math.max(0,u.knock-dt*4)}trauma=Math.max(0,trauma-dt*1.8)}
/** Runs dt real seconds; returns how much game time passed (less during a hit-stop). */
function step(dt){let done=0;while(dt>1e-6){const h=Math.min(dt,1/60);let g=h;if(stop>0){stop-=h;g=h*.03}sim(g);done+=g;dt-=h}return done}
function seek(t){if(t<clock-1e-6)clear();while(clock<t-1e-6){stop=0;sim(Math.min(1/60,t-clock))}}

// ---------- drawing ----------
const batches={},fxScene=new THREE.Scene(),VS='attribute vec4 c;varying vec2 u;varying vec4 k;void main(){u=uv;k=c;gl_Position=projectionMatrix*viewMatrix*vec4(position,1.);}';
function batch(tex,alpha){const key=tex+(alpha?'a':'');let b=batches[key];if(b)return b;
 const m=new THREE.ShaderMaterial({uniforms:{t:{value:texture(tex)}},vertexShader:VS,fragmentShader:'uniform sampler2D t;varying vec2 u;varying vec4 k;void main(){float a=texture2D(t,u).a*k.a;gl_FragColor='+(alpha?'vec4(k.rgb,a)':'vec4(k.rgb*a,0.)')+';}',depthTest:false,depthWrite:false,transparent:true,side:THREE.DoubleSide,
  ...(alpha?{}:{blending:THREE.CustomBlending,blendSrc:THREE.OneFactor,blendDst:THREE.OneFactor})});
 b=batches[key]={n:0,cap:0,mesh:new THREE.Mesh(new THREE.BufferGeometry(),m)};b.mesh.frustumCulled=false;b.mesh.renderOrder=alpha?0:1;fxScene.add(b.mesh);return b}
function room(b){if(b.n<b.cap)return;const cap=Math.max(64,b.cap*2),g=new THREE.BufferGeometry(),p=new Float32Array(cap*12),t=new Float32Array(cap*8),c=new Float32Array(cap*16),ix=new Uint32Array(cap*6);if(b.cap){p.set(b.p);t.set(b.t);c.set(b.c)}
 for(let i=0;i<cap;i++)ix.set([0,1,2,2,1,3].map(x=>x+i*4),i*6);g.setAttribute('position',new THREE.BufferAttribute(p,3));g.setAttribute('uv',new THREE.BufferAttribute(t,2));g.setAttribute('c',new THREE.BufferAttribute(c,4));g.setIndex(new THREE.BufferAttribute(ix,1));b.mesh.geometry.dispose();b.mesh.geometry=g;Object.assign(b,{cap,p,t,c})}
const lin=x=>x<=.04045?x/12.92:((x+.055)/1.055)**2.4;
function quad(b,v,u0,u1,color,intensity,alpha){room(b);const i=b.n++;for(let j=0;j<4;j++){b.p.set([v[j].x,v[j].y,v[j].z],i*12+j*3);b.t.set([j&1?u1:u0,j>>1],i*8+j*2)}
 const c=[lin(color.r)*intensity,lin(color.g)*intensity,lin(color.b)*intensity,c01(alpha)];for(let j=0;j<4;j++)b.c.set(c,i*16+j*4)}
const q=[0,1,2,3].map(()=>new THREE.Vector3()),P=new THREE.Vector3(),R=new THREE.Vector3(),U=new THREE.Vector3(),A=new THREE.Vector3(),S=new THREE.Vector3(),W=new THREE.Vector3();
const corners=(x,y)=>{q[0].copy(P).sub(x).sub(y);q[1].copy(P).add(x).sub(y);q[2].copy(P).sub(x).add(y);q[3].copy(P).add(x).add(y);return q};
function build(cam){for(const k in batches)batches[k].n=0;cam.matrixWorld.extractBasis(R,U,W);
 for(const s of sprites){const p=s.transform.position,z=s.transform.localScale.x/2,a=s.transform.turn*D,co=Math.cos(a)*z,si=Math.sin(a)*z,[tw,th]=paint[s.tex],m=Math.max(tw,th),e=tw/m,f=th/m;let i=0;for(const y of[-1,1])for(const x of[-1,1])toView(p.x+x*e*co-y*f*si,p.y+x*e*si+y*f*co,p.z,q[i++]);quad(batch(s.tex),q,0,1,s.color,s.intensity,s.color.a)}
 for(const p of parts){const t=p.t/p.life,z=p.size*(p.k.size?p.k.size(t):ss(1,0,t))*K/2,a=p.c.a*(t<.6?1:(1-t)/.4);toView(p.x,p.y,p.z,P);
  if(p.k.stretch){toView(p.x+p.vx,p.y+p.vy,p.z,A).sub(P);const v=A.length();A.normalize();S.crossVectors(A,W).normalize().multiplyScalar(z);A.multiplyScalar(z*2.2+v*.03);P.sub(A)}else{const r=p.r*D;A.copy(R).multiplyScalar(Math.cos(r)*z).addScaledVector(U,Math.sin(r)*z);S.copy(U).multiplyScalar(Math.cos(r)*z).addScaledVector(R,-Math.sin(r)*z)}
  quad(batch(p.k.t,p.k.alpha),corners(A,S),0,1,p.c,p.k.i,a)}
 for(const l of lines){if(l.p.includes(null))continue;const v=l.p.map(p=>toView(p.x,p.y,p.z,new THREE.Vector3())),n=v.map((x,i)=>new THREE.Vector3().subVectors(v[Math.min(i+1,v.length-1)],v[Math.max(0,i-1)]).cross(A.copy(cam.position).sub(x)).normalize().multiplyScalar(l.widthMultiplier*K/2));let u=0;
  for(let i=1;i<v.length;i++){const w=l.tile?u+v[i].distanceTo(v[i-1])/K*l.tile:i/(v.length-1);q[0].copy(v[i-1]).sub(n[i-1]);q[2].copy(v[i-1]).add(n[i-1]);q[1].copy(v[i]).sub(n[i]);q[3].copy(v[i]).add(n[i]);quad(batch(l.tex),q,u,w,l.startColor,l.intensity,l.startColor.a);u=w}}
 for(const k in batches){const b=batches[k],g=b.mesh.geometry;b.mesh.visible=b.n>0;if(!b.n)continue;for(const a of['position','uv','c'])g.attributes[a].needsUpdate=true;g.setDrawRange(0,b.n*6)}
 for(const u of dummies){toView(u.Body.position.x,0,u.Body.position.z,u.g.position);u.g.position.z+=Math.sin(u.knock*Math.PI)*.3*K;u.m.emissive.setScalar(u.flash*.6)}}
// Bloom as PostFx.cs: only light above 0.95 glows, 1.35 strong, spread wide.
const flat=new THREE.OrthographicCamera(-1,1,1,-1,0,1),tri=new THREE.Mesh(new THREE.PlaneGeometry(2,2)),tScene=new THREE.Scene();tScene.add(tri);tri.frustumCulled=false;
const mat=(f,u)=>new THREE.ShaderMaterial({uniforms:u,depthTest:false,depthWrite:false,vertexShader:'varying vec2 u;void main(){u=uv;gl_Position=vec4(position.xy,0.,1.);}',fragmentShader:'varying vec2 u;'+f});
const blur=mat('uniform sampler2D t;uniform vec2 d;uniform float cut;void main(){vec3 s=vec3(0.);float n=0.;for(int i=-4;i<=4;i++){float w=exp(-float(i*i)/7.);s+=w*max(vec3(0.),texture2D(t,u+d*float(i)).rgb-cut);n+=w;}gl_FragColor=vec4(s/n,1.);}',{t:{value:null},d:{value:new THREE.Vector2()},cut:{value:0}});
const last=mat('uniform sampler2D t,a,b,c;void main(){vec3 x=texture2D(t,u).rgb+1.35*(texture2D(a,u).rgb*.3+texture2D(b,u).rgb*.35+texture2D(c,u).rgb*.35);x=mix(x,.75+.25*(1.-exp(-(x-.75)/.25)),step(.75,x));gl_FragColor=vec4(mix(x*12.92,1.055*pow(max(x,vec3(1e-5)),vec3(1./2.4))-.055,step(.0031308,x)),1.);}',{t:{value:null},a:{value:null},b:{value:null},c:{value:null}});
let rt=null,size='';const buf=new THREE.Vector2();
function render(R,scene,cam,back){R.getDrawingBufferSize(buf);const w=buf.x,h=buf.y;if(size!==w+'x'+h){size=w+'x'+h;rt&&[rt.main,rt.fx,...rt.lv.flat()].forEach(t=>t.dispose());const mk=(d,s)=>new THREE.WebGLRenderTarget(Math.max(2,w/d|0),Math.max(2,h/d|0),{type:THREE.HalfFloatType,depthBuffer:!!s,samples:s||0});rt={main:mk(1,4),fx:mk(2),lv:[4,8,16].map(d=>[mk(d),mk(d)])}}
 const bg=scene.background,at=cam.position.clone(),j=trauma*trauma*.45*K,t=clock*35;scene.background=back;cam.position.x+=(noise(t,.3)-.5)*2*j;cam.position.y+=(noise(.7,t)-.5)*2*j;cam.updateMatrixWorld();build(cam);
 const cc=R.getClearColor(new THREE.Color()),ca=R.getClearAlpha();R.setRenderTarget(rt.main);R.render(scene,cam);R.autoClear=false;R.render(fxScene,cam);R.autoClear=true;R.setClearColor(0,1);R.setRenderTarget(rt.fx);R.render(fxScene,cam);
 let src=rt.fx.texture;const pass=(m,to)=>{tri.material=m;R.setRenderTarget(to);R.render(tScene,flat)};
 rt.lv.forEach(([a,b],i)=>{blur.uniforms.cut.value=i?0:.95;blur.uniforms.t.value=src;blur.uniforms.d.value.set(1/a.width,0);pass(blur,a);blur.uniforms.cut.value=0;blur.uniforms.t.value=a.texture;blur.uniforms.d.value.set(0,1/a.height);pass(blur,b);src=b.texture});
 last.uniforms.t.value=rt.main.texture;['a','b','c'].forEach((n,i)=>last.uniforms[n].value=rt.lv[i][1].texture);pass(last,null);R.setClearColor(cc,ca);scene.background=bg;cam.position.copy(at);cam.updateMatrixWorld()}
const camTo=toView(-.3,1.75,5,new THREE.Vector3()),camAt=toView(7.6,5.7,-2.3,new THREE.Vector3()).sub(toView(-.45,1.65,5.7,P)).multiplyScalar(1.2).add(camTo); // the battle camera's angle
return{group,set,step,seek,render,clear,camAt,camTo,offset:()=>act?stepped()*K:0,get on(){return!!act},get time(){return clock},
 /** True once the effect has played out and the hunter is home. */
 get over(){return!!act&&act.end>0&&clock>act.end+.3&&!parts.length},get count(){return[sprites.length,lines.length,parts.length]}}};
