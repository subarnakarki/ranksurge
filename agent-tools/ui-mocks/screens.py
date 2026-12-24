"""The Rank Surge "rift" UI mocks (plans/2026-12-24-rift-ui-redesign.md): eleven 390x844 screens.

No screen tells the player a chance of winning (owner, 2026-12-24). Types, roles, stats and costs are the game's own: Kai 16 and
hunters at level 12, no gear, against the Hive Knight. The battle screen is one real fight, seed 12, turn 14.
[[name]] stands for an asset file; build.py swaps in its address.
"""
INK, INK2, TEXT, DIM = '#0B0912', '#1A1526', '#F5F0E8', '#B9B2C8'
GO, GOINK, LAMP, KNOW, BAD = '#FF7F45', '#1C0903', '#FFCF6B', '#7DE8DF', '#FF8792'
D = "font-family:'Big Shoulders',sans-serif;font-weight:900;letter-spacing:.005em;line-height:1"
D7 = "font-family:'Big Shoulders',sans-serif;font-weight:700;letter-spacing:.01em;line-height:1.05"
X = "font-family:'Nunito Sans X',sans-serif"
TORN = 'polygon(2% 0,100% 0,97.5% 24%,99.2% 41%,96% 66%,98.4% 82%,95% 100%,0 100%,1.6% 70%,.3% 52%,2.6% 28%,1% 14%)'
CUT = 'polygon(0 0,100% 0,100% calc(100% - 12px),calc(100% - 12px) 100%,0 100%)'
EDGE = 'polygon(0 14px,7% 4px,15% 15px,24% 7px,31% 18px,42% 3px,50% 13px,58% 6px,69% 19px,77% 8px,88% 16px,95% 5px,100% 12px,100% 100%,0 100%)'

def img(n, st, alt=''): return f'<img src="[[{n}]]" alt="{alt}" style="{st}">'
def icon(n, s=24, st=''): return img(n + '.png', f'width:{s}px;height:{s}px;display:block;flex:none;{st}')
def go(label, href='', click='', h=60, size=26, st='', sub=''):
    tag, at = ('a', f'href="{href}"') if href else ('button', f'onClick="{click}"')
    s = f'<span style="{X};font-size:14px;line-height:1.1">{sub}</span>' if sub else ''
    return (f'<{tag} {at} style="display:flex;flex-direction:column;align-items:center;justify-content:center;gap:2px;width:100%;height:{h}px;box-sizing:border-box;border:0;'
            f'background:{GO};color:{GOINK};{D};font-size:{size}px;text-decoration:none;cursor:pointer;clip-path:{TORN};{st}"><span>{label}</span>{s}</{tag}>')
def quiet(label, href='', click='', st=''):
    tag, at = ('a', f'href="{href}"') if href else ('button', f'onClick="{click}"')
    return (f'<{tag} {at} style="display:flex;align-items:center;justify-content:center;gap:8px;min-height:48px;padding:0 14px;box-sizing:border-box;border:0;background:rgba(245,240,232,.1);'
            f'color:{TEXT};{X};font-size:15px;text-decoration:none;cursor:pointer;clip-path:{CUT};{st}">{label}</{tag}>')
def back(href): return (f'<a href="{href}" aria-label="Back" style="position:absolute;left:12px;top:44px;width:48px;height:48px;display:flex;align-items:center;justify-content:center;'
                        f'background:rgba(11,9,18,.72);clip-path:{CUT}">{icon("line-back", 24)}</a>')
def bg(n, st=''): return img(n, f'position:absolute;left:0;top:0;width:390px;height:844px;object-fit:cover;{st}')
def shade(css): return f'<div style="position:absolute;left:0;top:0;width:390px;height:844px;background:{css};pointer-events:none"></div>'
def dock(top, inner, st=''):
    return (f'<div style="position:absolute;left:0;top:{top}px;width:390px;height:{844-top}px;filter:drop-shadow(0 -2px 0 {GO}) drop-shadow(0 -8px 16px rgba(255,127,69,.35))">'
            f'<div style="width:390px;height:{844-top}px;background:{INK};clip-path:{EDGE}"></div></div>'
            f'<div style="position:absolute;left:20px;top:{top+28}px;width:350px;bottom:16px;display:flex;flex-direction:column;{st}">{inner}</div>')
def nav(on):
    items = [('Main', 'nav-home', 'City'), ('Hunters', 'nav-hunters', 'Hunters'), ('Breach', 'nav-map', 'Breach'), ('Recruit', 'nav-recruit', 'Recruit'), ('Today', 'nav-missions', 'Today')]
    out = ''
    for f, ic, t in items:
        if f == 'Breach' and on == 'Main':
            out += (f'<a href="Breach.dc.html" style="flex:1.7;height:70px;margin-top:-10px;display:flex;flex-direction:column;align-items:center;justify-content:center;background:{GO};color:{GOINK};'
                    f'text-decoration:none;clip-path:{TORN}"><span style="{D};font-size:27px">Step in</span><span style="{X};font-size:13px">Hive Knight</span></a>')
            continue
        lit = f == on
        out += (f'<a href="{f}.dc.html" style="flex:1;height:64px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:3px;color:{TEXT if lit else DIM};text-decoration:none;'
                f'{X};font-size:13px;box-shadow:{"inset 0 3px 0 " + TEXT if lit else "none"}">{icon(ic, 26, "" if lit else "opacity:.72")}<span>{t}</span></a>')
    return f'<nav style="position:absolute;left:0;top:772px;width:390px;height:72px;padding:0 6px;box-sizing:border-box;display:flex;align-items:flex-start;background:{INK}">{out}</nav>'
def purse(energy=True):
    def one(ic, v): return f'<span style="display:flex;align-items:center;gap:5px">{icon(ic, 22)}{v}</span>'
    return (f'<div style="position:absolute;right:14px;top:48px;height:40px;padding:0 14px;display:flex;align-items:center;gap:14px;background:rgba(11,9,18,.72);clip-path:{CUT};{X};font-size:15px;'
            f'font-variant-numeric:tabular-nums">{one("cur-energy", "100") if energy else ""}{one("cur-crystals", "1,240")}{one("cur-gold", "18.6k")}</div>')
def face(k, w, h, st='', alt=''): return img(f'p-{k}.jpg', f'width:{w}px;height:{h}px;object-fit:cover;object-position:50% 20%;display:block;{st}', alt)

S = {}
def screen(file, title, body, js='return {};', state='{}', interactive=True, bgc=INK):
    S[file] = dict(title=title, body=f'<div style="position:relative;width:390px;height:844px;overflow:hidden;background:{bgc};color:{TEXT};font-family:\'Nunito Sans\',sans-serif;font-size:15px;line-height:1.35">{body}</div>',
                   js=f'class Component extends DCLogic {{ constructor(p){{super(p);this.state={state};}} renderVals(){{ {js} }} }}', interactive=interactive)

# ---------- A hunter you can turn (City close-up and the hunter page) ----------
# The game shows the live model; the mock flips through 24 pictures of it, 15 degrees apart (hunter-shots.js TURN=24).
TURN_JS = '''
 const st=this.state, turnTo=a=>this.setState({a}), zoomTo=z=>this.setState({z:Math.max(1,Math.min(2.2,z))});
 const frame=(src,cx,ground,m)=>{const w=m*2.4,h=m*3,i=((Math.round(st.a/15)%24)+24)%24;return {src,x:cx-w/2,y:ground-h*.95,w,h,sw:w*6,sh:h*4,ox:-(i%6)*w,oy:-Math.floor(i/6)*h};};
 const hold={down:e=>{this.d={x:e.clientX,a:st.a};if(e.currentTarget.setPointerCapture&&e.pointerId)try{e.currentTarget.setPointerCapture(e.pointerId)}catch(_){}},move:e=>{if(this.d)turnTo(this.d.a+(e.clientX-this.d.x)*.9);},up:()=>{this.d=null;},left:()=>turnTo(st.a-45),right:()=>turnTo(st.a+45),near:()=>zoomTo(st.z>=2.2?1:st.z+.4)};'''
def turner(v, st=''): return (f'<div style="position:absolute;left:{{{{{v}.x}}}}px;top:{{{{{v}.y}}}}px;width:{{{{{v}.w}}}}px;height:{{{{{v}.h}}}}px;overflow:hidden;{st}"><img src="{{{{{v}.src}}}}" alt="" style="position:absolute;max-width:none;left:{{{{{v}.ox}}}}px;top:{{{{{v}.oy}}}}px;width:{{{{{v}.sw}}}}px;height:{{{{{v}.sh}}}}px"></div>')
def grab(top, h): return f'<div onPointerDown="{{{{hold.down}}}}" onPointerMove="{{{{hold.move}}}}" onPointerUp="{{{{hold.up}}}}" onPointerCancel="{{{{hold.up}}}}" role="img" aria-label="Drag to turn" style="position:absolute;left:0;top:{top}px;width:390px;height:{h}px;touch-action:none;cursor:grab"></div>'
def turnbar(y): return ''.join(f'<button onClick="{{{{hold.{c}}}}}" aria-label="{l}" style="position:absolute;left:{x}px;top:{y + dy}px;width:48px;height:48px;border:0;padding:0;background:rgba(11,9,18,.6);color:{TEXT};{X};font-size:26px;line-height:1;cursor:pointer;clip-path:{CUT}">{t}</button>'
   for c, l, t, x, dy in (('left', 'Turn left', '&#8249;', 14, 0), ('near', 'Zoom', '+', 328, -56), ('right', 'Turn right', '&#8250;', 328, 0)))

# ---------- Home ----------
TEAR = 'polygon(0 60%,8% 47%,14% 54%,25% 27%,33% 35%,46% 7%,55% 18%,69% 1%,78% 20%,89% 13%,100% 29%,100% 47%,92% 55%,86% 48%,75% 80%,66% 71%,53% 98%,43% 85%,30% 93%,21% 75%,10% 80%,0 70%)'
CITY_JS = TURN_JS + '''
 const N={kai:'Kai',haru:'Haru',noelle:'Noelle',toma:'Bram',mina:'Narae',doha:'Gunho',yuna:'Yuna',aya:'Aya',lio:'Lio',jax:'Jax'};
 const F=''' + '{' + ','.join(f"{k}:'[[front-{'kai-d' if k == 'kai' else k}.webp]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax'.split()) + '};' + ' const P={' + ','.join(f"{k}:'[[p-{k}.jpg]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax'.split()) + '''};
 const G=''' + '{' + ','.join(f"{k}:'[[turn-{'kai-d' if k == 'kai' else k}.webp]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax'.split()) + '''};
 const R={kai:'Surge, damage dealer',haru:'Ember, fire burst',noelle:'Frost, damage dealer',toma:'Ember, bruiser, shields',mina:'Frost, healer',doha:'Frost, tank, shields',yuna:'Ember, single-target burst',aya:'Frost, ice, slows',lio:'Storm, slows',jax:'Ember, fire damage'};
 const T=this.state.team, sel=this.state.sel, W=[['Rooftop','[[roof.jpg]]'],['Harbor 7','[[harbor.jpg]]'],['Old Market','[[street.jpg]]']], w=this.state.place;
 // Slots 1 and 2 stand in front, 3 and 4 a step behind. x is the middle of the hunter, f the ground line, m the pixels per metre.
 const spot=[[143,748,151],[251,748,151],[52,722,137],[342,722,137]];
 const team=T.map((k,i)=>{const [x,f,m]=spot[i], pw=m*2.4, ph=m*3; return {src:F[k],name:N[k],x:x-pw/2,y:f-ph*.95,w:pw,h:ph,tx:x-48,ty:f-m*1.95,th:m*1.95,gx:x-58,gy:f-13,ry:f-ph*.05,
   glow:i===sel?'rgba(255,207,107,.95)':'rgba(0,0,0,.6)',pick:()=>this.setState({sel:i,a:0,z:1})};});
 const bench=Object.keys(N).filter(k=>!T.includes(k)).map(k=>({name:N[k],src:P[k],pick:()=>{const t=[...T];t[sel]=k;this.setState({team:t,a:0});}}));
 return {hold,big:frame(sel<0?'':G[T[sel]],195,590,205),z:st.z,role:sel<0?'':R[T[sel]],team,back:[team[2],team[3]],front:[team[0],team[1]],bench,open:sel>=0,shut:sel<0,who:sel<0?'':N[T[sel]],done:()=>this.setState({sel:-1}),place:W[w][0],view:W[w][1],move:()=>this.setState({place:(w+1)%3})};'''
def crew(row): return (f'''<sc-for list="{{{{{row}}}}}" as="t" hint-placeholder-count="2"><img src="{{{{t.src}}}}" alt="" style="position:absolute;left:{{{{t.x}}}}px;top:{{{{t.ry}}}}px;width:{{{{t.w}}}}px;height:{{{{t.h}}}}px;transform:scaleY(-1);transform-origin:50% 50%;opacity:.2;filter:blur(2px);pointer-events:none">
  <span style="position:absolute;left:{{{{t.gx}}}}px;top:{{{{t.gy}}}}px;width:116px;height:26px;border-radius:50%;background:radial-gradient(closest-side,{{{{t.glow}}}},transparent)"></span><img src="{{{{t.src}}}}" alt="" style="position:absolute;left:{{{{t.x}}}}px;top:{{{{t.y}}}}px;width:{{{{t.w}}}}px;height:{{{{t.h}}}}px;filter:brightness(1.12);pointer-events:none"></sc-for>''')
screen('Main', 'City', f'<img src="{{{{view}}}}" alt="{{{{place}}}}" style="position:absolute;left:0;top:0;width:390px;height:844px;object-fit:cover;object-position:42% 50%;filter:brightness(1.1)">' + shade('linear-gradient(180deg,rgba(11,9,18,.55) 0,rgba(11,9,18,0) 30%,rgba(11,9,18,0) 72%,rgba(11,9,18,.7) 94%)')
  + '<sc-if value="{{shut}}" hint-placeholder-val="{{true}}">' + f'''<a href="Breach.dc.html" aria-label="Look through the tear: Hive Knight, Subway Line 9" style="position:absolute;left:-10px;top:92px;width:410px;height:252px;display:block;color:{TEXT};text-decoration:none;filter:drop-shadow(0 0 3px #FFE2B8) drop-shadow(0 0 14px {GO}) drop-shadow(0 0 34px rgba(255,90,30,.8))">
  <div style="position:absolute;left:0;top:0;width:410px;height:252px;background:#FFD9A8;clip-path:{TEAR}"></div>
  <div style="position:absolute;left:4px;top:4px;width:402px;height:244px;overflow:hidden;clip-path:{TEAR}">{img("hive.jpg", "position:absolute;left:0;top:-190px;width:402px;filter:brightness(1.15)")}{img("boss.png", "position:absolute;left:196px;top:16px;width:172px;filter:brightness(1.3)", "The Hive Knight waiting on its throne")}
  <div style="position:absolute;left:0;top:0;width:402px;height:244px;background:linear-gradient(90deg,rgba(5,12,8,.72) 25%,rgba(5,12,8,0) 62%)"></div></div>
  <div style="position:absolute;left:62px;top:112px"><div style="{D};font-size:40px;text-shadow:0 2px 8px #000">Hive Knight</div><div style="{X};font-size:15px;margin-top:3px;text-shadow:0 1px 5px #000">Subway Line 9, last breach</div></div></a>'''
  + crew('back') + crew('front') + f'''<sc-for list="{{{{team}}}}" as="t" hint-placeholder-count="4"><button onClick="{{{{t.pick}}}}" aria-label="{{{{t.name}}}}" style="position:absolute;left:{{{{t.tx}}}}px;top:{{{{t.ty}}}}px;width:96px;height:{{{{t.th}}}}px;border:0;padding:0;background:none;cursor:pointer"></button></sc-for>'''
  + f'''<div style="position:absolute;left:14px;top:46px;display:flex;align-items:center;gap:9px;height:44px;padding-right:14px;background:rgba(11,9,18,.72);clip-path:{CUT}">{face("kai", 44, 44, "", "Kai")}<span style="{X};font-size:15px">Kai 16</span></div>''' + purse()
  + f'''<div style="position:absolute;left:14px;top:350px;width:362px;display:flex;justify-content:space-between">''' + ''.join(quiet(t, href=h, click=c, st=f"padding:0 8px;font-size:15px;background:none;clip-path:none;text-shadow:0 1px 3px #000,0 0 10px #000,0 0 3px #000;color:{col}") for t, h, c, col in (("{{place}}", "", "{{move}}", TEXT), ("4 lanterns", "Today.dc.html", "", LAMP), ("Shop", "Main.dc.html", "", TEXT), ("Arena", "Main.dc.html", "", TEXT))) + '</div>'
  + f'''{nav('Main')}</sc-if><sc-if value="{{{{open}}}}" hint-placeholder-val="{{{{false}}}}">'''
  + f'<div style="position:absolute;left:0;top:0;width:390px;height:844px;overflow:hidden"><div style="position:absolute;left:0;top:0;width:390px;height:844px;transform:scale({{{{z}}}});transform-origin:195px 270px"><img src="{{{{view}}}}" alt="" style="position:absolute;left:-60px;top:-190px;width:510px;height:1000px;object-fit:cover;object-position:42% 50%;filter:brightness(.85) blur(2px)"><div style="position:absolute;left:85px;top:566px;width:220px;height:42px;border-radius:50%;background:radial-gradient(closest-side,rgba(255,207,107,.7),transparent)"></div>' + turner('big') + '</div></div>' + grab(100, 500)
  + f'<div style="position:absolute;left:20px;top:48px;pointer-events:none;text-shadow:0 2px 8px #000"><div style="{D};font-size:44px">{{{{who}}}}</div><div style="font-size:15px;margin-top:4px">{{{{role}}}}</div></div>' + turnbar(540)
  + dock(606, f'''<div style="display:flex;align-items:center;justify-content:space-between"><div style="font-size:14px;color:{DIM}">Tap who stands<br>here instead</div><div style="display:flex;gap:8px">{quiet("Train", href="Haru.dc.html")}{quiet("Step back", click="{{done}}")}</div></div>
   <div style="display:flex;gap:7px;margin-top:14px"><sc-for list="{{{{bench}}}}" as="h" hint-placeholder-count="6"><button onClick="{{{{h.pick}}}}" style="flex:1;min-width:0;border:0;padding:0;background:none;color:{TEXT};{X};font-size:13px;cursor:pointer"><img src="{{{{h.src}}}}" alt="" style="display:block;width:100%;height:70px;object-fit:cover;object-position:50% 20%;clip-path:{CUT}"><span style="display:block;margin-top:4px">{{{{h.name}}}}</span></button></sc-for></div>''') + '</sc-if>', CITY_JS, "{team:['kai','haru','noelle','toma'],sel:-1,place:0,a:0,z:1}")

# ---------- Breach ----------
def enemy(n, name, aff, x, y, w, st=''):
    return (img(n, f'position:absolute;left:{x}px;top:{y}px;width:{w}px;{st}', name))
def etag(name, aff, x, y): return (f'<div style="position:absolute;left:{x}px;top:{y}px;display:flex;align-items:center;gap:6px;height:30px;padding:0 10px 0 4px;background:rgba(11,9,18,.78);clip-path:{CUT};{X};font-size:13px">'
                                   f'{icon("aff-" + aff, 22)}{name}</div>')
SEAL = [('Iron', 'No healing', '+15% attack'), ('Restraint', 'No ultimates', '+25% attack'), ('Blood', 'Start at half health', '+30% attack')]
seals = ''.join(f'''<button onClick="{{{{s{i}.flip}}}}" aria-label="Oath of {n}: {a}, {b}" style="flex:1;height:104px;padding:0;border:0;background:none;color:{TEXT};cursor:pointer;display:flex;flex-direction:column;align-items:center;gap:3px;font-family:'Nunito Sans',sans-serif">
<span style="position:relative;display:block;width:76px;height:52px;filter:drop-shadow(0 2px 2px #000)"><span style="position:absolute;left:0;top:18px;width:76px;height:14px;border-radius:50%;background:radial-gradient(closest-side,#FFE2B8,rgba(255,127,69,0));opacity:{{{{s{i}.o}}}}"></span><span style="position:absolute;left:14px;top:{{{{s{i}.t0}}}}px;width:4px;height:{{{{s{i}.h}}}}px;border-radius:2px;background:{{{{s{i}.k}}}};transform:rotate({{{{s{i}.r0}}}}deg)"></span><span style="position:absolute;left:36px;top:{{{{s{i}.t1}}}}px;width:4px;height:{{{{s{i}.h}}}}px;border-radius:2px;background:{{{{s{i}.k}}}};transform:rotate({{{{s{i}.r1}}}}deg)"></span><span style="position:absolute;left:58px;top:{{{{s{i}.t2}}}}px;width:4px;height:{{{{s{i}.h}}}}px;border-radius:2px;background:{{{{s{i}.k}}}};transform:rotate({{{{s{i}.r2}}}}deg)"></span></span>
<span style="{X};font-size:14px;line-height:1.15;color:{{{{s{i}.c}}}}">{a}</span><span style="font-size:13px;line-height:1.1;color:{DIM}">{b}</span></button>''' for i, (n, a, b) in enumerate(SEAL))
def slot(k, name, extra=''): return f'<a href="Team.dc.html" aria-label="Change {name}" style="flex:1;color:{TEXT};text-decoration:none;{X};font-size:13px;text-align:center">{face(k, 80, 72, "clip-path:" + CUT + ";width:100%;" + extra)}<span style="display:block;margin-top:4px">{name}</span></a>'
BREACH_JS = '''
 const m=this.state.m, b=this.state.b;
 const s=i=>{const x=m>>i&1;return {flip:()=>this.setState({m:m^(1<<i)}),o:x?1:0,h:x?17:44,t0:x?2:3,t1:x?34:3,t2:x?4:3,r0:x?-38:24,r1:x?52:24,r2:x?-20:24,k:x?'#FF7F45':'#F5F0E8',c:x?'#FF7F45':'#F5F0E8'};};
 return {s0:s(0),s1:s(1),s2:s(2),bram:!b,gunho:b,swap:()=>this.setState({b:true}),undo:()=>this.setState({b:false}),atk:(m?'+'+((m&1?15:0)+(m&2?25:0)+(m&4?30:0))+'% attack':'No oath taken'),atkc:m?'#FF7F45':'#F5F0E8',
  gap:-6*((m&1)+(m>>1&1)+(m>>2&1))};'''
screen('Breach', 'Breach', bg('hive.jpg', 'height:600px;top:{{gap}}px;filter:brightness(1.15);object-position:50% 45%') + shade('linear-gradient(180deg,rgba(11,9,18,.8) 0,rgba(11,9,18,0) 24%)')
  + enemy('soldier.png', 'Hive Soldier', '', 10, 200, 118) + enemy('boss.png', 'Hive Knight', '', 102, 100, 192) + enemy('wolf.png', 'Breach Wolf', '', 268, 190, 122)
  + back('Main.dc.html') + f'<div style="position:absolute;left:74px;top:42px"><div style="{D};font-size:38px">Hive Knight</div><div style="font-size:14px;margin-top:3px">First win: 582 crystals and boss gear</div></div>'
  + etag('Soldier', 'storm', 16, 318) + etag('Knight', 'storm', 150, 346) + etag('Wolf', 'ember', 292, 318)
  + dock(400, f'''<div style="display:flex;margin-top:-42px">{seals}</div><div style="font-size:14px;color:{DIM};text-align:center;margin-top:4px">Cut a stitch: harder fight, more attack</div>
   <div style="display:flex;justify-content:space-between;align-items:center;margin:14px 0 12px"><span style="display:flex;align-items:center;gap:6px;{X};font-size:15px">{icon("aff-frost", 24)}Frost beats Storm</span><span style="{D7};font-size:21px;color:{{{{atkc}}}}">{{{{atk}}}}</span></div>
   <div style="display:flex;gap:8px">{slot("kai", "Kai")}{slot("haru", "Haru")}{slot("noelle", "Noelle")}<sc-if value="{{{{bram}}}}" hint-placeholder-val="{{{{true}}}}">{slot("toma", "Bram")}</sc-if><sc-if value="{{{{gunho}}}}" hint-placeholder-val="{{{{false}}}}">{slot("mina", "Narae", "box-shadow:inset 0 0 0 3px " + KNOW)}</sc-if></div>
   <div style="margin-top:10px"><sc-if value="{{{{bram}}}}" hint-placeholder-val="{{{{true}}}}">{quiet(f'<span>Nobody here can heal. <span style="color:{KNOW}">Bring Narae</span></span>', click="{{swap}}", st="width:100%")}</sc-if>
   <sc-if value="{{{{gunho}}}}" hint-placeholder-val="{{{{false}}}}">{quiet("Narae is in for Bram. Undo", click="{{undo}}", st="width:100%")}</sc-if></div>
   <div style="margin-top:auto">{go("Step in", href="Battle.dc.html", h=58)}</div>'''), BREACH_JS, '{m:0,b:false}')

# ---------- Team ----------
TEAM_JS = '''
 const N={kai:'Kai',haru:'Haru',noelle:'Noelle',toma:'Bram',mina:'Narae',doha:'Gunho',yuna:'Yuna',aya:'Aya',lio:'Lio',jax:'Jax'};
 const W={doha:['Strong','Shields all'],mina:['Strong','Heals all'],aya:['Strong','Slows'],lio:['Even','Slows'],yuna:['Weak','One target'],jax:['Weak','Burns all']};
 const P=''' + '{' + ','.join(f"{k}:'[[p-{k}.jpg]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax'.split()) + '''};
 const out=this.state.out, inn=this.state.inn;
 const team=['kai','haru','noelle','toma'].map(k=>({name:k===out&&inn?N[inn]:N[k],src:P[k===out&&inn?inn:k],edge:k===out?'#7DE8DF':'transparent',up:k===out?-8:0,pick:()=>this.setState({out:k,inn:null})}));
 const bench=Object.entries(W).map(([k,w])=>({name:N[k],src:P[k],w:w[0],role:w[1],c:w[0]==='Strong'?'#7DE8DF':w[0]==='Weak'?'#FF8792':'#F5F0E8',edge:k===inn?'#7DE8DF':'transparent',pick:()=>this.setState({inn:k})}));
 return {team,bench,outName:N[out]};'''
screen('Team', 'Team', bg('hive.jpg', 'height:420px;filter:brightness(.55);object-position:50% 50%') + back('Breach.dc.html')
  + f'<div style="position:absolute;left:74px;top:46px"><div style="{D};font-size:34px">Who goes in?</div><div style="font-size:14px;margin-top:2px">Against the Hive Knight</div></div>'
  + f'''<div style="position:absolute;left:20px;top:128px;width:350px;display:flex;gap:10px"><sc-for list="{{{{team}}}}" as="t" hint-placeholder-count="4"><button onClick="{{{{t.pick}}}}" style="flex:1;border:0;padding:0;background:none;color:{TEXT};{X};font-size:14px;cursor:pointer;transform:translateY({{{{t.up}}}}px)">
   <span style="display:block;padding:3px;background:{{{{t.edge}}}};clip-path:{CUT}"><img src="{{{{t.src}}}}" alt="" style="display:block;width:100%;height:112px;object-fit:cover;clip-path:{CUT}"></span><span style="display:block;margin-top:6px">{{{{t.name}}}}</span></button></sc-for></div>'''
  + dock(296, f'''<div style="display:flex;justify-content:space-between;align-items:flex-end"><div><div style="{D7};font-size:23px">In {{{{outName}}}}'s place</div><div style="font-size:14px;color:{DIM}">Strong or weak against the Knight's Storm</div></div></div>
   <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px;margin-top:14px"><sc-for list="{{{{bench}}}}" as="h" hint-placeholder-count="6"><button onClick="{{{{h.pick}}}}" aria-label="Try {{{{h.name}}}}" style="position:relative;height:164px;border:0;padding:3px;background:{{{{h.edge}}}};color:{TEXT};cursor:pointer;clip-path:{CUT}">
   <img src="{{{{h.src}}}}" alt="" style="display:block;width:100%;height:158px;object-fit:cover;clip-path:{CUT}"><span style="position:absolute;left:3px;right:3px;bottom:3px;height:74px;background:linear-gradient(0deg,rgba(11,9,18,.95) 20%,rgba(11,9,18,0))"></span>
   <span style="position:absolute;left:10px;right:8px;bottom:9px;text-align:left;{X};font-size:13px;line-height:1.2"><span style="display:block;color:{{{{h.c}}}}">{{{{h.w}}}}</span><span style="display:block;font-size:16px">{{{{h.name}}}}</span><span style="font-family:'Nunito Sans',sans-serif;color:{DIM};white-space:nowrap">{{{{h.role}}}}</span></span></button></sc-for></div>
   <div style="margin-top:auto">{go("Use this team", href="Breach.dc.html", h=58)}</div>'''), TEAM_JS, "{out:'toma',inn:'doha'}")

# ---------- Battle ----------
BATTLE_JS = '''
 const f=this.state.f; const P={a0:'[[p-kai.jpg]]',a1:'[[p-haru.jpg]]',a2:'[[p-noelle.jpg]]',a3:'[[p-doha.jpg]]',e0:'[[soldier.png]]',e1:'[[boss.png]]',e2:'[[wolf.png]]'};
 const Q={a0:'Kai',a1:'Haru',a2:'Noelle',a3:'Gunho',e0:'Soldier',e1:'Hive Knight',e2:'Wolf'};
 const links=['a1','e2','a0','a2','e0','e1','a1','a3'].map((id,i)=>{const dead=f&&id==='e2';const foe=id[0]==='e';return {src:P[id],name:Q[id]+(dead?', will not act':''),dead,size:i?38:56,fit:foe?'contain':'cover',edge:dead?'#4A4458':foe?'#FF8792':i?'#F5F0E8':'#FF7F45',op:dead?.28:1,dy:dead?12:(i%2?5:-5)*(i?1:0),rot:dead?14:0,bar:i<7};});
 const hp=(now,after,max)=>({now:now.toLocaleString('en-US'),cut:now===after?'':'-'+(now-after),keep:100*after/max,lost:Math.max(now===after?0:1.5,100*(now-after)/max)});
 return {links,e0:hp(1966,f?1715:1677,3602),e1:hp(10902,f?10666:10902,11528),e2:hp(140,f?0:140,2654),wolfOp:f?.42:1,
  say:f?'The Wolf falls before its turn. Two links gone.':'Hits the Soldier. The Wolf still goes next.',cast:f?'Solar Flare':'Ember Cleave',
  c0:f?'rgba(245,240,232,.1)':'rgba(255,127,69,.32)',c1:f?'rgba(255,127,69,.32)':'rgba(245,240,232,.1)',p0:()=>this.setState({f:false}),p1:()=>this.setState({f:true})};'''
def hpbar(e, name, x, y, w): return (f'<div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;{X};font-size:13px;text-shadow:0 1px 4px #000,0 0 2px #000"><div style="display:flex;justify-content:space-between;align-items:baseline"><span>{name}</span>'
   f'<span style="{D};font-size:22px;color:{GO}">{{{{{e}.cut}}}}</span></div><div style="display:flex;height:7px;background:rgba(11,9,18,.8)"><div style="width:{{{{{e}.keep}}}}%;background:{BAD}"></div><div style="width:{{{{{e}.lost}}}}%;background:repeating-linear-gradient(115deg,#fff 0 3px,{GO} 3px 6px)"></div></div></div>')
def skill(i, ic, name, note, click=True, c='rgba(245,240,232,.06)'):
    on = f'onClick="{{{{p{i}}}}}"' if click else 'disabled'
    return (f'<button {on} style="flex:1;height:92px;border:0;padding:6px 4px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:3px;background:{c};color:{TEXT if click else DIM};clip-path:{CUT};{X};font-size:13px;line-height:1.1;cursor:pointer">'
            f'{icon(ic, 46, "" if click else "opacity:.4")}<span>{name}</span><span style="font-family:\'Nunito Sans\',sans-serif;color:{DIM}">{note}</span></button>')
def model(k, x, y, h): return img(f'back-{k}.webp', f'position:absolute;left:{x}px;top:{y}px;height:{h}px;filter:brightness(1.05) drop-shadow(0 6px 6px rgba(0,0,0,.6))', k)
screen('Battle', 'Battle', bg('hive.jpg', 'top:-40px;height:720px;filter:brightness(1.1);object-position:60% 50%') + shade('linear-gradient(180deg,rgba(11,9,18,.65) 0,rgba(11,9,18,0) 18%)')
  + img('boss.png', 'position:absolute;left:206px;top:140px;width:176px', 'Hive Knight') + img('soldier.png', 'position:absolute;left:118px;top:206px;width:104px', 'Hive Soldier')
  + model('doha', 26, 194, 274) + model('noelle', -54, 188, 280) + img('wolf.png', 'position:absolute;left:258px;top:372px;width:126px;opacity:{{wolfOp}}', 'Breach Wolf') + model('kai-d', -72, 268, 312) + model('haru', 34, 262, 320)
  + ''.join(f'<div style="position:absolute;left:{x}px;top:{y}px;width:58px;{X};font-size:13px;line-height:1.2;text-shadow:0 1px 4px #000,0 0 2px #000">{n}<div style="height:6px;background:rgba(11,9,18,.8)"><div style="height:6px;width:{p}%;background:#7EE0B5"></div></div></div>' for n, x, y, p in (('Noelle', 16, 232, 85), ('Gunho', 92, 238, 83), ('Kai', 4, 326, 100), ('Haru', 112, 322, 30)))
  + hpbar('e1', 'Hive Knight', 208, 108, 164) + hpbar('e0', 'Soldier', 112, 178, 92) + hpbar('e2', 'Wolf', 272, 348, 100)
  + f'<div style="position:absolute;left:18px;top:52px;{D7};font-size:22px">Turn 14</div><div style="position:absolute;right:12px;top:44px;display:flex;gap:6px">' + ''.join(quiet(t, click='{{p1}}', st=f'background:rgba(11,9,18,.75);min-width:52px;padding:0 12px') for t in ('Auto', '2x', 'Menu')) + '</div>'
  + dock(570, f'''<div style="position:absolute;left:-8px;top:-6px;width:374px;height:62px;display:flex;align-items:center"><sc-for list="{{{{links}}}}" as="k" hint-placeholder-count="8"><span style="position:relative;flex:none;display:flex;align-items:center;transform:translateY({{{{k.dy}}}}px) rotate({{{{k.rot}}}}deg);opacity:{{{{k.op}}}}">
   <img src="{{{{k.src}}}}" alt="{{{{k.name}}}}" style="display:block;width:{{{{k.size}}}}px;height:{{{{k.size}}}}px;box-sizing:border-box;border:3px solid {{{{k.edge}}}};border-radius:50%;object-fit:{{{{k.fit}}}};background:{INK2}"><sc-if value="{{{{k.bar}}}}" hint-placeholder-val="{{{{true}}}}"><span style="display:block;width:7px;height:6px;margin:0 -2px;border:2px solid {{{{k.edge}}}};border-radius:4px;box-sizing:content-box;flex:none"></span></sc-if></span></sc-for></div>
   <div style="margin-top:58px;{X};font-size:14px;color:{KNOW};min-height:20px">{{{{say}}}}</div>
   <div style="display:flex;gap:8px;margin-top:6px">{skill(0, "skill-ember-cleave", "Ember Cleave", "One enemy", c="{{c0}}")}{skill(1, "skill-solar-flare", "Solar Flare", "All, burn 2", c="{{c1}}")}{skill(2, "skill-supernova", "Supernova", "67% charged", False)}</div>
   <div style="margin-top:auto">{go("Let go to cast {{cast}}", href="Victory.dc.html", h=46, size=20)}</div>'''), BATTLE_JS, '{f:true}')

# ---------- Victory ----------
def tile(ic, v, t): return f'<div style="flex:1;display:flex;align-items:center;gap:8px">{icon(ic, 34)}<div><div style="{D};font-size:24px">{v}</div><div style="font-size:13px;color:{DIM}">{t}</div></div></div>'
screen('Victory', 'Victory', img('map.jpg', 'position:absolute;left:-330px;top:-520px;width:780px;filter:brightness(.36) saturate(.5)') +
  f'<div style="position:absolute;left:0;top:0;width:390px;height:560px;overflow:hidden;-webkit-mask-image:radial-gradient(circle 165px at 226px 352px,#000 55%,transparent);mask-image:radial-gradient(circle 165px at 226px 352px,#000 55%,transparent)">{img("map.jpg", "position:absolute;left:-330px;top:-520px;width:780px;filter:brightness(1.35)", "Subway Line 9 lit up on the map of Kaelport")}</div>'
  + shade('linear-gradient(180deg,rgba(11,9,18,.85) 0,rgba(11,9,18,0) 30%)')
  + f'<div style="position:absolute;left:20px;top:58px;width:350px"><div style="{D};font-size:46px;line-height:.95">Subway Line 9 is running again</div></div>'
  + dock(500, f'''<div style="display:flex">{tile("cur-crystals", "582", "Crystals")}{tile("cur-gold", "360", "Gold")}{tile("cur-xp", "198", "XP")}</div>
   <div style="display:flex;align-items:center;gap:12px;margin-top:18px">{icon("forged-hive-knight-s-crest", 60)}<div style="flex:1"><div style="{X};font-size:16px">Hive Knight's Crest</div><div style="font-size:14px;color:{DIM}">Legendary helm. Haru's slot is empty.</div></div>{quiet("Equip", click="{{eq}}", st="min-width:78px;")}</div>
   <div style="display:flex;align-items:center;gap:12px;margin-top:12px">{img("boss.png", "width:60px;height:60px;object-fit:contain")}<div style="flex:1"><div style="{X};font-size:16px">Its Echo is still here</div><div style="font-size:14px;color:{DIM}">Bind it, and Kai can call on it.</div></div>{quiet("Bind", click="{{eq}}", st="min-width:78px;")}</div>
   <div style="margin-top:auto;display:flex;flex-direction:column;gap:8px">{go("On to Skyline Towers", href="Post.dc.html", h=58)}</div>'''), 'return {eq:()=>{}};')

# ---------- Defeat ----------
chain = ''
for t in range(1, 37):
    brk = {14: 'toma', 25: 'haru', 34: 'kai', 36: 'noelle'}.get(t)
    col = TEXT if t < 14 else ('#8E86A0' if t < 25 else '#5E566F')
    chain += f'<span style="position:absolute;left:{(t-1)*9.6:.1f}px;top:{60 if t % 2 else 62}px;width:9px;height:{10 if t % 2 else 6}px;border:2px solid {BAD if brk else col};border-radius:5px;box-sizing:border-box;transform:rotate({38 if brk else 0}deg)"></span>'
for t, k, x in ((14, 'toma', 103), (25, 'haru', 204), (34, 'kai', 268), (36, 'noelle', 312)):
    chain += (f'<span style="position:absolute;left:{x}px;top:0;width:44px;text-align:center;{X};font-size:13px;color:{BAD if t == 14 else DIM}">{face(k, 40, 40, f"margin:0 auto;border-radius:50%;box-sizing:border-box;border:2px solid {BAD if t == 14 else DIM};" + ("" if t == 14 else "filter:grayscale(.8) brightness(.7);"))}</span>'
              f'<span style="position:absolute;left:{x}px;top:78px;width:44px;text-align:center;{X};font-size:13px;color:{BAD if t == 14 else DIM}">{t}</span>')
DEFEAT_JS = '''
 const i=this.state.i; const A=[['Bring a healer','Nobody healed in 36 turns. Narae can.','Bring Narae and retry'],['Bring more Frost','It hits Storm 30% harder. Gunho, Narae, Aya.','Bring Gunho and retry'],['Train Haru','Weak to Storm, and took the most damage.','Train Haru']];
 return {fix:A.map((a,n)=>({t:a[0],d:a[1],w:n===i?'Picked':'',bg:n===i?'rgba(125,232,223,.17)':'rgba(245,240,232,.07)',pick:()=>this.setState({i:n})})),go:A[i][2],to:i===2?'Haru.dc.html':'Battle.dc.html'};'''
screen('Defeat', 'Defeat', bg('hive.jpg', 'height:520px;filter:grayscale(.75) brightness(.38);object-position:50% 45%') + img('boss.png', 'position:absolute;left:180px;top:34px;width:224px;filter:brightness(.62)', 'Hive Knight')
  + shade('linear-gradient(90deg,rgba(11,9,18,.8) 20%,rgba(11,9,18,.1) 90%)')
  + f'<div style="position:absolute;left:20px;top:62px;width:290px"><div style="{D};font-size:54px;line-height:.94">The line broke at turn 14</div><div style="font-size:15px;margin-top:10px">Bram fell first. After that nobody could shield Haru, who took 4,693 damage, the most of anyone.</div></div>'
  + f'<div style="position:absolute;left:20px;top:290px;width:350px;height:100px" role="img" aria-label="Fight timeline: Bram fell at turn 14, Haru at 25, Kai at 34, Noelle at 36">{chain}</div>'
  + dock(408, f'''<div style="display:flex;justify-content:space-between;align-items:baseline"><span style="{D7};font-size:24px">What to change</span></div>
   <div style="display:flex;flex-direction:column;gap:8px;margin-top:12px"><sc-for list="{{{{fix}}}}" as="f" hint-placeholder-count="3"><button onClick="{{{{f.pick}}}}" style="display:flex;align-items:center;justify-content:space-between;width:100%;min-height:66px;padding:8px 18px 8px 14px;border:0;background:{{{{f.bg}}}};color:{TEXT};text-align:left;cursor:pointer;clip-path:{CUT}">
   <span><span style="display:block;{X};font-size:16px">{{{{f.t}}}}</span><span style="display:block;font-family:'Nunito Sans',sans-serif;font-size:14px;color:{DIM}">{{{{f.d}}}}</span></span><span style="{X};font-size:14px;color:{KNOW}">{{{{f.w}}}}</span></button></sc-for></div>
   <div style="display:flex;gap:8px;margin-top:10px">{quiet("Watch turn 14", href="Battle.dc.html", st="flex:1")}{quiet("Leave", href="Main.dc.html", st="flex:1")}</div>
   <div style="margin-top:auto">{go("{{go}}", href="{{to}}", h=58, size=25)}</div>'''), DEFEAT_JS, '{i:0}')

# ---------- Hunters ----------
HUNT_JS = '''
 const P=''' + '{' + ','.join(f"{k}:'[[p-{k}.jpg]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax sera ezra teo pip dex rowan juno'.split()) + '''};
 const L=this.state.l; const F=[['doha','Gunho','Strong'],['mina','Narae','Strong'],['aya','Aya','Strong'],['noelle','Noelle','Strong'],['kai','Kai','Even'],['lio','Lio','Even'],['haru','Haru','Weak'],['yuna','Yuna','Weak'],['jax','Jax','Weak']];
 const V=[['kai','Kai',16],['haru','Haru',12],['noelle','Noelle',12],['toma','Bram',12],['mina','Narae',12],['doha','Gunho',12],['yuna','Yuna',12],['aya','Aya',12],['lio','Lio',12]];
 const M=[['sera','Sera','S'],['ezra','Ezra','S'],['teo','Teo','?'],['pip','Pip','?'],['dex','Dex','?'],['rowan','Rowan','?'],['juno','Juno','?']];
 const list=(L==='fight'?F:L==='level'?V:M).map(([k,n,v])=>({src:P[k],name:n,v:L==='missing'?'':v,z:L==='fight'?18:30,c:v==='Strong'?'#7DE8DF':v==='Weak'?'#FF8792':'#F5F0E8',f:L==='missing'?'grayscale(1) brightness(.5) blur(5px)':'none',href:k==='haru'?'Haru.dc.html':'Hunters.dc.html'}));
 const chip=(id,t)=>({t,bg:L===id?'#F5F0E8':'rgba(245,240,232,.1)',c:L===id?'#0B0912':'#F5F0E8',pick:()=>this.setState({l:id})});
 return {list,chips:[chip('fight','For Hive Knight'),chip('level','Level'),chip('missing','Not met')],say:L==='fight'?'Against Storm, the Knight\\'s type':L==='level'?'Highest level first':'40 hunters still out there'};'''
screen('Hunters', 'Hunters', f'<div style="position:absolute;left:20px;top:50px;{D};font-size:40px">Hunters</div><div style="position:absolute;right:20px;top:64px;font-size:15px;color:{DIM}">10 of 50 met</div>'
  + f'''<div style="position:absolute;left:20px;top:104px;display:flex;gap:8px"><sc-for list="{{{{chips}}}}" as="c" hint-placeholder-count="3"><button onClick="{{{{c.pick}}}}" style="height:48px;padding:0 15px;border:0;background:{{{{c.bg}}}};color:{{{{c.c}}}};{X};font-size:14px;cursor:pointer;clip-path:{CUT}">{{{{c.t}}}}</button></sc-for></div>
  <div style="position:absolute;left:20px;top:162px;font-size:14px;color:{KNOW}">{{{{say}}}}</div>
  <div style="position:absolute;left:0;top:192px;width:390px;height:580px;overflow:hidden"><div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:0 4px"><sc-for list="{{{{list}}}}" as="h" hint-placeholder-count="9"><a href="{{{{h.href}}}}" style="position:relative;display:block;height:206px;margin-bottom:-14px;color:{TEXT};text-decoration:none;clip-path:polygon(0 14px,100% 0,100% calc(100% - 16px),0 100%)">
  <img src="{{{{h.src}}}}" alt="" style="display:block;width:100%;height:206px;object-fit:cover;filter:{{{{h.f}}}}"><span style="position:absolute;left:0;right:0;bottom:0;height:96px;background:linear-gradient(0deg,rgba(11,9,18,.95) 26%,rgba(11,9,18,0))"></span>
  <span style="position:absolute;left:12px;bottom:26px;{X};font-size:15px">{{{{h.name}}}}</span><span style="position:absolute;right:12px;bottom:23px;{D7};font-size:{{{{h.z}}}}px;color:{{{{h.c}}}}">{{{{h.v}}}}</span></a></sc-for></div></div>''' + nav('Hunters'), HUNT_JS, "{l:'fight'}")

# ---------- Hunter ----------
HARU_JS = TURN_JS + '''
 const C=[850,915,980,1045,1110,1175,1240,1305,1370,1435]; const v=this.state.v; let g=0; for(let i=0;i<v-12;i++) g+=C[i]*3;
 const y=l=>560-(l-8)*30; const set=n=>this.setState({v:Math.max(12,Math.min(22,n))});
 
 return {hold,big:frame('[[turn-haru.webp]]',195,540,205),z:st.z,art:st.art,live:!st.art,sw:st.art?'3D':'Art',flip:()=>this.setState({art:!st.art}),v,atk:Math.round(165.99+14.94*(v-1)),hp:(1800+162*(v-1)).toLocaleString('en-US'),plus:v===12?'':'+'+Math.round(14.94*(v-12))+' attack, +'+(162*(v-12)).toLocaleString('en-US')+' health',gold:g.toLocaleString('en-US'),top:y(v),dark:v>12?y(v):0,up:()=>set(v+1),down:()=>set(v-1),slide:e=>set(+e.target.value),
  on:v>12,label:'Train to '+(v===12?13:v),cost:(v===12?2550:g).toLocaleString('en-US')+' of 18,600 gold'};'''
hf = 'position:absolute;left:-78px;top:0;width:540px;height:675px;object-fit:cover'
line = '<sc-if value="{{on}}" hint-placeholder-val="{{true}}">' + f'<div style="position:absolute;left:0;top:{{{{top}}}}px;width:390px;height:3px;background:{LAMP};box-shadow:0 0 18px 4px rgba(255,180,80,.8)"></div></sc-if>'
screen('Haru', 'Haru', '<sc-if value="{{art}}" hint-placeholder-val="{{false}}">' + img('haru-full.jpg', hf + ';filter:brightness(1.12) saturate(1.1)', 'Haru Kagami with greatsword') +
  f'<div style="position:absolute;left:0;top:0;width:390px;height:{{{{dark}}}}px;overflow:hidden">{img("haru-full.jpg", hf + ";filter:grayscale(.85) brightness(.5)")}</div>' + line + '</sc-if>'
  + '<sc-if value="{{live}}" hint-placeholder-val="{{true}}"><div style="position:absolute;left:0;top:0;width:390px;height:620px;overflow:hidden"><div style="position:absolute;left:0;top:0;width:390px;height:620px;transform:scale({{z}});transform-origin:195px 230px">'
  + img('roof.jpg', 'position:absolute;left:-60px;top:-240px;width:510px;height:1000px;object-fit:cover;object-position:42% 50%;filter:brightness(.8) blur(2px)') + '<div style="position:absolute;left:85px;top:518px;width:220px;height:40px;border-radius:50%;background:radial-gradient(closest-side,rgba(255,207,107,.6),transparent)"></div>'
  + turner('big', 'filter:brightness(1.15)') + '<div style="position:absolute;left:0;top:0;width:390px;height:{{dark}}px;overflow:hidden">' + turner('big', 'filter:grayscale(.6) brightness(.6)') + '</div>' + line + '</div></div></sc-if>'
  + grab(100, 460) + f'<sc-if value="{{{{on}}}}" hint-placeholder-val="{{{{true}}}}"><div style="position:absolute;left:14px;top:{{{{top}}}}px;{D};font-size:58px;color:{LAMP};transform:translateY(-62px);text-shadow:0 2px 12px #000;pointer-events:none">{{{{v}}}}</div></sc-if>'
  + shade('linear-gradient(180deg,rgba(11,9,18,.75) 0,rgba(11,9,18,0) 22%)') + back('Hunters.dc.html') + f'<div style="position:absolute;left:74px;top:42px"><div style="{D};font-size:38px">Haru Kagami</div><div style="display:flex;align-items:center;gap:6px;font-size:14px;margin-top:3px">{icon("aff-ember", 20)}Ember greatsword, rank S</div></div>' + quiet('{{sw}}', click='{{flip}}', st='position:absolute;right:14px;top:44px;min-width:56px;background:rgba(11,9,18,.72)') + '<sc-if value="{{live}}" hint-placeholder-val="{{true}}">' + turnbar(496) + '</sc-if>'
  + dock(566, f'''<div style="display:flex;align-items:flex-end;gap:22px"><div><div style="font-size:14px;color:{DIM}">Attack</div><div style="{D};font-size:32px">{{{{atk}}}}</div></div><div><div style="font-size:14px;color:{DIM}">Health</div><div style="{D};font-size:32px">{{{{hp}}}}</div></div><div style="margin-left:auto;{X};font-size:14px;color:{LAMP};padding-bottom:5px">{{{{plus}}}}</div></div>
   <div style="display:flex;align-items:center;gap:10px;margin-top:10px">{quiet("-1", click="{{down}}", st="min-width:52px")}<input type="range" min="12" max="22" value="{{{{v}}}}" onChange="{{{{slide}}}}" aria-label="Train to level" style="flex:1;height:48px;margin:0;accent-color:{LAMP}">{quiet("+1", click="{{up}}", st="min-width:52px")}</div>
   <div style="display:flex;gap:8px;margin-top:8px">{quiet("Skills", click="{{up}}", st="flex:1")}{quiet("Gear", click="{{up}}", st="flex:1")}{quiet("Story", click="{{up}}", st="flex:1")}</div>
   <div style="margin-top:auto">{go("{{label}}", click="{{up}}", h=62, size=24, sub="{{cost}}")}</div>'''), HARU_JS, '{v:12,a:0,z:1,art:false}')

# ---------- Recruit ----------
steps = ''
for i in range(8):
    y, w = 446 + i * 9 + i * i * .9, 7 + i * 2.6
    for side in (-1, 1): steps += f'<span style="position:absolute;left:{203 + side * (5 + i * 2.6) - w / 2:.0f}px;top:{y + (0 if side < 0 else 5 + i):.0f}px;width:{w:.0f}px;height:{4 + i * .9:.1f}px;border-radius:50%;background:#FFE3A6;box-shadow:0 0 10px 2px rgba(255,200,110,.8);opacity:{.95 - i * .1:.2f}"></span>'
screen('Recruit', 'Recruit', bg('street.jpg', 'top:-40px;height:730px;filter:brightness(1.12)') + f'<div style="position:absolute;left:95px;top:210px;width:200px;height:260px;background:radial-gradient(closest-side,rgba(255,200,110,.75),rgba(255,160,70,0))"></div>'
  + img('front-sera.webp', 'position:absolute;left:92px;top:196px;height:258px;filter:brightness(.05) drop-shadow(0 0 5px #FFCF6B)', 'A hunter walking toward you, still in shadow') + steps
  + shade('linear-gradient(180deg,rgba(11,9,18,.7) 0,rgba(11,9,18,0) 26%)') + f'<div style="position:absolute;left:20px;top:50px;{D};font-size:40px">Recruit</div>' + purse(False)
  + f'<div style="position:absolute;left:20px;top:112px;width:300px;{D};font-size:58px;line-height:.92;text-shadow:0 2px 14px rgba(0,0,0,.7)">37 steps away</div>'
  + f'<div style="position:absolute;left:0;top:548px;width:390px;height:224px;filter:drop-shadow(0 -2px 0 {GO})"><div style="width:390px;height:224px;background:{INK};clip-path:{EDGE}"></div></div>'
  + f'''<div style="position:absolute;left:20px;top:574px;width:350px"><div style="{X};font-size:16px">Each recruit brings an S hunter closer.</div><div style="font-size:14px;color:{DIM};margin-top:2px">Number 80 is certain. You are at 43.</div>
   <div style="display:flex;gap:10px;margin-top:12px">{quiet(f'<span style="{X};font-size:17px;line-height:1.15">1 recruit<br><span style="font-size:14px;color:{DIM}">100</span></span>', click="{{n}}", st="width:128px;height:58px;padding:0 6px")}{go("10 recruits", click="{{n}}", h=58, size=24, sub="900 crystals")}</div>
   <button onClick="{{{{odds}}}}" style="width:100%;min-height:48px;border:0;background:none;color:{DIM};font-family:'Nunito Sans',sans-serif;font-size:14px;cursor:pointer;padding:0">S 1%, A 5%, B 20%, C 40%, D 34%. See every hunter</button></div>''' + nav('Recruit'), 'return {n:()=>{},odds:()=>{}};')

# ---------- Today ----------
TODAY_JS = '''
 const lit=this.state.lit; const A=[['Login gift, day 3','150 crystals',2],['Win 5 battles','3,000 gold',2],['Narae is back','Gold, XP and a skill book',2],['Beat a district boss','80 crystals',2],['Train twice: 1 of 2','2,000 gold',1],['Enhance 3 times: 0 of 3','2,000 gold',0],['Arena: 5 tickets','Resets at midnight',0]];
 const rows=A.map((a,i)=>{const r=a[2]===2,on=r&&lit;return {t:a[0],d:on?'Collected':a[1],x:[14,34,18,40,16,36,20][i],g:on?'linear-gradient(180deg,#FFF0C2,#FFB347 70%,#E8742A)':r?'linear-gradient(180deg,#6E4A20,#8A5520)':'#262033',glow:on?'0 0 34px 10px rgba(255,170,70,.65)':r?'0 0 0 2px #FFCF6B':'0 0 0 1px #5E566F',tc:r?'#FFCF6B':'#F5F0E8',dc:on?'#FFCF6B':'#D2CCDC',tilt:i%2?5:-5,href:i===4?'Haru.dc.html':i===6?'Main.dc.html':'Today.dc.html'};});
 return {rows,lit,not:!lit,go:()=>this.setState({lit:true}),dim:lit?.62:.36,head:lit?'The street is lit':'4 to light'};'''
XS = [56, 76, 60, 82, 58, 78, 62]
wire = 'M0 92 Q30 112 56 134 ' + ' '.join(f'Q{(XS[i] + XS[i+1]) / 2 + (16 if i % 2 else -20):.0f} {186 + i*76} {XS[i+1]} {134 + (i+1)*76}' for i in range(6)) + ' Q66 640 30 676'
screen('Today', 'Today', bg('street.jpg', 'filter:brightness({{dim}})') + f'<div style="position:absolute;left:20px;top:46px;{D};font-size:40px">{{{{head}}}}</div>'
  + f'<svg aria-hidden="true" width="390" height="700" viewBox="0 0 390 700" style="position:absolute;left:0;top:0"><path d="{wire}" fill="none" stroke="#C9A36A" stroke-width="2" opacity=".7"></path></svg>'
  + f'''<div style="position:absolute;left:20px;top:122px;width:350px"><sc-for list="{{{{rows}}}}" as="r" hint-placeholder-count="7"><div style="display:flex;align-items:center;gap:22px;height:76px"><span style="position:relative;flex:none;width:44px;height:52px;margin-left:{{{{r.x}}}}px;border-radius:15px/20px;background:{{{{r.g}}}};box-shadow:{{{{r.glow}}}};transform:rotate({{{{r.tilt}}}}deg)"><span style="position:absolute;left:12px;top:-6px;width:20px;height:7px;background:#3A2A1C"></span><span style="position:absolute;left:12px;bottom:-6px;width:20px;height:7px;background:#3A2A1C"></span></span>
   <a href="{{{{r.href}}}}" style="flex:1;min-height:48px;color:{TEXT};text-decoration:none;text-shadow:0 1px 6px #000"><span style="display:block;{X};font-size:16px;color:{{{{r.tc}}}}">{{{{r.t}}}}</span><span style="display:block;font-size:14px;color:{{{{r.dc}}}}">{{{{r.d}}}}</span></a></div></sc-for></div>'''
  + f'''<div style="position:absolute;left:0;top:664px;width:390px;height:110px;background:linear-gradient(0deg,{INK} 60%,rgba(11,9,18,0))"></div><div style="position:absolute;left:20px;top:694px;width:350px"><sc-if value="{{{{not}}}}" hint-placeholder-val="{{{{true}}}}">{go("Light all 4", click="{{go}}", h=62, size=25, sub="or draw along the string")}</sc-if><sc-if value="{{{{lit}}}}" hint-placeholder-val="{{{{false}}}}">{go("Send Narae out again", href="Main.dc.html", h=62, size=25, sub="8 hours, same trip")}</sc-if></div>'''
  + nav('Today'), TODAY_JS, '{lit:false}')

# ---------- Night Post ----------
M, PI = "font-family:Marcellus,serif", '#1B1822'
screen('Post', 'Kaelport Night Post', f'''<div style="position:absolute;left:0;top:0;width:390px;height:844px;background:#0B0912"></div><div style="position:absolute;left:14px;top:46px;width:362px;height:648px;background:#D8D5D3;color:{PI};clip-path:polygon(0 0,100% 0,100% 97.4%,93% 98.6%,86% 97.2%,74% 99.4%,63% 98%,52% 100%,40% 98.2%,29% 99.5%,17% 97.6%,8% 99%,0 97.8%)">
  <div style="padding:18px 18px 0"><div style="{M};font-size:33px;line-height:1;text-align:center;white-space:nowrap">Kaelport Night Post</div><div style="display:flex;justify-content:space-between;margin-top:9px;padding:5px 0;border-top:2px solid {PI};border-bottom:1px solid {PI};font-size:13px"><span>Thursday 24 December</span><span>While you slept</span></div>
  <div style="{M};font-size:35px;line-height:1.04;margin-top:14px">Hive Knight falls. Trains run by morning.</div>
  <div style="height:204px;margin-top:12px;overflow:hidden;position:relative">{img("hive-photo.jpg", "width:326px;margin-top:-22px;filter:grayscale(1) brightness(3.4) contrast(.9)", "The Hive Knight in the tunnel, printed in grey")}<div style="position:absolute;left:0;top:0;width:326px;height:204px;background:radial-gradient(circle,rgba(27,24,34,.22) 28%,transparent 32%) 0 0/4px 4px"></div></div>
  <div style="font-size:14px;margin-top:7px">Haru struck the last blow.</div>
  <div style="display:flex;gap:16px;margin-top:14px;padding-top:12px;border-top:1px solid {PI}"><div style="flex:1"><div style="{M};font-size:20px;line-height:1.1">Narae home from the harbour</div><div style="font-size:14px;margin-top:5px">Eight hours out, back with gold and a skill book.</div></div><div style="width:1px;background:{PI};opacity:.4"></div><div style="flex:1"><div style="{M};font-size:20px;line-height:1.1">Energy full again</div><div style="font-size:14px;margin-top:5px">All 100. Skyline Towers has a new tear.</div></div></div></div></div>
  <div style="position:absolute;left:20px;top:706px;width:350px;display:flex;flex-direction:column;gap:10px">{go("Collect and head out", href="Today.dc.html", h=60, size=25)}{quiet("Share this page", click="{{n}}")}</div>''', 'return {n:()=>{}};')
