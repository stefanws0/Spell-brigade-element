"""2D crack decal frames that FORM over time (top-down decal space). Usage: cracks.py style seed outdir
Styles: game (Tx_crack_03 drawn outward), fissure (branching painted cracks), glow (fissure with ochre seam),
plates (ground splits into heaving plates)."""
import sys, math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

G = "/tmp/claude-0/ga/"
S = 512            # decal px, covers 4 world units
SS = 2             # supersample
N = 60             # frames (24 fps)
FORM = 26          # frames for the crack to spread
FADE0, FADE1 = 44, 60

style, seed, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]
os.makedirs(out, exist_ok=True)
rnd = random.Random(seed)
C = S * SS / 2

DARK = (38, 22, 12)
CORE = (62, 38, 20)
RIM = (226, 196, 140)
OCHRE = (255, 176, 70)

smoke = Image.open(G + "tex_Tx_Smoke_radial_01.png").convert("RGBA")
smoke_frames = [smoke.crop(((i % 3) * 341, (i // 3) * 341, (i % 3) * 341 + 341, (i // 3) * 341 + 341)) for i in range(9)]


def ease(x):
    x = max(0.0, min(1.0, x))
    return 1 - (1 - x) ** 2.2


def fade(f):
    return 1.0 if f < FADE0 else max(0.0, 1 - (f - FADE0) / (FADE1 - FADE0))


# ---------------- branching fissures ----------------
def grow_tree():
    segs = []  # (x0,y0,x1,y1,dist,width0, armlen)
    tips = []
    arms = rnd.randint(4, 6)
    base = rnd.random() * math.tau
    R = C * rnd.uniform(0.78, 0.92)

    def walk(x, y, ang, d0, L, w0, depth):
        d = d0
        steps = max(2, int(L / (13 * SS)))
        for i in range(steps):
            ang += rnd.uniform(-0.65, 0.65)
            # keep heading outward
            out_ang = math.atan2(y - C, x - C)
            if depth == 0 and math.hypot(x - C, y - C) > 4:
                diff = (out_ang - ang + math.pi) % math.tau - math.pi
                ang += diff * 0.45
            step = 13 * SS * rnd.uniform(0.7, 1.3)
            nx, ny = x + math.cos(ang) * step, y + math.sin(ang) * step
            frac = (i + 1) / steps
            w = w0 * (1 - frac) ** 0.9 + 1.5 * SS
            segs.append((x, y, nx, ny, d, w))
            d += step
            x, y = nx, ny
            if math.hypot(x - C, y - C) > C * 0.97:
                break
            if depth < 2 and rnd.random() < (0.16 if depth == 0 else 0.06) and i > 1:
                s = rnd.choice((-1, 1))
                walk(x, y, ang + s * rnd.uniform(0.45, 1.0), d, L * (1 - frac) * rnd.uniform(0.5, 0.85), w * 0.75, depth + 1)
        tips.append((x, y, d))

    for k in range(arms):
        a = base + k * math.tau / arms + rnd.uniform(-0.3, 0.3)
        walk(C + math.cos(a) * 4, C + math.sin(a) * 4, a, 0, R * rnd.uniform(0.65, 1.0), rnd.uniform(15, 20) * SS, 0)
    return segs, tips


def draw_tree(segs, tips, f, glow):
    img = Image.new("RGBA", (S * SS, S * SS), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    maxd = max(s[4] for s in segs)
    front = ease(f / FORM) * (maxd + 10)
    vis = [s for s in segs if s[4] <= front]
    # rim highlight (painted light edge, offset up-left), then dark outline, then core
    for x0, y0, x1, y1, d, w in vis:
        dr.line((x0 - 2 * SS, y0 - 2 * SS, x1 - 2 * SS, y1 - 2 * SS), fill=RIM + (200,), width=int(w + 3 * SS))
    for x0, y0, x1, y1, d, w in vis:
        dr.line((x0, y0, x1, y1), fill=DARK + (255,), width=int(w + 2 * SS))
        dr.ellipse((x1 - (w + 2 * SS) / 2, y1 - (w + 2 * SS) / 2, x1 + (w + 2 * SS) / 2, y1 + (w + 2 * SS) / 2), fill=DARK + (255,))
    for x0, y0, x1, y1, d, w in vis:
        age = (front - d) / max(1, maxd)
        if glow:
            t = min(1, age * 2.5)
            col = tuple(int(OCHRE[i] * (1 - t) + (150, 70, 20)[i] * t) for i in range(3))
        else:
            col = CORE
        dr.line((x0, y0, x1, y1), fill=col + (255,), width=int(max(1, w - 1.5 * SS)))
    # dust puffs where the crack front just arrived
    for x, y, d in tips:
        if d <= front:
            k = int((front - d) / (maxd / FORM) / 1.6)
            if 0 <= k < 9:
                pf = smoke_frames[k].resize((int(70 * SS), int(70 * SS)))
                a = np.array(pf).astype(float)
                a[..., :3] = np.array([210, 180, 135]) * (0.6 + 0.4 * a[..., :3] / 255)
                a[..., 3] *= 0.75
                pf = Image.fromarray(a.astype(np.uint8))
                img.alpha_composite(pf, (int(x - 35 * SS), int(y - 35 * SS)))
    dep = Image.new("L", img.size, 0); dd = ImageDraw.Draw(dep)
    rr = C * 0.55 * ease(f / FORM)
    dd.ellipse((C - rr, C - rr, C + rr, C + rr), fill=90)
    dep = dep.filter(ImageFilter.GaussianBlur(40 * SS))
    base = Image.new("RGBA", img.size, DARK + (0,)); base.putalpha(dep)
    base.alpha_composite(img)
    return base


# ---------------- game crack drawn outward ----------------
def game_crack(f, rot, flip, grit):
    t = Image.open(G + "tex_Tx_crack_03.png").convert("RGBA").resize((S * SS, S * SS))
    if flip:
        t = t.transpose(Image.FLIP_LEFT_RIGHT)
    t = t.rotate(rot, resample=Image.BICUBIC)
    a = np.array(t).astype(float)
    alpha = a[..., 3] / 255
    yy, xx = np.mgrid[0:S * SS, 0:S * SS]
    r = np.hypot(xx - C, yy - C) / C
    th = np.arctan2(yy - C, xx - C)
    # uneven front: some directions run ahead
    wob = 1 + 0.18 * np.sin(th * 3 + grit) + 0.1 * np.sin(th * 7 + grit * 2)
    R = ease(f / FORM) * 1.15
    m = np.clip((R * wob - r) / 0.06, 0, 1)
    band = np.clip(1 - np.abs(R * wob - r) / 0.08, 0, 1) * (f < FORM + 6)
    o = np.zeros_like(a)
    col = np.array(DARK, float)[None, None] * (1 - band[..., None]) + np.array(OCHRE, float)[None, None] * band[..., None]
    # painted rim: light copy offset under the dark line
    rim = np.roll(np.roll(alpha * m, -2 * SS, 0), -2 * SS, 1)
    o[..., :3] = np.array(RIM, float)
    o[..., 3] = rim * 200
    top = alpha * m
    o[..., :3] = o[..., :3] * (1 - top[..., None]) + col * top[..., None]
    o[..., 3] = np.maximum(o[..., 3], top * 255)
    return Image.fromarray(o.clip(0, 255).astype(np.uint8))


# ---------------- plates ----------------
def plates_setup():
    pts = [(C, C)]
    for i in range(rnd.randint(15, 20)):
        a = rnd.random() * math.tau
        d = C * math.sqrt(rnd.random()) * 0.75
        pts.append((C + math.cos(a) * d, C + math.sin(a) * d))
    n_in = len(pts)
    for k in range(rnd.randint(7, 10)):  # outer ring
        a = k * math.tau / 9 + rnd.uniform(-0.2, 0.2)
        pts.append((C + math.cos(a) * C * 1.05, C + math.sin(a) * C * 1.05))
    P = np.array(pts)
    ninner = len(P) - (len(pts) - 1 - 0)  # placeholder
    yy, xx = np.mgrid[0:S * SS, 0:S * SS].astype(float)
    yy0, xx0 = yy.copy(), xx.copy()
    ph = [rnd.uniform(0, 6) for _ in range(4)]
    xx = xx + 9 * SS * np.sin(yy0 / (23 * SS) + ph[0]) + 4 * SS * np.sin(yy0 / (7 * SS) + ph[1])
    yy = yy + 9 * SS * np.sin(xx0 / (27 * SS) + ph[2]) + 4 * SS * np.sin(xx0 / (8 * SS) + ph[3])
    d = np.stack([np.hypot(xx - p[0], yy - p[1]) for p in P])
    o = np.sort(d, axis=0)
    idx = np.argmin(d, axis=0)
    edge = o[1] - o[0]
    r = np.hypot(xx0 - C, yy0 - C) / C
    # jitter edge birth by noise
    th = np.arctan2(yy0 - C, xx0 - C)
    birth = r * (1 + 0.15 * np.sin(th * 5 + seed))
    lift = np.array([rnd.uniform(0.4, 1.0) for _ in P])
    lift[n_in:] = 0
    return dict(edge=edge, idx=idx, r=r, birth=birth, lift=lift, n=len(P))


def plates(f, st):
    R = ease(f / FORM) * 1.05
    edge, r, birth = st["edge"], st["r"], st["birth"]
    inner = r < (0.8 + 0.14 * np.sin(np.arctan2(*np.mgrid[-1:1:complex(0, S * SS), -1:1:complex(0, S * SS)]) * 4 + seed))
    w = 4 * SS * (1 - 0.5 * r)
    crack = (edge < w) & (birth < R) & inner
    rim = (edge >= w) & (edge < w + 1.5 * SS) & (birth < R) & inner
    o = np.zeros(edge.shape + (4,))
    # heave: plates rise after their edges formed -> light top, dark shadow band
    h = np.clip((f - FORM * 0.6) / 10, 0, 1) * (1 - np.clip((f - 40) / 14, 0, 1))
    lift = st["lift"][st["idx"]] * h * (birth < R) * inner
    sh = np.roll(lift, 4 * SS, 0) > lift + 0.05
    o[..., :3] = np.where(lift[..., None] > 0, np.array([255, 235, 190]), 0)
    o[..., 3] = 0
    o[rim] = (*RIM, 190)
    o[crack] = (*DARK, 255)
    core = crack & (edge < w * 0.45)
    o[core] = (*CORE, 255)
    return Image.fromarray(o.clip(0, 255).astype(np.uint8))


rot, flip, grit = rnd.uniform(0, 360), rnd.random() < 0.5, rnd.uniform(0, 6)
if style in ("fissure", "glow"):
    segs, tips = grow_tree()
if style == "plates":
    st = plates_setup()
for f in range(N):
    if style in ("fissure", "glow"):
        im = draw_tree(segs, tips, f, style == "glow")
    elif style == "game":
        im = game_crack(f, rot, flip, grit)
    elif style == "plates":
        im = plates(f, st)
    else:
        im = Image.new("RGBA", (S * SS, S * SS))
    im = im.resize((S, S), Image.LANCZOS)
    a = np.array(im).astype(float)
    a[..., 3] *= fade(f)
    Image.fromarray(a.astype(np.uint8)).save(f"{out}/{f + 1:04d}.png")
# tip positions for spikes (world units, decal spans 4 units)
if style in ("fissure", "glow"):
    md = max(s[4] for s in segs)
    with open(out + "/tips.txt", "w") as fh:
        for x, y, d in tips:
            fh.write(f"{(x / (S * SS) - 0.5) * 4:.3f} {(0.5 - y / (S * SS)) * 4:.3f} {d / md:.3f}\n")
if style == "game":
    t = Image.open(G + "tex_Tx_crack_03.png").convert("RGBA").resize((256, 256))
    if flip:
        t = t.transpose(Image.FLIP_LEFT_RIGHT)
    A = np.array(t.rotate(rot, resample=Image.BICUBIC))[..., 3]
    c = 128
    dirs = 72
    reach = [0.0] * dirs
    for i in range(dirs):
        a = i * math.tau / dirs
        for rr in np.arange(0.35, 0.97, 0.01):
            x = int(c + math.cos(a) * rr * c); y = int(c + math.sin(a) * rr * c)
            if A[y, x] > 90: reach[i] = rr
    tips = []
    for i in range(dirs):
        rr = reach[i]
        if rr < 0.6 or any(reach[(i + d) % dirs] > rr for d in range(-3, 4) if d): continue
        if tips and abs(((tips[-1][0] * 180 / math.pi) - i * 5 + 180) % 360 - 180) < 20: continue
        a = i * math.tau / dirs
        wob = 1 + 0.18 * math.sin(a * 3 + grit) + 0.1 * math.sin(a * 7 + grit * 2)
        e = min(1, rr / (1.15 * wob)); p = 1 - (1 - e) ** (1 / 2.2)
        tips.append((a, rr, p))
    with open(out + "/tips.txt", "w") as fh:
        for a, rr, p in tips:
            # image y points down; world y up
            fh.write(f"{math.cos(a) * rr * 2:.3f} {-math.sin(a) * rr * 2:.3f} {p:.3f}\n")
