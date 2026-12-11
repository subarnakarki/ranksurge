"""Renders Ranksurge item icons (original art) as 256px transparent PNGs."""
import math, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 1024          # working size
OUT = 256
YY, XX = np.mgrid[0:S, 0:S].astype(np.float32)

def hexc(h, a=255):
    h = h.lstrip('#'); return (int(h[0:2],16), int(h[2:4],16), int(h[4:6],16), a)

class Icon:
    def __init__(self):
        self.img = Image.new('RGBA', (S, S), (0,0,0,0))
        self.glow = Image.new('RGBA', (S, S), (0,0,0,0))
    def P(self, pts):  # unit coords -> pixels
        return [(x*S, y*S) for x, y in pts]
    def part(self, pts, c1, c2, a=(0.5,0), b=(0.5,1), outline='#12141c', ow=0.012, glow=None):
        pts = self.P(pts)
        mask = Image.new('L', (S, S), 0)
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        self.fill(mask, c1, c2, a, b)
        if outline:
            ImageDraw.Draw(self.img).line(pts + [pts[0]], fill=hexc(outline), width=max(1,int(ow*S)), joint='curve')
        if glow:
            ImageDraw.Draw(self.glow).polygon(pts, fill=hexc(glow))
        return mask
    def ellipse(self, cx, cy, rx, ry, c1, c2, a=(0.5,0), b=(0.5,1), outline='#12141c', ow=0.012, glow=None, width=None):
        box = [(cx-rx)*S, (cy-ry)*S, (cx+rx)*S, (cy+ry)*S]
        mask = Image.new('L', (S, S), 0)
        d = ImageDraw.Draw(mask)
        if width is None: d.ellipse(box, fill=255)
        else: d.ellipse(box, outline=255, width=int(width*S))
        self.fill(mask, c1, c2, a, b)
        if outline:
            dd = ImageDraw.Draw(self.img)
            dd.ellipse(box, outline=hexc(outline), width=max(1,int(ow*S)))
            if width is not None:
                w = width*S
                dd.ellipse([box[0]+w, box[1]+w, box[2]-w, box[3]-w], outline=hexc(outline), width=max(1,int(ow*S)))
        if glow:
            g = ImageDraw.Draw(self.glow)
            if width is None: g.ellipse(box, fill=hexc(glow))
            else: g.ellipse(box, outline=hexc(glow), width=int(width*S))
        return mask
    def fill(self, mask, c1, c2, a, b):
        c1 = np.array(hexc(c1), np.float32); c2 = np.array(hexc(c2), np.float32)
        ax, ay = a[0]*S, a[1]*S; bx, by = b[0]*S, b[1]*S
        dx, dy = bx-ax, by-ay; L = dx*dx+dy*dy or 1
        t = np.clip(((XX-ax)*dx + (YY-ay)*dy)/L, 0, 1)[..., None]
        grad = (c1*(1-t) + c2*t).astype(np.uint8)
        g = Image.fromarray(grad, 'RGBA')
        self.img.paste(g, (0,0), mask)
    def line(self, pts, col, w=0.01, glow=None):
        pts = self.P(pts)
        ImageDraw.Draw(self.img).line(pts, fill=hexc(col), width=int(w*S), joint='curve')
        if glow: ImageDraw.Draw(self.glow).line(pts, fill=hexc(glow), width=int(w*S*2.2), joint='curve')
    def spark(self, cx, cy, r, col='#ffffff'):
        d = ImageDraw.Draw(self.img)
        pts = []
        for i in range(8):
            ang = i*math.pi/4; rr = r if i % 2 == 0 else r*0.22
            pts.append(((cx + math.cos(ang)*rr)*S, (cy + math.sin(ang)*rr)*S))
        d.polygon(pts, fill=hexc(col))
    def render(self, path):
        glow = self.glow.filter(ImageFilter.GaussianBlur(S*0.03))
        base = Image.new('RGBA', (S, S), (0,0,0,0))
        # boost glow alpha
        ga = np.array(glow).astype(np.float32); ga[..., 3] = np.clip(ga[..., 3]*1.6, 0, 255)
        base = Image.alpha_composite(base, Image.fromarray(ga.astype(np.uint8)))
        # dark rim around the silhouette for readability on any frame
        a = self.img.split()[3]
        rim = a.filter(ImageFilter.MaxFilter(int(S*0.018)//2*2+1))
        shadow = Image.new('RGBA', (S, S), (8,10,16,0)); shadow.putalpha(rim.point(lambda v: int(v*0.9)))
        drop = shadow.copy().filter(ImageFilter.GaussianBlur(S*0.012))
        sh = Image.new('RGBA', (S, S), (0,0,0,0)); sh.paste(drop, (int(S*0.008), int(S*0.012)))
        base = Image.alpha_composite(base, sh)
        base = Image.alpha_composite(base, shadow)
        base = Image.alpha_composite(base, self.img)
        base.resize((OUT, OUT), Image.LANCZOS).save(path)

def rot(pts, ang, c=(0.5,0.5)):
    ca, sa = math.cos(ang), math.sin(ang)
    return [(c[0] + (x-c[0])*ca - (y-c[1])*sa, c[1] + (x-c[0])*sa + (y-c[1])*ca) for x, y in pts]

D = math.radians(45)  # vertical art tipped so the point faces top right

STEEL = ('#f2f6ff', '#7b879c'); STEEL_D = ('#c9d2e2', '#4a5468')
GOLD = ('#ffe9a8', '#b37a1c'); LEATHER = ('#8a5a3c', '#3e2618')
RIFT = '#5fe3ff'; VIOLET = '#b36bff'

# ---------- weapons ----------
def blade(ic, top, bot, half, tipy, edge=True, col=STEEL):
    # vertical blade centred x=0.5, from y=bot up to a point at tipy
    pts = [(0.5-half, bot), (0.5-half, top), (0.5, tipy), (0.5+half, top), (0.5+half, bot)]
    return pts

def dagger():
    ic = Icon()
    R = lambda p: rot(p, D)
    ic.part(R([(0.5-0.075,0.56),(0.5-0.075,0.30),(0.5,0.12),(0.5+0.075,0.30),(0.5+0.075,0.56)]), *STEEL, a=(0.3,0.3), b=(0.7,0.7))
    ic.part(R([(0.5,0.14),(0.5+0.07,0.30),(0.5+0.07,0.55),(0.5,0.55)]), '#aeb9cc', '#5b667c', a=(0.5,0.2), b=(0.8,0.8), outline=None)
    ic.line(R([(0.5,0.18),(0.5,0.54)]), '#ffffff', 0.008)
    ic.part(R([(0.30,0.56),(0.70,0.56),(0.66,0.62),(0.34,0.62)]), *GOLD)
    ic.part(R([(0.455,0.62),(0.545,0.62),(0.545,0.80),(0.455,0.80)]), *LEATHER, a=(0.45,0.7), b=(0.55,0.7))
    for y in (0.66,0.71,0.76): ic.line(R([(0.455,y),(0.545,y+0.02)]), '#2a1810', 0.007)
    ic.ellipse(*R([(0.5,0.84)])[0], 0.05, 0.05, *GOLD)
    ic.ellipse(*R([(0.5,0.84)])[0], 0.022, 0.022, '#ff8a8a', '#b01a2a', outline=None)
    return ic

def longsword():
    ic = Icon(); R = lambda p: rot(p, D)
    ic.part(R([(0.44,0.66),(0.44,0.15),(0.5,0.04),(0.56,0.15),(0.56,0.66)]), *STEEL, a=(0.35,0.3), b=(0.65,0.6))
    ic.part(R([(0.5,0.06),(0.555,0.16),(0.555,0.65),(0.5,0.65)]), '#a9b4c8', '#566175', outline=None)
    ic.part(R([(0.488,0.18),(0.512,0.18),(0.512,0.62),(0.488,0.62)]), '#5d6a82', '#2d3445', outline=None)
    ic.part(R([(0.24,0.66),(0.76,0.66),(0.80,0.70),(0.76,0.73),(0.24,0.73),(0.20,0.70)]), *GOLD)
    ic.ellipse(*R([(0.5,0.695)])[0], 0.035, 0.035, '#9ef3ff', '#1e7fb0', glow=RIFT)
    ic.part(R([(0.465,0.73),(0.535,0.73),(0.535,0.88),(0.465,0.88)]), *LEATHER, a=(0.46,0.8), b=(0.54,0.8))
    for y in (0.76,0.80,0.84): ic.line(R([(0.465,y),(0.535,y+0.02)]), '#2a1810', 0.007)
    ic.part(R([(0.5,0.87),(0.55,0.91),(0.5,0.96),(0.45,0.91)]), *GOLD)
    return ic

def katana():
    ic = Icon()
    # curved blade along an arc
    pts_top, pts_bot = [], []
    for i in range(21):
        t = i/20
        x = 0.24 + t*0.58; y = 0.80 - t*0.62 + math.sin(t*math.pi)*-0.05
        nx, ny = 0.7, 0.7
        w = 0.035*(1-t*0.55)
        pts_top.append((x - w*0.7, y - w*0.7 + (0 if t<0.95 else 0)))
        pts_bot.append((x + w*0.7, y + w*0.7))
    tip = (0.86, 0.12)
    ic.part(pts_top + [tip] + pts_bot[::-1], '#f7fbff', '#8a95aa', a=(0.4,0.4), b=(0.6,0.6))
    ic.part(pts_bot[3:] + [tip] + [((a[0]+b[0])/2, (a[1]+b[1])/2) for a, b in zip(pts_top, pts_bot)][3:][::-1], '#b9c3d6', '#6a7488', outline=None)
    # hamon wave
    hp = []
    for i in range(3, 20):
        t = i/20; x = 0.24 + t*0.58; y = 0.80 - t*0.62 - math.sin(t*math.pi)*0.05
        hp.append((x + 0.012 + math.sin(i*1.7)*0.006, y + 0.012))
    ic.line(hp, '#ffffff', 0.007)
    # tsuba and handle
    ic.ellipse(0.25, 0.79, 0.065, 0.065, '#3a3f52', '#14161e')
    ic.ellipse(0.25, 0.79, 0.03, 0.03, *GOLD, outline=None)
    hh = rot([(0.47,0.0),(0.53,0.0),(0.53,0.2),(0.47,0.2)], D, (0.5,0.0))
    hh = [(x-0.5+0.21-0.0, y+0.80) for x, y in rot([(-0.03,0.02),(0.03,0.02),(0.03,0.22),(-0.03,0.22)], D, (0,0))]
    hh = [(x+0.25, y+0.79) for x, y in rot([(-0.032,0.02),(0.032,0.02),(0.032,0.20),(-0.032,0.20)], D, (0,0))]
    ic.part(hh, '#2b2f40', '#0d0f16')
    for k in range(5):
        c = rot([(0,0.05+k*0.035)], D, (0,0))[0]
        ic.part([(0.25+c[0]+dx, 0.79+c[1]+dy) for dx, dy in rot([(-0.03,-0.01),(0,0.012),(0.03,-0.01),(0,-0.03)], D, (0,0))], '#d33a4a', '#7a1020', outline=None)
    return ic

def warlance():
    ic = Icon(); R = lambda p: rot(p, D)
    ic.part(R([(0.48,0.36),(0.52,0.36),(0.52,0.98),(0.48,0.98)]), '#7a5036', '#3a2416', a=(0.47,0.5), b=(0.53,0.5))
    for y in (0.55,0.75): ic.part(R([(0.47,y),(0.53,y),(0.53,y+0.035),(0.47,y+0.035)]), *GOLD)
    ic.part(R([(0.40,0.40),(0.5,0.02),(0.60,0.40),(0.5,0.34)]), *STEEL, a=(0.4,0.1), b=(0.6,0.4))
    ic.part(R([(0.5,0.05),(0.59,0.39),(0.5,0.335)]), '#a3aec2', '#545e72', outline=None)
    ic.part(R([(0.33,0.33),(0.44,0.36),(0.42,0.43),(0.36,0.47)]), *STEEL_D)
    ic.part(R([(0.67,0.33),(0.56,0.36),(0.58,0.43),(0.64,0.47)]), *STEEL_D)
    ic.part(R([(0.45,0.40),(0.55,0.40),(0.54,0.46),(0.46,0.46)]), *GOLD)
    # pennant
    ic.part(R([(0.52,0.47),(0.72,0.50),(0.66,0.56),(0.74,0.62),(0.52,0.60)]), '#ff6b5e', '#9c1c2c', a=(0.5,0.5), b=(0.72,0.6))
    return ic

def runestaff():
    ic = Icon(); R = lambda p: rot(p, math.radians(30))
    ic.part(R([(0.475,0.36),(0.525,0.36),(0.515,0.97),(0.485,0.97)]), '#6b4a8a', '#2a1a3c', a=(0.47,0.5), b=(0.53,0.5))
    for y in (0.5,0.66,0.82): ic.part(R([(0.465,y),(0.535,y),(0.53,y+0.03),(0.47,y+0.03)]), *GOLD)
    # claw head
    ic.part(R([(0.5,0.40),(0.36,0.30),(0.33,0.12),(0.40,0.22),(0.46,0.30)]), *GOLD)
    ic.part(R([(0.5,0.40),(0.64,0.30),(0.67,0.12),(0.60,0.22),(0.54,0.30)]), *GOLD)
    c = R([(0.5,0.22)])[0]
    ic.ellipse(c[0], c[1], 0.105, 0.105, '#f3d9ff', '#6a1fb8', a=(0.42,0.12), b=(0.58,0.32), glow=VIOLET)
    ic.ellipse(c[0]-0.03, c[1]-0.035, 0.03, 0.022, '#ffffff', '#ffffff', outline=None)
    for i in range(3):
        ang = i*2.1+0.4
        ic.line([(c[0]+math.cos(ang)*0.04, c[1]+math.sin(ang)*0.04), (c[0]+math.cos(ang+0.6)*0.075, c[1]+math.sin(ang+0.6)*0.075)], '#fff3ff', 0.008)
    ic.spark(c[0]+0.12, c[1]-0.1, 0.05)
    return ic

def gauntlets():
    ic = Icon()
    def fist(ox, oy, flip):
        sx = -1 if flip else 1
        f = lambda pts: [(ox + (x-0.5)*sx*0.82, oy + (y-0.5)*0.82) for x, y in pts]
        # cuff
        ic.part(f([(0.34,0.62),(0.66,0.62),(0.70,0.96),(0.30,0.96)]), *STEEL_D, a=(0.3,0.6), b=(0.7,0.96))
        ic.part(f([(0.29,0.90),(0.71,0.90),(0.72,0.97),(0.28,0.97)]), *GOLD)
        # back of hand plate
        ic.part(f([(0.30,0.36),(0.70,0.36),(0.68,0.64),(0.32,0.64)]), *STEEL, a=(0.3,0.36), b=(0.7,0.64))
        # curled fingers: rounded knuckle bands
        for k in range(4):
            x0 = 0.31 + k*0.097
            ic.ellipse(*f([(x0+0.045, 0.30)])[0], 0.045*0.82, 0.07*0.82, '#eef3fb', '#8792a6', a=(0.4,0.2), b=(0.6,0.4))
            ic.part(f([(x0+0.025,0.25),(x0+0.065,0.25),(x0+0.045,0.15)]), *GOLD)
        # thumb
        ic.part(f([(0.70,0.44),(0.80,0.40),(0.84,0.52),(0.72,0.60)]), '#dfe6f2', '#7f8aa0')
        ic.ellipse(*f([(0.5,0.50)])[0], 0.045, 0.045, '#9ef3ff', '#1e7fb0', glow=RIFT)
    fist(0.30, 0.55, True)
    fist(0.70, 0.45, False)
    return ic

def stormbow():
    ic = Icon()
    # limbs as an arc: a thick crescent
    outer, inner = [], []
    for i in range(25):
        t = -1 + 2*i/24
        ang = t*1.05
        outer.append((0.30 + math.cos(ang)*0.38 - 0.0, 0.5 + math.sin(ang)*0.42))
        inner.append((0.30 + math.cos(ang)*0.29 + 0.0*(1-abs(t)), 0.5 + math.sin(ang)*0.37))
    ic.part(outer + inner[::-1], '#3a6fd8', '#14246a', a=(0.4,0.1), b=(0.7,0.9))
    ic.part([(0.62,0.42),(0.71,0.44),(0.71,0.56),(0.62,0.58)], *LEATHER)
    top = outer[0]; bot = outer[-1]
    ic.line([top, (0.40,0.5), bot], '#e8f6ff', 0.008, glow=RIFT)
    # arrow
    ic.line([(0.40,0.5),(0.88,0.5)], '#d9c3a0', 0.014)
    ic.part([(0.86,0.45),(0.96,0.5),(0.86,0.55)], *STEEL)
    ic.part([(0.40,0.50),(0.36,0.44),(0.46,0.44),(0.48,0.50)], '#9ef3ff', '#2a76c0', outline=None)
    ic.part([(0.40,0.50),(0.36,0.56),(0.46,0.56),(0.48,0.50)], '#9ef3ff', '#2a76c0', outline=None)
    # lightning
    ic.line([(0.62,0.20),(0.56,0.30),(0.63,0.31),(0.55,0.42)], '#ffffff', 0.012, glow=RIFT)
    ic.line([(0.62,0.80),(0.56,0.70),(0.63,0.69),(0.55,0.58)], '#ffffff', 0.012, glow=RIFT)
    return ic

def chainblade():
    ic = Icon(); R = lambda p: rot(p, D)
    # sickle-like blade at top right
    ic.part(R([(0.44,0.52),(0.44,0.24),(0.52,0.08),(0.62,0.06),(0.54,0.16),(0.56,0.52)]), *STEEL, a=(0.4,0.1), b=(0.6,0.5))
    ic.line(R([(0.5,0.16),(0.5,0.50)]), '#ffffff', 0.007)
    ic.part(R([(0.40,0.52),(0.60,0.52),(0.58,0.58),(0.42,0.58)]), *GOLD)
    ic.part(R([(0.46,0.58),(0.54,0.58),(0.54,0.66),(0.46,0.66)]), *LEATHER)
    # chain links curling down-left
    for k in range(6):
        t = k/5
        x = 0.36 - t*0.18 + math.sin(t*3)*0.04; y = 0.66 + t*0.22
        if k % 2 == 0: ic.ellipse(x, y, 0.06, 0.036, *STEEL_D, width=0.022)
        else: ic.ellipse(x, y, 0.036, 0.06, *STEEL_D, width=0.022)
    ic.ellipse(0.16, 0.90, 0.05, 0.05, '#ffbdbd', '#a01020', glow='#ff5050')
    return ic

# ---------- armor ----------
def huntercoat():
    ic = Icon()
    ic.part([(0.34,0.14),(0.66,0.14),(0.84,0.26),(0.90,0.56),(0.78,0.58),(0.74,0.40),(0.74,0.90),(0.26,0.90),(0.26,0.40),(0.22,0.58),(0.10,0.56),(0.16,0.26)], '#3c4f7a', '#141c30', a=(0.3,0.1), b=(0.7,0.9))
    ic.part([(0.40,0.14),(0.5,0.40),(0.60,0.14),(0.56,0.12),(0.5,0.28),(0.44,0.12)], '#d9e2f2', '#8a96ac')
    ic.part([(0.36,0.14),(0.5,0.48),(0.42,0.90),(0.26,0.90),(0.26,0.30)], '#4d6496', '#1c2642', outline='#0c101a')
    ic.part([(0.64,0.14),(0.5,0.48),(0.58,0.90),(0.74,0.90),(0.74,0.30)], '#4d6496', '#1c2642', outline='#0c101a')
    ic.line([(0.5,0.48),(0.5,0.90)], '#0c101a', 0.01)
    ic.part([(0.26,0.60),(0.74,0.60),(0.74,0.66),(0.26,0.66)], *LEATHER)
    ic.part([(0.46,0.58),(0.54,0.58),(0.54,0.68),(0.46,0.68)], *GOLD)
    for y in (0.30,0.40,0.50): ic.ellipse(0.40, y, 0.012, 0.012, *GOLD, outline=None)
    ic.line([(0.12,0.54),(0.22,0.56)], '#5fe3ff', 0.012, glow=RIFT)
    ic.line([(0.88,0.54),(0.78,0.56)], '#5fe3ff', 0.012, glow=RIFT)
    return ic

def breachplate():
    ic = Icon()
    ic.part([(0.24,0.18),(0.40,0.12),(0.5,0.20),(0.60,0.12),(0.76,0.18),(0.80,0.50),(0.70,0.86),(0.5,0.94),(0.30,0.86),(0.20,0.50)], *STEEL, a=(0.3,0.15), b=(0.7,0.9))
    ic.part([(0.5,0.20),(0.60,0.12),(0.76,0.18),(0.80,0.50),(0.70,0.86),(0.5,0.94)], '#b2bccd', '#535d72', a=(0.5,0.2), b=(0.8,0.9), outline=None)
    ic.line([(0.5,0.22),(0.5,0.92)], '#3a4254', 0.012)
    ic.part([(0.10,0.20),(0.26,0.14),(0.30,0.34),(0.14,0.40)], *STEEL_D)
    ic.part([(0.90,0.20),(0.74,0.14),(0.70,0.34),(0.86,0.40)], *STEEL_D)
    ic.part([(0.5,0.36),(0.62,0.48),(0.5,0.64),(0.38,0.48)], '#9ef3ff', '#1a6aa8', glow=RIFT)
    ic.part([(0.5,0.42),(0.56,0.48),(0.5,0.56),(0.44,0.48)], '#ffffff', '#bff6ff', outline=None)
    for y in (0.70, 0.78): ic.line([(0.32,y),(0.5,y+0.04),(0.68,y)], '#3a4254', 0.01)
    return ic

def shadecloak():
    ic = Icon()
    ic.part([(0.5,0.08),(0.70,0.16),(0.76,0.40),(0.88,0.92),(0.66,0.84),(0.5,0.94),(0.34,0.84),(0.12,0.92),(0.24,0.40),(0.30,0.16)], '#5a3d8a', '#130a24', a=(0.5,0.1), b=(0.5,0.95))
    ic.part([(0.5,0.12),(0.66,0.20),(0.68,0.40),(0.5,0.50),(0.32,0.40),(0.34,0.20)], '#1a1030', '#05030c', outline='#05030c')
    ic.ellipse(0.44, 0.33, 0.026, 0.014, '#e9c8ff', '#b36bff', outline=None, glow=VIOLET)
    ic.ellipse(0.56, 0.33, 0.026, 0.014, '#e9c8ff', '#b36bff', outline=None, glow=VIOLET)
    ic.line([(0.36,0.52),(0.30,0.88)], '#2a1a46', 0.01)
    ic.line([(0.64,0.52),(0.70,0.88)], '#2a1a46', 0.01)
    ic.line([(0.5,0.54),(0.5,0.92)], '#2a1a46', 0.01)
    ic.part([(0.44,0.48),(0.56,0.48),(0.5,0.56)], *GOLD)
    return ic

def raidvest():
    ic = Icon()
    ic.part([(0.30,0.12),(0.42,0.12),(0.5,0.28),(0.58,0.12),(0.70,0.12),(0.80,0.30),(0.78,0.88),(0.22,0.88),(0.20,0.30)], '#5d6b3c', '#232a14', a=(0.3,0.1), b=(0.7,0.9))
    for x0 in (0.26, 0.56):
        for y0 in (0.46, 0.64):
            ic.part([(x0,y0),(x0+0.18,y0),(x0+0.18,y0+0.15),(x0,y0+0.15)], '#76854c', '#36401e')
            ic.part([(x0,y0),(x0+0.18,y0),(x0+0.17,y0+0.05),(x0+0.01,y0+0.05)], '#8d9c5e', '#4a5628', outline=None)
            ic.ellipse(x0+0.09, y0+0.025, 0.012, 0.012, *GOLD, outline=None)
    ic.part([(0.48,0.30),(0.52,0.30),(0.52,0.88),(0.48,0.88)], '#2a3016', '#151a0a', outline=None)
    ic.part([(0.22,0.84),(0.78,0.84),(0.78,0.90),(0.22,0.90)], *LEATHER)
    ic.part([(0.60,0.22),(0.74,0.26),(0.72,0.36),(0.58,0.32)], '#ffd04a', '#b37a1c')
    ic.line([(0.62,0.28),(0.70,0.30)], '#3a2a08', 0.008)
    return ic

# ---------- accessories ----------
def manaring():
    ic = Icon()
    ic.ellipse(0.5, 0.60, 0.30, 0.24, *GOLD, width=0.075, a=(0.3,0.3), b=(0.7,0.9))
    ic.part([(0.36,0.36),(0.64,0.36),(0.60,0.44),(0.40,0.44)], *GOLD)
    ic.part([(0.5,0.08),(0.66,0.24),(0.5,0.42),(0.34,0.24)], '#a8f8ff', '#1474c8', a=(0.4,0.1), b=(0.6,0.4), glow=RIFT)
    ic.part([(0.5,0.08),(0.66,0.24),(0.5,0.24)], '#ffffff', '#c8fbff', outline=None)
    ic.part([(0.34,0.24),(0.5,0.42),(0.5,0.24)], '#3fa6e8', '#0a4a96', outline=None)
    ic.spark(0.70, 0.12, 0.05)
    return ic

def riftamulet():
    ic = Icon()
    ic.line([(0.22,0.06),(0.34,0.28),(0.5,0.34)], '#d6b46a', 0.014)
    ic.line([(0.78,0.06),(0.66,0.28),(0.5,0.34)], '#d6b46a', 0.014)
    ic.part([(0.5,0.30),(0.76,0.46),(0.72,0.76),(0.5,0.92),(0.28,0.76),(0.24,0.46)], *GOLD, a=(0.3,0.3), b=(0.7,0.9))
    ic.part([(0.5,0.40),(0.66,0.50),(0.63,0.72),(0.5,0.82),(0.37,0.72),(0.34,0.50)], '#1a1030', '#05030c')
    # rift tear
    ic.part([(0.5,0.44),(0.56,0.56),(0.52,0.62),(0.56,0.74),(0.5,0.78),(0.46,0.66),(0.49,0.60),(0.44,0.50)], '#ffffff', '#b36bff', glow=VIOLET, outline=None)
    ic.part([(0.5,0.28),(0.55,0.32),(0.5,0.36),(0.45,0.32)], '#ffbdbd', '#a01020')
    return ic

def echoearring():
    ic = Icon()
    ic.ellipse(0.5, 0.16, 0.07, 0.07, *GOLD, width=0.03)
    ic.part([(0.48,0.22),(0.52,0.22),(0.52,0.34),(0.48,0.34)], *GOLD)
    ic.part([(0.5,0.32),(0.60,0.42),(0.5,0.52),(0.40,0.42)], *GOLD)
    ic.part([(0.5,0.48),(0.64,0.66),(0.5,0.94),(0.36,0.66)], '#b8ffe9', '#118a6a', a=(0.4,0.5), b=(0.6,0.94), glow='#40ffc0')
    ic.part([(0.5,0.48),(0.64,0.66),(0.5,0.66)], '#ffffff', '#d0fff2', outline=None)
    # echo rings
    for r, al in ((0.22, 200), (0.30, 120)):
        ic.ellipse(0.5, 0.70, r, r*0.45, '#7dffd6', '#2ac89a', width=0.012, outline=None)
    return ic

def guildsigil():
    ic = Icon()
    ic.ellipse(0.5, 0.5, 0.40, 0.40, *GOLD, a=(0.3,0.15), b=(0.7,0.9))
    ic.ellipse(0.5, 0.5, 0.32, 0.32, '#8a1c2c', '#3c0812', a=(0.5,0.2), b=(0.5,0.85))
    # notched rim
    for k in range(12):
        ang = k*math.pi/6
        ic.ellipse(0.5+math.cos(ang)*0.36, 0.5+math.sin(ang)*0.36, 0.014, 0.014, '#fff3c4', '#c8902a', outline=None)
    # rising surge emblem: chevrons + star
    ic.part([(0.30,0.66),(0.5,0.46),(0.70,0.66),(0.62,0.66),(0.5,0.54),(0.38,0.66)], *GOLD)
    ic.part([(0.30,0.52),(0.5,0.32),(0.70,0.52),(0.62,0.52),(0.5,0.40),(0.38,0.52)], *GOLD)
    ic.spark(0.5, 0.25, 0.07, '#fff6d8')
    return ic

ICONS = {
    'dagger': dagger, 'longsword': longsword, 'katana': katana, 'war-lance': warlance,
    'rune-staff': runestaff, 'gauntlets': gauntlets, 'storm-bow': stormbow, 'chain-blade': chainblade,
    'hunter-coat': huntercoat, 'breach-plate': breachplate, 'shade-cloak': shadecloak, 'raid-vest': raidvest,
    'mana-ring': manaring, 'rift-amulet': riftamulet, 'echo-earring': echoearring, 'guild-sigil': guildsigil,
}

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    only = sys.argv[2:] or list(ICONS)
    for k in only:
        ICONS[k]().render(os.path.join(out, k + '.png'))
        print('ok', k)
