#!/usr/bin/env python3
"""
Atlas des façades photo de Taxi Kmer : images 2:1 générées (prompts dans docs/design/da/prompts-facades.md), rangées en
COLS × ROWS cases de 1024 × 512 px, dans l'ordre des noms de fichiers (facade_01 → case 0, en haut à gauche). L'ordre et
le nombre de niveaux de chaque case sont dans Assets/Resources/Data/city_style.json (facadeLevels).
Recopie aussi les sources en JPG dans docs/design/da/facades (provenance, régénération).
Usage : python3 tools/art/facade_atlas.py <dossier des facade_NN.png> Assets/Art/Textures docs/design/da/facades
"""
import glob, os, sys
from PIL import Image

COLS, ROWS, CW, CH = 4, 5, 1024, 512  # 20 façades : 4096 × 2560
# Part du haut de l'image retirée (végétation au-dessus du mur de clôture : le mur du jeu n'a que 2,2 m).
CROP_TOP = {"facade_09": 0.22}


def main(src, dst, sources):
    files = sorted(glob.glob(os.path.join(src, "facade_*.png")))[: COLS * ROWS]
    if not files:
        sys.exit(f"Aucune façade dans {src}")
    atlas = Image.new("RGB", (COLS * CW, ROWS * CH), (128, 120, 110))
    os.makedirs(sources, exist_ok=True)
    for i, path in enumerate(files):
        img = Image.open(path).convert("RGB")
        # Recadrage au format 2:1 (centré) si l'image ne l'est pas tout à fait.
        name = os.path.basename(path)[:-4]
        if name in CROP_TOP:
            w, h = img.size
            img = img.crop((0, int(h * CROP_TOP[name]), w, h))
        w, h = img.size
        if name in CROP_TOP:
            pass  # gardé entier (légèrement resserré à l'atlas) : tout le mur et son portail
        elif w / h > 2:
            nw = h * 2
            img = img.crop(((w - nw) // 2, 0, (w - nw) // 2 + nw, h))
        elif w / h < 2:
            nh = w // 2
            img = img.crop((0, h - nh, w, h))  # on garde le bas (rez-de-chaussée, trottoir)
        img.save(os.path.join(sources, os.path.basename(path).replace(".png", ".jpg")), quality=88)
        atlas.paste(img.resize((CW, CH), Image.LANCZOS), ((i % COLS) * CW, (i // COLS) * CH))
    os.makedirs(dst, exist_ok=True)
    atlas.save(os.path.join(dst, "facades_atlas.jpg"), quality=90)
    print(f"{len(files)} façades → {dst}/facades_atlas.jpg ({COLS * CW} × {ROWS * CH})")


if __name__ == "__main__":
    main(*sys.argv[1:4])
