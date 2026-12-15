"""
Sótano 6: generador de texturas sin costuras (albedo + normal) para los escenarios.

Todo es procedural con numpy (ruido periódico por FFT), así que cada textura repite sin costura.
Se puede ejecutar:
  - con Python normal:      python s6_textures.py <carpeta_salida> [tamaño]   (necesita numpy y Pillow)
  - dentro de Blender:      exec del archivo y llamar a generate_all(carpeta, tamaño, save_blender)

Salida: <nombre>.png (color) y <nombre>_n.png (normal, formato OpenGL/Unity) por cada superficie.
Una textura cubre 2 × 2 m del mundo.
"""
import math
import os
import sys

import numpy as np

N = 1024


# ---------------------------------------------------------------- ruido básico

def _freq(n):
    f = np.fft.fftfreq(n) * n
    fx, fy = np.meshgrid(f, f)
    return np.sqrt(fx * fx + fy * fy), fx, fy


def fbm(seed, n, beta=2.0, lo=1.0, hi=None, aniso=(1.0, 1.0)):
    """Ruido periódico 1/f^beta, normalizado a 0..1. aniso estira el ruido (x, y)."""
    rng = np.random.default_rng(seed)
    white = rng.standard_normal((n, n))
    r, fx, fy = _freq(n)
    r = np.sqrt((fx * aniso[0]) ** 2 + (fy * aniso[1]) ** 2)
    r[0, 0] = 1.0
    filt = 1.0 / np.power(r, beta / 2.0)
    filt[r < lo] = 0.0
    if hi:
        filt *= np.exp(-(r / hi) ** 2)
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * filt))
    out -= out.min()
    out /= max(out.max(), 1e-6)
    return out


def blur(a, sigma):
    """Desenfoque gaussiano periódico."""
    n = a.shape[0]
    r, fx, fy = _freq(n)
    g = np.exp(-0.5 * (r * sigma * 2 * math.pi / n) ** 2)
    return np.real(np.fft.ifft2(np.fft.fft2(a) * g))


def ridged(seed, n, lo=2.0, hi=60.0):
    """Líneas finas tipo grieta."""
    a = fbm(seed, n, beta=2.2, lo=lo, hi=hi)
    return 1.0 - np.clip(np.abs(a - 0.5) * 40.0, 0, 1)


def coords(n):
    v = (np.arange(n) + 0.5) / n
    x, y = np.meshgrid(v, v)
    return x, y  # y = 0 arriba de la imagen


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    t = t[..., None] if np.ndim(t) == 2 else t
    return a * (1 - t) + b * t


def col(rgb, n):
    return np.ones((n, n, 3)) * np.array(rgb, dtype=float)


def normal_from_height(h, strength=4.0):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -dx, dy, np.ones_like(h)  # verde hacia arriba (OpenGL / Unity)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / l, ny / l, nz / l], axis=-1) * 0.5 + 0.5


def drips(seed, n, top_bias=0.7):
    """Manchas de humedad que chorrean de arriba hacia abajo."""
    streak = fbm(seed, n, beta=2.0, lo=2.0, aniso=(1.0, 0.08))
    x, y = coords(n)
    fade = 1.0 - smooth(0.0, 1.0, y) * top_bias
    return smooth(0.55, 0.85, streak) * fade


def grid_lines(n, cells_x, cells_y, width, offset_rows=False):
    x, y = coords(n)
    gy = y * cells_y
    row = np.floor(gy)
    gx = x * cells_x + (np.where(row % 2 == 1, 0.5, 0.0) if offset_rows else 0.0)
    fx = gx - np.floor(gx)
    fy = gy - row
    d = np.minimum(np.minimum(fx, 1 - fx) / cells_x * n, np.minimum(fy, 1 - fy) / cells_y * n) * 0 + \
        np.minimum(np.minimum(fx, 1 - fx) * (n / cells_x), np.minimum(fy, 1 - fy) * (n / cells_y))
    lines = 1.0 - smooth(width * 0.5, width * 0.5 + 1.5, d)
    cell_id = (np.floor(gx) % cells_x) + row * cells_x
    return lines, cell_id, fx, fy


def cell_random(cell_id, seed):
    ids = cell_id.astype(np.int64)
    return ((ids * 7919 + seed * 104729) % 1000) / 1000.0


# ---------------------------------------------------------------- superficies

def concrete_wall(n, s=1):
    base = col((0.52, 0.5, 0.45), n)
    m = fbm(s, n, 2.2, lo=2)
    fine = fbm(s + 1, n, 1.2, lo=40)
    a = base * (0.75 + 0.35 * m[..., None]) * (0.9 + 0.15 * fine[..., None])
    a = mix(a, col((0.33, 0.27, 0.17), n), drips(s + 2, n) * 0.75)
    pits = smooth(0.82, 0.9, fbm(s + 3, n, 0.6, lo=100))
    a *= (1 - 0.5 * pits)[..., None]
    h = m * 0.3 + fine * 0.15 - pits * 0.6
    return a, h, 2.5


def concrete_floor(n, s=11):
    a, h, _ = concrete_wall(n, s)
    a *= 0.62
    cracks = ridged(s + 5, n) * smooth(0.4, 0.7, fbm(s + 6, n, 2.0, lo=1))
    oil = smooth(0.62, 0.8, fbm(s + 7, n, 2.6, lo=1.5))
    a = mix(a, col((0.06, 0.05, 0.04), n), np.maximum(cracks * 0.9, oil * 0.55))
    return a, h - cracks * 0.8, 3.0


def mud_floor(n, s=21):
    m = fbm(s, n, 2.4, lo=1)
    stones = smooth(0.6, 0.66, fbm(s + 1, n, 1.4, lo=12, hi=120))
    a = mix(col((0.2, 0.15, 0.1), n), col((0.32, 0.26, 0.18), n), m)
    a = mix(a, col((0.38, 0.36, 0.32), n), stones * 0.8)
    wet = smooth(0.55, 0.75, fbm(s + 2, n, 2.8, lo=1))
    a *= (1 - 0.35 * wet)[..., None]
    return a, m * 0.5 + stones * 0.7, 3.5


def ceiling_tiles(n, s=31):
    lines, cid, fx, fy = grid_lines(n, 3, 3, 10)
    tone = 0.85 + 0.1 * cell_random(cid, s)
    a = col((0.78, 0.76, 0.68), n) * tone[..., None]
    a *= (0.92 + 0.1 * fbm(s, n, 0.8, lo=60))[..., None]
    stain = fbm(s + 1, n, 2.6, lo=1)
    ring = np.exp(-((stain - 0.72) * 30) ** 2)
    a = mix(a, col((0.45, 0.33, 0.18), n), smooth(0.68, 0.8, stain) * 0.55 + ring * 0.4)
    a = mix(a, col((0.32, 0.31, 0.3), n), lines)
    return a, (1 - lines) * 0.6, 3.0


def brick(n, s=41):
    lines, cid, fx, fy = grid_lines(n, 4, 8, 12, offset_rows=True)
    r = cell_random(cid, s)
    base = mix(col((0.42, 0.18, 0.12), n), col((0.3, 0.14, 0.1), n), r)
    base *= (0.8 + 0.35 * fbm(s, n, 1.4, lo=20))[..., None]
    soot = smooth(0.4, 0.8, fbm(s + 1, n, 2.2, lo=1)) * 0.6
    base = mix(base, col((0.05, 0.04, 0.035), n), soot)
    moss = smooth(0.7, 0.85, fbm(s + 2, n, 2.4, lo=1)) * (1 - coords(n)[1]) * 0.6
    base = mix(base, col((0.12, 0.16, 0.06), n), moss)
    a = mix(base, col((0.22, 0.21, 0.19), n), lines)
    a = mix(a, col((0.3, 0.24, 0.14), n), drips(s + 3, n) * 0.5)
    h = (1 - lines) * 0.8 + fbm(s + 4, n, 1.6, lo=10) * 0.2
    return a, h, 4.0


def wallpaper_house(n, s=51):
    x, y = coords(n)
    stripes = smooth(0.45, 0.5, np.abs(np.sin(x * math.pi * 10)))
    diamonds = smooth(0.82, 0.88, np.abs(np.sin((x * 10 + y * 10) * math.pi)) * np.abs(np.sin((x * 10 - y * 10) * math.pi)) * 4)
    a = mix(col((0.44, 0.47, 0.36), n), col((0.62, 0.6, 0.48), n), stripes)
    a = mix(a, col((0.55, 0.32, 0.28), n), diamonds * 0.45)
    a *= (0.85 + 0.2 * fbm(s, n, 1.8, lo=2))[..., None]
    peel_n = fbm(s + 1, n, 2.4, lo=1)
    peel = smooth(0.74, 0.76, peel_n)
    edge = np.exp(-((peel_n - 0.745) * 120) ** 2)
    a = mix(a, col((0.6, 0.57, 0.5), n) * (0.85 + 0.2 * fbm(s + 2, n, 1, lo=50))[..., None], peel)
    a = mix(a, col((0.3, 0.22, 0.12), n), edge * 0.7)
    a = mix(a, col((0.3, 0.25, 0.15), n), drips(s + 3, n) * 0.6)
    return a, -peel * 0.4 + edge * 0.3, 3.0


def wood_floor(n, s=61):
    x, y = coords(n)
    planks = 8
    gy = y * planks
    row = np.floor(gy)
    shift = cell_random(row, s)
    gx = x * 2 + shift
    seg = np.floor(gx)
    fy = gy - row
    fx = gx - seg
    gap = np.maximum(1 - smooth(0.0, 0.03, np.minimum(fy, 1 - fy)), 1 - smooth(0.0, 0.006, np.minimum(fx, 1 - fx)))
    grain = fbm(s + 1, n, 2.0, lo=2, aniso=(0.05, 1.0))
    rings = 0.5 + 0.5 * np.sin(grain * 40)
    tone = cell_random(row * 3 + seg, s + 2)
    a = mix(col((0.3, 0.17, 0.09), n), col((0.45, 0.28, 0.15), n), tone)
    a *= (0.75 + 0.3 * rings)[..., None]
    a = mix(a, col((0.08, 0.05, 0.03), n), smooth(0.6, 0.8, fbm(s + 3, n, 2.4, lo=1)) * 0.5)
    a = mix(a, col((0.03, 0.02, 0.01), n), gap)
    return a, (1 - gap) * 0.7 + rings * 0.1, 3.0


def plaster_ceiling(n, s=71):
    m = fbm(s, n, 2.0, lo=2)
    a = col((0.7, 0.68, 0.62), n) * (0.85 + 0.15 * m[..., None])
    cracks = ridged(s + 1, n) * smooth(0.5, 0.7, fbm(s + 2, n, 2, lo=1))
    stain = smooth(0.65, 0.85, fbm(s + 3, n, 2.6, lo=1))
    a = mix(a, col((0.42, 0.33, 0.2), n), stain * 0.5)
    a = mix(a, col((0.15, 0.13, 0.1), n), cracks * 0.8)
    return a, m * 0.2 - cracks * 0.6, 2.0


def hospital_tiles(n, s=81):
    lines, cid, fx, fy = grid_lines(n, 10, 10, 5)
    r = cell_random(cid, s)
    a = col((0.72, 0.76, 0.72), n) * (0.9 + 0.1 * r)[..., None]
    broken = (r > 0.96).astype(float)
    a = mix(a, col((0.35, 0.35, 0.32), n), broken)
    mold = smooth(0.62, 0.85, fbm(s + 1, n, 2.4, lo=1))
    a = mix(a, col((0.2, 0.26, 0.15), n), mold * 0.6)
    grout = mix(col((0.4, 0.4, 0.36), n), col((0.12, 0.12, 0.08), n), mold)
    a = mix(a, grout, lines)
    a = mix(a, col((0.25, 0.2, 0.12), n), drips(s + 2, n) * 0.55)
    h = (1 - lines) * 0.6 - broken * 0.5
    return a, h, 3.0


def checker_floor(n, s=91):
    x, y = coords(n)
    k = ((np.floor(x * 8) + np.floor(y * 8)) % 2)
    a = mix(col((0.62, 0.62, 0.52), n), col((0.14, 0.24, 0.2), n), k)
    wear = fbm(s, n, 1.8, lo=3)
    a *= (0.75 + 0.3 * wear)[..., None]
    scuff = smooth(0.7, 0.9, fbm(s + 1, n, 1.2, lo=20, aniso=(1, 0.2)))
    a = mix(a, col((0.08, 0.08, 0.07), n), scuff * 0.5)
    a = mix(a, col((0.1, 0.09, 0.06), n), smooth(0.66, 0.85, fbm(s + 2, n, 2.6, lo=1)) * 0.5)
    lines, _, _, _ = grid_lines(n, 8, 8, 2)
    a = mix(a, col((0.1, 0.1, 0.1), n), lines * 0.6)
    return a, wear * 0.15 - lines * 0.3, 2.0


def plaster_cracked(n, s=101):
    m = fbm(s, n, 2.2, lo=1.5)
    a = mix(col((0.4, 0.46, 0.5), n), col((0.55, 0.58, 0.6), n), m)
    peel_n = fbm(s + 1, n, 2.3, lo=1)
    peel = smooth(0.7, 0.72, peel_n)
    a = mix(a, col((0.62, 0.6, 0.55), n) * (0.85 + 0.2 * fbm(s + 9, n, 1.0, lo=40))[..., None], peel)
    a = mix(a, col((0.2, 0.18, 0.15), n), np.exp(-((peel_n - 0.71) * 150) ** 2) * 0.7)
    cracks = ridged(s + 2, n, lo=1.5) * smooth(0.35, 0.6, fbm(s + 3, n, 2, lo=1))
    a = mix(a, col((0.06, 0.06, 0.06), n), cracks)
    a = mix(a, col((0.28, 0.25, 0.18), n), drips(s + 4, n) * 0.7)
    return a, m * 0.2 - cracks * 0.7 - peel * 0.5, 3.0


def hotel_wallpaper(n, s=111):
    x, y = coords(n)
    u, v = x * 6, y * 4
    fu, fv = u - np.floor(u) - 0.5, v - np.floor(v) - 0.5
    shape = np.sqrt((fu * 1.6) ** 2 + (fv * 1.0) ** 2)
    petal = np.abs(np.sin(np.arctan2(fv, fu) * 3)) * 0.18 + 0.18
    motif = 1 - smooth(petal - 0.02, petal, shape)
    ring = np.exp(-((shape - 0.38) * 25) ** 2)
    a = col((0.45, 0.06, 0.08), n)
    a = mix(a, col((0.7, 0.48, 0.2), n), np.clip(motif * 0.75 + ring * 0.5, 0, 1))
    a *= (0.8 + 0.25 * fbm(s, n, 1.8, lo=2))[..., None]
    fade = smooth(0.55, 0.9, fbm(s + 1, n, 2.4, lo=1))
    a = mix(a, col((0.38, 0.22, 0.2), n), fade * 0.5)
    a = mix(a, col((0.12, 0.05, 0.03), n), drips(s + 2, n) * 0.6)
    return a, motif * 0.2, 2.0


def hotel_carpet(n, s=121):
    x, y = coords(n)
    u, v = x * 8, y * 8
    hexes = (np.abs(np.sin(u * math.pi)) + np.abs(np.sin((u * 0.5 + v * 0.866) * math.pi)) + np.abs(np.sin((u * 0.5 - v * 0.866) * math.pi))) / 3
    a = mix(col((0.36, 0.07, 0.05), n), col((0.65, 0.36, 0.1), n), smooth(0.62, 0.66, hexes))
    a = mix(a, col((0.06, 0.03, 0.02), n), smooth(0.3, 0.34, 1 - hexes) * 0.0 + smooth(0.86, 0.9, hexes))
    fiber = fbm(s, n, 0.4, lo=200)
    a *= (0.75 + 0.35 * fiber)[..., None]
    a = mix(a, col((0.08, 0.04, 0.02), n), smooth(0.65, 0.85, fbm(s + 1, n, 2.5, lo=1)) * 0.6)
    return a, fiber * 0.3, 1.5


def metal_panels(n, s=131):
    lines, cid, fx, fy = grid_lines(n, 2, 2, 8)
    r = cell_random(cid, s)
    a = col((0.17, 0.18, 0.19), n) * (0.85 + 0.25 * r)[..., None]
    scratches = smooth(0.92, 0.97, fbm(s, n, 0.8, lo=30, aniso=(1, 0.03)))
    a = mix(a, col((0.4, 0.4, 0.4), n), scratches * 0.6)
    edge = np.minimum(np.minimum(fx, 1 - fx), np.minimum(fy, 1 - fy))
    rust = smooth(0.55, 0.8, fbm(s + 1, n, 2.2, lo=2) + (0.08 - np.clip(edge, 0, 0.08)) * 3)
    a = mix(a, col((0.3, 0.12, 0.05), n), rust * 0.8)
    rx = (fx * (n / 2)) % (n / 2)
    rivet = np.zeros((n, n))
    for cx in (0.06, 0.94):
        for cy in (0.06, 0.94):
            rivet = np.maximum(rivet, 1 - smooth(4, 7, np.sqrt(((fx - cx) * n / 2) ** 2 + ((fy - cy) * n / 2) ** 2)))
    a = mix(a, col((0.32, 0.32, 0.3), n), rivet)
    a = mix(a, col((0.02, 0.02, 0.02), n), lines)
    return a, (1 - lines) * 0.5 + rivet * 0.5 - scratches * 0.1, 3.0


def tent_stripes(n, s=141):
    x, y = coords(n)
    stripe = smooth(0.48, 0.52, (x * 6) % 1.0)
    a = mix(col((0.5, 0.05, 0.06), n), col((0.72, 0.66, 0.52), n), stripe)
    weave = (np.sin(x * n * 0.9) * np.sin(y * n * 0.9)) * 0.5 + 0.5
    a *= (0.85 + 0.12 * weave)[..., None]
    a *= (0.8 + 0.25 * fbm(s, n, 1.6, lo=3, aniso=(0.3, 1)))[..., None]
    dirt = smooth(0.4, 1.0, y) * smooth(0.4, 0.8, fbm(s + 1, n, 2.2, lo=1))
    a = mix(a, col((0.12, 0.08, 0.04), n), dirt * 0.8)
    a = mix(a, col((0.15, 0.1, 0.06), n), drips(s + 2, n) * 0.4)
    folds = fbm(s + 3, n, 2.0, lo=2, aniso=(1, 0.05))
    return a, weave * 0.1 + folds * 0.6, 3.0


def stage_floor(n, s=151):
    a = col((0.09, 0.09, 0.1), n) * (0.8 + 0.4 * fbm(s, n, 1.6, lo=4))[..., None]
    scuff = smooth(0.75, 0.95, fbm(s + 1, n, 1.0, lo=20, aniso=(1, 0.15)))
    a = mix(a, col((0.18, 0.18, 0.18), n), scuff * 0.5)
    x, y = coords(n)
    tape_r = 1 - smooth(0.004, 0.008, np.abs(x - 0.3))
    tape_b = 1 - smooth(0.004, 0.008, np.abs(y - 0.7))
    a = mix(a, col((0.55, 0.06, 0.06), n), tape_r)
    a = mix(a, col((0.08, 0.15, 0.6), n), tape_b)
    return a, scuff * 0.1 + (tape_r + tape_b) * 0.2, 1.5


def acoustic_panels(n, s=161):
    lines, cid, fx, fy = grid_lines(n, 2, 3, 10)
    r = cell_random(cid, s)
    a = col((0.13, 0.14, 0.24), n) * (0.8 + 0.3 * r)[..., None]
    fabric = fbm(s, n, 0.5, lo=150)
    a *= (0.8 + 0.3 * fabric)[..., None]
    tear = smooth(0.8, 0.83, fbm(s + 1, n, 2.2, lo=2))
    a = mix(a, col((0.35, 0.3, 0.2), n), tear)
    a = mix(a, col((0.01, 0.01, 0.015), n), lines)
    pillow = np.sin(fx * math.pi) * np.sin(fy * math.pi)
    return a, pillow * 0.8 - tear * 0.3, 2.5



# ---------------------------------------------------------------- casa de Fede (referencias de sus videos)

def grime(s, n, amount=0.35):
    """Suciedad suave para que lo blanco no se vea de plástico."""
    return smooth(0.55, 0.9, fbm(s, n, 2.4, lo=1)) * amount


def white_paint(n, s=201):
    m = fbm(s, n, 2.0, lo=2)
    a = col((0.8, 0.79, 0.76), n) * (0.94 + 0.06 * m[..., None])
    a = mix(a, col((0.55, 0.52, 0.46), n), grime(s + 1, n, 0.3))
    a = mix(a, col((0.42, 0.38, 0.32), n), drips(s + 2, n) * 0.25)
    marks = smooth(0.93, 0.97, fbm(s + 3, n, 0.9, lo=25, aniso=(1, 0.25)))
    a = mix(a, col((0.5, 0.48, 0.45), n), marks * 0.35)
    return a, m * 0.08, 1.0


def ceiling_white(n, s=211):
    m = fbm(s, n, 2.0, lo=2)
    a = col((0.82, 0.81, 0.79), n) * (0.95 + 0.05 * m[..., None])
    a = mix(a, col((0.6, 0.55, 0.45), n), smooth(0.7, 0.92, fbm(s + 1, n, 2.6, lo=1)) * 0.35)
    return a, m * 0.05, 0.8


def floor_tile_grey(n, s=221):
    lines, cid, fx, fy = grid_lines(n, 3, 3, 3)
    r = cell_random(cid, s)
    a = col((0.62, 0.62, 0.6), n) * (0.95 + 0.06 * r)[..., None]
    a *= (0.94 + 0.08 * fbm(s, n, 1.6, lo=6))[..., None]
    scuff = smooth(0.75, 0.92, fbm(s + 1, n, 1.2, lo=12, aniso=(1, 0.3)))
    a = mix(a, col((0.32, 0.31, 0.29), n), scuff * 0.35)
    a = mix(a, col((0.3, 0.3, 0.29), n), lines * 0.8)
    return a, (1 - lines) * 0.3, 1.5


def stone_slate(n, s=231):
    x, y = coords(n)
    rows = 14
    gy = y * rows
    row = np.floor(gy)
    shift = cell_random(row, s)
    gx = x * (2 + np.floor(shift * 3)) + shift
    seg = np.floor(gx)
    fy, fx = gy - row, gx - seg
    gap = np.maximum(1 - smooth(0.0, 0.08, np.minimum(fy, 1 - fy)), 1 - smooth(0.0, 0.015, np.minimum(fx, 1 - fx)))
    tone = cell_random(row * 5 + seg, s + 1)
    a = mix(col((0.16, 0.16, 0.17), n), col((0.3, 0.29, 0.28), n), tone)
    rough = fbm(s + 2, n, 1.2, lo=15, aniso=(0.2, 1))
    a *= (0.8 + 0.35 * rough)[..., None]
    a = mix(a, col((0.05, 0.05, 0.05), n), gap)
    return a, (1 - gap) * 0.7 + rough * 0.3, 4.0


def wood_warm(n, s=241):
    x, y = coords(n)
    planks = 10
    gy = y * planks
    row = np.floor(gy)
    gx = x * 1.5 + cell_random(row, s)
    seg = np.floor(gx)
    fy, fx = gy - row, gx - seg
    gap = np.maximum(1 - smooth(0.0, 0.02, np.minimum(fy, 1 - fy)), 1 - smooth(0.0, 0.004, np.minimum(fx, 1 - fx)))
    grain = fbm(s + 1, n, 2.0, lo=2, aniso=(0.04, 1.0))
    rings = 0.5 + 0.5 * np.sin(grain * 35)
    tone = cell_random(row * 3 + seg, s + 2)
    a = mix(col((0.5, 0.31, 0.16), n), col((0.62, 0.42, 0.24), n), tone)
    a *= (0.82 + 0.22 * rings)[..., None]
    a = mix(a, col((0.25, 0.15, 0.08), n), grime(s + 3, n, 0.25))
    a = mix(a, col((0.1, 0.06, 0.03), n), gap)
    return a, (1 - gap) * 0.6 + rings * 0.08, 2.0


def bath_tile(n, s=251):
    lines, cid, fx, fy = grid_lines(n, 2, 4, 3)
    r = cell_random(cid, s)
    m = fbm(s, n, 1.8, lo=4)
    a = col((0.42, 0.43, 0.43), n) * (0.85 + 0.15 * m + 0.06 * r)[..., None]
    a = mix(a, col((0.25, 0.26, 0.24), n), grime(s + 1, n, 0.3))
    a = mix(a, col((0.2, 0.2, 0.2), n), lines * 0.8)
    return a, (1 - lines) * 0.25 + m * 0.1, 1.5


def red_paint(n, s=261):
    m = fbm(s, n, 2.2, lo=1.5)
    fine = fbm(s + 1, n, 1.0, lo=40)
    a = mix(col((0.45, 0.04, 0.03), n), col((0.62, 0.1, 0.06), n), m)
    a *= (0.85 + 0.25 * fine)[..., None]
    chip = smooth(0.78, 0.8, fbm(s + 2, n, 2.3, lo=1))
    a = mix(a, col((0.45, 0.43, 0.4), n), chip)
    a = mix(a, col((0.15, 0.02, 0.02), n), drips(s + 3, n) * 0.5)
    return a, m * 0.3 + fine * 0.2 - chip * 0.4, 3.0


def bunker_plaster(n, s=271):
    m = fbm(s, n, 2.2, lo=1.5)
    a = mix(col((0.62, 0.58, 0.48), n), col((0.74, 0.7, 0.6), n), m)
    a = mix(a, col((0.38, 0.33, 0.24), n), smooth(0.62, 0.9, fbm(s + 1, n, 2.6, lo=1)) * 0.55)
    a = mix(a, col((0.3, 0.26, 0.18), n), drips(s + 2, n) * 0.6)
    spots = smooth(0.9, 0.93, fbm(s + 3, n, 0.6, lo=60))
    a = mix(a, col((0.2, 0.18, 0.14), n), spots * 0.6)
    return a, m * 0.25, 2.5


def stripes_redblue(n, s=281):
    x, y = coords(n)
    k = np.floor(x * 8) % 2
    a = mix(col((0.72, 0.09, 0.1), n), col((0.08, 0.1, 0.35), n), k)
    a *= (0.88 + 0.15 * fbm(s, n, 1.6, lo=4))[..., None]
    a = mix(a, col((0.2, 0.15, 0.12), n), grime(s + 1, n, 0.35))
    a = mix(a, col((0.15, 0.1, 0.08), n), drips(s + 2, n) * 0.35)
    return a, fbm(s + 3, n, 1.0, lo=30) * 0.1, 1.0


def sky_wall(n, s=291):
    x, y = coords(n)
    clouds = smooth(0.5, 0.85, fbm(s, n, 3.4, lo=1.0, hi=12, aniso=(0.5, 1)))
    a = mix(col((0.42, 0.66, 0.85), n), col((0.88, 0.9, 0.92), n), clouds * 0.8)
    a = mix(a, col((0.25, 0.3, 0.32), n), grime(s + 1, n, 0.25))
    return a, clouds * 0.03, 0.5


def asphalt(n, s=301):
    m = fbm(s, n, 1.2, lo=20)
    a = col((0.17, 0.17, 0.18), n) * (0.75 + 0.45 * m)[..., None]
    stones = smooth(0.85, 0.9, fbm(s + 1, n, 0.2, lo=150))
    a = mix(a, col((0.38, 0.37, 0.35), n), stones * 0.6)
    a = mix(a, col((0.08, 0.08, 0.08), n), smooth(0.6, 0.85, fbm(s + 2, n, 2.4, lo=1)) * 0.5)
    return a, m * 0.4 + stones * 0.3, 3.0


def tile_white_black(n, s=311):
    lines, cid, fx, fy = grid_lines(n, 10, 10, 6)
    r = cell_random(cid, s)
    a = col((0.86, 0.86, 0.84), n) * (0.95 + 0.05 * r)[..., None]
    a = mix(a, col((0.55, 0.52, 0.45), n), grime(s + 1, n, 0.3))
    a = mix(a, col((0.03, 0.03, 0.03), n), lines)
    return a, (1 - lines) * 0.5, 2.0


def eyes_wall(n, s=321):
    x, y = coords(n)
    a = col((0.035, 0.035, 0.04), n)
    h = np.zeros((n, n))
    rng = np.random.default_rng(s)
    for _ in range(9):
        cx, cy = rng.random(), rng.random()
        rx = 0.07 + rng.random() * 0.1
        ry = rx * (0.45 + rng.random() * 0.15)
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                dx, dy = (x - cx - ox) / rx, (y - cy - oy) / ry
                d = np.sqrt(dx * dx + dy * dy)
                eye = 1 - smooth(0.92, 1.0, d)
                rim = np.exp(-((d - 1.05) * 8) ** 2)
                rr = np.sqrt(((x - cx - ox) / ry) ** 2 + ((y - cy - oy) / ry) ** 2)
                iris = 1 - smooth(0.78, 0.84, rr)
                pupil = 1 - smooth(0.32, 0.37, rr)
                glint = 1 - smooth(0.08, 0.12, np.sqrt(((x - cx - ox) / ry + 0.3) ** 2 + ((y - cy - oy) / ry + 0.3) ** 2))
                a = mix(a, col((0.3, 0.28, 0.26), n), rim * 0.8)
                a = mix(a, col((0.85, 0.82, 0.76), n), eye)
                a = mix(a, col((0.35, 0.22, 0.08), n), eye * iris)
                a = mix(a, col((0.0, 0.0, 0.0), n), eye * pupil)
                a = mix(a, col((1, 1, 1), n), eye * glint * 0.9)
                h += eye * 0.5 + rim * 0.5
    return a, h, 3.0


def hotel_pale(n, s=331):
    x, y = coords(n)
    stripes = smooth(0.48, 0.5, np.abs(np.sin(x * math.pi * 14)))
    a = mix(col((0.74, 0.64, 0.4), n), col((0.8, 0.71, 0.47), n), stripes * 0.5)
    a *= (0.9 + 0.1 * fbm(s, n, 1.8, lo=2))[..., None]
    a = mix(a, col((0.45, 0.36, 0.2), n), drips(s + 1, n) * 0.4)
    return a, stripes * 0.05, 1.0


def red_carpet(n, s=341):
    fiber = fbm(s, n, 0.4, lo=200)
    a = col((0.42, 0.04, 0.05), n) * (0.75 + 0.35 * fiber)[..., None]
    a = mix(a, col((0.15, 0.02, 0.02), n), smooth(0.62, 0.88, fbm(s + 1, n, 2.5, lo=1)) * 0.5)
    return a, fiber * 0.3, 1.5


def yellow_chevron(n, s=351):
    x, y = coords(n)
    cols_ = 6
    u = x * cols_
    fu = u - np.floor(u)
    v = y * 8 + np.abs(fu - 0.5) * 1.2
    chev = smooth(0.42, 0.48, np.abs((v - np.floor(v)) - 0.5)) * (1 - smooth(0.36, 0.42, np.abs(fu - 0.5)))
    lane = 1 - smooth(0.0, 0.03, np.minimum(fu, 1 - fu))
    a = col((0.72, 0.63, 0.3), n)
    a = mix(a, col((0.84, 0.77, 0.47), n), chev * 0.75)
    a = mix(a, col((0.62, 0.52, 0.22), n), lane * 0.5)
    a *= (0.88 + 0.14 * fbm(s, n, 1.8, lo=2))[..., None]
    a = mix(a, col((0.42, 0.33, 0.14), n), drips(s + 1, n) * 0.45)
    return a, chev * 0.06, 1.0


def yellow_carpet(n, s=361):
    fiber = fbm(s, n, 0.4, lo=200)
    a = col((0.68, 0.58, 0.24), n) * (0.8 + 0.3 * fiber)[..., None]
    damp = smooth(0.58, 0.85, fbm(s + 1, n, 2.5, lo=1))
    a = mix(a, col((0.42, 0.35, 0.14), n), damp * 0.6)
    return a, fiber * 0.3, 1.5


def grass(n, s=371):
    blades = fbm(s, n, 0.6, lo=120, aniso=(1, 0.3))
    patch = fbm(s + 1, n, 2.2, lo=1.5)
    a = mix(col((0.08, 0.2, 0.05), n), col((0.2, 0.36, 0.1), n), blades)
    a = mix(a, col((0.25, 0.22, 0.1), n), smooth(0.65, 0.85, patch) * 0.5)
    return a, blades * 0.6, 3.0


def wall_white_green(n, s=381):
    """Muro del jardín: aplanado blanco sucio por la lluvia."""
    m = fbm(s, n, 2.0, lo=2)
    a = col((0.76, 0.76, 0.72), n) * (0.9 + 0.1 * m[..., None])
    a = mix(a, col((0.35, 0.36, 0.3), n), drips(s + 1, n, 0.2) * 0.6)
    a = mix(a, col((0.25, 0.3, 0.18), n), smooth(0.7, 0.9, fbm(s + 2, n, 2.4, lo=1)) * (coords(n)[1]) * 0.6)
    return a, m * 0.2, 2.0


SURFACES = {
    "concrete_wall": concrete_wall,
    "concrete_floor": concrete_floor,
    "mud_floor": mud_floor,
    "ceiling_tiles": ceiling_tiles,
    "brick": brick,
    "wallpaper_house": wallpaper_house,
    "wood_floor": wood_floor,
    "plaster_ceiling": plaster_ceiling,
    "hospital_tiles": hospital_tiles,
    "checker_floor": checker_floor,
    "plaster_cracked": plaster_cracked,
    "hotel_wallpaper": hotel_wallpaper,
    "hotel_carpet": hotel_carpet,
    "metal_panels": metal_panels,
    "tent_stripes": tent_stripes,
    "stage_floor": stage_floor,
    "acoustic_panels": acoustic_panels,
    "white_paint": white_paint,
    "ceiling_white": ceiling_white,
    "floor_tile_grey": floor_tile_grey,
    "stone_slate": stone_slate,
    "wood_warm": wood_warm,
    "bath_tile": bath_tile,
    "red_paint": red_paint,
    "bunker_plaster": bunker_plaster,
    "stripes_redblue": stripes_redblue,
    "sky_wall": sky_wall,
    "asphalt": asphalt,
    "tile_white_black": tile_white_black,
    "eyes_wall": eyes_wall,
    "hotel_pale": hotel_pale,
    "red_carpet": red_carpet,
    "yellow_chevron": yellow_chevron,
    "yellow_carpet": yellow_carpet,
    "grass": grass,
    "wall_white_green": wall_white_green,
}


def to_u8(a):
    return (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)


def save_pil(path, rgb):
    from PIL import Image
    Image.fromarray(to_u8(rgb), "RGB").save(path, optimize=True)


def save_blender(path, rgb):
    import bpy
    n = rgb.shape[0]
    name = os.path.basename(path)
    img = bpy.data.images.new(name, n, n, alpha=False)
    rgba = np.ones((n, n, 4), dtype=np.float32)
    rgba[..., :3] = np.clip(rgb[::-1], 0, 1)  # Blender guarda de abajo hacia arriba
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def generate_all(outdir, n=N, saver=save_pil, only=None):
    os.makedirs(outdir, exist_ok=True)
    made = []
    for name, fn in SURFACES.items():
        if only and name not in only:
            continue
        albedo, height, strength = fn(n)
        # La fuerza de las normales se da para 1024 px; se ajusta al tamaño.
        normal = normal_from_height(blur(height, 1.0), strength * n / 1024.0 * 6.0)
        saver(os.path.join(outdir, name + ".png"), albedo)
        saver(os.path.join(outdir, name + "_n.png"), normal)
        made.append(name)
    return made


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "s6_textures"
    size = int(sys.argv[2]) if len(sys.argv) > 2 else N
    print(generate_all(out, size))
