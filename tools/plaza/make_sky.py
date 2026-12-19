"""Paint the Lantern Plaza sky ring (plaza-sky.png) from Subarna's five views.

The ring stands 130 m round the camera, from 18 m below it to 155 m above, so a row of the picture is a
height on the ring (elevation about -8 to 50 degrees) and a column is a compass bearing, north first,
turning east. Storm clouds are painted procedurally; the landmarks are cut from the references:
view 1's skyline (cranes, towers, rift, eclipse, observatory, the Red Spire and its searchlights)
stands in the north, behind the Lantern House.

Run:  python make_sky.py REFS_DIR SKYLINE_NORTH_PNG OUT_PNG
"""
import sys, math
import numpy as np
from PIL import Image, ImageFilter

REFS, NORTH, OUT = sys.argv[1:4]
W, H = 4096, 1024
R, BOTTOM, TOP = 130.0, -18.0, 155.0
rng = np.random.default_rng(1217)

def row_of(elev_deg):
    return (TOP - R * math.tan(math.radians(elev_deg))) / (TOP - BOTTOM) * H
def col_of(az_deg):
    return (az_deg % 360) / 360 * W

# elevation of every row
y = TOP - (np.arange(H) + 0.5) / H * (TOP - BOTTOM)
elev = np.degrees(np.arctan2(y, R))

# ---- base gradient: fog colour at the horizon, deep night above ----
fog = np.array([20, 28, 48], float); horizon = np.array([30, 42, 66], float); top = np.array([10, 15, 28], float)
k = np.clip(elev / 45, 0, 1)[:, None]
base = horizon * (1 - k) + top * k
base = np.where((elev < 0)[:, None], fog, base)
img = np.repeat(base[:, None, :], W, axis=1)

# ---- storm clouds: wrapped fractal noise, lit edges, dark bellies ----
def wrap_noise(cells_x, cells_y):
    g = rng.random((cells_y + 1, cells_x))
    g = np.concatenate([g, g[:, :1]], axis=1)  # wrap in x
    xs = np.linspace(0, cells_x, W, endpoint=False); ys = np.linspace(0, cells_y, H, endpoint=False)
    x0 = xs.astype(int); y0 = ys.astype(int); fx = xs - x0; fy = ys - y0
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = g[y0][:, x0]; b = g[y0][:, x0 + 1]; c = g[y0 + 1][:, x0]; d = g[y0 + 1][:, x0 + 1]
    top_ = a * (1 - fx) + b * fx; bot = c * (1 - fx) + d * fx
    return top_ * (1 - fy[:, None]) + bot * fy[:, None]
n = sum(wrap_noise(8 * 2 ** o, 3 * 2 ** o) * 0.5 ** o for o in range(6)) / 1.97
cloud = np.clip((n - 0.40) * 3.2, 0, 1)
# clouds flatten and thin toward the horizon, none below it
band = np.clip((elev - 1) / 10, 0, 1) * np.clip(1.15 - elev / 60, 0, 1)
cloud *= band[:, None]
shade = np.clip((n - np.roll(n, 6, axis=0)) * 6 + 0.5, 0, 1)   # lit from above
lit = np.array([78, 92, 120], float); belly = np.array([16, 20, 34], float)
ccol = belly + (lit - belly) * shade[..., None]
img = img * (1 - cloud[..., None] * 0.85) + ccol * cloud[..., None] * 0.85

# ---- far hills over the sea to the south, a few town lights ----
hill = np.zeros(W)
for f, a in [(3, 1.2), (7, 0.7), (17, 0.35), (41, 0.15)]:
    hill += a * np.sin(np.linspace(0, 2 * np.pi * f, W) + rng.random() * 6)
az = np.linspace(0, 360, W, endpoint=False)
south = np.clip(1 - np.abs(((az - 180 + 180) % 360) - 180) / 75, 0, 1)
hill_top = (0.6 + hill * 0.6 + 1.2) * south   # degrees above the horizon
for c in range(W):
    if hill_top[c] <= 0.05: continue
    r0, r1 = int(row_of(hill_top[c])), int(row_of(-0.3))
    img[r0:r1, c] = img[r0:r1, c] * 0.25 + np.array([13, 17, 28]) * 0.75
for _ in range(70):
    c = int(rng.uniform(0.32, 0.68) * W)
    if hill_top[c] < 0.4: continue
    rr = int(rng.uniform(row_of(hill_top[c] * 0.8), row_of(0.1)))
    img[rr:rr + 2, c:c + 2] = [255, 190, 110]

def paste(src_rgba, az_mid, width_deg, elev_bottom):
    """Lay a cut-out with alpha onto the ring: centred on a bearing, its bottom at an elevation."""
    global img
    wpx = int(width_deg / 360 * W)
    hpx = int(wpx * src_rgba.height / src_rgba.width)
    s = np.asarray(src_rgba.resize((wpx, hpx), Image.LANCZOS)).astype(float)
    r1 = int(row_of(elev_bottom)); r0 = r1 - hpx
    c0 = int(col_of(az_mid)) - wpx // 2
    for j in range(wpx):
        cc = (c0 + j) % W
        rr0, rr1 = max(r0, 0), min(r1, H)
        a = s[rr0 - r0:rr1 - r0, j, 3:4] / 255
        img[rr0:rr1, cc] = img[rr0:rr1, cc] * (1 - a) + s[rr0 - r0:rr1 - r0, j, :3] * a

def feathered(im, fx=0.16, fy=0.18, bottom_hard=False):
    """Soft alpha toward every edge of a rectangular crop (the bottom stays solid if asked)."""
    im = im.convert('RGB'); w, h = im.size
    xs = np.minimum(np.arange(w), np.arange(w)[::-1]) / (w * fx)
    ys_top = np.arange(h) / (h * fy); ys_bot = np.arange(h)[::-1] / (h * fy)
    ay = np.minimum(ys_top, ys_bot if not bottom_hard else np.inf)
    a = np.clip(np.minimum(xs[None, :], ay[:, None]), 0, 1)
    a = a * a * (3 - 2 * a)
    out = np.dstack([np.asarray(im), (a * 255).astype(np.uint8)])
    return Image.fromarray(out.astype(np.uint8), 'RGBA')

# View 1's skyline already holds every landmark (cranes, towers, rift, eclipse, observatory and the Red
# Spire with its searchlights); its sides are softened further so it melts into the clouds.
north = Image.open(NORTH).convert('RGBA')
na = np.asarray(north).astype(float)
w = na.shape[1]; side = np.clip(np.minimum(np.arange(w), np.arange(w)[::-1]) / (w * 0.14), 0, 1)
na[..., 3] *= (side * side * (3 - 2 * side))[None, :]
paste(Image.fromarray(na.astype(np.uint8), 'RGBA'), 0, 80, 4)

out = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))
out = out.filter(ImageFilter.GaussianBlur(0.6))
out.save(OUT, optimize=True)
print('sky', OUT, out.size)
