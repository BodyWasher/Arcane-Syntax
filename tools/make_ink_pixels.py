"""The ink pixels' patterns (Core/Visuals/InkPixels.cs): one atlas, Assets/FX/InkPixelAtlas.png, 384x1280.

A row per ink material (InkStyle order: Arcane, Fire, Frost, Water, Nature, Blood, Shadow, Holy, Wind, Earth), a column per
particle kind: flow (the light one, like molten metal), crust (the heavy one, like slag), spark. Every tile is a seamless
128x128 grey pattern; a particle shows one texel of its tile under it and the pattern drifts, so the swarm reads as windows onto
one substance. The shader (InkPixel_<Material>.fx) colours it from the spell's colour.
The technique is the molten pixels of Starborn's blade boss (the user's mod).

Usage: python tools/make_ink_pixels.py
"""
import os
import numpy as np
from PIL import Image

N = 128
rng = np.random.default_rng(20261128)
STYLES = ['Arcane', 'Fire', 'Frost', 'Water', 'Nature', 'Blood', 'Shadow', 'Holy', 'Wind', 'Earth']


def octave(cx, cy=None):
    """Tileable value noise with cx x cy lattice cells (cy differs: stretched streaks)."""
    cy = cy or cx
    g = rng.random((cy, cx))
    x = np.arange(N) * cx / N
    y = np.arange(N) * cy / N
    ix0 = np.floor(x).astype(int); fx = x - ix0; ix1 = (ix0 + 1) % cx
    iy0 = np.floor(y).astype(int); fy = y - iy0; iy1 = (iy0 + 1) % cy
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    a = g[np.ix_(iy0, ix0)]; b = g[np.ix_(iy0, ix1)]; c = g[np.ix_(iy1, ix0)]; d = g[np.ix_(iy1, ix1)]
    fy = fy[:, None]; fx = fx[None, :]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def norm(v):
    return (v - v.min()) / (v.max() - v.min() + 1e-9)


def fbm(weights):
    return norm(sum(octave(*c) * w if isinstance(c, tuple) else octave(c) * w for c, w in weights))


def warp(img, amount):
    by = fbm(((4, 0.6), (8, 0.4)))
    yy, xx = np.mgrid[0:N, 0:N]
    dx = ((by - 0.5) * amount).astype(int)
    dy = ((np.roll(by, 37, axis=0) - 0.5) * amount).astype(int)
    return img[(yy + dy) % N, (xx + dx) % N]


def ridge():
    r = 1 - np.abs(fbm(((4, 0.45), (8, 0.35), (16, 0.2))) * 2 - 1)
    return np.clip((r - 0.55) / 0.45, 0, 1) ** 1.6


def cells(n, edges):
    """Tileable Voronoi: edges=True - bright borders (facets, veins), False - bright cell middles with a random tone each."""
    pts = rng.random((n, 2)) * N
    tone = rng.uniform(0.35, 1.0, n)
    yy, xx = np.mgrid[0:N, 0:N]
    d = np.full((N, N, n), 1e9)
    for k, (px, py) in enumerate(pts):
        ddx = np.abs(xx - px); ddx = np.minimum(ddx, N - ddx)
        ddy = np.abs(yy - py); ddy = np.minimum(ddy, N - ddy)
        d[:, :, k] = np.sqrt(ddx * ddx + ddy * ddy)
    s = np.sort(d, axis=2)
    if edges:
        return norm(np.clip(1 - (s[:, :, 1] - s[:, :, 0]) / 6.0, 0, 1) ** 2)
    near = np.argmin(d, axis=2)
    return norm(tone[near] * (1 - np.clip(s[:, :, 0] / (s[:, :, 1] + 1e-9), 0, 1) * 0.6))


def points(density, ground=0.35):
    g = fbm(((8, 0.5), (16, 0.5))) * ground
    p = (rng.random((N, N)) < density) * rng.uniform(0.6, 1.0, (N, N))
    return np.clip(np.maximum(g, p), 0, 1)


def waves():
    yy, xx = np.mgrid[0:N, 0:N]
    n = fbm(((4, 0.6), (8, 0.4)))
    return norm(np.sin(yy / N * 2 * np.pi * 6 + n * 6.0) * 0.5 + 0.5)


def streaks():
    return norm(octave(2, 16) * 0.6 + octave(4, 32) * 0.4) ** 1.4


def melt(amount=40, power=1.3):
    return warp(fbm(((4, 0.5), (8, 0.3), (16, 0.2))), amount) ** power


def blobs():
    v = fbm(((6, 0.6), (12, 0.4)))
    return np.clip((v - 0.4) / 0.35, 0, 1) ** 0.8


PATTERNS = {
    'Arcane': (melt, ridge, lambda: points(0.15)),
    'Fire': (melt, ridge, lambda: points(0.18)),
    'Frost': (lambda: melt(24, 1.0), lambda: cells(18, True), lambda: points(0.08, 0.2)),
    'Water': (waves, lambda: fbm(((4, 0.6), (8, 0.4))), lambda: points(0.12, 0.25)),
    'Nature': (lambda: melt(30, 1.1), lambda: cells(14, False), lambda: points(0.2)),
    'Blood': (lambda: melt(50, 1.2), blobs, lambda: points(0.1, 0.25)),
    'Shadow': (lambda: fbm(((3, 0.5), (6, 0.3), (12, 0.2))) ** 1.5, lambda: fbm(((8, 0.4), (16, 0.6))), lambda: points(0.14, 0.2)),
    'Holy': (lambda: melt(20, 0.8), lambda: cells(10, False), lambda: points(0.1, 0.3)),
    'Wind': (streaks, lambda: fbm(((16, 0.5), (32, 0.5))), lambda: norm(octave(4, 48)) ** 3),
    'Earth': (lambda: melt(30, 1.1), lambda: cells(12, False), lambda: points(0.25, 0.4)),
}

atlas = np.zeros((N * len(STYLES), N * 3, 4), np.uint8)
atlas[:, :, 3] = 255
for row, style in enumerate(STYLES):
    for col, make in enumerate(PATTERNS[style]):
        v = (np.clip(make(), 0, 1) * 255).astype(np.uint8)
        for ch in range(3):
            atlas[row * N:(row + 1) * N, col * N:(col + 1) * N, ch] = v
out = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'FX', 'InkPixelAtlas.png'))
Image.fromarray(atlas, 'RGBA').save(out)
print('saved', out)
