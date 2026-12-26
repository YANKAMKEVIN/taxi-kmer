"""Textures du lot « visible 3 bis » (dessinées par le code, sans source externe : aucune licence à créditer).
Sortie : Assets/Art/Textures/v3b/*.png  —  python3 tools/art/v3b_textures.py"""
import math, random, os
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "Textures", "v3b")
os.makedirs(OUT, exist_ok=True)
R = random.Random(2612)

def leaf(draw, cx, cy, length, width, ang, col):
    pts = []
    for i in range(13):
        t = i / 12
        w = math.sin(t * math.pi) ** 0.8 * width / 2
        pts.append((t * length, -w))
    for i in range(12, -1, -1):
        t = i / 12
        w = math.sin(t * math.pi) ** 0.8 * width / 2
        pts.append((t * length, w))
    c, s = math.cos(ang), math.sin(ang)
    draw.polygon([(cx + x * c - y * s, cy + x * s + y * c) for x, y in pts], fill=col)

GREENS = [(52, 98, 38), (68, 120, 44), (86, 140, 52), (40, 80, 34), (104, 150, 60)]

def leaves_cluster(size=512, count=420, spread=0.40, big=False):
    S = size * 2
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(count):
        a = R.uniform(0, 2 * math.pi)
        r = spread * S * math.sqrt(R.random()) * (0.55 + 0.45 * R.random())
        cx, cy = S / 2 + math.cos(a) * r, S / 2 + math.sin(a) * r * 0.85
        L = S * (0.13 if not big else 0.2) * R.uniform(0.7, 1.2)
        col = R.choice(GREENS)
        shade = 0.75 + 0.35 * (1 - (cy / S))  # haut plus clair
        col = tuple(min(255, int(c * shade)) for c in col) + (255,)
        leaf(d, cx, cy, L, L * 0.38, R.uniform(0, 2 * math.pi), col)
    im = im.resize((size, size), Image.LANCZOS)
    a = im.getchannel("A").point(lambda v: 255 if v > 90 else 0)
    im.putalpha(a)
    return im

def frond(w=256, h=512):
    S = 2
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w * S / 2
    d.line([(cx, h * S * 0.98), (cx, h * S * 0.02)], fill=(80, 110, 50, 255), width=int(5 * S))
    n = 30
    for i in range(n):
        t = i / (n - 1)
        y = h * S * (0.95 - 0.9 * t)
        L = w * S * 0.48 * math.sin(math.pi * (0.15 + 0.85 * t) * 0.95) ** 0.7
        for side in (-1, 1):
            tip = (cx + side * L, y + L * 0.35)
            col = R.choice(GREENS) + (255,)
            d.polygon([(cx, y - 5 * S), (cx + side * L * 0.5, y - 9 * S + L * 0.1), tip, (cx + side * L * 0.5, y + 10 * S + L * 0.1), (cx, y + 6 * S)], fill=col)
    im = im.resize((w, h), Image.LANCZOS)
    im.putalpha(im.getchannel("A").point(lambda v: 255 if v > 90 else 0))
    return im

def banana(w=256, h=512):
    S = 2
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w * S / 2
    pts = []
    for i in range(41):
        t = i / 40
        pts.append((cx - math.sin(math.pi * t) ** 0.6 * w * S * 0.44, h * S * (0.97 - 0.94 * t)))
    for i in range(40, -1, -1):
        t = i / 40
        pts.append((cx + math.sin(math.pi * t) ** 0.6 * w * S * 0.44, h * S * (0.97 - 0.94 * t)))
    d.polygon(pts, fill=(96, 150, 58, 255))
    for k in range(18):  # nervures et déchirures
        y = h * S * (0.1 + 0.8 * k / 17)
        for side in (-1, 1):
            d.line([(cx, y), (cx + side * w * S * 0.3, y + h * S * 0.04)], fill=(70, 118, 44, 255), width=S * 2)
    d.line([(cx, h * S * 0.98), (cx, h * S * 0.03)], fill=(150, 170, 80, 255), width=S * 4)
    im = im.resize((w, h), Image.LANCZOS)
    im.putalpha(im.getchannel("A").point(lambda v: 255 if v > 90 else 0))
    return im

def grass(w=256, h=256):
    S = 2
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(46):
        x0 = w * S * R.uniform(0.15, 0.85)
        top = (x0 + R.uniform(-0.28, 0.28) * w * S, h * S * R.uniform(0.04, 0.55))
        wd = R.uniform(5, 11) * S
        col = R.choice([(110, 140, 52), (146, 160, 66), (88, 120, 44), (170, 165, 80)]) + (255,)
        d.polygon([(x0 - wd, h * S), (x0 + wd, h * S), top], fill=col)
    im = im.resize((w, h), Image.LANCZOS)
    im.putalpha(im.getchannel("A").point(lambda v: 255 if v > 90 else 0))
    return im

def grime(w=8, h=128):
    im = Image.new("RGBA", (w, h))
    for y in range(h):
        t = y / (h - 1)            # 0 = haut du bandeau, 1 = pied du mur
        a = (max(0.0, t - 0.15) / 0.85) ** 1.6
        for x in range(w):
            im.putpixel((x, y), (92, 44, 24, int(255 * a)))
    return im

def blob(size=128, tint=(0, 0, 0), power=2.0, ragged=0.0):
    im = Image.new("RGBA", (size, size))
    px = im.load()
    for y in range(size):
        for x in range(size):
            dx, dy = (x - size / 2) / (size / 2), (y - size / 2) / (size / 2)
            r = math.hypot(dx, dy)
            a = max(0.0, 1 - r) ** power
            px[x, y] = (*tint, int(255 * min(1.0, a)))
    return im

def blotch(size=256):
    """Tache irrégulière et douce (variation de teinte du sol à grande échelle)."""
    S = size
    m = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(m)
    for _ in range(14):
        a = R.uniform(0, 2 * math.pi)
        r = R.uniform(0, 0.28) * S
        cx, cy = S / 2 + math.cos(a) * r, S / 2 + math.sin(a) * r
        rr = R.uniform(0.12, 0.3) * S
        d.ellipse([cx - rr, cy - rr * R.uniform(0.6, 1.0), cx + rr, cy + rr * R.uniform(0.6, 1.0)], fill=255)
    m = m.filter(ImageFilter.GaussianBlur(S * 0.06))
    edge = blob(S, power=0.7).getchannel("A")
    from PIL import ImageChops
    m = ImageChops.multiply(m, edge)
    im = Image.new("RGBA", (S, S), (255, 255, 255, 0))
    im.putalpha(m)
    return im

def tyre_marks(w=64, h=256):
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for x0 in (14, 46):
        for y in range(h):
            a = int(120 * (0.5 + 0.5 * math.sin(y * 0.07 + x0)) * (0.4 + 0.6 * R.random()))
            d.line([(x0 - 4, y), (x0 + 4, y)], fill=(40, 30, 28, a))
    return im.filter(ImageFilter.GaussianBlur(0.8))

for name, im in {
    "leaves": leaves_cluster(), "leaves_big": leaves_cluster(count=160, big=True), "frond": frond(), "banana": banana(), "grass": grass(),
    "grime": grime(), "shadow": blob(128, (0, 0, 0), 1.6), "blotch": blotch(), "tyres": tyre_marks(),
}.items():
    im.save(os.path.join(OUT, name + ".png"))
print("ok")
