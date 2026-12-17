"""UI polish mockups for Ranksurge (plans/2026-12-17-ui-polish.md).

Draws phone screens at the game's 1080x1920 reference size with Pillow, using the game's own
fonts (Resources/Fonts) and icons (Resources/Art/Icons, Items). Usage:
    python3 tools/ui/mock_polish.py <repo> <captures dir> <out dir>
The captures dir holds the current-build shots from the captures branch (pr-159/119-tutorial,
pr-159/119-screens-ui, pr-159/119-battle-video), named as in the code below.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

REPO, CAPS, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
RES = os.path.join(REPO, "unity/Assets/Resources")
W, H = 1080, 1920

NAVY = (13, 15, 28)
GLASS = (22, 26, 44, 170)
EDGE = (255, 255, 255, 70)
GOLD = (242, 200, 107)
GOLD_L = (255, 231, 170)
GOLD_D = (214, 150, 52)
INK = (42, 26, 5)
TEXT = (238, 240, 248)
DIM = (184, 190, 210)
RED = (255, 72, 92)
RARITY = {"Legendary": (255, 190, 60), "Epic": (179, 107, 255), "Rare": (79, 163, 255), "Uncommon": (110, 231, 183)}


def font(name, size):
    return ImageFont.truetype(os.path.join(RES, "Fonts", name), size)


def bold(size):
    return font("NunitoSans-ExtraBold.ttf", size)


def semi(size):
    return font("NunitoSans-SemiBold.ttf", size)


def icon(name, size, tint=None):
    p = os.path.join(RES, "Art/Icons", name + ".png")
    im = Image.open(p).convert("RGBA").resize((size, size), Image.LANCZOS)
    if tint:
        a = im.split()[3]
        im = Image.new("RGBA", im.size, tint + (255,))
        im.putalpha(a)
    return im


def item(name, size):
    return Image.open(os.path.join(RES, "Art/Items", name + ".png")).convert("RGBA").resize((size, size), Image.LANCZOS)


def round_img(path, size):
    im = Image.open(path).convert("RGBA")
    im = ImageOps.fit(im, (size, size), Image.LANCZOS)
    m = Image.new("L", (size * 4, size * 4), 0)
    ImageDraw.Draw(m).ellipse((0, 0, size * 4 - 1, size * 4 - 1), fill=255)
    im.putalpha(m.resize((size, size), Image.LANCZOS))
    return im


class Canvas:
    def __init__(self, bg):
        self.im = bg.convert("RGBA")

    def layer(self):
        return Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def comp(self, lay):
        self.im = Image.alpha_composite(self.im, lay)

    def shadow(self, box, r, blur=18, alpha=150, dy=8):
        lay = self.layer()
        x0, y0, x1, y1 = box
        ImageDraw.Draw(lay).rounded_rectangle((x0, y0 + dy, x1, y1 + dy), r, fill=(0, 0, 0, alpha))
        self.comp(lay.filter(ImageFilter.GaussianBlur(blur)))

    def glass(self, box, r=28, fill=GLASS, edge=EDGE, shadow=True, width=2):
        if shadow:
            self.shadow(box, r)
        # frosted: blur what is behind the panel
        x0, y0, x1, y1 = [int(v) for v in box]
        crop = self.im.crop((x0, y0, x1, y1)).filter(ImageFilter.GaussianBlur(14))
        m = Image.new("L", crop.size, 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, crop.size[0] - 1, crop.size[1] - 1), r, fill=255)
        self.im.paste(crop, (x0, y0), m)
        lay = self.layer()
        d = ImageDraw.Draw(lay)
        d.rounded_rectangle(box, r, fill=fill, outline=edge, width=width)
        self.comp(lay)

    def gold_button(self, box, r=None):
        x0, y0, x1, y1 = box
        r = r if r is not None else (y1 - y0) // 2
        self.shadow(box, r, blur=22, alpha=170, dy=10)
        h = int(y1 - y0)
        grad = Image.new("RGBA", (int(x1 - x0), h))
        gd = ImageDraw.Draw(grad)
        for y in range(h):
            t = y / max(1, h - 1)
            c = tuple(int(GOLD_L[i] * (1 - t) + GOLD_D[i] * t) for i in range(3))
            gd.line((0, y, grad.size[0], y), fill=c + (255,))
        m = Image.new("L", grad.size, 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, grad.size[0] - 1, h - 1), r, fill=255)
        lay = self.layer()
        lay.paste(grad, (int(x0), int(y0)), m)
        d = ImageDraw.Draw(lay)
        d.rounded_rectangle(box, r, outline=(255, 245, 210, 255), width=3)
        self.comp(lay)
        # top shine, on its own layer so it blends instead of replacing pixels
        lay = self.layer()
        ImageDraw.Draw(lay).rounded_rectangle((x0 + 12, y0 + 6, x1 - 12, y0 + h * 0.42), min(r, h * 0.2), fill=(255, 255, 255, 45))
        self.comp(lay)

    def text(self, xy, s, f, fill=TEXT, anchor="la", stroke=0, stroke_fill=(0, 0, 0)):
        lay = self.layer()
        ImageDraw.Draw(lay).text(xy, s, font=f, fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=stroke_fill)
        self.comp(lay)

    def paste(self, im, xy):
        lay = self.layer()
        lay.paste(im, (int(xy[0]), int(xy[1])), im)
        self.comp(lay)

    def dot(self, cx, cy, r=16, n=None):
        lay = self.layer()
        d = ImageDraw.Draw(lay)
        if n is None:
            d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=RED + (255,), outline=(255, 255, 255, 255), width=3)
        else:
            s = str(n)
            w = max(2 * r, 22 * len(s) + 20)
            d.rounded_rectangle((cx - w / 2, cy - r - 4, cx + w / 2, cy + r + 4), r + 4, fill=RED + (255,), outline=(255, 255, 255, 255), width=3)
            d.text((cx, cy), s, font=bold(28), fill=(255, 255, 255), anchor="mm")
        self.comp(lay)

    def dim(self, top, bottom, alpha=170, height=360):
        """Gradient scrims at the top and bottom so HUD text reads over a busy 3D scene."""
        lay = self.layer()
        d = ImageDraw.Draw(lay)
        for y in range(height):
            a = int(alpha * (1 - y / height) ** 1.6)
            if top:
                d.line((0, y, W, y), fill=(5, 6, 14, a))
            if bottom:
                d.line((0, H - 1 - y, W, H - 1 - y), fill=(5, 6, 14, a))
        self.comp(lay)

    def save(self, name):
        self.im.convert("RGB").save(os.path.join(OUT, name), quality=90)
        return self.im


def bg_from(path, darken=0.0):
    im = Image.open(path).convert("RGB")
    im = ImageOps.fit(im, (W, H), Image.LANCZOS)
    if darken:
        im = Image.blend(im, Image.new("RGB", im.size, (0, 0, 0)), darken)
    return im


# ---------------------------------------------------------------- shared HUD pieces

def player_card(c, x=24, y=54):
    c.glass((x, y, x + 400, y + 128), r=64)
    c.paste(round_img(os.path.join(RES, "Art/kai-round.png"), 112), (x + 8, y + 8))
    # rank badge on the portrait
    lay = c.layer()
    d = ImageDraw.Draw(lay)
    d.ellipse((x + 82, y + 76, x + 128, y + 122), fill=(110, 231, 183, 255), outline=(255, 255, 255, 255), width=3)
    c.comp(lay)
    c.text((x + 105, y + 99), "D", bold(30), fill=(10, 40, 30), anchor="mm")
    c.text((x + 140, y + 22), "Kai", bold(40))
    c.text((x + 140, y + 74), "Lv 12  ·  Power 1,960", semi(28), fill=DIM)


def currency_row(c, y=72, items=(("cur-energy", "102/102"), ("cur-gold", "85"), ("cur-crystals", "1,286")), right=W - 24):
    widths = [236, 196, 236][: len(items)] if len(items) == 3 else [196, 236]
    x = right
    for (ic, val), w in reversed(list(zip(items, widths))):
        x0 = x - w
        c.glass((x0, y, x, y + 76), r=38, shadow=False)
        c.paste(icon(ic, 56), (x0 + 8, y + 10))
        c.text((x0 + 70, y + 38), val, bold(32), anchor="lm")
        # + top-up button
        lay = c.layer()
        ImageDraw.Draw(lay).ellipse((x - 54, y + 14, x - 6, y + 62), fill=GOLD + (255,))
        c.comp(lay)
        c.text((x - 30, y + 37), "+", bold(40), fill=INK, anchor="mm")
        x = x0 - 12


def bottom_nav(c, current="Home", badges=None):
    badges = badges or {}
    top = H - 190
    lay = c.layer()
    d = ImageDraw.Draw(lay)
    for y in range(190):
        d.line((0, top + y, W, top + y), fill=(8, 10, 20, min(245, 150 + y)))
    d.line((0, top, W, top), fill=(255, 255, 255, 50), width=2)
    c.comp(lay)
    tabs = [("Home", "nav-home"), ("Hunters", "nav-hunters"), ("Recruit", "nav-recruit"), ("Map", "nav-map"), ("Missions", "nav-missions")]
    step = W / 5
    for i, (name, ic) in enumerate(tabs):
        cx = step * i + step / 2
        if name == "Recruit":
            # raised centre tab
            r = 92
            cy = top + 10
            c.shadow((cx - r, cy - r, cx + r, cy + r), r, blur=20, alpha=180)
            lay = c.layer()
            d = ImageDraw.Draw(lay)
            d.ellipse((cx - r - 14, cy - r - 14, cx + r + 14, cy + r + 14), fill=(242, 200, 107, 60))
            d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(40, 30, 70, 255), outline=GOLD + (255,), width=5)
            c.comp(lay)
            c.paste(icon(ic, 104, GOLD_L), (cx - 52, cy - 60))
            c.text((cx, top + 148), name, bold(30), fill=GOLD_L, anchor="mm")
        else:
            sel = name == current
            if sel:
                lay = c.layer()
                ImageDraw.Draw(lay).rounded_rectangle((cx - 86, top + 18, cx + 86, top + 120), 40, fill=(242, 200, 107, 60), outline=GOLD + (200,), width=2)
                c.comp(lay)
            c.paste(icon(ic, 84, GOLD if sel else (200, 206, 226)), (cx - 42, top + 26))
            c.text((cx, top + 148), name, bold(30), fill=GOLD if sel else (200, 206, 226), anchor="mm")
        if name in badges:
            c.dot(cx + (60 if name != "Recruit" else 70), top + (34 if name != "Recruit" else -60), 16, badges[name])


def round_button(c, cx, cy, ic, label, r=62, dot=False, gold=False):
    c.glass((cx - r, cy - r, cx + r, cy + r), r=r)
    c.paste(icon(ic, int(r * 1.15), GOLD_L if gold else TEXT), (cx - r * 0.575, cy - r * 0.575))
    c.text((cx, cy + r + 24), label, bold(28), anchor="mm", stroke=4, stroke_fill=(5, 6, 14))
    if dot:
        c.dot(cx + r * 0.72, cy - r * 0.72, 15)


def plate(c, cx, cy, ic, label, dot=None):
    """Building name plate: icon disc + one-line bold label, the whole thing one tap target."""
    f = bold(34)
    tw = f.getlength(label)
    w = tw + 120
    x0, y0 = cx - w / 2, cy - 40
    c.glass((x0, y0, x0 + w, y0 + 80), r=40)
    lay = c.layer()
    ImageDraw.Draw(lay).ellipse((x0 + 6, y0 + 6, x0 + 74, y0 + 74), fill=(242, 200, 107, 255))
    c.comp(lay)
    c.paste(icon(ic, 52, INK), (x0 + 14, y0 + 14))
    c.text((x0 + 88, cy), label, f, anchor="lm")
    # pointer down to the building
    lay = c.layer()
    ImageDraw.Draw(lay).polygon([(cx - 14, y0 + 80), (cx + 14, y0 + 80), (cx, y0 + 100)], fill=(22, 26, 44, 220))
    c.comp(lay)
    if dot is not None:
        c.dot(x0 + w - 6, y0 + 4, 16, dot if dot else None)


def back_title(c, title, y=60):
    c.glass((24, y, 124, y + 100), r=50)
    c.paste(icon("line-back", 60, TEXT), (44, y + 20))
    c.text((148, y + 50), title, bold(46), anchor="lm", stroke=3, stroke_fill=(5, 6, 14))


# ---------------------------------------------------------------- screens

def home_after():
    c = Canvas(bg_from(os.path.join(REPO, "plans/art/lantern-plaza/1-eye-level.jpg")))
    c.dim(True, True, alpha=200, height=420)
    player_card(c)
    currency_row(c, y=80, items=(("cur-gold", "85"), ("cur-crystals", "1,286")))
    # left column: time-limited and daily things, right column: menu
    round_button(c, 90, 330, "line-daily", "Daily", dot=True)
    round_button(c, 90, 510, "line-shop", "Shop")
    round_button(c, W - 90, 330, "line-settings", "Menu")
    # building plates (placed over the reference buildings)
    plate(c, 540, 470, "line-house", "Lantern House")
    plate(c, 250, 900, "line-gate", "Gatehouse", dot=0)
    plate(c, 840, 900, "line-board", "Notice Board", dot=4)
    plate(c, 300, 1110, "line-summon", "Summon")
    plate(c, 800, 1110, "line-hunters", "Barracks")
    # bottom row: quest chip on the left, Battle on the right (right thumb)
    yb = H - 190 - 130 - 170
    c.glass((24, yb + 22, 452, yb + 148), r=32)
    c.paste(icon("line-missions", 52, GOLD), (40, yb + 58))
    c.text((106, yb + 54), "Next goal", semi(26), fill=DIM)
    c.text((106, yb + 92), "Claim 4 rewards", bold(32))
    c.dot(436, yb + 26, 15)
    c.gold_button((476, yb, W - 24, yb + 170), r=44)
    c.paste(icon("line-play", 86, INK), (510, yb + 42))
    c.text((616, yb + 52), "BATTLE", bold(56), fill=INK)
    c.text((618, yb + 116), "Old Market 1-2  ·  4", semi(28), fill=(70, 45, 10))
    c.paste(icon("cur-energy", 34), (850, yb + 99))
    bottom_nav(c, "Home", {"Hunters": 8, "Missions": 4})
    return c.save("after-home.jpg")


def battle_after():
    c = Canvas(bg_from(os.path.join(CAPS, "battle-mid.jpg")))
    c.dim(True, True, alpha=190, height=380)
    # top: pause, stage, wave + turn order
    c.glass((24, 54, 124, 154), r=50)
    c.paste(icon("line-close", 56, TEXT), (46, 76))
    c.text((148, 80), "Old Market 1-1", bold(40), stroke=3, stroke_fill=(5, 6, 14))
    c.text((148, 128), "Lantern Row", semi(28), fill=DIM, stroke=3, stroke_fill=(5, 6, 14))
    order = ["sera", "monster-goblin", "kai", "monster-goblin", "mina", "doha", "monster-orc"]
    x = 30
    c.glass((20, 200, W - 20, 320), r=60, shadow=False)
    for i, k in enumerate(order):
        p = os.path.join(RES, "Art", (k if k.startswith("monster") else k) + "-round.png")
        s = 100 if i == 0 else 84
        y = 210 if i == 0 else 218
        im = round_img(p, s)
        lay = c.layer()
        col = (255, 72, 92) if k.startswith("monster") else (110, 200, 255)
        ImageDraw.Draw(lay).ellipse((x - 4, y - 4, x + s + 4, y + s + 4), outline=col + (255,), width=5 if i == 0 else 3)
        c.comp(lay)
        c.paste(im, (x, y))
        x += s + 26
    c.text((x + 10, 262), "Turn order", semi(26), fill=DIM, anchor="lm")
    # bottom left: auto + speed, in the left thumb's reach
    yb = H - 330
    for i, (lbl, on) in enumerate((("AUTO", True), ("2x", False))):
        cx, cy = 100 + i * 170, yb
        if on:
            c.gold_button((cx - 72, cy - 72, cx + 72, cy + 72))
            c.text((cx, cy), lbl, bold(36), fill=INK, anchor="mm")
        else:
            c.glass((cx - 72, cy - 72, cx + 72, cy + 72), r=72)
            c.text((cx, cy), lbl, bold(40), anchor="mm")
    # active hunter strip
    c.glass((24, H - 210, 560, H - 40), r=36)
    c.paste(round_img(os.path.join(RES, "Art/sera-round.png"), 130), (44, H - 190))
    c.text((196, H - 176), "Sera Vance", bold(38), fill=(110, 200, 255))
    c.text((196, H - 124), "HP", semi(24), fill=DIM)
    lay = c.layer()
    d = ImageDraw.Draw(lay)
    d.rounded_rectangle((240, H - 120, 530, H - 96), 12, fill=(255, 255, 255, 40))
    d.rounded_rectangle((240, H - 120, 470, H - 96), 12, fill=(74, 222, 128, 255))
    d.rounded_rectangle((240, H - 82, 530, H - 66), 8, fill=(255, 255, 255, 40))
    d.rounded_rectangle((240, H - 82, 530, H - 66), 8, fill=(245, 184, 61, 255))
    c.comp(lay)
    c.text((196, H - 86), "Ult", semi(24), fill=DIM)
    # skills: right thumb arc, ultimate biggest
    skills = [(700, H - 150, 76, "line-storm", "Flash", None), (724, H - 390, 76, "line-crit", "Arc Storm", 2), (928, H - 250, 112, "line-star", "Verdict", "ready")]
    for cx, cy, r, ic, lbl, cd in skills:
        if cd == "ready":
            lay = c.layer()
            ImageDraw.Draw(lay).ellipse((cx - r - 22, cy - r - 22, cx + r + 22, cy + r + 22), fill=(245, 184, 61, 90))
            c.comp(lay.filter(ImageFilter.GaussianBlur(10)))
            c.gold_button((cx - r, cy - r, cx + r, cy + r))
            c.paste(icon(ic, int(r * 1.2), INK), (cx - r * 0.6, cy - r * 0.62))
        else:
            c.glass((cx - r, cy - r, cx + r, cy + r), r=r)
            c.paste(icon(ic, int(r * 1.15), TEXT), (cx - r * 0.575, cy - r * 0.575))
            if cd:
                lay = c.layer()
                ImageDraw.Draw(lay).ellipse((cx - r, cy - r, cx + r, cy + r), fill=(0, 0, 0, 150))
                c.comp(lay)
                c.text((cx, cy), str(cd), bold(70), anchor="mm")
        c.text((cx, cy + r + 26), lbl, bold(28), anchor="mm", stroke=4, stroke_fill=(5, 6, 14))
    return c.save("after-battle.jpg")


def loot_after():
    bg = Image.new("RGB", (W, H), NAVY)
    c = Canvas(bg)
    # soft light behind the header
    lay = c.layer()
    ImageDraw.Draw(lay).ellipse((140, -260, 940, 520), fill=(242, 200, 107, 70))
    c.comp(lay.filter(ImageFilter.GaussianBlur(90)))
    c.text((W / 2, 150), "VICTORY", bold(110), fill=GOLD_L, anchor="mm", stroke=6, stroke_fill=(70, 40, 5))
    c.text((W / 2, 250), "Old Market 1-1 cleared  ·  3 stars", semi(34), fill=DIM, anchor="mm")
    for i in range(3):
        c.paste(icon("line-star", 72, GOLD), (W / 2 - 126 + i * 90, 290))
    # currencies row
    y = 420
    for i, (ic, v) in enumerate((("cur-gold", "+585"), ("cur-xp", "+240 XP"), ("cur-crystals", "+20"))):
        x0 = 60 + i * 330
        c.glass((x0, y, x0 + 300, y + 96), r=48, shadow=False)
        c.paste(icon(ic, 64), (x0 + 16, y + 16))
        c.text((x0 + 96, y + 48), v, bold(36), anchor="lm")
    c.text((60, 580), "Loot  ·  9 items", bold(40))
    c.text((W - 60, 588), "Tap one for details", semi(28), fill=DIM, anchor="ra")
    loot = [("chain-blade", "Legendary", 20, True), ("rift-amulet", "Epic", 35, True), ("katana", "Epic", 26, False), ("mana-ring", "Rare", 38, True),
            ("hunter-coat", "Rare", 29, False), ("shade-cloak", "Rare", 32, False), ("echo-earring", "Uncommon", 41, False), ("gauntlets", "Uncommon", 23, False),
            ("guild-sigil", "Uncommon", 44, False)]
    size, gap = 220, 26
    x0 = (W - (4 * size + 3 * gap)) / 2
    for i, (nm, rar, lv, new) in enumerate(loot):
        col, row = i % 4, i // 4
        x, y = x0 + col * (size + gap), 650 + row * (size + 70)
        rc = RARITY[rar]
        c.shadow((x, y, x + size, y + size), 28, blur=14, alpha=160)
        lay = c.layer()
        d = ImageDraw.Draw(lay)
        for k in range(size):
            t = k / size
            cc = tuple(int(rc[j] * (0.55 - 0.4 * t) + 20 * t) for j in range(3))
            d.line((x, y + k, x + size, y + k), fill=cc + (255,))
        m = Image.new("L", (W, H), 0)
        ImageDraw.Draw(m).rounded_rectangle((x, y, x + size, y + size), 28, fill=255)
        lay.putalpha(Image.composite(lay.split()[3], Image.new("L", (W, H), 0), m))
        c.comp(lay)
        lay = c.layer()
        ImageDraw.Draw(lay).rounded_rectangle((x, y, x + size, y + size), 28, outline=rc + (255,), width=5)
        c.comp(lay)
        c.paste(item(nm, 170), (x + 25, y + 18))
        c.text((x + 14, y + size - 46), f"iLv {lv}", bold(28), stroke=3, stroke_fill=(0, 0, 0))
        c.text((x + size / 2, y + size + 30), rar, bold(26), fill=rc, anchor="mm")
        if new:
            lay = c.layer()
            ImageDraw.Draw(lay).rounded_rectangle((x + size - 88, y - 14, x + size + 8, y + 32), 22, fill=RED + (255,), outline=(255, 255, 255, 255), width=3)
            c.comp(lay)
            c.text((x + size - 40, y + 9), "NEW", bold(24), fill=(255, 255, 255), anchor="mm")
    # buttons: secondary + primary, bottom in thumb reach
    yb = H - 230
    c.glass((40, yb, 500, yb + 150), r=75)
    c.paste(icon("line-play", 60, TEXT), (90, yb + 45))
    c.text((310, yb + 75), "Next stage", bold(42), anchor="mm")
    c.gold_button((540, yb, W - 40, yb + 150))
    c.text(((540 + W - 40) / 2, yb + 75), "Continue", bold(48), fill=INK, anchor="mm")
    return c.save("after-loot.jpg")


def team_after():
    c = Canvas(bg_from(os.path.join(CAPS, "battle-mid.jpg"), darken=0.62).filter(ImageFilter.GaussianBlur(18)))
    back_title(c, "Your team")
    currency_row(c, y=72, items=(("cur-gold", "85"), ("cur-crystals", "1,286")))
    c.glass((24, 200, W - 24, 330), r=36)
    c.paste(icon("line-atk", 70, GOLD), (54, 230))
    c.text((140, 222), "Team power", semi(30), fill=DIM)
    c.text((140, 262), "1,960", bold(54), fill=GOLD_L)
    team = [("kai", "Kai", "E", "Damage dealer", "aff-surge", 420), ("sera", "Sera Vance", "S", "Lightning", "aff-storm", 584),
            ("mina", "Narae Seol", "B", "Healer", "aff-venom", 459), ("doha", "Gunho Pyo", "B", "Tank, shields", "aff-ember", 497)]
    cw, ch, gap = 240, 520, 16
    x0 = (W - (4 * cw + 3 * gap)) / 2
    rank_col = {"E": (184, 192, 204), "S": (255, 77, 109), "B": (179, 107, 255)}
    for i, (k, nm, rk, role, aff, pw) in enumerate(team):
        x, y = x0 + i * (cw + gap), 380
        c.shadow((x, y, x + cw, y + ch), 26)
        body = Image.open(os.path.join(RES, f"Art/{k}-cutin.png")).convert("RGBA")
        body = ImageOps.fit(body, (cw, ch), Image.LANCZOS, centering=(0.5, 0.2))
        m = Image.new("L", (cw, ch), 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, cw - 1, ch - 1), 26, fill=255)
        body.putalpha(m)
        c.paste(body, (x, y))
        lay = c.layer()
        d = ImageDraw.Draw(lay)
        for yy in range(220):
            d.line((x, y + ch - 220 + yy, x + cw, y + ch - 220 + yy), fill=(8, 10, 20, int(235 * yy / 220)))
        d.rounded_rectangle((x, y, x + cw, y + ch), 26, outline=rank_col[rk] + (255,), width=4)
        d.rounded_rectangle((x + 12, y + 12, x + 72, y + 72), 16, fill=rank_col[rk] + (255,))
        c.comp(lay)
        c.text((x + 42, y + 42), rk, bold(44), fill=(20, 12, 20), anchor="mm")
        c.paste(icon(aff, 60), (x + cw - 72, y + 12))
        c.text((x + cw / 2, y + ch - 116), nm, bold(32), anchor="mm")
        c.text((x + cw / 2, y + ch - 76), role, semi(26), fill=DIM, anchor="mm")
        c.text((x + cw / 2, y + ch - 36), f"{pw}", bold(36), fill=GOLD_L, anchor="mm")
    # bench row
    c.text((40, 960), "Bench  ·  tap to swap in", bold(34))
    bench = ["narae", "haru", "pip", "silas", "suki", "jax"]
    for i, k in enumerate(["haru", "pip", "silas", "suki", "jax", "nadia"]):
        x = 40 + i * 172
        p = os.path.join(RES, f"Art/{k}-round.png")
        c.glass((x, 1020, x + 150, 1170), r=75, shadow=False)
        c.paste(round_img(p, 136), (x + 7, 1027))
    yb = H - 260
    c.glass((40, yb, 500, yb + 150), r=75)
    c.paste(icon("line-autoequip", 60, TEXT), (78, yb + 45))
    c.text((300, yb + 75), "Auto-equip", bold(40), anchor="mm")
    c.gold_button((540, yb, W - 40, yb + 150))
    c.text(((540 + W - 40) / 2, yb + 75), "Save team", bold(48), fill=INK, anchor="mm")
    return c.save("after-team.jpg")


def before(name, src):
    im = Image.open(src).convert("RGB").resize((W, H), Image.LANCZOS)
    im.save(os.path.join(OUT, name), quality=90)
    return im.convert("RGBA")


def pair(b, a, title, notes, name):
    """Before and after side by side with a short caption column."""
    s = 0.5
    bw, bh = int(W * s), int(H * s)
    sheet = Image.new("RGB", (bw * 2 + 120, bh + 260), (10, 11, 20))
    d = ImageDraw.Draw(sheet)
    d.text((40, 40), title, font=bold(52), fill=GOLD_L)
    d.text((40, 120), "Before (current build)", font=semi(30), fill=DIM)
    d.text((bw + 80, 120), "After (mockup)", font=semi(30), fill=DIM)
    sheet.paste(b.convert("RGB").resize((bw, bh), Image.LANCZOS), (40, 170))
    sheet.paste(a.convert("RGB").resize((bw, bh), Image.LANCZOS), (bw + 80, 170))
    sheet.save(os.path.join(OUT, name), quality=88)


os.makedirs(OUT, exist_ok=True)
pair(before("before-home.jpg", os.path.join(CAPS, "t-7-Done.jpg")), home_after(), "1  Home", "", "compare-home.jpg")
pair(before("before-battle.jpg", os.path.join(CAPS, "t-1-PrologueBattle.jpg")), battle_after(), "2  Battle", "", "compare-battle.jpg")
pair(before("before-loot.jpg", os.path.join(CAPS, "s-item-list.jpg")), loot_after(), "3  Rewards", "", "compare-loot.jpg")
pair(before("before-team.jpg", os.path.join(CAPS, "t-3-TeamUp.jpg")), team_after(), "4  Team", "", "compare-team.jpg")
print("ok")
