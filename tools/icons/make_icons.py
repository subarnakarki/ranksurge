#!/usr/bin/env python3
"""Custom Rank Surge icons: one distinct glyph per skill/nav/gear/currency/status/set/system.
Style: anime/manhwa gacha skill-icon presentation - vibrant elemental aura disc, gold rim, sparkles and speed streaks behind a bold literal glyph, dark outline, two-tone fill, small accent spark. 256px PNG, transparent.
Regenerate: python3 tools/icons/make_icons.py  (writes unity/Assets/Resources/Art/Icons/)
"""
import math, os, re
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "../../unity/Assets/Resources/Art/Icons")
S = 512  # supersample, downscale to 256
INK = (24, 20, 18, 255)
WHITE = (255, 241, 194, 255)

def C(hexs): h=hexs.lstrip('#'); return tuple(int(h[i:i+2],16) for i in (0,2,4))+(255,)
def shade(c,f): return tuple(min(255,int(v*f)) for v in c[:3])+(255,)

class G:
    def __init__(self, main, accent):
        self.img = Image.new("RGBA",(S,S),(0,0,0,0)); self.d = ImageDraw.Draw(self.img)
        self.m, self.a = C(main), C(accent)
    def poly(self, pts, fill=None, outline=True, w=14):
        fill = fill or self.m
        if outline: self.d.polygon(pts, fill=INK)
        # shrink toward centroid for outline effect
        cx=sum(p[0] for p in pts)/len(pts); cy=sum(p[1] for p in pts)/len(pts)
        inner=[(cx+(x-cx)*0.92, cy+(y-cy)*0.92) for x,y in pts]
        self.d.polygon(inner, fill=fill)
    def line(self, pts, fill=None, w=34):
        fill=fill or self.m
        self.d.line(pts, fill=INK, width=w+16, joint="curve")
        self.d.line(pts, fill=fill, width=w, joint="curve")
        for x,y in (pts[0],pts[-1]):
            self.d.ellipse([x-w/2-8,y-w/2-8,x+w/2+8,y+w/2+8],fill=INK)
            self.d.ellipse([x-w/2,y-w/2,x+w/2,y+w/2],fill=fill)
    def circ(self,cx,cy,r,fill=None,outline=True):
        if outline: self.d.ellipse([cx-r-9,cy-r-9,cx+r+9,cy+r+9],fill=INK)
        self.d.ellipse([cx-r,cy-r,cx+r,cy+r],fill=fill or self.m)
    def ring(self,cx,cy,r,w=30,fill=None,start=0,end=360):
        self.d.arc([cx-r,cy-r,cx+r,cy+r],start,end,fill=INK,width=w+16)
        self.d.arc([cx-r,cy-r,cx+r,cy+r],start,end,fill=fill or self.m,width=w)
    def spark(self,cx,cy,r,fill=None):
        pts=[]
        for i in range(8):
            ang=i*math.pi/4; rad=r if i%2==0 else r*0.32
            pts.append((cx+rad*math.cos(ang),cy+rad*math.sin(ang)))
        self.poly(pts,fill=fill or self.a)
    def save(self,path):
        # Anime/gacha presentation: radial elemental aura disc, gold rim, sparkles,
        # speed streaks behind the literal glyph (seeded per icon so each differs).
        import hashlib, random
        rng=random.Random(hashlib.md5(path.encode()).hexdigest())
        bg=Image.new("RGBA",(S,S),(0,0,0,0)); bd=ImageDraw.Draw(bg)
        for r in range(240,0,-8):
            f=r/240
            col=tuple(int(self.m[i]*(1.15-0.75*f)+18*f) for i in range(3))+(int(235*(1-f*0.35)),)
            bd.ellipse([256-r,256-r,256+r,256+r],fill=col)
        for _ in range(7):  # speed streaks
            a=rng.uniform(0,6.283); r0=rng.uniform(120,190)
            x0,y0=256+r0*math.cos(a),256+r0*math.sin(a)
            bd.line([x0,y0,256+235*math.cos(a),256+235*math.sin(a)],fill=(255,255,255,70),width=7)
        bg.alpha_composite(self.img)
        d=ImageDraw.Draw(bg)
        d.ellipse([16,16,S-16,S-16],outline=(245,184,61,255),width=13)
        d.ellipse([34,34,S-34,S-34],outline=(255,241,194,140),width=5)
        for _ in range(4):
            cx,cy=rng.uniform(70,442),rng.uniform(70,442); r=rng.uniform(13,26)
            pts=[]
            for i in range(8):
                ang=i*math.pi/4; rad=r if i%2==0 else r*0.3
                pts.append((cx+rad*math.cos(ang),cy+rad*math.sin(ang)))
            d.polygon(pts,fill=(255,255,255,225))
        bg.resize((256,256),Image.LANCZOS).quantize(colors=128,method=Image.FASTOCTREE).save(path,optimize=True)

# ---- motif painters (variant changes count/angle/accent placement) ----
def rot(pts,deg,cx=256,cy=256):
    a=math.radians(deg); return [(cx+(x-cx)*math.cos(a)-(y-cy)*math.sin(a), cy+(x-cx)*math.sin(a)+(y-cy)*math.cos(a)) for x,y in pts]

def m_slash(g,v):
    for i in range(1+v%3):
        o=(i-(v%3)/2)*70
        g.line(rot([(150+o,380),(330+o,140)], v*7-10), w=44-i*8)
    g.spark(370,140,42)
def m_claw(g,v):
    for i in range(3):
        x=170+i*85
        g.line([(x,130),(x-30+v*8,300),(x-55,400)],w=36)
def m_fist(g,v):
    g.poly([(150,230),(170,140),(340,140),(365,230),(350,390),(175,390)])
    for i in range(3): g.line([(205+i*55,150),(205+i*55,235)],fill=shade(g.m,0.65),w=16)
    g.line([(160,300),(355,300)],fill=g.a,w=26)
    if v: g.spark(256,95,40)
def m_shield(g,v):
    g.poly([(256,90),(400,150),(400,300),(256,435),(112,300),(112,150)])
    g.poly([(256,140),(350,180),(350,295),(256,385),(162,295),(162,180)],fill=shade(g.m,1.25))
    if v==1: g.line([(256,170),(256,350)],fill=g.a,w=30)
    elif v==2:
        for i in range(3): g.line([(185,210+i*55),(327,210+i*55)],fill=g.a,w=24)
    elif v>=3: g.spark(256,265,62)
def m_arrow(g,v):
    n=1+v%3
    for i in range(n):
        o=(i-(n-1)/2)*95
        g.line([(140,380+o*0.3),(370,150+o*0.3)],w=30)
        g.poly(rot([(370,150+o*0.3),(300,155+o*0.3),(355,220+o*0.3)],0),fill=g.a)
        g.poly([(140,380+o*0.3),(205,375+o*0.3),(150,310+o*0.3)],fill=g.a)
def m_bolt(g,v):
    pts=[(300,70),(165,290),(245,290),(205,445),(365,215),(278,215)]
    g.poly(rot(pts,v*6-8))
    if v>=2: g.spark(140,150,38); g.spark(385,360,34)
def m_fire(g,v):
    for i,(cx,r,h) in enumerate([(256,105,300),(185,70,210),(330,75,235)][:1+v%3]):
        pts=[(cx-r,410),(cx-r*0.7,300),(cx-r*0.25,350),(cx,410-h),(cx+r*0.45,320),(cx+r*0.8,270),(cx+r,410)]
        g.poly(pts, fill=g.m if i==0 else shade(g.m,1.2))
    g.circ(256,375,42,fill=g.a)
def m_meteor(g,v):
    g.circ(320,320,95); g.circ(290,295,26,fill=shade(g.m,0.6),outline=False); g.circ(350,350,18,fill=shade(g.m,0.6),outline=False)
    for i in range(3): g.line([(120+i*45,110+i*10),(235+i*30,235+i*22)],fill=g.a,w=26-i*5)
def m_heal(g,v):
    g.poly([(216,110),(296,110),(296,216),(402,216),(402,296),(296,296),(296,402),(216,402),(216,296),(110,296),(110,216),(216,216)])
    if v: g.ring(256,256,205,w=22,fill=g.a)
    if v>=2: g.spark(120,120,36); g.spark(395,395,36)
def m_ice(g,v):
    for i in range(6):
        a=i*math.pi/3+v*0.15
        x,y=256+165*math.cos(a),256+165*math.sin(a)
        g.line([(256,256),(x,y)],w=30)
        for s in (-1,1):
            bx,by=256+105*math.cos(a),256+105*math.sin(a)
            g.line([(bx,by),(bx+62*math.cos(a+s*0.8),by+62*math.sin(a+s*0.8))],w=20)
    g.circ(256,256,34,fill=g.a)
def m_lance(g,v):
    g.poly([(256,60),(310,300),(256,390),(202,300)])
    g.line([(256,390),(256,455)],fill=g.a,w=30)
    g.spark(150,180,34); g.spark(365,250,28)
def m_chain(g,v):
    for i in range(5):
        x,y=130+i*62,380-i*58
        g.ring(x,y,44,w=24,fill=g.m if i%2==0 else g.a)
    if v==1: g.poly([(390,70),(455,170),(360,185),(330,110)],fill=g.a)  # hook
    if v>=2: g.ring(256,256,185,w=26,fill=g.a); g.ring(256,256,120,w=20)
def m_petal(g,v):
    for i in range(5+v%3):
        a=i*2*math.pi/(5+v%3)+v*0.3
        cx,cy=256+105*math.cos(a),256+105*math.sin(a)
        pts=[(cx+95*math.cos(a),cy+95*math.sin(a)),(cx+40*math.cos(a+1.2),cy+40*math.sin(a+1.2)),(cx-55*math.cos(a),cy-55*math.sin(a)),(cx+40*math.cos(a-1.2),cy+40*math.sin(a-1.2))]
        g.poly(pts,fill=g.m if i%2==0 else shade(g.m,1.25))
    g.circ(256,256,36,fill=g.a)
def m_spirit(g,v):
    g.circ(256,230,110)
    g.poly([(170,300),(200,430),(256,360),(312,430),(342,300)],fill=shade(g.m,1.15))
    g.circ(218,220,17,fill=INK,outline=False); g.circ(294,220,17,fill=INK,outline=False)
    if v: g.spark(390,120,36)
def m_wave(g,v):
    for i in range(3):
        pts=[(90+j*22, 200+i*70+38*math.sin(j*0.9+v)) for j in range(16)]
        g.line(pts,fill=g.m if i!=1 else g.a,w=32)
def m_eye(g,v):
    g.poly([(70,256),(256,120),(442,256),(256,392)])
    g.circ(256,256,72,fill=g.a); g.circ(256,256,34,fill=INK,outline=False)
def m_note(g,v):
    g.circ(190,380,58); g.line([(245,380),(245,130)],w=30)
    g.poly([(245,130),(360,95),(360,205),(245,240)],fill=g.a)
    if v: g.spark(390,330,36)
def m_crack(g,v):
    g.line([(256,80),(205,200),(300,265),(225,380),(270,450)],w=36)
    g.line([(250,235),(130,320)],fill=g.a,w=24); g.line([(275,300),(395,360)],fill=g.a,w=24)
def m_sun(g,v):
    g.circ(256,256,95)
    for i in range(8+v%4):
        a=i*2*math.pi/(8+v%4)
        g.line([(256+125*math.cos(a),256+125*math.sin(a)),(256+185*math.cos(a),256+185*math.sin(a))],fill=g.a,w=28)
def m_moon(g,v):
    g.circ(240,256,150); g.d.ellipse([300,120,560,392],fill=(0,0,0,0))
    # punch hole via alpha
    hole=Image.new("RGBA",(S,S),(0,0,0,0)); hd=ImageDraw.Draw(hole); hd.ellipse([315,105,575,407],fill=(0,0,0,255))
    g.img.paste((0,0,0,0),(0,0),hole); g.d=ImageDraw.Draw(g.img)
    g.spark(385,150,44)
def m_gem(g,v):
    g.poly([(256,440),(110,210),(175,95),(337,95),(402,210)])
    g.poly([(256,440),(175,95),(256,210)],fill=shade(g.m,1.3))
    g.poly([(256,440),(337,95),(256,210)],fill=shade(g.m,0.75))
    g.line([(110,210),(402,210)],fill=g.a,w=18)
def m_coin(g,v):
    g.circ(256,256,155); g.ring(256,256,112,w=20,fill=g.a); g.spark(256,256,62,fill=g.a)
def m_star(g,v):
    pts=[]
    for i in range(10):
        a=-math.pi/2+i*math.pi/5; r=175 if i%2==0 else 78
        pts.append((256+r*math.cos(a),256+r*math.sin(a)))
    g.poly(pts)
    if v: g.circ(256,256,34,fill=g.a)
def m_heart(g,v):
    g.poly([(256,430),(110,270),(105,160),(185,105),(256,175),(327,105),(407,160),(402,270)])
    if v: g.line([(150,250),(220,250),(245,205),(275,295),(300,250),(365,250)],fill=g.a,w=22)
def m_skull(g,v):
    g.circ(256,225,125); g.poly([(190,300),(322,300),(322,405),(190,405)])
    g.circ(208,235,30,fill=INK,outline=False); g.circ(304,235,30,fill=INK,outline=False)
    for i in range(3): g.line([(222+i*34,345),(222+i*34,395)],fill=INK,w=14)
def m_drop(g,v):
    g.poly([(256,70),(370,300),(340,410),(172,410),(142,300)])
    g.circ(215,330,30,fill=WHITE,outline=False)
def m_leaf(g,v):
    g.poly([(120,400),(140,180),(300,90),(420,110),(390,300),(230,400)])
    g.line([(145,385),(370,140)],fill=g.a,w=24)
def m_key(g,v):
    g.ring(185,200,85,w=36); g.line([(245,260),(410,425)],w=36)
    g.line([(355,370),(410,320)],fill=g.a,w=28); g.line([(400,415),(450,365)],fill=g.a,w=28)
def m_book(g,v):
    g.poly([(130,110),(256,150),(382,110),(382,410),(256,370),(130,410)])
    g.line([(256,150),(256,370)],fill=g.a,w=22)
    for i in range(3): g.line([(165,200+i*55),(225,215+i*55)],fill=shade(g.m,0.6),w=16)
def m_chest(g,v):
    g.poly([(105,230),(407,230),(407,410),(105,410)]); g.poly([(105,230),(130,140),(382,140),(407,230)],fill=shade(g.m,1.2))
    g.poly([(226,230),(286,230),(286,330),(226,330)],fill=g.a)
def m_trophy(g,v):
    g.poly([(150,100),(362,100),(340,280),(256,330),(172,280)])
    g.ring(140,175,62,w=28,fill=g.a); g.ring(372,175,62,w=28,fill=g.a)
    g.line([(256,330),(256,400)],w=34); g.line([(175,425),(337,425)],w=34); g.spark(256,205,48,fill=g.a)
def m_swords(g,v):
    g.line([(140,390),(360,130)],w=34); g.line([(372,390),(152,130)],fill=g.a,w=34)
    g.poly([(360,130),(320,135),(355,175)],fill=WHITE); g.poly([(152,130),(192,135),(157,175)],fill=WHITE)
def m_house(g,v):
    g.poly([(256,85),(430,240),(365,240),(365,420),(147,420),(147,240),(82,240)])
    g.poly([(216,420),(216,300),(296,300),(296,420)],fill=g.a)
def m_map(g,v):
    g.poly([(95,140),(200,100),(320,145),(420,105),(420,380),(320,420),(200,375),(95,415)])
    g.line([(200,100),(200,375)],fill=g.a,w=20); g.line([(320,145),(320,420)],fill=g.a,w=20)
    g.circ(285,235,26,fill=C("#F87171"))
def m_people(g,v):
    g.circ(190,190,72); g.poly([(105,420),(120,300),(260,300),(275,420)])
    g.circ(345,205,58,fill=g.a); g.poly([(285,420),(300,320),(395,320),(410,420)],fill=shade(g.a,0.85))
def m_portal(g,v):
    g.ring(256,256,175,w=42); g.ring(256,256,115,w=30,fill=g.a); g.spark(256,256,58)
def m_scroll(g,v):
    g.poly([(150,110),(380,110),(380,400),(150,400)])
    g.circ(150,110,42,fill=g.a); g.circ(150,400,42,fill=g.a)
    for i in range(3): g.line([(205,185+i*65),(335,185+i*65)],fill=shade(g.m,0.55),w=20)
def m_gear(g,v):
    for i in range(8):
        a=i*math.pi/4
        g.poly(rot([(226,70),(286,70),(286,150),(226,150)],i*45))
    g.circ(256,256,130); g.circ(256,256,58,fill=g.a)
def m_helm(g,v):
    g.poly([(130,360),(140,210),(256,105),(372,210),(382,360),(320,360),(320,275),(192,275),(192,360)])
    g.line([(256,105),(256,275)],fill=g.a,w=26)
def m_boot(g,v):
    g.poly([(185,85),(320,85),(320,300),(430,360),(430,425),(185,425)])
    g.line([(185,375),(430,375)],fill=g.a,w=26)
def m_ring(g,v):
    g.ring(256,310,115,w=42); g.poly([(256,70),(330,165),(256,225),(182,165)],fill=g.a)
def m_armor(g,v):
    g.poly([(170,110),(256,155),(342,110),(395,190),(350,230),(350,420),(162,420),(162,230),(117,190)])
    g.spark(256,290,52,fill=g.a)
def m_weapon(g,v):
    g.poly([(360,70),(410,120),(230,340),(175,300)])
    g.line([(205,315),(300,410)],fill=g.a,w=34); g.line([(150,360),(255,265)],fill=g.a,w=28)
def m_relic(g,v):
    g.poly([(256,70),(360,200),(320,420),(192,420),(152,200)])
    g.circ(256,255,58,fill=g.a); g.spark(256,255,34,fill=WHITE)
def m_lantern(g,v):
    g.line([(256,70),(256,130)],w=26); g.poly([(175,130),(337,130),(365,390),(147,390)])
    g.circ(256,265,62,fill=g.a); g.line([(147,390),(365,390)],fill=g.a,w=26)
def m_wing(g,v):
    for i in range(4):
        g.poly([(120,400-i*25),(300-i*20,120+i*45),(420,90+i*60),(330,300-i*10)],fill=g.m if i%2==0 else shade(g.m,1.2))
def m_horn(g,v):
    g.poly([(120,350),(330,180),(420,120),(400,300),(210,420)])
    g.circ(150,375,48,fill=g.a)
def m_fang(g,v):
    g.poly([(170,100),(300,100),(285,300),(225,450),(185,290)])
    g.poly([(320,100),(410,100),(395,260),(350,380),(330,250)],fill=g.a)
def m_anchor(g,v):
    g.ring(256,130,48,w=30); g.line([(256,175),(256,420)],w=34); g.line([(165,240),(347,240)],fill=g.a,w=28)
    g.line([(130,320),(180,415),(256,435),(332,415),(382,320)],w=34)
def m_train(g,v):
    g.poly([(150,110),(362,110),(390,360),(122,360)]); g.circ(195,300,30,fill=g.a); g.circ(317,300,30,fill=g.a)
    g.line([(170,420),(256,360),(342,420)],w=28)
def m_tower(g,v):
    g.poly([(180,450),(195,170),(317,170),(332,450)]); g.poly([(165,170),(347,170),(320,95),(192,95)],fill=g.a)
    g.circ(256,260,34,fill=g.a)
def m_spire(g,v):
    g.poly([(256,55),(345,450),(167,450)]); g.spark(256,210,44,fill=g.a)
def m_crown(g,v):
    g.poly([(105,390),(90,180),(195,275),(256,130),(317,275),(422,180),(407,390)])
    g.line([(105,390),(407,390)],fill=g.a,w=30)
def m_banner(g,v):
    g.line([(150,80),(150,445)],w=30); g.poly([(150,100),(395,145),(340,230),(395,315),(150,330)],fill=g.m)
    g.spark(255,215,42,fill=g.a)
def m_clock(g,v):
    g.circ(256,256,170,fill=shade(g.m,1.15)); g.line([(256,256),(256,145)],fill=INK,w=30); g.line([(256,256),(340,300)],fill=INK,w=30)
def m_target(g,v):
    g.ring(256,256,175,w=36); g.ring(256,256,105,w=32,fill=g.a); g.circ(256,256,42,fill=C("#F87171"))
def m_foot(g,v):
    g.poly([(190,90),(300,90),(310,300),(390,390),(360,435),(185,420),(170,300)])
    for i in range(3): g.circ(190+i*70,80,30,fill=g.a)

MOTIFS={k[2:]:v for k,v in list(globals().items()) if k.startswith("m_")}

# name -> (motif, main, accent, variant)
SKILLS = {
 "Chain Lash":("chain","#F5B83D","#FFF1C2",0),"Surge Hook":("chain","#F5B83D","#E39B2E",1),"Tether Storm":("chain","#E39B2E","#F5B83D",2),
 # Kai's inherited moves (KaiKit): goblin iron, moonfang, hive chitin, colossus steel, crimson banner, rift light, black sun
 "Warlord's Sweep":("slash","#65A30D","#F5B83D",2),"Moonfang Rush":("fang","#1F2937","#F97316",1),"Hiveguard Swarm":("shield","#7C3AED","#84CC16",3),
 "Colossus Slam":("fist","#38BDF8","#E2E8F0",2),"Warlord's Hunger":("skull","#DC2626","#F5B83D",0),"Riftwalk":("portal","#A855F7","#F5B83D",0),
 "Hollow Sunfall":("moon","#111827","#F5B83D",3),
 "Jab":("fist","#FDBA74","#FFF1C2",0),"Iron Body":("shield","#A8A29E","#F5B83D",1),"Meteor Fist":("meteor","#F97316","#FDBA74",1),
 "Arrow":("arrow","#A3E635","#ECFCCB",0),"Volt Arrow":("bolt","#FACC15","#A3E635",1),"Thunder Rain":("arrow","#FACC15","#7DD3FC",2),
 "Ember Shot":("fire","#F97316","#FDE68A",0),"Fireball":("fire","#EF4444","#FDBA74",1),"Meteor":("meteor","#EF4444","#F97316",0),
 "Spirit Bolt":("spirit","#34D399","#A7F3D0",0),"Mend":("heal","#4ADE80","#ECFCCB",0),"Sanctuary":("heal","#FDE68A","#4ADE80",2),
 "Shield Bash":("shield","#93C5FD","#F5B83D",0),"Bulwark":("shield","#60A5FA","#DBEAFE",2),"Titan Wall":("tower","#93C5FD","#F5B83D",0),
 "Frost Thrust":("lance","#7DD3FC","#E0F2FE",0),"Glacial Lance":("lance","#38BDF8","#BAE6FD",1),"Absolute Zero":("ice","#BAE6FD","#FFFFFF",0),
 "Draw Cut":("slash","#F8FAFC","#F87171",0),"Crimson Arc":("slash","#EF4444","#FCA5A5",2),"Thousand Petals":("petal","#F472B6","#FBCFE8",2),
 "Flash":("bolt","#FDE047","#FFFFFF",0),"Arc Storm":("bolt","#A78BFA","#FDE047",2),"Heaven's Verdict":("sun","#FDE68A","#FFFFFF",1),
 "Ember Cleave":("slash","#F97316","#FDE68A",1),"Solar Flare":("sun","#FBBF24","#F97316",0),"Supernova":("sun","#FDE68A","#EF4444",3),
 "Twin Fang":("fang","#E2E8F0","#FACC15",0),"Static Step":("foot","#FACC15","#7DD3FC",0),"Raijin Dance":("petal","#FACC15","#A78BFA",1),
 "Frost Sigil":("ice","#A5F3FC","#818CF8",1),"Rime Ward":("shield","#A5F3FC","#FFFFFF",3),"Glacier Bloom":("petal","#7DD3FC","#E0F2FE",0),
 "Railshot":("target","#FCA5A5","#FDE68A",0),"Overcharge":("bolt","#38BDF8","#FDE047",1),"Ion Barrage":("arrow","#38BDF8","#F472B6",2),
 "Quick Stab":("weapon","#E2E8F0","#7DD3FC",0),"Frostbite":("fang","#BAE6FD","#38BDF8",1),"Whiteout":("wave","#E0F2FE","#FFFFFF",1),
 "Rime Arc":("slash","#7DD3FC","#FFFFFF",2),"Frozen Orbit":("ice","#60A5FA","#BAE6FD",2),"Corona Freeze":("sun","#BAE6FD","#FDE68A",2),
 "Hammer Fist":("fist","#D6D3D1","#F97316",1),"Fault Line":("crack","#A8A29E","#F97316",0),"Molten Anvil":("meteor","#F97316","#EF4444",2),
 "Static Note":("note","#C084FC","#FDE047",0),"Rain Song":("wave","#7DD3FC","#4ADE80",0),"Eye of the Storm":("eye","#A78BFA","#7DD3FC",0),
 "Club":("weapon","#A3E635","#365314",1),"Bite":("fang","#F97316","#FFF7ED",0),"Mandible":("claw","#A3E635","#ECFCCB",1),
 "Acid Spit":("drop","#84CC16","#D9F99D",0),"Slam":("fist","#A8A29E","#E7E5E4",0),"Quake":("crack","#78716C","#FDBA74",1),
 "Cleave":("slash","#EF4444","#FCA5A5",1),"War Sweep":("slash","#DC2626","#FDE68A",2),"Hex":("eye","#C026D3","#F0ABFC",1),
 "Hellfire":("fire","#C026D3","#F97316",2),"Cold Touch":("spirit","#93C5FD","#E0F2FE",1),"Frost Wail":("note","#93C5FD","#FFFFFF",1),
 "Rake":("claw","#FDBA74","#F97316",0),"Starfire Breath":("fire","#FDBA74","#FDE68A",1),
 "Lantern Light":("lantern","#FDE68A","#FFF1C2",0),"Idol Storm":("bolt","#A78BFA","#FDE68A",3),
 "Warden's Ward":("shield","#34D399","#FDE68A",2),"Marked Shot":("target","#F87171","#FDE68A",1),
 "Rampage":("claw","#EF4444","#F5B83D",2),
 # the 20 painted-card hunters
 "Burnout Hook":("slash","#EA580C","#FDE68A",0),
 "Hook and Drift":("swords","#F97316","#FDBA74",1),
 "Final Take":("meteor","#EA580C","#FDE68A",2),
 "Door Policy":("weapon","#FDBA74","#F97316",0),
 "Not On the List":("shield","#FDBA74","#F5B83D",1),
 "Last Call":("tower","#F97316","#FDE68A",2),
 "Flare Shot":("target","#F59E0B","#FDE68A",0),
 "A Toast to You":("star","#F59E0B","#FFF1C2",1),
 "Champagne Tower":("sun","#F59E0B","#F97316",2),
 "Spark Dart":("arrow","#FB7A3C","#FDE68A",0),
 "Knot of Fire":("chain","#FB7A3C","#EF4444",1),
 "Dragon Dance":("fire","#FB7A3C","#FDE047",2),
 "Censer Swing":("lantern","#A5F3FC","#FDE68A",0),
 "Snowfall Prayer":("heal","#A5F3FC","#FFFFFF",1),
 "Vigil of Still Snow":("ice","#A5F3FC","#FDE68A",2),
 "Grave Chill":("skull","#E0F2FE","#7DD3FC",0),
 "Last Rites":("crack","#E0F2FE","#38BDF8",1),
 "Frozen Wake":("ice","#E0F2FE","#818CF8",2),
 "Spark Throw":("lance","#8B5CF6","#FDE047",0),
 "Thunderclap Throw":("bolt","#8B5CF6","#FDE047",1),
 "Triple Strike":("arrow","#8B5CF6","#FDE047",2),
 "Spike Tap":("fist","#818CF8","#FDE047",0),
 "Mind the Gap":("shield","#818CF8","#FDE68A",1),
 "Third Rail":("train","#818CF8","#FDE047",2),
 "Arc Toss":("star","#FDE68A","#FFFFFF",0),
 "Gravity Well":("portal","#FDE68A","#F5B83D",1),
 "Event Horizon":("moon","#FDE68A","#F5B83D",2),
 "Dose":("drop","#65A30D","#D9F99D",0),
 "Miasma":("wave","#65A30D","#ECFCCB",1),
 "Black Remedy":("skull","#65A30D","#D9F99D",2),
 "Velvet Lash":("chain","#E11D48","#FBCFE8",0),
 "Heart's Command":("heart","#E11D48","#FDE68A",1),
 "Crimson Rapture":("petal","#E11D48","#FBCFE8",2),
 "Fan Flick":("wing","#F9A8D4","#FFFFFF",0),
 "Feather Veil":("petal","#F9A8D4","#FDE68A",1),
 "Grand Finale":("star","#F9A8D4","#FDE68A",2),
 "Pearl Note":("note","#F0ABFC","#FFFFFF",0),
 "Siren Song":("note","#F0ABFC","#FDE68A",1),
 "Undertow Serenade":("wave","#F0ABFC","#7DD3FC",2),
 "Scent Mist":("drop","#F472B6","#FBCFE8",0),
 "Rose Philter":("heal","#F472B6","#FDE68A",1),
 "Heartstring Philter":("heart","#F472B6","#FFFFFF",2),
 "Needle Kiss":("lance","#A3E635","#FDE68A",0),
 "Venom Kiss":("heart","#A3E635","#F472B6",1),
 "Last Dance":("petal","#A3E635","#F472B6",2),
 "Foam Burst":("wave","#60A5FA","#FFFFFF",0),
 "Firebreak":("shield","#60A5FA","#E0F2FE",1),
 "Total Freeze-Out":("ice","#60A5FA","#FFFFFF",2),
 "Signal Flash":("lantern","#DDD6FE","#FDE047",0),
 "Harbor Light":("heal","#DDD6FE","#FDE68A",1),
 "Beacon Home":("lantern","#C4B5FD","#FFFFFF",2),
 "Drone Zap":("gear","#C084FC","#FDE047",0),
 "Swarm Lock":("target","#C084FC","#FDE047",1),
 "Overclock":("bolt","#C084FC","#FFFFFF",2),
 "Kickflip":("boot","#EAB308","#FFF1C2",0),
 "Rail Grind":("slash","#EAB308","#FDE68A",1),
 "900 Spin":("star","#EAB308","#F97316",2),
 "Web Drop":("drop","#22C55E","#ECFCCB",1),
 "Widow's Descent":("claw","#22C55E","#ECFCCB",2),
 # the 2026-12-20 hunters (procedural stand-ins until the painted sheets land: plans/2026-12-20-new-hunters-join.md)
 "Candle Hymn":("lantern","#FDE68A","#FFFBEB",0),"Saint's Procession":("heal","#FDE68A","#FFFBEB",1),"Longest Night's Dawn":("sun","#FDE68A","#FCA5A5",2),
 "Star Thrust":("lance","#FDE68A","#FFFBEB",0),"Tinsel Flash":("star","#FDE68A","#86EFAC",1),"Topper Nova":("star","#FDE047","#FFFBEB",2),
 "Crook Swing":("weapon","#FCD34D","#FCA5A5",0),"Open the Sack":("chest","#FCD34D","#FCA5A5",1),"Every Door, One Night":("house","#FCD34D","#FFFBEB",2),
 "Lens Bash":("shield","#FEF9C3","#D6B26E",0),"Harbor Beacon":("lantern","#FEF9C3","#93C5FD",1),"Full Beam":("sun","#FEF9C3","#93C5FD",2),
 "Snapshot":("eye","#FFFBEB","#FDE68A",0),"Burst Mode":("bolt","#FFFBEB","#FDE68A",1),"Front Page":("scroll","#FFFBEB","#FDE68A",2),
 "Spindle Prick":("lance","#6366F1","#C4B5FD",0),"Twelve Nights' Ledger":("book","#6366F1","#C4B5FD",1),"Spinning the Year Shut":("clock","#6366F1","#C4B5FD",2),
 "Switch Lash":("chain","#818CF8","#C7D2FE",0),"Naughty Mark":("target","#818CF8","#C7D2FE",1),"Coal and Iron":("meteor","#818CF8","#94A3B8",2),
 "Pounce":("claw","#A5B4FC","#E0E7FF",0),"Stalk the Cold":("eye","#A5B4FC","#E0E7FF",1),"Nine Lives Rend":("fang","#A5B4FC","#E0E7FF",2),
 "Chain Hook":("chain","#7C83F7","#C7D2FE",0),"Overdue":("clock","#7C83F7","#C7D2FE",1),"Final Notice":("scroll","#7C83F7","#C7D2FE",2),
 "Spade Swing":("weapon","#94A3F8","#E2E8F0",0),"Grave Mark":("skull","#94A3F8","#E2E8F0",1),"Six Feet Under":("crack","#94A3F8","#E2E8F0",2),
 "Runner Slash":("slash","#A78BFA","#EDE9FE",0),"Sleigh Drift":("bolt","#A78BFA","#EDE9FE",1),"Christmas Eve Express":("train","#A78BFA","#FCA5A5",2),
 "Line Cut":("slash","#C4B5FD","#F5F3FF",0),"Downdraft":("wave","#C4B5FD","#F5F3FF",1),"Kite Cyclone":("bolt","#C4B5FD","#F5F3FF",2),
 "Bellchime Cut":("slash","#7DD3FC","#FCA5A5",0),"Naughty List":("scroll","#7DD3FC","#FCA5A5",1),"Silent Night":("moon","#7DD3FC","#F0F9FF",2),
}
OTHER = {
 # nav
 "nav-home":("house","#F5B83D","#FFF1C2",0),"nav-map":("map","#7DD3FC","#F5B83D",0),
 "nav-hunters":("people","#F472B6","#F5B83D",0),"nav-recruit":("portal","#C084FC","#FDE68A",0),
 "nav-missions":("scroll","#4ADE80","#FDE68A",0),
 # gear slots
 "slot-weapon":("weapon","#E2E8F0","#F5B83D",0),"slot-armor":("armor","#93C5FD","#F5B83D",0),
 "slot-accessory":("relic","#C084FC","#FDE68A",0),"slot-helm":("helm","#FDBA74","#F5B83D",0),
 "slot-boots":("boot","#A3E635","#FDE68A",0),"slot-ring":("ring","#FDE68A","#7DD3FC",0),
 "slot-relic":("lantern","#F472B6","#FDE68A",0),
 # currencies / rewards
 "cur-crystals":("gem","#38BDF8","#E0F2FE",0),"cur-gold":("coin","#F5B83D","#FFF1C2",0),
 "cur-xp":("star","#A78BFA","#EDE9FE",1),"cur-evolve":("gem","#F472B6","#FDE68A",1),
 "cur-echo-shards":("gem","#C084FC","#F5D0FE",2),"cur-skill-book":("book","#60A5FA","#FDE68A",0),
 "cur-arena-ticket":("scroll","#F87171","#FDE68A",1),"cur-points":("trophy","#F5B83D","#FFF1C2",0),
 "cur-gear-crate":("chest","#B45309","#F5B83D",0),"cur-chest":("chest","#92400E","#FDE68A",1),
 # status
 "status-burn":("fire","#F97316","#EF4444",0),"status-stun":("star","#FDE047","#FFFFFF",0),
 "status-defdown":("shield","#F87171","#7F1D1D",1),"status-atkup":("swords","#4ADE80","#FDE68A",0),
 "status-charm":("heart","#F472B6","#FFE4F1",2),"status-poison":("drop","#84CC16","#365314",1),
 "status-blind":("eye","#FEF3C7","#F5B83D",1),"status-mark":("target","#818CF8","#1E1B4B",0),
 # rarity
 "rarity-common":("gem","#A8A29E","#E7E5E4",0),"rarity-rare":("gem","#38BDF8","#FFFFFF",1),
 "rarity-epic":("gem","#C084FC","#FFFFFF",2),"rarity-legendary":("crown","#F5B83D","#FFF1C2",0),
 # set effects
 "seteff-cleanse":("drop","#4ADE80","#ECFCCB",0),"seteff-chain":("chain","#FACC15","#FFF1C2",0),
 "seteff-reflect":("shield","#7DD3FC","#FFFFFF",3),"seteff-ignite":("fire","#EF4444","#FDBA74",2),
 "seteff-leech":("heart","#F472B6","#FBCFE8",1),"seteff-momentum":("clock","#38BDF8","#FDE68A",0),
 "seteff-execute":("skull","#E2E8F0","#F87171",0),
 # systems
 "sys-summon":("portal","#C084FC","#F472B6",1),"sys-daily":("clock","#F5B83D","#FFF1C2",0),
 "sys-achievements":("trophy","#FDE68A","#F97316",1),"sys-shard-shop":("chest","#C084FC","#FDE68A",0),
 "sys-arena":("swords","#F87171","#F5B83D",0),"sys-map":("map","#4ADE80","#F5B83D",1),
 "sys-settings":("gear","#A8A29E","#F5B83D",0),"sys-handbook":("book","#F5B83D","#FFF1C2",1),
 "sys-breach":("crack","#C026D3","#F0ABFC",0),"sys-guild":("banner","#F5B83D","#F87171",0),
 "sys-team":("people","#7DD3FC","#F5B83D",1),"sys-story":("book","#F472B6","#FDE68A",2),
 # districts
 "district-old-market":("lantern","#F5B83D","#FFF1C2",1),"district-harbor-7":("anchor","#38BDF8","#E0F2FE",0),
 "district-subway-9":("train","#A3E635","#FDE68A",0),"district-skyline":("tower","#CBD5E1","#7DD3FC",0),
 "district-red-spire":("spire","#EF4444","#FDBA74",0),"district-rift-core":("portal","#C026D3","#F0ABFC",2),
 "district-hollow-sun":("moon","#FDE68A","#F5B83D",0),
 # rank / stars / affinity / oath / missions / offers / perks
 "rank-d":("gem","#A8A29E","#FDE68A",1),"rank-c":("gem","#4ADE80","#ECFCCB",1),
 "rank-b":("gem","#38BDF8","#FDE68A",2),"rank-a":("gem","#C084FC","#FDE68A",1),
 "rank-s":("crown","#F5B83D","#F87171",1),"rank-ss":("crown","#FDE68A","#F472B6",2),
 "star":("star","#F5B83D","#FFF1C2",0),"star-empty":("star","#57534E","#78716C",1),
 "awakened":("wing","#FDE68A","#FFFFFF",0),
 "aff-surge":("bolt","#F5B83D","#FFF1C2",0),"aff-ember":("fire","#F97316","#FDE68A",1),
 "aff-frost":("ice","#7DD3FC","#FFFFFF",0),"aff-storm":("wave","#A78BFA","#FDE047",2),
 "aff-charm":("heart","#F472B6","#FDE68A",1),"aff-venom":("drop","#84CC16","#ECFCCB",2),
 "aff-radiant":("sun","#FDE68A","#FFFFFF",1),"aff-umbral":("moon","#6366F1","#C4B5FD",2),
 "oath-nohealing":("heal","#78716C","#F87171",1),"oath-noultimate":("star","#78716C","#F87171",1),
 "oath-halfhealth":("heart","#F87171","#7F1D1D",0),
 "mission-win":("swords","#4ADE80","#7DD3FC",1),"mission-bosswin":("crown","#F87171","#FDE68A",0),
 "mission-recruit":("portal","#C084FC","#4ADE80",0),"mission-enhance":("weapon","#F5B83D","#FFF1C2",1),
 "mission-train":("fist","#7DD3FC","#FDE68A",1),
 "offer-pickhunter":("people","#F472B6","#FDE68A",0),"offer-skillbook":("book","#60A5FA","#FFFFFF",1),
 "offer-gearcrate":("chest","#B45309","#FDE68A",2),"offer-echoshards":("gem","#C084FC","#4ADE80",0),
 "offer-energytonic":("drop","#22D3EE","#FDE68A",1),"cur-energy":("bolt","#FACC15","#22D3EE",0),
 "sys-expeditions":("boot","#4ADE80","#FDE68A",1),"sys-pass":("key","#F5B83D","#C084FC",0),
 "sys-hunter-info":("eye","#7DD3FC","#F5B83D",1),"sys-reveal-all":("bolt","#F5B83D","#C084FC",1),
 "sys-abilities":("star","#F472B6","#FDE68A",1),
 "perk-cleave":("slash","#F97316","#FDE68A",0),"perk-howl":("horn","#FDBA74","#F5B83D",0),
 "perk-chitin":("shield","#A3E635","#365314",2),"perk-taunt":("banner","#A8A29E","#F87171",1),
 "perk-rally":("banner","#EF4444","#FDE68A",0),"perk-riftstep":("foot","#C026D3","#F0ABFC",0),
 "perk-hunger":("fang","#FDE68A","#F87171",1),
 # Echo-forged signature pieces: literal depiction of the named item
 "forged-warlord-s-cleaver":("weapon","#A3E635","#FDE68A",2),
 "forged-moonfang-charm":("moon","#FDBA74","#FFF7ED",1),
 "forged-hive-knight-s-crest":("helm","#FDE68A","#A3E635",1),
 "forged-colossus-plate":("armor","#A8A29E","#F5B83D",1),
 "forged-crimson-banner-ring":("ring","#EF4444","#FDE68A",1),
 "forged-sovereign-rift-treads":("boot","#C026D3","#F0ABFC",1),
 "forged-eclipse-fang":("fang","#FDE68A","#818CF8",1),
}
# district sets: motif by theme, color by district
SETS = [("brawler","fist","#F5B83D"),("lantern","lantern","#FDE68A"),("tide","wave","#38BDF8"),
 ("flare","fire","#F97316"),("rail","train","#A3E635"),("tunnel","heart","#84CC16"),
 ("storm","bolt","#CBD5E1"),("warden","shield","#93C5FD"),("oath","banner","#EF4444"),
 ("blood","drop","#DC2626"),("rift","portal","#C026D3"),("mender","heal","#4ADE80"),
 ("eclipse","moon","#FDE68A"),("sunless","wave","#818CF8")]
for i,(sid,motif,col) in enumerate(SETS):
    OTHER[f"set-{sid}"]=(motif,col,"#F5B83D" if sid=="lantern" else "#FFF1C2",i%3)

def slug(name): return re.sub(r'[^a-z0-9]+','-',name.lower()).strip('-')

def main():
    os.makedirs(OUT,exist_ok=True)
    items={}
    for name,(motif,main,acc,v) in SKILLS.items(): items["skill-"+slug(name)]=(motif,main,acc,v)
    items.update(OTHER)
    # Moonlit Glass line icons own these keys now (make_line_icons.py); never paint over them.
    import json
    with open(os.path.join(os.path.dirname(__file__),"moonlit","key-map.json")) as f: moonlit=json.load(f)
    for k in moonlit: items.pop(k,None)
    # Painted icons (painted_icons.py slice) own the keys listed in painted.txt; never paint over them either.
    painted=os.path.join(os.path.dirname(__file__),"painted.txt")
    if os.path.exists(painted):
        for k in open(painted).read().split(): items.pop(k,None)
    for key,(motif,main,acc,v) in sorted(items.items()):
        g=G(main,acc); MOTIFS[motif](g,v); g.save(os.path.join(OUT,key+".png"))
    print(len(items),"icons ->",os.path.normpath(OUT))

if __name__=="__main__": main()
