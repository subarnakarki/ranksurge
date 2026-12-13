"""Renders the stand-in hunter portraits (cut-in and round icon) from a short persona spec.

These are flat, original illustrations drawn from shapes, made so every hunter has a face until the
3D models arrive. Run:  python3 tools/portraits/render.py [hunter ...]
Writes unity/Assets/Resources/Art/<id>-cutin.png (765x960) and <id>-round.png (256x256).
"""
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

from personas import PERSONAS

W, H = 765, 960
SS = 2  # supersampling
OUT = os.environ.get("PORTRAIT_OUT") or os.path.join(os.path.dirname(__file__), "..", "..", "unity", "Assets", "Resources", "Art")


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mix(c1, c2, t):
    return tuple(int(round(c1[i] + (c2[i] - c1[i]) * t)) for i in range(4))


def shade(c, k):
    """k < 0 darkens, k > 0 lightens."""
    return mix(c, (0, 0, 0, c[3]) if k < 0 else (255, 255, 255, c[3]), abs(k))


def P(pts):
    return [(x * SS, y * SS) for x, y in pts]


def catmull(pts, closed=True, n=10):
    out = []
    m = len(pts)
    rng = range(m) if closed else range(m - 1)
    for i in rng:
        p0 = pts[(i - 1) % m] if closed or i > 0 else pts[i]
        p1 = pts[i]
        p2 = pts[(i + 1) % m]
        p3 = pts[(i + 2) % m] if closed or i + 2 < m else pts[(i + 1) % m]
        for k in range(n):
            t = k / n
            t2, t3 = t * t, t * t * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    if not closed:
        out.append(pts[-1])
    return out


class Canvas:
    def __init__(self):
        self.img = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))

    def layer(self):
        return Image.new("RGBA", self.img.size, (0, 0, 0, 0))

    def put(self, lay, mask=None, blur=0):
        if blur:
            lay = lay.filter(ImageFilter.GaussianBlur(blur * SS))
        if mask is not None:
            a = ImageChops.multiply(lay.getchannel("A"), mask)
            lay.putalpha(a)
        self.img = Image.alpha_composite(self.img, lay)


def mask_of(draw_fn):
    m = Image.new("L", (W * SS, H * SS), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def poly(d, pts, fill, smooth=True, closed=True):
    pts = catmull(pts, closed) if smooth else pts
    d.polygon(P(pts), fill=fill)


def ellipse(d, cx, cy, rx, ry, fill):
    d.ellipse([(cx - rx) * SS, (cy - ry) * SS, (cx + rx) * SS, (cy + ry) * SS], fill=fill)


def line(d, pts, fill, width, smooth=False):
    pts = catmull(pts, closed=False) if smooth else pts
    d.line(P(pts), fill=fill, width=int(width * SS), joint="curve")


def strand(d, root, tip, width, bend, fill):
    """A tapered lock of hair from root to tip, bowed sideways by `bend`."""
    (x0, y0), (x1, y1) = root, tip
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    dx, dy = x1 - x0, y1 - y0
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L, dx / L
    c = (mx + nx * bend, my + ny * bend)
    left = [(x0 - nx * width, y0 - ny * width), (c[0] - nx * width * 0.55, c[1] - ny * width * 0.55)]
    right = [(c[0] + nx * width * 0.55, c[1] + ny * width * 0.55), (x0 + nx * width, y0 + ny * width)]
    pts = left + [(x1, y1)] + right
    d.polygon(P(catmull(pts, closed=True, n=8)), fill=fill)


# ---------------------------------------------------------------- the figure

CX = 382
HEAD_TOP, EYE_Y, CHIN = 268, 440, 566


def face_points(p):
    hw = p.get("face_w", 104)
    jaw = p.get("jaw", 0.55)  # 0.45 = pointed chin, 0.7 = square
    return [
        (CX - hw * 0.98, 330), (CX - hw, 420), (CX - hw * 0.94, 478), (CX - hw * jaw - 8, 532),
        (CX - 18, CHIN - 2), (CX, CHIN), (CX + 18, CHIN - 2), (CX + hw * jaw + 8, 532),
        (CX + hw * 0.94, 478), (CX + hw, 420), (CX + hw * 0.98, 330), (CX + hw * 0.6, 262),
        (CX, 246), (CX - hw * 0.6, 262),
    ]


def body_points(p):
    sw = p.get("shoulders", 232)
    return [
        (CX - 52, 596), (CX - sw * 0.55, 640), (CX - sw, 690), (CX - sw - 40, 760), (CX - sw - 70, 900),
        (CX - sw - 80, 980), (CX + sw + 80, 980), (CX + sw + 70, 900), (CX + sw + 40, 760), (CX + sw, 690),
        (CX + sw * 0.55, 640), (CX + 52, 596),
    ]


def draw_background(cv, p):
    glow = hexc(p["glow"])
    top, bot = hexc("#0B0D12"), mix(hexc("#14161E"), glow, 0.35)
    bg = cv.layer()
    d = ImageDraw.Draw(bg)
    for y in range(H * SS):
        t = y / (H * SS)
        d.line([(0, y), (W * SS, y)], fill=mix(top, bot, t ** 1.4))
    cv.put(bg)
    halo = cv.layer()
    ellipse(ImageDraw.Draw(halo), CX, 430, 330, 330, glow[:3] + (120,))
    cv.put(halo, blur=90)
    rnd = random.Random(p["id"])
    # A skyline in the distance, the setting's city.
    city = cv.layer()
    d = ImageDraw.Draw(city)
    x = -10
    col = mix(hexc("#07080C"), glow, 0.12)
    while x < W + 10:
        bw = rnd.randint(40, 95)
        bh = rnd.randint(120, 330)
        d.rectangle([x * SS, (H - bh) * SS, (x + bw) * SS, H * SS], fill=col)
        for wy in range(H - bh + 20, H - 10, 26):
            for wx in range(x + 8, x + bw - 8, 18):
                if rnd.random() < 0.18:
                    d.rectangle([wx * SS, wy * SS, (wx + 6) * SS, (wy + 9) * SS], fill=glow[:3] + (90,))
        x += bw + rnd.randint(4, 16)
    cv.put(city)
    motif = cv.layer()
    d = ImageDraw.Draw(motif)
    el = p["element"]
    if el == "ember":
        for _ in range(70):
            x, y, r = rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(2, 7)
            ellipse(d, x, y, r, r, mix(glow, hexc("#FFE08A"), rnd.random())[:3] + (rnd.randint(90, 220),))
    elif el == "frost":
        for _ in range(60):
            x, y, r = rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(2, 5)
            ellipse(d, x, y, r, r, (235, 248, 255, rnd.randint(80, 200)))
        for _ in range(10):
            x, y, s = rnd.uniform(0, W), rnd.uniform(0, H * 0.7), rnd.uniform(14, 34)
            a = rnd.uniform(0, math.pi)
            pts = [(x + math.cos(a + k * math.pi / 2) * s * (1 if k % 2 == 0 else 0.3), y + math.sin(a + k * math.pi / 2) * s * (1 if k % 2 == 0 else 0.3)) for k in range(4)]
            d.polygon(P(pts), fill=glow[:3] + (110,))
    elif el == "storm":
        for _ in range(4):
            x, y = rnd.uniform(40, W - 40), -10
            pts = [(x, y)]
            while y < H * 0.75:
                x += rnd.uniform(-45, 45)
                y += rnd.uniform(40, 80)
                pts.append((x, y))
            line(d, pts, glow[:3] + (200,), 4)
            line(d, pts, (255, 255, 255, 220), 1.5)
    else:  # surge
        for _ in range(40):
            x, y, r = rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(2, 6)
            ellipse(d, x, y, r, r, glow[:3] + (rnd.randint(80, 200),))
    cv.put(motif, blur=0.6)


def draw_weapon(cv, p):
    w = p["weapon"]
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    glow = hexc(p["glow"])
    steel, dark, wood = hexc("#C9D2DC"), hexc("#3A3F4B"), hexc("#6B4A2E")
    if w in ("greatsword", "sword", "katana", "glaive", "lance"):
        ang = math.radians(-71)
        bx, by = 420, 1010
        length = {"greatsword": 900, "sword": 800, "katana": 860, "glaive": 940, "lance": 980}[w]
        ux, uy = math.cos(ang), math.sin(ang)
        nx, ny = -uy, ux
        if w in ("glaive", "lance"):
            shaft_end = (bx + ux * (length - 220), by + uy * (length - 220))
            line(d, [(bx, by), shaft_end], dark, 18)
            line(d, [(bx, by), shaft_end], shade(dark, 0.25), 6)
            hx, hy = shaft_end
            if w == "lance":
                pts = [(hx + nx * 30, hy + ny * 30), (hx + ux * 240, hy + uy * 240), (hx - nx * 30, hy - ny * 30)]
            else:
                pts = [(hx + nx * 16, hy + ny * 16), (hx + ux * 90 + nx * 70, hy + uy * 90 + ny * 70), (hx + ux * 230 + nx * 10, hy + uy * 230 + ny * 10), (hx + ux * 120 - nx * 20, hy + uy * 120 - ny * 20), (hx - nx * 16, hy - ny * 16)]
            d.polygon(P(pts), fill=steel)
            d.line(P([(hx, hy), (hx + ux * 200, hy + uy * 200)]), fill=glow, width=4 * SS)
        else:
            half = {"greatsword": 46, "sword": 26, "katana": 18}[w]
            hilt = 150
            gx, gy = bx + ux * hilt, by + uy * hilt
            line(d, [(bx, by), (gx, gy)], dark, 22)
            tip = (bx + ux * length, by + uy * length)
            if w == "katana":
                pts = [(gx + nx * half, gy + ny * half), (tip[0] + nx * 10, tip[1] + ny * 10), tip, (gx - nx * half * 0.6, gy - ny * half * 0.6)]
            else:
                pts = [(gx + nx * half, gy + ny * half), (tip[0] - ux * 60 + nx * half * 0.8, tip[1] - uy * 60 + ny * half * 0.8), tip,
                       (tip[0] - ux * 60 - nx * half * 0.8, tip[1] - uy * 60 - ny * half * 0.8), (gx - nx * half, gy - ny * half)]
            d.polygon(P(pts), fill=steel)
            d.line(P([(gx, gy), (tip[0] - ux * 40, tip[1] - uy * 40)]), fill=shade(steel, 0.6), width=3 * SS)
            guard = 70 if w != "katana" else 34
            line(d, [(gx + nx * guard, gy + ny * guard), (gx - nx * guard, gy - ny * guard)], hexc("#B08D57") if w != "katana" else dark, 16)
    elif w == "staff":
        line(d, [(600, 980), (668, 180)], wood, 20)
        line(d, [(600, 980), (668, 180)], shade(wood, 0.2), 6)
        ellipse(d, 670, 160, 46, 46, glow)
        ellipse(d, 660, 150, 16, 16, (255, 255, 255, 220))
        cv.put(_glow_dot(cv, 670, 160, 120, glow), blur=30)
    elif w == "bow":
        pts = [(560, 980), (660, 700), (690, 420), (640, 140)]
        line(d, pts, wood, 18, smooth=True)
        line(d, [(560, 980), (640, 140)], (230, 230, 230, 200), 2)
    elif w == "rifle":
        a = math.radians(-58)
        ux, uy = math.cos(a), math.sin(a)
        nx, ny = -uy, ux
        b = (600, 990)
        def at(t, o=0):
            return (b[0] + ux * t + nx * o, b[1] + uy * t + ny * o)
        d.polygon(P([at(0, 40), at(260, 40), at(300, 26), at(820, 14), at(820, -14), at(300, -26), at(0, -36)]), fill=dark)
        d.polygon(P([at(310, 16), at(800, 8), at(800, -8), at(310, -16)]), fill=shade(dark, 0.3))
        line(d, [at(330, 0), at(790, 0)], glow, 4)
        d.polygon(P([at(200, -36), at(260, -60), at(300, -36)]), fill=shade(dark, 0.15))
    elif w == "daggers":
        for sx, ang in ((610, -70), (150, -110)):
            a = math.radians(ang)
            ux, uy = math.cos(a), math.sin(a)
            nx, ny = -uy, ux
            b = (sx, 900)
            line(d, [b, (b[0] + ux * 90, b[1] + uy * 90)], dark, 18)
            g = (b[0] + ux * 90, b[1] + uy * 90)
            tip = (b[0] + ux * 330, b[1] + uy * 330)
            d.polygon(P([(g[0] + nx * 16, g[1] + ny * 16), tip, (g[0] - nx * 16, g[1] - ny * 16)]), fill=steel)
            line(d, [g, tip], glow, 3)
    elif w == "dagger":
        a = math.radians(-72)
        ux, uy = math.cos(a), math.sin(a)
        nx, ny = -uy, ux
        b = (600, 930)
        g = (b[0] + ux * 90, b[1] + uy * 90)
        line(d, [b, g], dark, 18)
        tip = (b[0] + ux * 330, b[1] + uy * 330)
        d.polygon(P([(g[0] + nx * 18, g[1] + ny * 18), tip, (g[0] - nx * 18, g[1] - ny * 18)]), fill=steel)
    cv.put(lay)


def _glow_dot(cv, x, y, r, col):
    lay = cv.layer()
    ellipse(ImageDraw.Draw(lay), x, y, r, r, col[:3] + (160,))
    return lay


def draw_gauntlets(cv, p):
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    glow = hexc(p["glow"])
    metal = hexc(p.get("gauntlet", "#4B5563"))
    for x, y, flip in ((170, 820, -1), (600, 840, 1)):
        poly(d, [(x - 95, y + 140), (x - 90, y - 40), (x - 40, y - 95), (x + 50, y - 95), (x + 95, y - 40), (x + 92, y + 140)], metal)
        for k in range(4):
            kx = x - 66 + k * 44
            ellipse(d, kx, y - 70, 22, 18, shade(metal, 0.25))
        line(d, [(x - 80, y + 10), (x + 80, y + 10)], glow, 6)
    cv.put(lay)


def hair_masks(p):
    style = p["hair"]
    long_ = p.get("hair_len", "short")
    back = mask_of(lambda d: None)
    d = ImageDraw.Draw(back)
    # the skull's hair cap
    ellipse(d, CX, 372, 140 if style != "buzz" else 116, 150 if style != "buzz" else 128, 255)
    if style == "spiky":
        for k in range(9):
            a = math.radians(-170 + k * 20)
            r = 150
            bx, by = CX + math.cos(a) * 110, 360 + math.sin(a) * 120
            strand(d, (bx, by), (CX + math.cos(a) * (r + 70), 350 + math.sin(a) * (r + 60)), 34, 10, 255)
    if style == "curly":
        for k in range(14):
            a = math.radians(-180 + k * 13)
            ellipse(d, CX + math.cos(a) * 128, 360 + math.sin(a) * 130, 40, 40, 255)
    if style == "twintails":
        for s in (-1, 1):
            poly(d, [(CX + s * 120, 330), (CX + s * 210, 380), (CX + s * 250, 560), (CX + s * 230, 760), (CX + s * 190, 860), (CX + s * 160, 700), (CX + s * 150, 480), (CX + s * 110, 400)], 255)
            ellipse(d, CX + s * 128, 318, 26, 22, 255)
    if style == "ponytail":
        poly(d, [(CX + 60, 260), (CX + 170, 230), (CX + 260, 300), (CX + 270, 470), (CX + 240, 640), (CX + 200, 720), (CX + 200, 560), (CX + 180, 380), (CX + 120, 300)], 255)
    if style == "bun":
        ellipse(d, CX + 92, 300, 52, 48, 255)
    if long_ == "long":
        poly(d, [(CX - 132, 360), (CX - 160, 520), (CX - 175, 720), (CX - 150, 860), (CX + 150, 860), (CX + 175, 720), (CX + 160, 520), (CX + 132, 360)], 255)
    elif long_ == "medium":
        poly(d, [(CX - 135, 360), (CX - 150, 480), (CX - 140, 600), (CX - 80, 640), (CX + 80, 640), (CX + 140, 600), (CX + 150, 480), (CX + 135, 360)], 255)
    elif long_ == "bob":
        poly(d, [(CX - 138, 360), (CX - 150, 470), (CX - 140, 560), (CX - 110, 575), (CX + 110, 575), (CX + 140, 560), (CX + 150, 470), (CX + 138, 360)], 255)
    return back


def skull_arc(rx=132, ry=128, cy=372, a0=200, a1=340, n=24):
    return [(CX + math.cos(math.radians(a0 + (a1 - a0) * k / n)) * rx, cy + math.sin(math.radians(a0 + (a1 - a0) * k / n)) * ry) for k in range(n + 1)]


def fringe_tips(p):
    """The fringe's lower edge, right to left: alternating tips (low) and notches (high)."""
    style = p["hair"]
    rnd = random.Random(p["id"] + "f")
    xs = [CX + 128 - k * 256 / 12 for k in range(13)]
    pts = []
    for k, x in enumerate(xs):
        tip = k % 2 == 0
        if style in ("straight", "hime", "bob"):
            y = 404 if tip else 380
        elif style == "swept":  # long on the left of the face, short on the right
            t = k / 12
            y = (340 + 70 * t) if tip else (318 + 50 * t)
            x -= 14 if tip else 0
        elif style == "spiky":
            y = 398 + rnd.uniform(-8, 10) if tip else 340
        elif style in ("messy", "curly"):
            y = 384 + rnd.uniform(-10, 26) if tip else 350 + rnd.uniform(-8, 8)
        elif style in ("ponytail", "bun", "twintails"):  # parted in the middle, curtains to the sides
            c = abs(k - 6) / 6
            y = (330 + 70 * c) if tip else (312 + 50 * c)
            if k == 6:
                y = 300
        elif style == "slick":
            y = 300 + abs(k - 6) * 4 if tip else 296 + abs(k - 6) * 4
        else:
            y = 390 if tip else 360
        pts.append((x, y))
    return pts


def fringe_mask(p):
    style = p["hair"]
    m = mask_of(lambda d: None)
    d = ImageDraw.Draw(m)
    if style == "buzz":
        arc = skull_arc(118, 124, 372, 196, 344)
        d.polygon(P(arc + [(CX + 112, 370), (CX + 60, 318), (CX, 308), (CX - 60, 318), (CX - 112, 370)]), fill=255)
        return m
    arc = skull_arc(134, 132, 372, 190, 350)
    edge = [(CX + 132, 430)] + fringe_tips(p) + [(CX - 132, 430)]
    d.polygon(P(arc + edge), fill=255)
    if p.get("side_locks", True) and style not in ("slick",):
        low = 510 if p.get("hair_len") in ("long", "medium", "bob") else 460
        for s in (-1, 1):
            d.polygon(P(catmull([(CX + s * 132, 360), (CX + s * 136, 420), (CX + s * 124, low), (CX + s * 104, 420), (CX + s * 100, 380)], closed=True, n=8)), fill=255)
    return m


def eye(d, cx, cy, p, side):
    glow = hexc(p["eye"])
    w = p.get("eye_w", 34)
    h = p.get("eye_h", 22)
    tilt = p.get("eye_tilt", 4) * side
    lash = hexc(p.get("lash", "#1C1620"))
    # almond outline
    shape = [(cx - w, cy + tilt * 0.2), (cx - w * 0.5, cy - h), (cx + w * 0.4, cy - h * 1.05), (cx + w, cy - tilt), (cx + w * 0.4, cy + h * 0.75), (cx - w * 0.5, cy + h * 0.7)]
    if side < 0:
        shape = [(2 * cx - x, y) for x, y in shape]
    m = mask_of(lambda dd: poly(dd, shape, 255))
    return shape, m, glow, lash, w, h


def draw_face(cv, p):
    skin = hexc(p["skin"])
    sh = shade(skin, -0.22)
    face = mask_of(lambda d: poly(d, face_points(p), 255))
    # ears
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    for s in (-1, 1):
        ellipse(d, CX + s * (p.get("face_w", 104) + 4), 448, 18, 32, skin)
        ellipse(d, CX + s * (p.get("face_w", 104) + 6), 450, 8, 16, sh)
    cv.put(lay)
    lay = cv.layer()
    ImageDraw.Draw(lay).rectangle([0, 0, W * SS, H * SS], fill=skin)
    cv.put(lay, mask=face)
    # soft shading: under the hair and along the jaw
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    ellipse(d, CX, 330, 150, 70, sh[:3] + (150,))
    for s in (-1, 1):
        ellipse(d, CX + s * 118, 470, 40, 110, sh[:3] + (120,))
    cv.put(lay, mask=face, blur=14)
    if p.get("blush"):
        lay = cv.layer()
        d = ImageDraw.Draw(lay)
        for s in (-1, 1):
            ellipse(d, CX + s * 62, 488, 26, 12, (255, 120, 130, 110))
        cv.put(lay, mask=face, blur=6)
    if p.get("freckles"):
        lay = cv.layer()
        d = ImageDraw.Draw(lay)
        rnd = random.Random(p["id"])
        for s in (-1, 1):
            for _ in range(9):
                ellipse(d, CX + s * rnd.uniform(36, 80), rnd.uniform(470, 500), 2.4, 2.4, shade(skin, -0.4))
        cv.put(lay)
    # eyes
    for s in (-1, 1):
        ex, ey = CX + s * 50, EYE_Y
        shape, m, iris, lash, w, h = eye(None, ex, ey, p, s)
        lay = cv.layer()
        d = ImageDraw.Draw(lay)
        d.rectangle([0, 0, W * SS, H * SS], fill=(250, 248, 246, 255))
        ix = ex - s * 2
        ellipse(d, ix, ey + 2, w * 0.66, h * 1.35, shade(iris, -0.45))
        ellipse(d, ix, ey + 6, w * 0.56, h * 1.1, iris)
        ellipse(d, ix, ey + 14, w * 0.4, h * 0.55, shade(iris, 0.4))
        ellipse(d, ix, ey + 1, w * 0.22, h * 0.5, (20, 14, 22, 255))
        ellipse(d, ix + w * 0.18, ey - h * 0.35, w * 0.14, w * 0.14, (255, 255, 255, 255))
        ellipse(d, ix - w * 0.16, ey + h * 0.45, w * 0.07, w * 0.07, (255, 255, 255, 230))
        # lid shadow
        ellipse(d, ex, ey - h * 1.2, w * 1.2, h * 0.7, shade(skin, -0.35)[:3] + (120,))
        cv.put(lay, mask=m)
        lay = cv.layer()
        d = ImageDraw.Draw(lay)
        top = [shape[0], shape[1], shape[2], shape[3]]
        line(d, top, lash, 7 if not p.get("soft_lash") else 5, smooth=True)
        outer = shape[3]
        line(d, [outer, (outer[0] + s * 12, outer[1] - 6)], lash, 5)
        line(d, [shape[4], shape[5]] if s > 0 else [shape[5], shape[4]], lash[:3] + (150,), 2.2, smooth=False)
        # brow
        bt = p.get("brow", 0)  # positive = stern
        bw = p.get("brow_w", 5)
        line(d, [(ex - s * 36, ey - 46 + bt * 0.5), (ex + s * 4, ey - 56), (ex + s * 40, ey - 50 - bt)], hexc(p["hair_c"]) if not p.get("brow_c") else hexc(p["brow_c"]), bw, smooth=True)
        cv.put(lay)
    # nose and mouth
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    line(d, [(CX + 4, 470), (CX + 8, 500), (CX + 1, 504)], shade(skin, -0.32), 2.6, smooth=True)
    m = p.get("mouth", "calm")
    mc = shade(skin, -0.5)
    if m == "smile":
        line(d, [(CX - 24, 528), (CX, 538), (CX + 24, 528)], mc, 3.2, smooth=True)
    elif m == "grin":
        poly(d, [(CX - 28, 524), (CX + 28, 524), (CX + 16, 542), (CX - 16, 542)], (250, 250, 250, 255))
        line(d, [(CX - 30, 522), (CX, 528), (CX + 30, 522)], mc, 3, smooth=True)
        line(d, [(CX - 17, 543), (CX + 17, 543)], mc, 2.4)
    elif m == "smirk":
        line(d, [(CX - 20, 532), (CX + 4, 533), (CX + 24, 524)], mc, 3, smooth=True)
    elif m == "open":
        ellipse(d, CX, 532, 16, 12, shade(mc, -0.2))
        ellipse(d, CX, 538, 10, 5, (210, 90, 100, 255))
    elif m == "stern":
        line(d, [(CX - 20, 532), (CX + 20, 532)], mc, 3)
    else:
        line(d, [(CX - 16, 530), (CX, 533), (CX + 16, 530)], mc, 2.6, smooth=True)
    if p.get("stubble"):
        stub = cv.layer()
        sd = ImageDraw.Draw(stub)
        poly(sd, [(CX - 96, 470), (CX - 60, 545), (CX, 566), (CX + 60, 545), (CX + 96, 470), (CX + 60, 520), (CX, 548), (CX - 60, 520)], shade(hexc(p["hair_c"]), 0.0)[:3] + (110,))
        cv.put(stub, mask=face, blur=3)
    if p.get("scar"):
        line(d, [(CX + 58, 400), (CX + 80, 470)], shade(skin, -0.35), 3)
    if p.get("smudge"):
        ellipse(d, CX - 66, 506, 22, 9, (40, 34, 30, 110))
    cv.put(lay)
    return face


def draw_body(cv, p):
    skin = hexc(p["skin"])
    coat = hexc(p["coat"])
    inner = hexc(p.get("inner", "#E5E7EB"))
    trim = hexc(p.get("trim", p["glow"]))
    # neck
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    poly(d, [(CX - 44, 520), (CX + 44, 520), (CX + 50, 650), (CX - 50, 650)], skin, smooth=False)
    cv.put(lay)
    lay = cv.layer()
    ellipse(ImageDraw.Draw(lay), CX, 568, 70, 34, shade(skin, -0.35)[:3] + (200,))
    neck = mask_of(lambda d: poly(d, [(CX - 44, 520), (CX + 44, 520), (CX + 50, 650), (CX - 50, 650)], 255, smooth=False))
    cv.put(lay, mask=neck, blur=8)
    body = mask_of(lambda d: poly(d, body_points(p), 255))
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    d.rectangle([0, 0, W * SS, H * SS], fill=coat)
    # inner shirt V
    v = p.get("collar", "v")
    if v == "v":
        poly(d, [(CX - 70, 600), (CX + 70, 600), (CX + 20, 800), (CX - 20, 800)], inner, smooth=False)
    elif v == "high":
        poly(d, [(CX - 62, 560), (CX + 62, 560), (CX + 72, 660), (CX - 72, 660)], inner, smooth=False)
    elif v == "hood":
        poly(d, [(CX - 70, 600), (CX + 70, 600), (CX + 30, 720), (CX - 30, 720)], inner, smooth=False)
    # lapels / trim
    line(d, [(CX - 70, 600), (CX - 18, 820)], trim, 7)
    line(d, [(CX + 70, 600), (CX + 18, 820)], trim, 7)
    if p.get("stripes"):
        for y in (800, 860):
            line(d, [(CX - 330, y), (CX - 120, y)], (230, 230, 200, 255), 14)
            line(d, [(CX + 120, y), (CX + 330, y)], (230, 230, 200, 255), 14)
    cv.put(lay, mask=body)
    # shading: darker toward the sides
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    ellipse(d, CX - 340, 860, 150, 320, shade(coat, -0.45)[:3] + (220,))
    ellipse(d, CX + 340, 860, 150, 320, shade(coat, -0.45)[:3] + (220,))
    ellipse(d, CX, 600, 150, 50, (0, 0, 0, 120))
    cv.put(lay, mask=body, blur=30)
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    for s in (-1, 1):
        line(d, [(CX + s * 140, 660), (CX + s * (p.get("shoulders", 232) + 30), 720)], shade(coat, 0.25), 6, smooth=False)
    cv.put(lay, mask=body, blur=3)
    acc = p.get("neck")
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    if acc == "scarf":
        sc = hexc(p.get("scarf_c", "#60A5FA"))
        poly(d, [(CX - 110, 580), (CX + 110, 580), (CX + 120, 650), (CX - 120, 650)], sc)
        poly(d, [(CX + 40, 630), (CX + 100, 640), (CX + 90, 780), (CX + 50, 770)], shade(sc, -0.15))
    elif acc == "mask":
        mc = hexc(p.get("scarf_c", "#1F1B2E"))
        poly(d, [(CX - 112, 470), (CX + 112, 470), (CX + 120, 600), (CX + 80, 650), (CX - 80, 650), (CX - 120, 600)], mc)
        line(d, [(CX - 104, 520), (CX + 104, 520)], shade(mc, 0.15), 3)
    elif acc == "fur":
        for k in range(22):
            a = k / 21
            ellipse(d, CX - 190 + a * 380, 630 + math.sin(a * math.pi) * -14 + (k % 2) * 6, 26, 20, (232, 238, 244, 255) if k % 3 else (205, 214, 226, 255))
    elif acc == "goggles":
        line(d, [(CX - 90, 612), (CX + 90, 612)], (40, 40, 40, 255), 10)
        for s in (-1, 1):
            ellipse(d, CX + s * 46, 612, 32, 24, (60, 60, 60, 255))
            ellipse(d, CX + s * 46, 612, 22, 16, hexc(p["glow"])[:3] + (220,))
    elif acc == "pendant":
        line(d, [(CX - 50, 590), (CX, 660), (CX + 50, 590)], (210, 190, 140, 255), 3, smooth=True)
        ellipse(d, CX, 668, 12, 12, hexc(p["glow"]))
    cv.put(lay)
    if p.get("pin"):
        lay = cv.layer()
        d = ImageDraw.Draw(lay)
        x, y = CX - 120, 720
        pts = []
        for k in range(10):
            r = 22 if k % 2 == 0 else 9
            a = -math.pi / 2 + k * math.pi / 5
            pts.append((x + math.cos(a) * r, y + math.sin(a) * r))
        d.polygon(P(pts), fill=hexc("#FDE68A"))
        cv.put(lay)
    return body


def draw_hair(cv, p, mask, front=False):
    hc = hexc(p["hair_c"])
    lay = cv.layer()
    ImageDraw.Draw(lay).rectangle([0, 0, W * SS, H * SS], fill=hc if front else shade(hc, -0.18))
    cv.put(lay, mask=mask)
    if not front:
        return
    # strand lines rising from each notch, a shadow toward the lower edge, a ring of light on the crown
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    tips = fringe_tips(p) if p["hair"] != "buzz" else []
    for k, (x, y) in enumerate(tips):
        if k % 2 == 1:
            line(d, [(x, y), (x + (x - CX) * 0.1, y - 55)], shade(hc, -0.35)[:3] + (130,), 3)
    cv.put(lay, mask=mask, blur=1.2)
    lay = cv.layer()
    ellipse(ImageDraw.Draw(lay), CX, 420, 190, 50, shade(hc, -0.35)[:3] + (150,))
    cv.put(lay, mask=mask, blur=10)
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    hl = p.get("hair_hl", None)
    hlc = hexc(hl) if hl else shade(hc, 0.45)
    line(d, [(CX - 100, 312), (CX - 40, 290), (CX + 20, 286), (CX + 80, 296), (CX + 108, 312)], hlc[:3] + (170,), 12, smooth=True)
    cv.put(lay, mask=mask, blur=3)


def draw_headwear(cv, p):
    hw = p.get("head")
    if not hw:
        return
    lay = cv.layer()
    d = ImageDraw.Draw(lay)
    glow = hexc(p["glow"])
    if hw == "headband":
        c = hexc(p.get("head_c", "#B91C1C"))
        poly(d, [(CX - 132, 330), (CX - 60, 304), (CX + 60, 304), (CX + 132, 330), (CX + 128, 352), (CX + 60, 328), (CX - 60, 328), (CX - 128, 352)], c)
        poly(d, [(CX + 120, 334), (CX + 200, 380), (CX + 190, 410), (CX + 120, 356)], shade(c, -0.15))
    elif hw == "beanie":
        c = hexc(p.get("head_c", "#7DD3FC"))
        poly(d, [(CX - 140, 350), (CX - 130, 270), (CX - 60, 214), (CX + 60, 214), (CX + 130, 270), (CX + 140, 350)], c)
        poly(d, [(CX - 146, 330), (CX + 146, 330), (CX + 146, 368), (CX - 146, 368)], shade(c, -0.12), smooth=False)
        ellipse(d, CX, 206, 28, 26, (245, 245, 250, 255))
    elif hw == "goggles":
        line(d, [(CX - 136, 318), (CX + 136, 318)], (40, 40, 44, 255), 12)
        for s in (-1, 1):
            ellipse(d, CX + s * 52, 300, 40, 30, (70, 70, 76, 255))
            ellipse(d, CX + s * 52, 300, 30, 21, glow[:3] + (230,))
            ellipse(d, CX + s * 60, 293, 8, 6, (255, 255, 255, 200))
    elif hw == "circlet":
        line(d, [(CX - 124, 330), (CX, 300), (CX + 124, 330)], hexc("#E5C07B"), 6, smooth=True)
        d.polygon(P([(CX - 20, 302), (CX, 250), (CX + 20, 302)]), fill=glow)
        d.polygon(P([(CX - 64, 314), (CX - 50, 278), (CX - 36, 312)]), fill=glow)
        d.polygon(P([(CX + 36, 312), (CX + 50, 278), (CX + 64, 314)]), fill=glow)
    elif hw == "headphones":
        c = hexc(p.get("head_c", "#E9D5FF"))
        line(d, [(CX - 140, 430), (CX - 150, 300), (CX, 220), (CX + 150, 300), (CX + 140, 430)], c, 16, smooth=True)
        for s in (-1, 1):
            poly(d, [(CX + s * 118, 400), (CX + s * 160, 396), (CX + s * 166, 470), (CX + s * 120, 474)], c)
            ellipse(d, CX + s * 142, 436, 12, 20, glow)
    elif hw == "ribbon":
        c = hexc(p.get("head_c", "#DC2626"))
        x, y = CX + 150, 262
        d.polygon(P([(x, y), (x + 60, y - 40), (x + 66, y + 30)]), fill=c)
        d.polygon(P([(x, y), (x - 50, y - 46), (x - 60, y + 20)]), fill=c)
        ellipse(d, x, y, 14, 14, shade(c, -0.2))
        line(d, [(x + 4, y + 10), (x + 30, y + 120)], c, 10)
    elif hw == "bandana":
        c = hexc(p.get("head_c", "#9F1239"))
        poly(d, [(CX - 134, 340), (CX - 120, 270), (CX, 236), (CX + 120, 270), (CX + 134, 340), (CX + 60, 314), (CX - 60, 314)], c)
        poly(d, [(CX - 130, 330), (CX - 196, 360), (CX - 180, 392), (CX - 120, 352)], shade(c, -0.15))
    elif hw == "earpiece":
        ellipse(d, CX - 114, 452, 16, 22, (40, 44, 52, 255))
        line(d, [(CX - 108, 470), (CX - 60, 520)], (40, 44, 52, 255), 4)
        ellipse(d, CX - 58, 522, 6, 6, glow)
    elif hw == "glasses":
        for s in (-1, 1):
            d.ellipse([(CX + s * 50 - 42) * SS, (EYE_Y - 30) * SS, (CX + s * 50 + 42) * SS, (EYE_Y + 32) * SS], outline=(70, 60, 60, 255), width=4 * SS)
        line(d, [(CX - 8, EYE_Y - 4), (CX + 8, EYE_Y - 4)], (70, 60, 60, 255), 4)
    elif hw == "hood":
        c = hexc(p.get("head_c", p["coat"]))
        poly(d, [(CX - 178, 560), (CX - 186, 360), (CX - 120, 230), (CX, 196), (CX + 120, 230), (CX + 186, 360), (CX + 178, 560), (CX + 150, 400), (CX + 110, 300), (CX, 270), (CX - 110, 300), (CX - 150, 400)], c)
    cv.put(lay)


def rim_light(cv, sil, glow):
    # outer glow behind the figure and a thin rim of light on its edge
    g = Image.new("RGBA", cv.img.size, glow[:3] + (0,))
    a = sil.filter(ImageFilter.GaussianBlur(22 * SS)).point(lambda v: int(v * 0.85))
    g.putalpha(a)
    shifted = ImageChops.offset(sil, -5 * SS, 4 * SS)
    edge = ImageChops.subtract(sil, shifted)
    r = Image.new("RGBA", cv.img.size, shade(glow, 0.35)[:3] + (0,))
    r.putalpha(edge.filter(ImageFilter.GaussianBlur(2 * SS)))
    return g, r


def render(p):
    cv = Canvas()
    draw_background(cv, p)
    # figure on its own canvas so it can get a rim light
    fig = Canvas()
    if p["weapon"] not in ("gauntlets",):
        draw_weapon(fig, p)
    back = hair_masks(p)
    draw_hair(fig, p, back, front=False)
    body = draw_body(fig, p)
    if p.get("head") == "hood":
        draw_headwear(fig, p)
    face = draw_face(fig, p)
    front = fringe_mask(p)
    if p.get("head") == "beanie":
        draw_hair(fig, p, front, front=True)
        draw_headwear(fig, p)
    else:
        draw_hair(fig, p, front, front=True)
        if p.get("head") != "hood":
            draw_headwear(fig, p)
    if p.get("neck") == "mask":
        pass
    if p["weapon"] == "gauntlets":
        draw_gauntlets(fig, p)
    sil = fig.img.getchannel("A")
    glow = hexc(p["glow"])
    g, r = rim_light(fig, sil, glow)
    cv.put(g)
    cv.img = Image.alpha_composite(cv.img, fig.img)
    cv.put(r)
    # vignette
    vig = cv.layer()
    d = ImageDraw.Draw(vig)
    for k in range(30):
        t = k / 29
        d.rectangle([k * 6 * SS, k * 6 * SS, (W - k * 6) * SS, (H - k * 6) * SS], outline=(0, 0, 0, int(140 * (1 - t) ** 2)), width=6 * SS)
    cv.put(vig, blur=6)
    img = cv.img.resize((W, H), Image.LANCZOS)
    # rounded corners like the painted cut-ins
    cm = Image.new("L", (W, H), 0)
    ImageDraw.Draw(cm).rounded_rectangle([0, 0, W - 1, H - 1], radius=10, fill=255)
    img.putalpha(ImageChops.multiply(img.getchannel("A"), cm))
    return img


def round_icon(cut):
    S = 256
    # head and shoulders: a square around the face
    box = (CX - 245, 205, CX + 245, 695)
    crop = cut.crop(box).resize((S * 2, S * 2), Image.LANCZOS)
    m = Image.new("L", (S * 2, S * 2), 0)
    ImageDraw.Draw(m).ellipse([2, 2, S * 2 - 3, S * 2 - 3], fill=255)
    crop.putalpha(ImageChops.multiply(crop.getchannel("A"), m))
    return crop.resize((S, S), Image.LANCZOS)


def painted_ids():
    """Hunters with painted portraits (tools/art/painted.txt). Their drawings are never written over the paintings."""
    path = os.path.join(os.path.dirname(__file__), "..", "art", "painted.txt")
    if not os.path.exists(path):
        return []
    return [l.strip() for l in open(path, encoding="utf-8") if l.strip() and not l.startswith("#")]


def main(ids):
    os.makedirs(OUT, exist_ok=True)
    painted = painted_ids()
    for p in PERSONAS:
        if ids and p["id"] not in ids:
            continue
        if p["id"] in painted:
            print("skip", p["id"], "(painted portrait)")
            continue
        cut = render(p)
        cut.save(os.path.join(OUT, p["id"] + "-cutin.png"), optimize=True)
        round_icon(cut).save(os.path.join(OUT, p["id"] + "-round.png"), optimize=True)
        print("wrote", p["id"])


if __name__ == "__main__":
    main(sys.argv[1:])
