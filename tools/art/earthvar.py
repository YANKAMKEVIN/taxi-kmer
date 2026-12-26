"""Texture tuilable de variation de la terre (lot visible 9) : bruit de valeur périodique, teinte chaude/sombre selon
la valeur, alpha plus fort loin du milieu. Posée en un seul grand décalque sous les routes (WorldBuilder → EarthVariation).
Usage : python3 tools/art/earthvar.py  → Assets/Resources/Art/Textures/earthvar.png (256 × 256, sans dépendance hors Pillow)."""
import math
import random
from PIL import Image

N = 256


def lattice(cells, seed):
    rng = random.Random(seed)
    return [[rng.random() for _ in range(cells)] for _ in range(cells)]


def smooth(t):
    return t * t * (3 - 2 * t)


def sample(grid, cells, x, y):
    fx, fy = x * cells, y * cells
    x0, y0 = int(fx) % cells, int(fy) % cells
    x1, y1 = (x0 + 1) % cells, (y0 + 1) % cells
    tx, ty = smooth(fx - int(fx)), smooth(fy - int(fy))
    a = grid[y0][x0] * (1 - tx) + grid[y0][x1] * tx
    b = grid[y1][x0] * (1 - tx) + grid[y1][x1] * tx
    return a * (1 - ty) + b * ty


def main():
    octaves = [(3, 0.5, 11), (6, 0.3, 23), (12, 0.14, 37), (24, 0.06, 41)]
    grids = [(c, w, lattice(c, s)) for c, w, s in octaves]
    img = Image.new("RGBA", (N, N))
    px = img.load()
    dark, light = (74, 33, 18), (232, 148, 98)
    for j in range(N):
        for i in range(N):
            v = sum(w * sample(g, c, i / N, j / N) for c, w, g in grids)  # 0..1
            v = max(0.0, min(1.0, (v - 0.5) * 2.1 + 0.5))
            k = v
            rgb = tuple(int(dark[c] + (light[c] - dark[c]) * k) for c in range(3))
            a = int(255 * min(0.42, 0.9 * abs(2 * v - 1) ** 1.3))
            px[i, j] = rgb + (a,)
    img.save("Assets/Resources/Art/Textures/earthvar.png")


if __name__ == "__main__":
    main()
