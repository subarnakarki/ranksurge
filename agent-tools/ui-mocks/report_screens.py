"""The battle report mocks (plans/2026-12-26-battle-report.md). Every fight number is from real fights in fights.json, played by
../battle-report and packed by pack_fights.py. One page draws every state: the fight, the open tab and the open fighter come from its starting state."""
import json, os
from screens import *
FIGHTS = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fights.json')))
HEAL, SHIELD, HURT = '#7EE0B5', KNOW, BAD
STAGE = dict(repeat20=('The Hive Throne', ''), arena=('Against Saltglass Company', ''), repeat=('The Hive Throne', ''), tower=('Gate Tower', ''), win=('The Hive Throne', 'Subway Line 9'), loss=('The Hive Throne', 'Subway Line 9'), many=('Colossus Forge', 'Skyline Towers'))
ART = {k: f'p-{k}.jpg' for k in 'kai haru doha mina noelle toma calla isolde liv ezra kiri diego lio'.split()}
FOE = {'ant': 'soldier.png', 'ant!': 'boss.png', 'wolf': 'wolf.png', 'golem!': 'golem.png', 'rivetling': 'monster-rivetling.png', 'broodling': 'monster-broodling.png'}
STATUS = dict(AtkUp=('Attack up', '+25% attack'), DefDown=('Defense down', '-35% defense'), Burn=('Burn', 'Loses 5% health each turn'), Poison=('Poison', 'Loses 4% health per stack each turn'),
              Stun=('Stun', 'Skips a turn'), Charm=('Charm', 'Skips a turn'), Blind=('Blind', '50% chance each hit misses'), Mark=('Mark', 'Takes 25% more damage'))
TINT = dict(Burn='#FB923C', Poison='#84CC16')

JS = '''
 const ALL=__DATA__, st=this.state, RUNS=ALL.runs, D=RUNS?RUNS[st.run]:ALL, ONE='__ONE__', whole=RUNS&&!st.run;
 const PIC=__PIC__, ST=__ST__, AFF=__AFF__, H=u=>u.hunter, n=v=>Math.round(v).toLocaleString('en-US'), short=v=>v<1e6?n(v):(v/1e6).toFixed(2)+'M', sum=(a,k)=>a.reduce((s,u)=>s+u[k],0);
 const by={}; D.units.forEach(u=>by[u.id]=u); const first=u=>H(u)?u.name.split(' ')[0]:u.name, pic=u=>PIC[u.key+(!H(u)&&u.boss?'!':'')];
 const times=x=>x===1?'once':x===2?'twice':x+' times', turns=x=>x+(x===1?' turn':' turns');
 const chips=(o)=>Object.entries(o).map(([k,c])=>({i:ST[k].i,n:c,t:ST[k].n,l:ST[k].n+', '+times(c)}));
 const dots=o=>['Burn','Poison'].filter(k=>o[k]), bar=x=>x===1?'1 turn':x.toLocaleString('en-US')+' turns';
 const did=u=>{const r=[],g=u.gave;dots(u.ticks).forEach(k=>r.push(k+' did '+n(u.ticks[k])+' damage'));if(u.cost)r.push((g.Stun&&g.Charm?'Stun and Charm':g.Stun?'Stun':'Charm')+' cost them '+turns(u.cost));if(u.madeMiss)r.push('Blind made '+u.madeMiss+(u.madeMiss>1?' hits miss':' hit miss'));if(u.cleansed)r.push('Cleansed '+u.cleansed+(u.cleansed>1?' bad effects':' bad effect'));if(u.pushed)r.push('Took '+bar(u.pushed)+' from the other side');if(u.gained)r.push('Gained '+(u.gained===1?'1 extra turn':u.gained.toLocaleString('en-US')+' extra turns'));return r.join('. ');};
 const felt=u=>{const r=[];dots(u.from).forEach(k=>r.push('Lost '+n(u.from[k])+' health to '+k));if(u.lost)r.push('Lost '+turns(u.lost));if(u.missed)r.push(u.missed+(u.missed>1?' hits missed':' hit missed'));return r.join('. ');};
 const COL=[['dealt','__DEALT__'],['taken','__HURT__'],['healed','__HEAL__'],['shield','__SHIELD__']];
 const tab=st.tab, top=Math.max(1,...D.units.map(u=>tab==='heal'?Math.max(u.healed,u.healGot):tab==='shield'?Math.max(u.shield,u.blocked):Math.max(u.dealt,u.taken)));
 const W=v=>Math.max(v>0?3:0,Math.round(v/top*200));
 const side=(s,name)=>{const all=D.units.filter(u=>u.side===s), best={}; COL.forEach(([k])=>best[k]=Math.max(...all.map(u=>u[k])));
  const rows=all.map(u=>{const r={name:first(u),src:pic(u),fell:whole?(u.falls?'Fell '+times(u.falls):''):u.fell?'Fell turn '+u.fell:'',dim:H(u)?(u.fell?'brightness(.6) saturate(.45)':'none'):u.fell?'brightness(1.15) saturate(.55)':'brightness(1.5)',back:H(u)?'#2A2638':'#5A5472',pos:H(u)?'50% 20%':'50% 0%',open:()=>this.setState({who:u.id}),label:first(u)+', every number',
    cells:COL.map(([k,c])=>({v:short(u[k]),c:u[k]&&u[k]===best[k]?c:u[k]?'__TEXT__':'__DIM__',o:u[k]?1:.75})),used:chips(u.gave),got:chips(u.got),did:did(u),felt:felt(u)};
   r.hasUsed=r.used.length>0;r.hasGot=r.got.length>0;r.hasUsed=r.hasUsed||!!r.did;r.icons=r.used.length>0;r.none=!r.hasUsed&&!r.hasGot;
   if(tab==='dmg'){const bits=[];dots(u.ticks).forEach(k=>bits.push(k+' '+n(u.ticks[k])));bits.push(u.hits?(u.crits||'No')+(u.crits===1?' crit':' crits')+' in '+u.hits+(u.hits===1?' hit':' hits'):'Never hit anyone');
     r.bars=[{l:'Dealt',v:n(u.dealt),a:W(u.dealt-u.overTime),b:W(u.ticks.Burn||0),ca:'__DEALT__',cb:'__BURN__',c:u.ticks.Poison||0},{l:'Taken',v:n(u.taken),a:W(u.taken-u.blocked),b:W(u.blocked),ca:'__HURT__',cb:'__SHIELD__'}];r.note=bits.join('. ');}
   if(tab==='heal'){r.bars=[{l:'Gave',v:n(u.healed),a:W(u.healed),b:0,ca:'__HEAL__',cb:'__HEAL__'},{l:'Got',v:n(u.healGot),a:W(u.healGot),b:0,ca:'__DIM__',cb:'__DIM__'}];r.note=u.healOver?n(u.healOver)+' more went past full health':'';}
   if(tab==='shield'){r.bars=[{l:'Gave',v:n(u.shield),a:W(u.shield),b:0,ca:'__SHIELD__',cb:'__SHIELD__'},{l:'Blocked',v:n(u.blocked),a:W(u.blocked),b:0,ca:'__DIM__',cb:'__DIM__'}];r.note=u.shieldGot?'Got '+n(u.shieldGot)+' of shield':'';}
   if(r.bars&&tab!=='dmg'&&r.bars[0].v==='0')r.bars.shift();if(r.bars)r.bars.forEach(b=>b.p=W(b.c||0));r.noted=!!r.note;return r;});
  const quiet=tab==='heal'?!sum(all,'healed'):tab==='shield'?!sum(all,'shield'):false;
  const total=tab==='heal'?n(sum(all,'healed'))+' healed':tab==='shield'?n(sum(all,'shield'))+' of shield':tab==='dmg'?n(sum(all,'dealt'))+' dealt':'';
  return {name,rows:quiet?[]:rows,quiet,none:tab==='heal'?'Nobody healed':'Nobody shielded',total:quiet?'':total,sums:COL.map(([k])=>({v:short(sum(all,k))}))};};
 const sides=[side('Ally','Your team'),side('Enemy','__FOES__')];
 const tabs=[['all','All'],['dmg','Damage'],['heal','Healing'],['shield','Shields'],['fx','Effects']].map(([k,t])=>({t,on:k===tab,bg:k===tab?'__TEXT__':'rgba(245,240,232,.1)',c:k===tab?'__INK__':'__TEXT__',pick:()=>this.setState({tab:k})}));
 const u=by[st.who]||D.units[0], ids=D.units.map(x=>x.id), step=d=>()=>this.setState({who:ids[(ids.indexOf(u.id)+d+ids.length)%ids.length]});
 const mates=D.units.filter(x=>x.side===u.side), share=(k,of)=>{const t=sum(mates,k);return t&&u[k]?Math.round(u[k]/t*100)+of:'';};
 const list=(o)=>{const m=Math.max(1,...o.map(x=>x.v));return o.sort((a,b)=>b.v-a.v).map(x=>({...x,w:Math.max(3,Math.round(x.v/m*350)),v:n(x.v)}));};
 const ultra=k=>k==='Poison'?'__POISON__':'__BURN__';
 const moves=k=>Object.entries(u.moves).filter(([,m])=>m[k]).map(([t,m])=>({t,s:'Used '+times(m.used),v:m[k],c:k==='damage'?'__DEALT__':k==='healed'?'__HEAL__':'__SHIELD__'}));
 const hits=moves('damage'); Object.entries(u.ticks).forEach(([k,v])=>hits.push({t:k,s:'Over time',v,c:ultra(k)}));if(u.reflected)hits.push({t:'Reflected',s:'Sent back by a shield',v:u.reflected,c:'__SHIELD__'});
 const from=Object.entries(u.from).map(([k,v])=>({t:by[k]?first(by[k]):k,s:'',v,c:by[k]?'__HURT__':ultra(k)}));
 const sec=(t,v,c,s,l,f)=>({t,v:n(v),c:v?c:'__DIM__',s,rows:list(l),facts:f.filter(Boolean).map(x=>({x})),any:v>0});
 const secs=[sec('Damage dealt',u.dealt,'__DEALT__',share('dealt',u.side==='Ally'?"% of the team's":"% of the "+'__FOES__'.toLowerCase()+"'"),hits,[u.hits&&((u.crits||'No')+(u.crits===1?' critical hit':' critical hits')+' in '+u.hits+(u.hits===1?' hit':' hits')),u.best&&('Hardest hit: '+n(u.best)+', '+u.bestMove+' on '+first(by[u.bestOn])),u.missed&&(u.missed+(u.missed>1?' hits':' hit')+' missed because of Blind'),u.kills&&(u.kills===1?'Knocked out 1':'Knocked out '+u.kills)]),
  sec('Damage taken',u.taken,'__HURT__','',from,[u.blocked&&(n(u.blocked)+' of it hit a shield, not health')]),
  sec('Healing given',u.healed,'__HEAL__','',moves('healed'),[u.healOver&&(n(u.healOver)+' more went past full health'),u.healGot&&('Got '+n(u.healGot)+' health back')]),
  sec('Shield given',u.shield,'__SHIELD__','',moves('shield'),[u.shieldGot&&('Got '+n(u.shieldGot)+' of shield')])];
 const fx=o=>Object.entries(o).map(([k,c])=>({i:ST[k].i,t:ST[k].n,d:ST[k].d,n:c}));
 const used=fx(u.gave), got=fx(u.got);
 return {report:!st.who,person:!!st.who,where:'__WHERE__',result:whole?'__WHOLE__':(D.won?'Won in ':D.turns>=500?'Out of time after ':'Lost in ')+D.turns+' turns',run:RUNS?(whole?'All '+(RUNS.length-1)+' '+ONE.toLowerCase()+'s together':ONE+' '+st.run+' of '+(RUNS.length-1)):'',runBack:()=>this.setState({run:(st.run+RUNS.length-1)%RUNS.length}),runOn:()=>this.setState({run:(st.run+1)%RUNS.length}),resultc:D.won?'__SHIELD__':'__HURT__',tabs,all:tab==='all',barsOn:tab==='dmg'||tab==='heal'||tab==='shield',fxOn:tab==='fx',dmgOn:tab==='dmg',sides,
  stay:()=>{},back:()=>this.setState({who:''}),prev:step(-1),next:step(1),
  u:{name:u.name,src:pic(u),pos:H(u)?'50% 12%':'50% 0%',fit:H(u)?'cover':'contain',aff:AFF[u.type],line:u.type+(u.low&&u.low<u.level?', levels '+u.low+' to ':', level ')+u.level,fate:(whole?(u.falls?'Fell in '+u.falls+' of '+u.fights+' '+ONE.toLowerCase()+'s':'Never fell'):u.fell?'Fell at turn '+u.fell:'Stood to the end')+', acted '+times(u.turns),fatec:u.fell||u.falls?'__HURT__':'__SHIELD__',secs,used,got,hasUsed:used.length>0,hasGot:got.length>0,noUsed:!used.length&&!did(u),noGot:!got.length,did:did(u),felt:felt(u),hasDid:!!did(u),hasFelt:!!felt(u)}};'''

NUM = f"{D7};font-variant-numeric:tabular-nums"
def cutbtn(label, click, inner, x): return f'<button onClick="{{{{{click}}}}}" aria-label="{label}" style="position:absolute;{x};top:44px;width:48px;height:48px;border:0;padding:0;display:flex;align-items:center;justify-content:center;background:rgba(11,9,18,.72);cursor:pointer;clip-path:{CUT}">{inner}</button>'
def scroll(top, inner, bottom=84): return f'<div style="position:absolute;left:0;top:{top}px;width:390px;bottom:{bottom}px;overflow-y:auto;scrollbar-width:none"><div style="padding:0 20px 24px">{inner}</div></div>'
PIC = '<img src="{{u.src}}" alt="" style="width:46px;height:50px;object-fit:cover;object-position:{{u.pos}};display:block;flex:none;background:{{u.back}};filter:{{u.dim}};clip-path:' + CUT.replace('12px', '8px') + '">'
FELL = f'<sc-if value="{{{{u.fell}}}}" hint-placeholder-val="{{{{false}}}}"><span style="{X};font-size:13px;color:{HURT}">{{{{u.fell}}}}</span></sc-if>'
ROWST = f'width:100%;border:0;border-top:1px solid rgba(245,240,232,.12);background:none;color:{TEXT};text-align:left;cursor:pointer;padding:8px 0;font-family:\'Nunito Sans\',sans-serif;font-size:15px;line-height:1.35;'
COLS = 'display:grid;grid-template-columns:repeat(4,minmax(0,1fr));text-align:right'
def sides(row, head): return f'<sc-for list="{{{{sides}}}}" as="s" hint-placeholder-count="2"><section style="margin-bottom:18px">{head}<sc-for list="{{{{s.rows}}}}" as="u" hint-placeholder-count="4">{row}</sc-for><sc-if value="{{{{s.quiet}}}}" hint-placeholder-val="{{{{false}}}}"><div style="border-top:1px solid rgba(245,240,232,.12);padding:14px 0;color:{DIM}">{{{{s.none}}}}</div></sc-if></section></sc-for>'
def chip(v): return f'<sc-for list="{{{{{v}}}}}" as="c" hint-placeholder-count="1"><span role="img" aria-label="{{{{c.l}}}}" style="display:flex;align-items:center;gap:3px"><img src="{{{{c.i}}}}" alt="" style="width:20px;height:20px;display:block"><span style="{X};font-size:13px;color:{DIM}">{{{{c.n}}}}</span></span></sc-for>'

ALL = sides(f'''<button onClick="{{{{u.open}}}}" aria-label="{{{{u.label}}}}" style="{ROWST}display:flex;gap:10px;align-items:center">{PIC}<span style="flex:1;min-width:0">
 <span style="display:flex;align-items:center;gap:8px;height:22px"><span style="{X};font-size:15px;white-space:nowrap">{{{{u.name}}}}</span>{FELL}<span style="margin-left:auto;display:flex;gap:7px;align-items:center"><sc-if value="{{{{u.icons}}}}" hint-placeholder-val="{{{{true}}}}"><span style="font-size:13px;color:{DIM}">Used</span></sc-if>{chip("u.used")}</span></span>
 <span style="{COLS};{NUM};font-size:21px;margin-top:3px"><sc-for list="{{{{u.cells}}}}" as="c" hint-placeholder-count="4"><span style="color:{{{{c.c}}}};opacity:{{{{c.o}}}}">{{{{c.v}}}}</span></sc-for></span></span></button>''',
 f'''<div style="position:relative;padding:5px 0 7px 56px"><h2 style="position:absolute;left:0;top:6px;margin:0;{D7};font-size:18px;white-space:nowrap">{{{{s.name}}}}</h2><div style="{COLS};{NUM};font-size:17px;color:{DIM}"><sc-for list="{{{{s.sums}}}}" as="c" hint-placeholder-count="4"><span>{{{{c.v}}}}</span></sc-for></div></div>''')
ALLHEAD = (f'<div style="position:absolute;left:20px;top:164px;width:350px;display:flex;gap:10px;height:26px;align-items:center;{X};font-size:14px"><span style="width:46px"></span><div style="flex:1;{COLS}"><span style="color:{LAMP}">Dealt</span><span style="color:{HURT}">Taken</span><span style="color:{HEAL}">Healed</span><span style="color:{SHIELD}">Shield</span></div></div>')
BARHEAD = f'<div style="display:flex;justify-content:space-between;align-items:baseline;padding-bottom:9px"><h2 style="margin:0;{D7};font-size:22px">{{{{s.name}}}}</h2><span style="{NUM};font-size:18px;color:{DIM}">{{{{s.total}}}}</span></div>'
BARS = sides(f'''<button onClick="{{{{u.open}}}}" aria-label="{{{{u.label}}}}" style="{ROWST}display:flex;gap:10px;align-items:flex-start">{PIC}<span style="flex:1;min-width:0">
 <span style="display:flex;align-items:center;gap:8px"><span style="{X};font-size:15px">{{{{u.name}}}}</span>{FELL}</span>
 <sc-for list="{{{{u.bars}}}}" as="b" hint-placeholder-count="2"><span style="display:flex;align-items:center;height:23px"><span style="width:54px;font-size:13px;color:{DIM}">{{{{b.l}}}}</span><span style="display:flex;gap:2px;width:164px;overflow:hidden"><span style="flex:none;width:calc({{{{b.a}}}}px * .81);height:10px;background:{{{{b.ca}}}}"></span><span style="flex:none;width:calc({{{{b.b}}}}px * .81);height:10px;background:{{{{b.cb}}}}"></span><span style="flex:none;width:calc({{{{b.p}}}}px * .81);height:10px;background:{TINT["Poison"]}"></span></span><span style="margin-left:auto;{NUM};font-size:19px">{{{{b.v}}}}</span></span></sc-for>
 <sc-if value="{{{{u.noted}}}}" hint-placeholder-val="{{{{true}}}}"><span style="display:block;font-size:13px;color:{DIM};margin-top:1px">{{{{u.note}}}}</span></sc-if></span></button>''', BARHEAD)
def key(c, t): return f'<span style="display:flex;align-items:center;gap:6px"><span style="width:12px;height:10px;background:{c}"></span>{t}</span>'
KEY = f'<sc-if value="{{{{dmgOn}}}}" hint-placeholder-val="{{{{false}}}}"><div style="display:flex;gap:14px;font-size:13px;white-space:nowrap;color:{DIM};padding-bottom:14px">{key(LAMP,"Hits")}__OVER__{key(HURT,"Health lost")}{key(SHIELD,"Blocked by shield")}</div></sc-if>'
def fxline(label, v, words): return (f'<span style="display:flex;gap:10px;margin-top:7px"><span style="width:44px;font-size:13px;color:{DIM};flex:none;line-height:24px">{label}</span><span style="flex:1"><span style="display:flex;flex-wrap:wrap;gap:5px 12px"><sc-for list="{{{{{v}}}}}" as="c" hint-placeholder-count="2"><span style="display:flex;align-items:center;gap:5px;height:24px;font-size:14px"><img src="{{{{c.i}}}}" alt="" style="width:24px;height:24px;display:block">{{{{c.t}}}} <span style="{X}">{{{{c.n}}}}</span></span></sc-for></span><span style="display:block;font-size:13px;color:{DIM}">{{{{{words}}}}}</span></span></span>')
FX = sides(f'''<button onClick="{{{{u.open}}}}" aria-label="{{{{u.label}}}}" style="{ROWST}display:flex;gap:10px;align-items:flex-start">{PIC}<span style="flex:1;min-width:0"><span style="display:flex;align-items:center;gap:8px"><span style="{X};font-size:15px">{{{{u.name}}}}</span>{FELL}</span>
 <sc-if value="{{{{u.hasUsed}}}}" hint-placeholder-val="{{{{true}}}}">{fxline("Used", "u.used", "u.did")}</sc-if><sc-if value="{{{{u.hasGot}}}}" hint-placeholder-val="{{{{true}}}}">{fxline("Got", "u.got", "u.felt")}</sc-if>
 <sc-if value="{{{{u.none}}}}" hint-placeholder-val="{{{{false}}}}"><span style="display:block;font-size:13px;color:{DIM};margin-top:6px">No effects, used or got</span></sc-if></span></button>''', BARHEAD)
TABS = f'<div role="group" aria-label="What to show" style="position:absolute;left:20px;top:108px;width:350px;display:flex;gap:5px"><sc-for list="{{{{tabs}}}}" as="t" hint-placeholder-count="5"><button onClick="{{{{t.pick}}}}" aria-pressed="{{{{t.on}}}}" style="flex:1 1 auto;height:46px;min-width:46px;padding:0 8px;border:0;background:{{{{t.bg}}}};color:{{{{t.c}}}};{X};font-size:14px;cursor:pointer;clip-path:{CUT.replace("12px", "9px")}">{{{{t.t}}}}</button></sc-for></div>'

def effects(title, v, has, none, words, hasw): return (f'<section style="border-top:1px solid rgba(245,240,232,.16);padding:14px 0 16px"><h2 style="margin:0;{D7};font-size:23px">{title}</h2><sc-if value="{{{{u.{none}}}}}" hint-placeholder-val="{{{{false}}}}"><div style="color:{DIM};font-size:14px;margin-top:4px">None</div></sc-if>'
  f'<sc-for list="{{{{u.{v}}}}}" as="e" hint-placeholder-count="2"><div style="display:flex;align-items:center;gap:12px;margin-top:10px"><img src="{{{{e.i}}}}" alt="" style="width:38px;height:38px;display:block"><div style="flex:1"><div style="{X};font-size:15px">{{{{e.t}}}}</div><div style="font-size:13px;color:{DIM}">{{{{e.d}}}}</div></div><div style="{NUM};font-size:24px">{{{{e.n}}}}</div></div></sc-for>'
  f'<sc-if value="{{{{u.{hasw}}}}}" hint-placeholder-val="{{{{false}}}}"><div style="font-size:14px;margin-top:10px">{{{{u.{words}}}}}</div></sc-if></section>')
SECS = f'''<sc-for list="{{{{u.secs}}}}" as="s" hint-placeholder-count="4"><section style="border-top:1px solid rgba(245,240,232,.16);padding:14px 0 16px"><div style="display:flex;align-items:baseline;gap:10px"><h2 style="margin:0;{D7};font-size:23px;white-space:nowrap">{{{{s.t}}}}</h2><span style="white-space:nowrap;font-size:13px;color:{DIM}">{{{{s.s}}}}</span><span style="margin-left:auto;{NUM};font-size:28px;color:{{{{s.c}}}}">{{{{s.v}}}}</span></div>
 <sc-for list="{{{{s.rows}}}}" as="r" hint-placeholder-count="3"><div style="margin-top:9px"><div style="display:flex;align-items:baseline;gap:8px;font-size:15px"><span>{{{{r.t}}}}</span><span style="font-size:13px;color:{DIM}">{{{{r.s}}}}</span><span style="margin-left:auto;{NUM};font-size:19px">{{{{r.v}}}}</span></div><div style="width:{{{{r.w}}}}px;height:6px;margin-top:3px;background:{{{{r.c}}}}"></div></div></sc-for>
 <sc-for list="{{{{s.facts}}}}" as="f" hint-placeholder-count="1"><div style="font-size:14px;color:{DIM};margin-top:8px">{{{{f.x}}}}</div></sc-for></section></sc-for>'''
def foot(label, href='', click=''): return f'<div style="position:absolute;left:20px;bottom:20px;width:350px">{quiet(label, href=href, click=click, st="width:100%;min-height:54px;background:#231F31;font-size:16px;")}</div>'

def report(file, title, fight, tab='all', who='', run=0, one='Fight', foes='Enemies', whole='', res=None):
    d = FIGHTS[fight]; runs = d.get('runs'); every = [u for r in runs for u in r['units']] if runs else d['units']; 
    pics = {**{u['key'] + ('!' if not u['hunter'] and u['boss'] else ''): '[[' + (ART if u['hunter'] else FOE)[u['key'] + ('!' if not u['hunter'] and u['boss'] else '')] + ']]' for u in every}}
    dump = lambda o: json.dumps(o, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    js = JS.replace('__DATA__', dump(d)).replace('__PIC__', dump(pics)).replace('__ST__', dump({k: dict(n=n, d=t, i=f'[[status-{k.lower()}.png]]') for k, (n, t) in STATUS.items()}))
    js = js.replace('__AFF__', dump({t: f'[[aff-{t.lower()}.png]]' for t in sorted({u['type'] for u in every})})).replace('__WHERE__', STAGE[fight][0].replace("'", "\\'")).replace('__ONE__', one).replace('__FOES__', foes).replace('__WHOLE__', whole)
    for k, v in dict(DEALT=LAMP, TEXT=TEXT, DIM=DIM, INK=INK, HURT=HURT, HEAL=HEAL, SHIELD=SHIELD, POISON=TINT['Poison'], BURN=TINT['Burn']).items(): js = js.replace(f'__{k}__', v)
    if res is None: res = ('ReportWin' if d['won'] else 'ReportLoss')
    picker = '' if not runs else f'<div style="position:absolute;left:20px;bottom:20px;width:350px;height:54px;display:flex;align-items:center;background:#231F31;clip-path:{CUT}">' + ''.join(f'<button onClick="{{{{{c}}}}}" aria-label="{l}" style="width:64px;height:54px;border:0;background:none;display:flex;align-items:center;justify-content:center;cursor:pointer;order:{o}">{icon("line-back", 22, t)}</button>' for c, l, o, t in (('runBack', f'Previous {one.lower()}', 0, ''), ('runOn', f'Next {one.lower()}', 2, 'transform:scaleX(-1)'))) + f'<span aria-live="polite" style="order:1;flex:1;text-align:center;{X};font-size:15px">{{{{run}}}}</span></div>'
    key_ = KEY.replace('__OVER__', ''.join(key(TINT[k], k) for k in TINT if any(u['gave'].get(k) for u in every))).replace('Blocked by shield', 'Blocked')
    turn = '<div style="position:absolute;left:20px;bottom:20px;width:350px;display:flex;gap:8px">' + ''.join(f'<button onClick="{{{{{c}}}}}" style="flex:1;height:54px;border:0;display:flex;align-items:center;justify-content:center;gap:8px;background:#231F31;color:{TEXT};{X};font-size:16px;cursor:pointer;clip-path:{CUT}">{l}</button>' for c, l in (('prev', icon('line-back', 20) + 'Previous'), ('next', 'Next' + icon('line-back', 20, 'transform:scaleX(-1)')))) + '</div>'
    body = (f'<sc-if value="{{{{report}}}}" hint-placeholder-val="{{{{true}}}}">{back(res + ".dc.html") if res else cutbtn("Back to the result", "stay", icon("line-back", 24), "left:12px")}'
      f'<h1 style="position:absolute;left:74px;top:43px;margin:0;{D};font-size:32px">Battle report</h1><div style="position:absolute;left:74px;top:78px;font-size:14px;color:{DIM};white-space:nowrap">{{{{where}}}}. <span style="{X};color:{{{{resultc}}}}">{{{{result}}}}</span></div>{TABS}'
      f'<sc-if value="{{{{all}}}}" hint-placeholder-val="{{{{true}}}}">{ALLHEAD}{scroll(194, ALL)}</sc-if><sc-if value="{{{{barsOn}}}}" hint-placeholder-val="{{{{false}}}}">{scroll(172, key_ + BARS)}</sc-if><sc-if value="{{{{fxOn}}}}" hint-placeholder-val="{{{{false}}}}">{scroll(172, FX)}</sc-if>{picker or foot("Back to the result", href=res + ".dc.html" if res else "", click="" if res else "{{stay}}")}</sc-if>'
      f'<sc-if value="{{{{person}}}}" hint-placeholder-val="{{{{false}}}}"><img src="{{{{u.src}}}}" alt="" style="position:absolute;right:0;top:0;width:250px;height:216px;object-fit:{{{{u.fit}}}};object-position:{{{{u.pos}}}}">{shade(f"linear-gradient(90deg,{INK} 36%,rgba(11,9,18,.2) 75%),linear-gradient(0deg,{INK} 628px,rgba(11,9,18,0) 720px)")}'
      f'{cutbtn("Back to the report", "back", icon("line-back", 24), "left:12px")}'
      f'<h1 style="position:absolute;left:20px;top:104px;margin:0;width:250px;{D};font-size:36px;line-height:.95">{{{{u.name}}}}</h1><div style="position:absolute;left:20px;top:176px;font-size:14px;line-height:19px"><div style="display:flex;gap:6px;align-items:center"><img src="{{{{u.aff}}}}" alt="" style="width:20px;height:20px">{{{{u.line}}}}</div><div style="{X};color:{{{{u.fatec}}}}">{{{{u.fate}}}}</div></div>'
      f'{scroll(226, SECS + effects("Effects used", "used", "hasUsed", "noUsed", "did", "hasDid") + effects("Effects got", "got", "hasGot", "noGot", "felt", "hasFelt"))}{turn}</sc-if>')
    screen(file, title, body, js, json.dumps(dict(tab=tab, who=who, run=run)))

report('Report', 'Battle report', 'win')
report('ReportDamage', 'Damage', 'win', 'dmg')
report('ReportHealing', 'Healing', 'win', 'heal')
report('ReportShields', 'Shields', 'win', 'shield')
report('ReportEffects', 'Effects', 'win', 'fx')
report('ReportHaru', 'One hunter', 'win', who='a1')
report('ReportNarae', 'One hunter who heals', 'win', who='a3')
report('ReportBoss', 'One enemy', 'win', who='e1')
report('ReportLost', 'Report after a loss', 'loss')
report('ReportManyAll', 'The busiest fight', 'many', res='')
report('ReportMany', 'The busiest fight, effects', 'many', 'fx', res='')

# ---------- The two result pages as built, with one new button ----------
def cells(rows): return '<div style="display:flex;gap:6px">' + ''.join(f'<div style="flex:1;background:#201E27;clip-path:{CUT};text-align:center;padding-bottom:7px">{face(k, 83, 66, "width:100%;")}<div style="{X};font-size:14px;margin-top:5px">{n}</div><div style="{X};font-size:13px;color:{c}">{t}</div></div>' for k, n, t, c in rows) + '</div>'
def three(a, b): return f'<div style="display:flex;gap:7px;margin-bottom:9px">{quiet(a, click="{{none}}", st="flex:1;padding:0 4px;")}{quiet("Report", href="REPORT.dc.html", st="flex:1;padding:0 4px;")}{quiet(b, click="{{none}}", st="flex:1;padding:0 4px;")}</div>'
def result(file, title, head, sub, glow, mid, a, b, main, rep, top):
    screen(file, title, f'<div style="position:absolute;left:0;top:0;width:390px;height:300px;background:radial-gradient(ellipse 300px 190px at 50% 0,{glow},transparent)"></div><div style="position:absolute;left:20px;top:{top}px;width:350px"><h1 style="margin:0;{D};font-size:44px;line-height:1">{head}</h1><div style="color:{DIM};margin:8px 0 14px">{sub}</div>{mid}</div>'
      f'<div style="position:absolute;left:20px;bottom:16px;width:350px">{three(a, b).replace("REPORT", rep)}{main}</div>', 'return {none:()=>{}};')
def paid(ic, v, t): return f'<div style="flex:1;display:flex;align-items:center;gap:6px;background:#201E27;clip-path:{CUT};padding:9px 6px">{icon(ic, 28)}<div><div style="{D};font-size:23px">{v}</div><div style="font-size:13px;color:{DIM}">{t}</div></div></div>'
lv = lambda k, n, l: (k, n, f'Level {l}', DIM)
result('ReportWin', 'Won, with the new Report button', 'Hive Knight is down', 'Subway Line 9, last breach', 'rgba(255,127,69,.42)', cells([lv('kai', 'Kai', 38), lv('haru', 'Haru', 34), lv('doha', 'Gunho', 34), lv('mina', 'Narae', 34)])
  + f'<div style="display:flex;gap:6px;margin-top:9px">{paid("cur-crystals", "582", "Crystals")}{paid("cur-gold", "360", "Gold")}{paid("cur-xp", "198", "XP")}</div>'
  + f'<div style="display:flex;align-items:center;gap:12px;margin-top:9px;background:#201E27;clip-path:{CUT};padding:12px">{icon("forged-hive-knight-s-crest", 56)}<div><div style="{X};font-size:15px">Hive Knight\'s Crest</div><div style="font-size:14px;color:{DIM}">Legendary helm</div></div></div>', 'Map', 'Fight again', go('Next breach', click='{{none}}', h=66, sub='Rooftop Garden'), 'Report', 110)
def fix(k, t, s, on): return f'<div style="display:flex;align-items:center;gap:12px;height:62px;margin-top:7px;background:{"#231F31" if on else "#201E27"};clip-path:{CUT};box-shadow:{"inset 0 0 0 2px " + KNOW if on else "none"}">{face(k, 62, 62)}<div style="flex:1"><div style="{X};font-size:15px">{t}</div><div style="font-size:14px;color:{DIM}">{s}</div></div><span style="{X};font-size:14px;margin-right:14px;color:{KNOW if on else DIM}">{"Picked" if on else "Pick"}</span></div>'
L = {u['key']: u for u in FIGHTS['loss']['units'] if u['side'] == 'Ally'}; order = sorted(L.values(), key=lambda u: u['fell']); worst = max(L.values(), key=lambda u: u['taken'])
nm = lambda u: u['name'].split()[0]
result('ReportLoss', 'Lost, with the new Report button', f'The line broke at turn&nbsp;{order[0]["fell"]}', 'Subway Line 9, last breach', 'rgba(255,135,146,.3)', f'<div style="margin-bottom:14px">{nm(order[0])} fell first. {nm(worst)} took the most damage, {worst["taken"]:,}. Nobody healed.</div>'
  + cells([(u['key'], nm(u), f'Turn {u["fell"]}', BAD) for u in order]) + f'<h2 style="{D7};font-size:23px;margin:16px 0 0">What to change</h2>' + fix('mina', 'Bring a healer', 'Narae in for Bram', True) + fix('haru', 'Train Haru', 'To level 35', False), 'Leave', 'Change team', go('Bring Narae and retry', click='{{none}}', h=60), 'ReportLost', 44)

# ---------- The arena, repeat runs, and any fight still to come ----------
A, R = FIGHTS['arena']['rival'], FIGHTS['repeat']
def chain(d): return f'Won {d["wins"]} of {d["asked"]}' if d['runs'][-1]['won'] else f'Won {d["wins"]}, then lost'  # as RepeatResult.cs
def money(ic, t): return f'<span style="display:flex;align-items:center;gap:6px;{X};font-size:16px">{icon(ic, 26)}{t}</span>'
def popup(file, title, h, inner, pair, rep, main):
    screen(file, title, img('hive.jpg', 'position:absolute;left:0;top:0;width:390px;height:844px;object-fit:cover;filter:brightness(.32)') + f'<div style="position:absolute;left:17px;top:{(844 - h) // 2}px;width:356px;height:{h}px;box-sizing:border-box;padding:18px 17px 16px;background:#201E27;clip-path:{CUT};display:flex;flex-direction:column">{inner}'
      f'<div style="margin-top:auto"><div style="display:flex;gap:8px;margin-bottom:9px">{quiet(pair, click="{{none}}", st="flex:1;background:#3B3550;")}{quiet("Report", href=rep + ".dc.html", st="flex:1;background:#3B3550;")}</div>{go(main, click="{{none}}", h=58)}</div></div>', 'return {none:()=>{}};')
popup('ReportArenaWin', 'Arena: the new Report button', 372, f'<h1 style="margin:0;{D};font-size:48px;color:{LAMP}">You won</h1><div style="color:{DIM};margin-top:4px">Against {A["name"]}</div><div style="{D};font-size:31px;color:{HEAL};margin-top:16px">+{A["points"]} points</div><div style="margin-top:4px">{A["tier"]}, {A["total"]} points</div><div style="display:flex;gap:20px;margin-top:16px">{money("cur-crystals", str(A["crystals"]) + " crystals")}{money("cur-gold", format(A["gold"], ",") + " gold")}</div>', 'Home', 'ReportArena', 'Next rival')
best = sorted(R['loot'], key=lambda x: -int(x['rarity']))[:10]
def tile_(x):
    n = x['name']; pic = 'forged-hive-knight-s-crest' if n == "Hive Knight's Crest" else next((v for k, v in {'Mana Ring': 'it-mana-ring', 'Echo Earring': 'it-echo-earring', 'Hunter Coat': 'it-hunter-coat'}.items() if k in n), 'slot-' + x['slot'].lower())
    return f'<div role="img" aria-label="{n}" style="background:#3B3550;clip-path:{CUT.replace("12px", "8px")};height:66px;display:flex;align-items:center;justify-content:center">' + icon(pic, 46, f'border-radius:50%;box-shadow:0 0 0 2px {({"3": "#F5B83D", "2": "#B469F0"}).get(x["rarity"], "#8E86A0")}') + '</div>'
EXTRA = [f'Evolve stones +{R["stones"]}', 'Cores: ' + '&nbsp; '.join(f'<span style="color:{c}">{k} +{R["cores"][k]}</span>' for k, c in (('Ember', '#FF8A5C'), ('Frost', '#8FD8F5'), ('Storm', '#B9A2FF')) if k in R['cores']), f'Daily quest done: +{R["dailyQuestCrystals"]} crystals']
popup('ReportRepeatWin', 'Repeat runs: the new Report button', 610, f'<h1 style="margin:0;{D};font-size:40px;color:{LAMP}">{chain(R)}</h1><div style="color:{DIM};margin-top:4px">The Hive Throne</div><div style="display:flex;gap:16px;margin-top:14px">{money("cur-gold", format(R["gold"], ","))}{money("cur-xp", R["xp"])}{money("cur-energy", "-" + str(R["energySpent"]))}</div><div style="font-size:14px;margin-top:12px">{"<br>".join(EXTRA)}</div><div style="{X};margin:14px 0 10px">{len(R["loot"])} gear. Tap one to look at it</div><div style="display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:6px">{"".join(map(tile_, best))}</div>{quiet(f"See all {len(R['loot'])}", click="{{none}}", st="margin-top:8px;background:#3B3550;")}', '5 more', 'ReportRepeat', 'Done')
report('ReportArena', 'Report after an arena fight', 'arena', foes='Rivals', res='ReportArenaWin')
report('ReportArenaFx', 'Arena, effects', 'arena', 'fx', foes='Rivals', res='ReportArenaWin')
report('ReportRepeat', 'Report after five repeats', 'repeat', whole=chain(R), res='ReportRepeatWin')
report('ReportRepeatOne', 'One of the five', 'repeat', run=3, whole=chain(R), res='ReportRepeatWin')
report('ReportRepeat20', 'Twenty repeats: numbers past a million', 'repeat20', whole=chain(FIGHTS['repeat20']), res='')
report('ReportTower', 'Example: a climb in the Gate Tower', 'tower', one='Floor', whole='Cleared 3 floors', res='')
