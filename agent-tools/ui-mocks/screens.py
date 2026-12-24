"""The Rank Surge "rift" UI mocks (plans/2026-12-24-rift-ui-redesign.md): eighteen 390x844 screens.

No screen tells the player a chance of winning (owner, 2026-12-24). Types, roles, stats and costs are the game's own: Kai 38 and
hunters at level 34, no gear, against the Hive Knight.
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
    items = [('Main', 'nav-home', 'City'), ('Hunters', 'nav-hunters', 'Hunters'), ('Map', 'nav-map', 'Map'), ('Recruit', 'nav-recruit', 'Recruit'), ('Today', 'nav-missions', 'Today')]
    out = ''
    for f, ic, t in items:
        if f == 'Map' and on == 'Main':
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

TEAR = 'polygon(0 60%,8% 47%,14% 54%,25% 27%,33% 35%,46% 7%,55% 18%,69% 1%,78% 20%,89% 13%,100% 29%,100% 47%,92% 55%,86% 48%,75% 80%,66% 71%,53% 98%,43% 85%,30% 93%,21% 75%,10% 80%,0 70%)'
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
  + f'''<div style="position:absolute;left:14px;top:46px;display:flex;align-items:center;gap:9px;height:44px;padding-right:14px;background:rgba(11,9,18,.72);clip-path:{CUT}">{face("kai", 44, 44, "", "Kai")}<span style="{X};font-size:15px">Kai 38</span></div>''' + purse()
  + f'''<div style="position:absolute;left:14px;top:350px;width:362px;display:flex;justify-content:space-between">''' + ''.join(quiet(t, href=h, click=c, st=f"padding:0 7px;font-size:15px;background:none;clip-path:none;text-shadow:0 1px 3px #000,0 0 10px #000,0 0 3px #000;color:{col}") for t, h, c, col in (("{{place}}", "", "{{move}}", TEXT), ("Map", "Map.dc.html", "", TEXT), ("4 lanterns", "Today.dc.html", "", LAMP), ("Shop", "Main.dc.html", "", TEXT), ("Arena", "Main.dc.html", "", TEXT))) + '</div>'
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

# ---------- Battle: seven moments ----------
# Each picture is battle-shot.js drawing battle.json: shipped models on the game's slots, camera and paintings. Six moments are one real
# fight (WATCH=1035 in fight-odds); the last is Old Market's second breach (WATCH=1007). The panel starts at 667, where the game keeps feet above it.
FOE = {'knight': ('boss.png', 'Hive Knight'), 'soldier': ('soldier.png', 'Soldier'), 'wolf': ('wolf.png', 'Wolf'), 'lurker': ('monster-lurker.png', 'Canal Lurker'), 'stall': ('monster-stallskulk.png', 'Stallskulk')}
CREW = {'kai': 'Kai', 'haru': 'Haru', 'noelle': 'Noelle', 'doha': 'Gunho'}
def crewbar(rows, on=''):
    """The team, top left: health, shield (white) and the ultimate's charge, so nothing floats over crowded heads."""
    out = ''
    for k, hp, sh, ult in rows:
        c = BAD if hp < 35 else '#7EE0B5'; ready = ult >= 100
        out += (f'<div style="display:flex;align-items:center;gap:7px;height:40px" aria-label="{CREW[k]}: health {hp}%, ultimate {"ready" if ready else f"{ult}%"}">'
                f'<span style="padding:2px;background:{GO if k == on else LAMP if ready else "rgba(11,9,18,.7)"};border-radius:50%">{face(k, 32, 32, "border-radius:50%")}</span>'
                f'<span style="display:block;width:72px;padding:3px;background:rgba(11,9,18,.72)"><span style="display:block;height:7px;background:#3A3348;position:relative"><span style="position:absolute;left:0;top:0;height:7px;width:{hp}%;background:{c}"></span>'
                + (f'<span style="position:absolute;left:0;top:0;height:3px;width:{sh}%;background:{TEXT}"></span>' if sh else '') + f'</span><span style="display:block;height:4px;margin-top:2px;background:#3A3348"><span style="display:block;height:4px;width:{ult}%;background:{LAMP}"></span></span></span></div>')
    return f'<div style="position:absolute;left:14px;top:86px">{out}</div>'
def foebar(k, x, y, w, now, was=None, tag='', tagc=KNOW, click=''):
    b = f'<div style="height:7px;background:rgba(11,9,18,.85);display:flex"><div style="width:{now}%;background:{BAD}"></div>' + (f'<div style="width:{max(2, was - now)}%;background:#fff"></div>' if was else '') + '</div>'
    t = f'<div style="color:{tagc};{D7};font-size:17px;margin-top:3px">{tag}</div>' if tag else ''
    return f'<div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;{X};font-size:13px;line-height:1.25;text-shadow:0 1px 4px #000,0 0 2px #000">{FOE[k][1]}{b}{t}</div>'
def links(ids, gone=(), w=8):
    out = ''
    for i, k in enumerate(ids):
        foe, dead, z = k in FOE, k in gone, 46 if i == 0 else 34
        edge = '#5E566F' if dead else BAD if foe else GO if i == 0 else TEXT
        name = FOE[k][1] if foe else CREW[k]
        out += (f'<span style="flex:none;display:flex;align-items:center;' + ('transform:translateY(9px) rotate(16deg);opacity:.45' if dead else '') + '">'
                + img(FOE[k][0] if foe else f'p-{k}.jpg', f'display:block;width:{z}px;height:{z}px;box-sizing:border-box;border:{3 if i == 0 else 2}px solid {edge};border-radius:50%;object-fit:{"contain" if foe else "cover"};object-position:50% 20%;background:{INK2}', name + (', will not act' if dead else ''))
                + (f'<span style="width:4px;height:4px;margin:0 -1px;border:2px solid {edge};border-radius:4px"></span>' if i < len(ids) - 1 else '') + '</span>')
    return f'<div style="display:flex;align-items:center;height:48px" role="img" aria-label="Who acts next, in order">{out}</div>'
def skill(ic, name, note, href='', hot=False):
    tag, at = ('a', f'href="{href}"') if href else ('button', 'disabled')
    return (f'<{tag} {at} style="flex:1;height:82px;box-sizing:border-box;border:0;padding:4px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:1px;text-decoration:none;background:{"rgba(255,207,107,.24)" if hot else "rgba(245,240,232,.1)" if href else "rgba(245,240,232,.04)"};'
            f'color:{TEXT if href else DIM};clip-path:{CUT};{X};font-size:14px;line-height:1.15">{icon(ic, 40, "" if href else "opacity:.35")}<span>{name}</span><span style="font-size:13px;font-family:\'Nunito Sans\',sans-serif;color:{LAMP if hot else DIM}">{note}</span></{tag}>')
def extra(ic, name, note, href=''):
    tag, at = ('a', f'href="{href}"') if href else ('button', 'disabled')
    return (f'<{tag} {at} style="flex:1;height:48px;border:0;padding:0 5px;display:flex;align-items:center;gap:5px;text-align:left;text-decoration:none;background:rgba(245,240,232,{".1" if href else ".04"});color:{TEXT if href else DIM};clip-path:{CUT};{X};font-size:13px;line-height:1.05">'
            f'{icon(ic, 32, "" if href else "opacity:.35")}<span>{name}<br><span style="color:{DIM};font-family:\'Nunito Sans\',sans-serif">{note}</span></span></{tag}>')
def said(what, who): return f'<div style="height:82px;display:flex;flex-direction:column;justify-content:center"><div style="{D};font-size:32px">{what}</div><div style="font-size:15px;color:{DIM};margin-top:3px">{who}</div></div>'
def hitno(n, x, y, size=54, c='#fff', note=''): return (f'<div style="position:absolute;left:{x}px;top:{y}px;{D};font-size:{size}px;color:{c};-webkit-text-stroke:6px {INK};paint-order:stroke fill;transform:rotate(-6deg)">{n}'
    + (f'<div style="{X};font-size:14px;-webkit-text-stroke:4px {INK};paint-order:stroke fill">{note}</div>' if note else '') + '</div>')
def moment(file, title, shot, turn, crew, foes, row, panel, over='', nxt='', where='The Hive Throne', on='', head=None):
    tap = f'<a href="{nxt}.dc.html" aria-label="Next moment" style="position:absolute;left:0;top:250px;width:390px;height:415px"></a>' if nxt else ''
    screen(file, title, bg(f'fight-{shot}.jpg') + shade('linear-gradient(180deg,rgba(11,9,18,.75) 0,rgba(11,9,18,0) 14%)') + tap
      + f'<div style="position:absolute;left:18px;top:46px;pointer-events:none"><div style="{D7};font-size:22px">Turn {turn}</div><div style="font-size:13px;color:{TEXT}">{where}</div></div>'
      + '<div style="position:absolute;right:12px;top:44px;display:flex;gap:6px">' + ''.join(quiet(t, href=f'{file}.dc.html', st='background:rgba(11,9,18,.75);min-width:50px;padding:0 11px') for t in ('Auto', '2x', 'Menu')) + '</div>'
      + '<div style="pointer-events:none">' + crewbar(crew, on) + ''.join(foes) + over + (f'<div style="position:absolute;left:{head[0] - 11}px;top:{head[1] - 30}px;width:22px;height:18px;background:{GO};clip-path:polygon(0 0,100% 0,50% 100%);filter:drop-shadow(0 0 6px {GO})"></div>' if head else '') + '</div>'
      + f'<div style="position:absolute;left:0;top:660px;width:390px;height:184px;filter:drop-shadow(0 -2px 0 {GO})"><div style="width:390px;height:184px;background:{INK};clip-path:{EDGE}"></div></div>'
      + f'<div style="position:absolute;left:16px;top:680px;width:358px;display:flex;flex-direction:column;gap:3px">{row}{panel}</div>')
KN, SO, WO = (246, 262, 126), (292, 488, 86), (196, 446, 88)
C18 = [('kai', 50, 0, 100), ('haru', 56, 0, 94), ('noelle', 86, 21, 79), ('doha', 66, 0, 94)]
C24 = [('kai', 50, 0, 0), ('haru', 56, 0, 100), ('noelle', 86, 21, 0), ('doha', 56, 0, 100)]
moment('Strike', 'The boss hits', 'strike', 17, [('kai', 50, 0, 100), ('haru', 56, 0, 94), ('noelle', 86, 21, 79), ('doha', 66, 0, 94)],
  [foebar('knight', 184, 272, 126, 84), foebar('soldier', *SO, 57), foebar('wolf', *WO, 2)], links(['knight', 'haru', 'soldier', 'noelle', 'kai', 'wolf', 'doha', 'knight']),
  said('Mandible', 'Hive Knight strikes Haru'), hitno('-1,433', 22, 392, 58, BAD, '456 blocked'), 'Battle')
moment('Battle', 'Your turn', 'turn', 18, C18, [foebar('knight', *KN, 84), foebar('soldier', *SO, 57), foebar('wolf', *WO, 2, tag='Falls first')], links(['haru', 'soldier', 'noelle', 'kai', 'wolf', 'doha', 'knight', 'soldier'], ('wolf',)),
  f'<div style="display:flex;gap:8px">{skill("skill-ember-cleave", "Ember Cleave", "One enemy", "Hit.dc.html")}{skill("skill-solar-flare", "Solar Flare", "Next turn")}{skill("skill-supernova", "Supernova", "94% charged")}</div>', '', 'Hit', on='haru', head=(119, 416))
moment('Hit', 'Your hit lands', 'hit', 18, C18[:1] + [('haru', 56, 0, 100)] + C18[2:], [foebar('knight', *KN, 84), foebar('soldier', *SO, 57), foebar('wolf', *WO, 0, 2)], links(['haru', 'soldier', 'noelle', 'kai', 'wolf', 'doha', 'knight', 'soldier'], ('wolf',)),
  said('Ember Cleave', "The Wolf falls. It never gets its turn."), hitno('-1,797', 178, 372, 66, '#FFE2B8', 'Critical'), 'KaiTurn')
moment('KaiTurn', "Kai's turn", 'kai', 21, [('kai', 50, 0, 100), ('haru', 56, 0, 100), ('noelle', 86, 21, 100), ('doha', 56, 0, 99)], [foebar('knight', *KN, 84), foebar('soldier', *SO, 50, tag='Stunned', tagc=LAMP)],
  f'<div style="display:flex;align-items:center;gap:6px"><div style="flex:none">{links(["kai", "doha", "knight"])}</div>{extra("skill-warlord-s-sweep", "Warlord&#39;s Sweep", "Ready", "Cutin.dc.html")}{extra("skill-moonfang-rush", "Moonfang Rush", "Next turn")}</div>',
  f'<div style="display:flex;gap:8px">{skill("skill-chain-lash", "Chain Lash", "One enemy", "Cutin.dc.html")}{skill("skill-surge-hook", "Surge Hook", "In 2 turns")}{skill("skill-tether-storm", "Tether Storm", "Ready", "Cutin.dc.html", True)}</div>', '', 'Cutin', on='kai', head=(100, 368))
moment('Cutin', 'An ultimate starts', 'still', 24, C24, [foebar('knight', *KN, 76, tag='Stunned', tagc=LAMP), foebar('soldier', *SO, 5)], links(['haru', 'kai', 'knight', 'noelle', 'doha', 'soldier', 'haru', 'kai']), said('Supernova', 'Hits every enemy and lowers their defense'),
  shade('rgba(11,9,18,.45)').replace('height:844px', 'height:662px') + f"""<div style="position:absolute;left:-14px;top:300px;width:418px;height:300px;transform:rotate(-4deg);filter:drop-shadow(0 0 3px #FFE2B8) drop-shadow(0 0 16px {GO}) drop-shadow(0 0 40px rgba(255,90,30,.8))">
  <div style="position:absolute;left:0;top:0;width:418px;height:300px;background:#FFD9A8;clip-path:{TEAR}"></div><div style="position:absolute;left:0;top:5px;width:418px;height:290px;overflow:hidden;clip-path:{TEAR};background:linear-gradient(100deg,#5A1608,#1A0A08 70%)">
  {img('haru-full.jpg', 'position:absolute;left:56px;top:-6px;width:330px;-webkit-mask-image:linear-gradient(90deg,#000 70%,transparent);mask-image:linear-gradient(90deg,#000 70%,transparent)', 'Haru Kagami')}</div>
  <div style="position:absolute;right:24px;top:172px;text-align:right"><div style="{D};font-size:56px;color:#FFE2B8;text-shadow:0 3px 0 {INK},0 0 18px #000">Supernova</div><div style="{X};font-size:16px;text-shadow:0 1px 5px #000">Haru Kagami</div></div></div>""", 'Nova', on='haru')
moment('Nova', 'The ultimate lands', 'nova', 24, C24[:1] + [('haru', 56, 0, 0)] + C24[2:], [foebar('knight', *KN, 73, 76), foebar('soldier', *SO, 0, 5)], links(['haru', 'kai', 'knight', 'noelle', 'doha', 'soldier', 'haru', 'kai'], ('soldier',)),
  said('Supernova', 'The Soldier falls. The Knight stands alone.'), hitno('-1,049', 220, 330, 62, '#FFE2B8') + hitno('-1,124', 236, 520, 56, '#FFE2B8'), 'Victory', on='haru')
moment('Street', 'An ordinary breach', 'street', 1, [(k, 100, 0, 30) for k in CREW], [foebar('stall', 262, 352, 88, 100), foebar('lurker', 288, 462, 92, 100), foebar('wolf', 184, 438, 88, 100)], links(['kai', 'wolf', 'noelle', 'stall', 'haru', 'doha', 'lurker', 'kai']),
  f'<div style="display:flex;gap:8px">{skill("skill-chain-lash", "Chain Lash", "One enemy", "Street.dc.html")}{skill("skill-surge-hook", "Surge Hook", "One, weakens it", "Street.dc.html")}{skill("skill-tether-storm", "Tether Storm", "30% charged")}</div>', '', 'Map', where='Canal Steps, Old Market', on='kai', head=(100, 368))

# ---------- Map ----------
MW, MH, MX, MY = 450, 800, -30, -20
PLACES = [('old-market', 'Old Market', .731, .895, 'l'), ('harbor-7', 'Harbor 7', .422, .755, 'r'), ('subway-9', 'Subway Line 9', .714, .633, 'l'), ('skyline', 'Skyline Towers', .394, .5, 'r'), ('red-spire', 'Red Spire', .7, .378, 'l'), ('rift-core', 'Rift Core', .292, .25, 'r'), ('hollow-sun', 'Hollow Sun', .583, .159, 'r')]
STAGES = {'old-market': [('Lantern Row', .44, .885), ('Canal Steps', .583, .638), ('Night Bazaar', .353, .422), ("Warlord\\'s Den", .506, .203)], 'harbor-7': [('Pier 3', .403, .836), ('Container Maze', .606, .63), ('Crane Yard', .439, .409), ("Moonfang\\'s Hollow", .708, .245)],
          'subway-9': [('Platform 9', .492, .194), ('Flooded Tunnel', .744, .427), ('Maintenance Bay', .5, .544), ('The Hive Throne', .611, .895)]}
def spot(x, y): return round(MX + x * MW), round(MY + y * MH)
MAP_JS = """
 const d=this.state.d, D=[""" + ','.join(f"{{id:'{k}',n:'{n}',x:{spot(x, y)[0]},y:{spot(x, y)[1]},left:{'true' if s == 'l' else 'false'}}}" for k, n, x, y, s in PLACES) + """];
 const T={""" + ','.join(f"'{k}':[" + ','.join(f"['{n}',{spot(x, y)[0]},{spot(x, y)[1]}]" for n, x, y in v) + ']' for k, v in STAGES.items()) + """}, A={'old-market':'[[map-old-market.jpg]]','harbor-7':'[[map-harbor-7.jpg]]','subway-9':'[[map-subway-9.jpg]]'};
 const lab=(x,left)=>left?{l:'auto',r:390-x+24,al:'right'}:{l:x+24,r:'auto',al:'left'}; const px=v=>v==='auto'?v:v+'px';
 const mark=(x,y,n,note,state,left,pick,ring)=>{const b=lab(x,left);return {x:x-24,y:y-24,n,note,pick,lx:px(b.l),rx:px(b.r),al:b.al,ly:y-17,tick:state==='free',lock:state==='shut',here:state==='now',c:state==='shut'?'#B9B2C8':'#F5F0E8',nc:state==='free'?'#7EE0B5':state==='now'?'#FFCF6B':'#B9B2C8'};};
 const pins=D.map((p,i)=>mark(p.x,p.y,p.n,i<2?'Sealed':i===2?'3 of 4 sealed':'',i<2?'free':i===2?'now':'shut',p.left,()=>this.setState(i<3?{d:p.id,say:'',menu:false}:{say:p.n+' opens after '+D[i-1].n,menu:false})));
 const free=d==='old-market'||d==='harbor-7', S=(T[d]||[]).map((q,i)=>{const now=d==='subway-9'&&i===3;return mark(q[1],q[2],now?'':q[0],now?'':'Fight again',now?'now':'free',q[1]>195,()=>this.setState({say:now?'':q[0]+': fight it again for gold and gear'}));});
 return {city:!d,far:!!d,art:A[d]||A['subway-9'],marks:d?S:pins,title:d?D.find(p=>p.id===d).n:'Kaelport',sub:this.state.say||(d?(free?'All 4 breaches sealed':'3 of 4 sealed'):''),subc:this.state.say?'#7DE8DF':'#F5F0E8',home:free,boss:d==='subway-9',up:()=>this.setState({d:'',say:''}),live:()=>this.setState({say:'Your team now stands in '+D.find(p=>p.id===d).n}),
  menu:this.state.menu&&!d,open:()=>this.setState({menu:!this.state.menu,say:''}),shut:()=>this.setState({menu:false,say:'Clear Hollow Sun on Normal to unlock Medium'})};"""
mapart = f'position:absolute;left:{MX}px;top:{MY}px;width:{MW}px;height:{MH}px;max-width:none'
gx, gy = spot(.714, .633); bx, by = spot(.611, .895)
screen('Map', 'Map', '<sc-if value="{{city}}" hint-placeholder-val="{{true}}">' + img('map.jpg', mapart + ';filter:grayscale(.85) brightness(.5)') + img('map.jpg', mapart + ';filter:brightness(1.15);-webkit-mask-image:linear-gradient(0deg,#000 40%,transparent 47%);mask-image:linear-gradient(0deg,#000 40%,transparent 47%)', 'Kaelport, lit where the breaches are sealed') + '</sc-if>'
  + '<sc-if value="{{far}}" hint-placeholder-val="{{false}}"><img src="{{art}}" alt="{{title}}" style="' + mapart + ';filter:brightness(1.1)"></sc-if>' + shade('linear-gradient(180deg,rgba(11,9,18,.85) 0,rgba(11,9,18,0) 18%)')
  + f"""<sc-for list="{{{{marks}}}}" as="m" hint-placeholder-count="7"><button onClick="{{{{m.pick}}}}" aria-label="{{{{m.n}}}}" style="position:absolute;left:{{{{m.x}}}}px;top:{{{{m.y}}}}px;width:48px;height:48px;border:0;padding:0;background:none;cursor:pointer;display:flex;align-items:center;justify-content:center">
   <sc-if value="{{{{m.tick}}}}" hint-placeholder-val="{{{{true}}}}"><span style="width:30px;height:30px;border-radius:50%;background:#1F6B52;box-shadow:0 0 0 2px #7EE0B5;display:flex;align-items:center;justify-content:center">{icon('line-check', 18)}</span></sc-if>
   <sc-if value="{{{{m.lock}}}}" hint-placeholder-val="{{{{false}}}}"><span style="width:30px;height:30px;border-radius:50%;background:{INK};box-shadow:0 0 0 2px #5E566F;display:flex;align-items:center;justify-content:center">{icon('line-lock', 16, 'opacity:.8')}</span></sc-if>
   <sc-if value="{{{{m.here}}}}" hint-placeholder-val="{{{{false}}}}"><span style="width:34px;height:34px;border-radius:50%;background:rgba(255,207,107,.25);box-shadow:0 0 0 3px {LAMP},0 0 22px 6px rgba(255,190,90,.8)"></span></sc-if></button>
   <span style="position:absolute;left:{{{{m.lx}}}};right:{{{{m.rx}}}};top:{{{{m.ly}}}}px;text-align:{{{{m.al}}}};white-space:nowrap;pointer-events:none;{X};font-size:15px;line-height:1.15;color:{{{{m.c}}}};text-shadow:0 1px 3px #000,0 0 8px #000,0 0 3px #000">{{{{m.n}}}}<span style="display:block;font-size:13px;color:{{{{m.nc}}}}">{{{{m.note}}}}</span></span></sc-for>"""
  + f'<sc-if value="{{{{city}}}}" hint-placeholder-val="{{{{true}}}}"><div style="position:absolute;left:{gx - 206}px;top:{gy + 22}px;width:176px">{go("Step in", href="Breach.dc.html", h=54, size=24, sub="Hive Knight")}</div></sc-if>'
  + f'<sc-if value="{{{{boss}}}}" hint-placeholder-val="{{{{false}}}}">{img("boss.png", f"position:absolute;left:{bx - 62}px;top:{by - 152}px;width:138px;filter:brightness(1.25) drop-shadow(0 0 12px rgba(90,255,160,.5));pointer-events:none", "Hive Knight")}<div style="position:absolute;left:20px;top:{by - 96}px;width:150px">{go("Step in", href="Breach.dc.html", h=62, size=25, sub="The Hive Throne")}</div></sc-if>'
  + f'<sc-if value="{{{{home}}}}" hint-placeholder-val="{{{{false}}}}">{quiet("Make this home", click="{{live}}", st="position:absolute;right:14px;top:708px;background:rgba(11,9,18,.85)")}</sc-if>'
  + f'<sc-if value="{{{{city}}}}" hint-placeholder-val="{{{{true}}}}"><div style="position:absolute;left:20px;top:44px;{D};font-size:40px">Kaelport</div><div role="status" style="position:absolute;left:20px;top:88px;width:190px;font-size:14px;line-height:1.25;color:{{{{subc}}}};{X};text-shadow:0 1px 4px #000">{{{{sub}}}}</div>{quiet("Normal, 11 of 28", click="{{open}}", st="position:absolute;right:14px;top:42px;background:rgba(11,9,18,.72)")}</sc-if>'
  + f'<sc-if value="{{{{far}}}}" hint-placeholder-val="{{{{false}}}}"><button onClick="{{{{up}}}}" aria-label="Back to Kaelport" style="position:absolute;left:12px;top:44px;width:48px;height:48px;border:0;display:flex;align-items:center;justify-content:center;background:rgba(11,9,18,.72);clip-path:{CUT};cursor:pointer">{icon("line-back", 24)}</button><div style="position:absolute;left:74px;top:42px"><div style="{D};font-size:38px">{{{{title}}}}</div><div style="font-size:14px;margin-top:3px;width:300px;color:{{{{subc}}}}">{{{{sub}}}}</div></div></sc-if>'
  + f'<sc-if value="{{{{menu}}}}" hint-placeholder-val="{{{{false}}}}"><div style="position:absolute;right:14px;top:94px;width:196px;background:{INK};clip-path:{CUT};padding:4px 0">' + ''.join(f'<button onClick="{{{{{c}}}}}" style="display:flex;align-items:center;justify-content:space-between;width:100%;height:48px;padding:0 14px;border:0;background:none;color:{t};{X};font-size:15px;cursor:pointer">{n}{e}</button>' for n, c, t, e in (('Normal', 'open', TEXT, '<span>11 of 28</span>'), ('Medium', 'shut', DIM, icon('line-lock', 18, 'opacity:.7')), ('Hard', 'shut', DIM, icon('line-lock', 18, 'opacity:.7')))) + '</div></sc-if>'
  + nav('Map'), MAP_JS, "{d:'',say:'',menu:false}")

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
for t in range(1, 39):
    brk = {7: 'toma', 27: 'kai', 33: 'haru', 38: 'noelle'}.get(t)
    col = TEXT if t < 7 else ('#8E86A0' if t < 27 else '#5E566F')
    chain += f'<span style="position:absolute;left:{(t-1)*9.1:.1f}px;top:{60 if t % 2 else 62}px;width:9px;height:{10 if t % 2 else 6}px;border:2px solid {BAD if brk else col};border-radius:5px;box-sizing:border-box;transform:rotate({38 if brk else 0}deg)"></span>'
for t, k, x in ((7, 'toma', 37), (27, 'kai', 215), (33, 'haru', 262), (38, 'noelle', 308)):
    chain += (f'<span style="position:absolute;left:{x}px;top:0;width:44px;text-align:center;{X};font-size:13px;color:{BAD if t == 7 else DIM}">{face(k, 40, 40, f"margin:0 auto;border-radius:50%;box-sizing:border-box;border:2px solid {BAD if t == 7 else DIM};" + ("" if t == 7 else "filter:grayscale(.8) brightness(.7);"))}</span>'
              f'<span style="position:absolute;left:{x}px;top:78px;width:44px;text-align:center;{X};font-size:13px;color:{BAD if t == 7 else DIM}">{t}</span>')
DEFEAT_JS = '''
 const i=this.state.i; const A=[['Bring a healer','Nobody healed in 38 turns. Narae can.','Bring Narae and retry'],['Bring more Frost','It hits Storm 30% harder. Gunho, Narae, Aya.','Bring Gunho and retry'],['Train Haru','Weak to Storm, and took the most damage.','Train Haru']];
 return {fix:A.map((a,n)=>({t:a[0],d:a[1],w:n===i?'Picked':'',bg:n===i?'rgba(125,232,223,.17)':'rgba(245,240,232,.07)',pick:()=>this.setState({i:n})})),go:A[i][2],to:i===2?'Haru.dc.html':'Battle.dc.html'};'''
screen('Defeat', 'Defeat', bg('hive.jpg', 'height:520px;filter:grayscale(.75) brightness(.38);object-position:50% 45%') + img('boss.png', 'position:absolute;left:180px;top:34px;width:224px;filter:brightness(.62)', 'Hive Knight')
  + shade('linear-gradient(90deg,rgba(11,9,18,.8) 20%,rgba(11,9,18,.1) 90%)')
  + f'<div style="position:absolute;left:20px;top:62px;width:290px"><div style="{D};font-size:54px;line-height:.94">The line broke at turn 7</div><div style="font-size:15px;margin-top:10px">Bram fell first. After that nobody could shield Haru, who took 7,992 damage, the most of anyone.</div></div>'
  + f'<div style="position:absolute;left:20px;top:290px;width:350px;height:100px" role="img" aria-label="Fight timeline: Bram fell at turn 7, Kai at 27, Haru at 33, Noelle at 38">{chain}</div>'
  + dock(408, f'''<div style="display:flex;justify-content:space-between;align-items:baseline"><span style="{D7};font-size:24px">What to change</span></div>
   <div style="display:flex;flex-direction:column;gap:8px;margin-top:12px"><sc-for list="{{{{fix}}}}" as="f" hint-placeholder-count="3"><button onClick="{{{{f.pick}}}}" style="display:flex;align-items:center;justify-content:space-between;width:100%;min-height:66px;padding:8px 18px 8px 14px;border:0;background:{{{{f.bg}}}};color:{TEXT};text-align:left;cursor:pointer;clip-path:{CUT}">
   <span><span style="display:block;{X};font-size:16px">{{{{f.t}}}}</span><span style="display:block;font-family:'Nunito Sans',sans-serif;font-size:14px;color:{DIM}">{{{{f.d}}}}</span></span><span style="{X};font-size:14px;color:{KNOW}">{{{{f.w}}}}</span></button></sc-for></div>
   <div style="display:flex;gap:8px;margin-top:10px">{quiet("Watch turn 7", href="Battle.dc.html", st="flex:1")}{quiet("Leave", href="Main.dc.html", st="flex:1")}</div>
   <div style="margin-top:auto">{go("{{go}}", href="{{to}}", h=58, size=25)}</div>'''), DEFEAT_JS, '{i:0}')

# ---------- Hunters ----------
HUNT_JS = '''
 const P=''' + '{' + ','.join(f"{k}:'[[p-{k}.jpg]]'" for k in 'kai haru noelle toma mina doha yuna aya lio jax sera ezra teo pip dex rowan juno'.split()) + '''};
 const L=this.state.l; const F=[['doha','Gunho','Strong'],['mina','Narae','Strong'],['aya','Aya','Strong'],['noelle','Noelle','Strong'],['kai','Kai','Even'],['lio','Lio','Even'],['haru','Haru','Weak'],['yuna','Yuna','Weak'],['jax','Jax','Weak']];
 const V=[['kai','Kai',38],['haru','Haru',34],['noelle','Noelle',34],['toma','Bram',34],['mina','Narae',34],['doha','Gunho',34],['yuna','Yuna',34],['aya','Aya',34],['lio','Lio',34]];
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
 const C=[17244,18060,18894,19746,20616,21504,22410,23334,24276,25236]; const v=this.state.v; let g=0; for(let i=0;i<v-34;i++) g+=C[i];
 const y=l=>560-(l-30)*30; const set=n=>this.setState({v:Math.max(34,Math.min(44,n))});
 
 return {hold,big:frame('[[turn-haru.webp]]',195,540,205),z:st.z,art:st.art,live:!st.art,sw:st.art?'3D':'Art',flip:()=>this.setState({art:!st.art}),v,atk:Math.round(165.99+14.94*(v-1)),hp:(1800+162*(v-1)).toLocaleString('en-US'),plus:v===34?'':'+'+Math.round(14.94*(v-34))+' attack, +'+(162*(v-34)).toLocaleString('en-US')+' health',gold:g.toLocaleString('en-US'),top:y(v),dark:v>34?y(v):0,up:()=>set(v+1),down:()=>set(v-1),slide:e=>set(+e.target.value),
  on:v>34,label:'Train to '+(v===34?35:v),cost:(v===34?17244:g).toLocaleString('en-US')+' of 18,600 gold'};'''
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
   <div style="display:flex;align-items:center;gap:10px;margin-top:10px">{quiet("-1", click="{{down}}", st="min-width:52px")}<input type="range" min="34" max="44" value="{{{{v}}}}" onChange="{{{{slide}}}}" aria-label="Train to level" style="flex:1;height:48px;margin:0;accent-color:{LAMP}">{quiet("+1", click="{{up}}", st="min-width:52px")}</div>
   <div style="display:flex;gap:8px;margin-top:8px">{quiet("Skills", click="{{up}}", st="flex:1")}{quiet("Gear", click="{{up}}", st="flex:1")}{quiet("Story", click="{{up}}", st="flex:1")}</div>
   <div style="margin-top:auto">{go("{{label}}", click="{{up}}", h=62, size=24, sub="{{cost}}")}</div>'''), HARU_JS, '{v:34,a:0,z:1,art:false}')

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
  <div style="font-size:14px;margin-top:7px">Noelle struck the last blow, 48 turns in.</div>
  <div style="display:flex;gap:16px;margin-top:14px;padding-top:12px;border-top:1px solid {PI}"><div style="flex:1"><div style="{M};font-size:20px;line-height:1.1">Narae home from the harbour</div><div style="font-size:14px;margin-top:5px">Eight hours out, back with gold and a skill book.</div></div><div style="width:1px;background:{PI};opacity:.4"></div><div style="flex:1"><div style="{M};font-size:20px;line-height:1.1">Energy full again</div><div style="font-size:14px;margin-top:5px">All 100. Skyline Towers has a new tear.</div></div></div></div></div>
  <div style="position:absolute;left:20px;top:706px;width:350px;display:flex;flex-direction:column;gap:10px">{go("Collect and head out", href="Today.dc.html", h=60, size=25)}{quiet("Share this page", click="{{n}}")}</div>''', 'return {n:()=>{}};')
