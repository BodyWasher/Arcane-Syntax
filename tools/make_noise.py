"""Seamless noise for the ink material shaders: Assets/FX/Noise.png, 128x128, opaque.

  R - smooth fbm (flames, smoke, dissolving)
  G - fine grain (dust, frost sparkle, crumbs)
  B - cells: bright on cell borders, dark in cell middles (crystals, veins, scales)

Usage: python tools/make_noise.py
"""
import os
import numpy as np
from PIL import Image

N = 128
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'FX', 'Noise.png')
rng = np.random.default_rng(7)


def value_noise(freq):
    """Tileable smooth value noise: random lattice freq x freq, smoothstep interpolation, wraps around."""
    grid = rng.random((freq, freq))
    xs = np.arange(N) * freq / N
    i0 = np.floor(xs).astype(int)
    f = xs - i0
    f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % freq
    a = grid[np.ix_(i0, i0)]
    b = grid[np.ix_(i0, i1)]
    c = grid[np.ix_(i1, i0)]
    d = grid[np.ix_(i1, i1)]
    fy, fx = f[:, None], f[None, :]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(base, octaves):
    total, amp, norm = np.zeros((N, N)), 1.0, 0.0
    for o in range(octaves):
        total += value_noise(base * 2 ** o) * amp
        norm += amp
        amp *= 0.5
    return total / norm


def cells(count):
    """Tileable Worley noise: F2 - F1 (borders bright)."""
    pts = rng.random((count, 2)) * N
    yy, xx = np.mgrid[0:N, 0:N]
    d = []
    for px, py in pts:
        dx = np.abs(xx - px); dx = np.minimum(dx, N - dx)
        dy = np.abs(yy - py); dy = np.minimum(dy, N - dy)
        d.append(np.sqrt(dx * dx + dy * dy))
    d = np.sort(np.stack(d), axis=0)
    e = d[1] - d[0]
    return 1.0 - np.clip(e / np.percentile(e, 95), 0, 1)


def norm(a):
    a = a - a.min()
    return a / a.max()


r = norm(fbm(4, 5))
g = norm(fbm(16, 3))
b = norm(cells(28))
img = np.stack([r, g, b, np.ones_like(r)], axis=-1)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
Image.fromarray((img * 255).astype(np.uint8), 'RGBA').save(OUT)
print('ok', os.path.normpath(OUT))
