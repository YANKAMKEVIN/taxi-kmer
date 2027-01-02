#!/usr/bin/python3
"""Planche avant/après du lot 16 (captures de VuesPlayTests avec TAXI_LOT16=1 et TAXI_VIE=1, dans Logs/vues/).

Usage : /usr/bin/python3 tools/art/planche_lot16.py [avant] [apres] [sortie]
Une ligne par point de vue : « avant » à gauche, « après » à droite (mêmes caméras). Sans « après » : une seule colonne.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

avant = sys.argv[1] if len(sys.argv) > 1 else "avant"
apres = sys.argv[2] if len(sys.argv) > 2 else "apres"
out = sys.argv[3] if len(sys.argv) > 3 else "docs/design/da/monde-lot16-avant-apres.png"
src = "Logs/vues"
vues = [("crete0", "Crête des collines, cap 0"), ("crete1", "Crête, cap 90°"), ("crete2", "Crête, cap 180°"), ("crete3", "Crête, cap 270°"),
        ("fond0", "Bleuté du fond (téléobjectif)"), ("fond1", "Bleuté du fond, cap inverse"), ("febe", "Mont Fébé"),
        ("terre", "Terre à grande échelle"), ("kiosque_dos", "Dos du kiosque"),
        ("fenetre_a", "Fenêtres, coulures A"), ("fenetre_b", "Fenêtres, coulures B"), ("fenetre_c", "Fenêtres, coulures C")]
try:
    font = ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", 20)
except OSError:
    font = ImageFont.load_default()
TW, TH, HEAD = 780, 360, 30
rows = []
for key, label in vues:
    a, b = os.path.join(src, f"{avant}_{key}.png"), os.path.join(src, f"{apres}_{key}.png")
    if os.path.exists(a) and os.path.exists(b):
        rows.append((label, a, b))
sheet = Image.new("RGB", (TW * 2 + 6, len(rows) * (TH + HEAD)), (20, 20, 20))
d = ImageDraw.Draw(sheet)
for i, (label, a, b) in enumerate(rows):
    y = i * (TH + HEAD)
    d.text((8, y + 4), f"{label} — avant", fill=(255, 255, 255), font=font)
    d.text((TW + 14, y + 4), f"{label} — après", fill=(255, 255, 255), font=font)
    sheet.paste(Image.open(a).convert("RGB").resize((TW, TH)), (0, y + HEAD))
    sheet.paste(Image.open(b).convert("RGB").resize((TW, TH)), (TW + 6, y + HEAD))
os.makedirs(os.path.dirname(out), exist_ok=True)
sheet.save(out)
print(out, sheet.size, len(rows), "vues")
