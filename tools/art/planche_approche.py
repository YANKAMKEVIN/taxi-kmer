#!/usr/bin/python3
"""Planche des suites d'approche du lot 14 (captures de LodPlayTests.Lod_Approche_SuiteDImages, Logs/approche/).

Usage : /usr/bin/python3 tools/art/planche_approche.py [dossier] [sortie]
Trois bandes (véhicule, passant, façade). Chaque vignette est le centre de l'image agrandi (la cible est visée au centre).
Sous les paires prises au même endroit, l'écart moyen par pixel de la zone agrandie (0 = identiques, sur 255).
"""
import os
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageStat

src = sys.argv[1] if len(sys.argv) > 1 else "Logs/approche"
out = sys.argv[2] if len(sys.argv) > 2 else "docs/design/da/approche-lot14.png"
try:
    font = ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", 17)
except OSError:
    font = ImageFont.load_default()
TW, TH, PAD, HEAD = 420, 300, 6, 50


def crop(name, frac):
    path = os.path.join(src, name + ".png")
    if not os.path.exists(path):
        return None
    im = Image.open(path).convert("RGB")
    w, h = im.size
    cw, ch = int(w * frac), int(w * frac * TH / TW)
    return im.crop((w // 2 - cw // 2, h // 2 - ch // 2, w // 2 + cw // 2, h // 2 + ch // 2)).resize((TW, TH), Image.LANCZOS)


def diff(a, b):
    return sum(ImageStat.Stat(ImageChops.difference(a, b)).mean) / 3


def changed(a, b):
    """Part des pixels dont une couleur bouge de plus de 24 niveaux (ce qui se voit), en pour cent."""
    g = ImageChops.difference(a, b).convert("L").point(lambda v: 255 if v > 24 else 0)
    return 100.0 * ImageStat.Stat(g).mean[0] / 255


fac = sorted({f[4:7] for f in os.listdir(src) if f.startswith("fac_") and f.endswith("_jeu.png")}, reverse=True)
bands = [
    ("Véhicule du trafic (zone centrale agrandie)", 0.14, [("veh_150", "150 m"), ("veh_100", "100 m"), ("veh_091_de_loin", "91 m, simplifié"), ("veh_091_de_pres", "91 m, rendu unique"),
                                                            ("veh_060", "60 m"), ("veh_042_de_loin", "42 m, rendu unique"), ("veh_042_de_pres", "42 m, pièces"), ("veh_025", "25 m")],
     [("veh_091_de_loin", "veh_091_de_pres"), ("veh_042_de_loin", "veh_042_de_pres")]),
    ("Passant de la foule (zone centrale agrandie)", 0.10, [("pas_100", "100 m"), ("pas_057_de_loin", "57 m, simplifié"), ("pas_057_de_pres", "57 m, complet"), ("pas_030", "30 m")],
     [("pas_057_de_loin", "pas_057_de_pres")]),
    ("Façade, le jeu tel quel (zone centrale agrandie)", 0.30, [("fac_%s_jeu" % d, "%d m" % int(d)) for d in fac], []),
    ("Façade, tous les détails forcés (ce que la coupe retire)", 0.30, [("fac_%s_tout" % d, "%d m" % int(d)) for d in fac], [("fac_%s_jeu" % d, "fac_%s_tout" % d) for d in fac]),
]
rows = []
for title, frac, items, pairs in bands:
    tiles = [(label, crop(name, frac), name) for name, label in items]
    tiles = [t for t in tiles if t[1] is not None]
    if not tiles:
        continue
    notes = {}
    for a, b in pairs:
        ia, ib = crop(a, frac), crop(b, frac)
        if ia is None or ib is None:
            continue
        d, c = diff(ia, ib), changed(ia, ib)
        notes[b] = ("écart avec la voisine : %.2f / 255, %.1f %% des pixels" if "fac_" not in a else "écart jeu / tout : %.2f / 255, %.1f %% des pixels") % (d, c)
        print("%s | %s : écart moyen %.2f / 255, pixels nettement changés %.2f %%" % (a, b, d, c))
    rows.append((title, tiles, notes))
cols = max(len(r[1]) for r in rows)
W = PAD + cols * (TW + PAD)
H = sum(HEAD + TH + 28 + PAD for _ in rows) + PAD
sheet = Image.new("RGB", (W, H), (24, 24, 26))
draw = ImageDraw.Draw(sheet)
y = PAD
for title, tiles, notes in rows:
    draw.text((PAD, y + 4), title, fill=(255, 255, 255), font=font)
    for i, (label, im, name) in enumerate(tiles):
        x = PAD + i * (TW + PAD)
        draw.text((x, y + 26), label, fill=(200, 200, 205), font=font)
        sheet.paste(im, (x, y + HEAD))
        if name in notes:
            draw.text((x, y + HEAD + TH + 4), notes[name], fill=(255, 210, 120), font=font)
    y += HEAD + TH + 28 + PAD
os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
sheet.save(out)
print("Planche :", out, sheet.size)
