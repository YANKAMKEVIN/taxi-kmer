"""Textures du lot « visible 4 » : saleté et rouille des véhicules (dessinées par le code, aucune source externe).
Sortie : Assets/Resources/Textures/vehicle_dirt_{light,heavy}.png (multiplient la peinture). u se répète, v = hauteur
(0 = bas de caisse, 1 = ~2,2 m : le toit reçoit la poussière).  python3 tools/art/v4_textures.py"""
import math, random, os
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Textures")
os.makedirs(OUT, exist_ok=True)
S = 512

def wrap_draw(draw_fn, x, *args):
    for dx in (-S, 0, S):
        draw_fn(x + dx, *args)

def make(seed, mud, streaks, rust, scratches, name):
    R = random.Random(seed)
    im = Image.new("RGB", (S, S), (255, 255, 255))
    d = ImageDraw.Draw(im, "RGBA")
    # Haut de l'image = v élevé (le toit) : poussière claire.
    for y in range(0, int(S * 0.10)):
        a = int(40 * (1 - y / (S * 0.10)))
        d.line([(0, y), (S, y)], fill=(215, 200, 170, a))
    # Coulures de pluie : traînées verticales grises, plus marquées sous les vitres et le toit.
    for _ in range(streaks):
        x = R.uniform(0, S); y0 = R.uniform(S * 0.05, S * 0.55); ln = R.uniform(S * 0.08, S * 0.38)
        w = R.uniform(1.5, 5); a = R.randint(14, 40)
        wrap_draw(lambda xx: d.rectangle([xx, y0, xx + w, y0 + ln], fill=(120, 105, 90, a)), x)
    # Boue du bas de caisse : bande brune au bord déchiqueté + éclaboussures vers le haut.
    for x in range(S):
        top = S * (1 - mud) - R.uniform(0, S * 0.06) - 14 * math.sin(x * 0.07) - 9 * math.sin(x * 0.19 + 1)
        d.line([(x, top), (x, S)], fill=(104, 78, 52, 215))
        d.line([(x, top - S * 0.05), (x, top)], fill=(120, 92, 62, 95))
    for _ in range(int(mud * 900)):
        x = R.uniform(0, S); y = S * (1 - mud) - R.expovariate(1 / (S * 0.07))
        r = R.uniform(0.8, 3.2)
        wrap_draw(lambda xx: d.ellipse([xx - r, y - r, xx + r, y + r], fill=(98, 72, 48, R.randint(110, 200))), x)
    # Rouille : taches orangées au bas de caisse, aux bords, quelques piqûres plus haut.
    for _ in range(rust):
        x = R.uniform(0, S); y = S - R.expovariate(1 / (S * 0.14)) - 8
        r = R.uniform(2, 14)
        for k in range(R.randint(2, 6)):
            ox, oy = R.gauss(0, r), R.gauss(0, r * 0.7)
            rr = r * R.uniform(0.2, 0.6)
            col = R.choice([(150, 76, 36), (120, 58, 28), (168, 96, 48)])
            wrap_draw(lambda xx: d.ellipse([xx + ox - rr, y + oy - rr, xx + ox + rr, y + oy + rr], fill=col + (R.randint(150, 235),)), x)
    # Rayures et chocs : petits traits clairs/sombres.
    for _ in range(scratches):
        x = R.uniform(0, S); y = R.uniform(S * 0.3, S * 0.9); ln = R.uniform(8, 40); ang = R.uniform(-0.4, 0.4)
        c = R.choice([(70, 60, 50, 70), (255, 255, 255, 0)])
        wrap_draw(lambda xx: d.line([(xx, y), (xx + math.cos(ang) * ln, y + math.sin(ang) * ln)], fill=c, width=1), x)
    im = im.filter(ImageFilter.GaussianBlur(0.9))
    im.save(os.path.join(OUT, name))

make(41, 0.14, 26, 18, 30, "vehicle_dirt_light.png")
make(77, 0.24, 60, 70, 70, "vehicle_dirt_heavy.png")
print("ok")
