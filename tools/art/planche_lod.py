#!/usr/bin/python3
"""Planche « pièces détaillées / fusionné » du lot 13, à partir des captures de LodPlayTests (Logs/lod/).

Usage : /usr/bin/python3 tools/art/planche_lod.py [dossier] [sortie]
Une ligne par sujet : à gauche les pièces détaillées, à droite la version fusionnée, au centre un agrandissement ×3 des deux.
Affiche aussi l'écart moyen entre les deux images (0 = identiques).
"""
import os
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFont, ImageStat

src = sys.argv[1] if len(sys.argv) > 1 else "Logs/lod"
out = sys.argv[2] if len(sys.argv) > 2 else "docs/design/da/lod-lot13-pres.png"
subjects = [("taxi_concurrent", "Taxi concurrent"), ("voiture", "Voiture"), ("minibus", "Minibus"),
            ("mototaxi", "Mototaxi et conducteur"), ("pieton", "Piéton"), ("passant", "Passant de la foule"), ("rue", "Vue de conduite")]
W, H, PAD, HEAD = 640, 360, 8, 34
try:
    font = ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", 20)
except OSError:
    font = ImageFont.load_default()
rows = []
for key, label in subjects:
    a, b = os.path.join(src, key + "_pieces.png"), os.path.join(src, key + "_fusion.png")
    if not (os.path.exists(a) and os.path.exists(b)):
        continue
    ia, ib = Image.open(a).convert("RGB"), Image.open(b).convert("RGB")
    diff = sum(ImageStat.Stat(ImageChops.difference(ia, ib)).mean) / 3
    w, h = ia.size
    box = (w // 2 - w // 6, h // 2 - h // 6, w // 2 + w // 6, h // 2 + h // 6)  # tiers central, agrandi ×3
    rows.append((label, diff, [ia.resize((W, H)), ia.crop(box).resize((W, H), Image.LANCZOS), ib.crop(box).resize((W, H), Image.LANCZOS), ib.resize((W, H))]))
    print(f"{label} : écart moyen {diff:.2f} / 255")
if not rows:
    sys.exit("aucune capture dans " + src)
board = Image.new("RGB", (4 * W + 5 * PAD, len(rows) * (H + HEAD + PAD) + PAD), (24, 24, 28))
draw = ImageDraw.Draw(board)
titles = ["pièces détaillées", "pièces détaillées, centre ×3", "fusionné, centre ×3", "fusionné (un seul rendu)"]
titles_street = ["tout détaillé, sans limite de distance", "tout détaillé, centre ×3", "état du jeu, centre ×3", "état du jeu (allégé au loin)"]
for r, (label, diff, images) in enumerate(rows):
    y = PAD + r * (H + HEAD + PAD)
    for c, im in enumerate(images):
        x = PAD + c * (W + PAD)
        draw.text((x + 4, y + 6), f"{label} : {(titles_street if label.startswith('Vue') else titles)[c]}" + (f"  (écart moyen {diff:.2f}/255)" if c == 3 else ""), fill=(235, 235, 235), font=font)
        board.paste(im, (x, y + HEAD))
os.makedirs(os.path.dirname(out), exist_ok=True)
board.save(out)
print(out, board.size)
