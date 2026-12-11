"""Four monster designs for the scale shop. Standing at the origin, facing -Y. Moshak is ~1 tall."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

BRASS = ('#b8873a', 0.38, 0.95)


def brass():
    return mat(*BRASS, scale=8, vary=0.4)


def pan(top, r=0.28, drop=0.7):
    top = Vector(top)
    c = top - Vector((0, 0, drop))
    for i in range(3):
        a = i / 3 * math.tau + 0.5
        chain(top, c + Vector((r * 0.9 * math.cos(a), r * 0.9 * math.sin(a), 0.03)), brass(), 0.035)
    lathe(c, [(0.01, -0.07), (r * 0.7, -0.045), (r, 0.03)], brass(), solid=0.015)


def hand(wrist, direction, size, m):
    w, d = Vector(wrist), Vector(direction).normalized()
    side = d.orthogonal().normalized()
    parts = [ball(w + d * size * 0.35, size * 0.55, None, (1, 0.8, 1))]
    for i in (-1.2, -0.4, 0.4, 1.2):
        b = w + d * size * 0.5 + side * i * size * 0.3
        parts.append(tube([b, b + d * size * 0.8 + side * i * size * 0.25, b + d * size * 1.4 + Vector((0, 0, -size * 0.35))],
                          [size * 0.2, size * 0.16, size * 0.07], None))
    clay(parts, m, size * 0.08, 3)


# ---------- 1: the blind shopkeeper ----------
def keeper():
    skin = mat('#a68a74', 0.6, scale=7, vary=0.35, bump=0.5, sss=0.1)
    coat = mat('#3d4234', 0.9, scale=10, vary=0.35, bump=0.5)
    for s in (-1, 1):
        tube([(0.35 * s, 0.1, 0.8), (0.45 * s, 0.05, 0.4), (0.42 * s, 0, 0.1)], [0.26, 0.2, 0.15], mat('#2a2522'))
        ball((0.44 * s, -0.12, 0.09), 0.17, mat('#1d1512', 0.45), (1, 1.5, 0.6))
    clay([ball((0, 0.1, 1.25), 0.72, None, (1.05, 0.95, 1)), ball((0, 0.28, 1.8), 0.62, None, (1.15, 0.9, 0.9)),
          ball((0, -0.08, 1.0), 0.55, None)], coat, 0.035, 6, lumpy=0.04)
    lathe((0, -0.04, 0), [(0.68, 0.45), (0.7, 0.9), (0.62, 1.35), (0.5, 1.5)], mat('#8d7d62', 0.95, scale=5, vary=0.45, bump=0.6),
          squash=0.93, wrinkle=0.06, wscale=7, solid=0.025, open_front=0)
    torus((0, -0.04, 1.28), 0.66, 0.04, mat('#4a2f1c'), scale=(1, 0.92, 1))
    # head, thrust forward and low
    parts = [ball((0, -0.52, 1.98), 0.36, None, (1, 0.95, 1.05)), ball((0, -0.62, 1.8), 0.27, None, (1.15, 0.9, 0.8)),
             tube([(0, -0.82, 2.0), (0, -1.02, 1.9), (0, -1.0, 1.78)], [0.06, 0.09, 0.1], None),
             tube([(-0.2, -0.78, 2.1), (0, -0.87, 2.07), (0.2, -0.78, 2.1)], [0.06, 0.05, 0.06], None)]
    for s in (-1, 1):
        parts.append(tube([(0.3 * s, -0.46, 1.98), (0.55 * s, -0.44, 2.14), (0.68 * s, -0.42, 2.06),
                           (0.55 * s, -0.46, 1.86), (0.32 * s, -0.5, 1.84)], [0.07, 0.055, 0.06, 0.055, 0.06], None))
        parts.append(ball((0.47 * s, -0.42, 1.99), 0.16, None, (1, 0.22, 1.05)))
    clay(parts, skin, 0.018, 4)
    cloth = mat('#7d2f27', 0.95, scale=25, bump=0.8)
    torus((0, -0.52, 2.02), 0.365, 0.055, cloth, rot=(0.08, 0, 0), scale=(1, 0.97, 1))
    tube([(0.05, -0.14, 2.04), (0.15, 0.02, 1.9), (0.13, 0.1, 1.72)], [0.05, 0.05, 0.015], cloth)
    tube([(-0.2, -0.82, 1.7), (0, -0.89, 1.66), (0.2, -0.82, 1.72)], [0.02, 0.028, 0.02], mat('#2b1512'))
    for i in range(-3, 4):
        box((i * 0.045, -0.885, 1.685), (0.03, 0.03, 0.05 if i % 2 else 0.035), mat('#c9bc8f', 0.4), 0.006)
    for s in (-1, 1):
        sh, el, wr = (0.6 * s, 0.05, 1.85), (1.08 * s, -0.15, 1.35), (0.98 * s, -0.62, 1.25 if s > 0 else 0.55)
        tube([sh, el], [0.25, 0.16], coat)
        tube([el, wr], [0.14, 0.09], skin)
        hand(wr, (-0.1 * s, -0.8, 0.2 if s > 0 else -0.6), 0.17, skin)
    # balance in the raised hand
    tube([(0.97, -0.82, 1.2), (0.97, -0.82, 1.62)], 0.022, brass())
    tube([(0.62, -0.82, 1.62), (0.97, -0.82, 1.66), (1.32, -0.82, 1.62)], [0.018, 0.035, 0.018], brass())
    for x in (0.62, 1.32):
        pan((x, -0.82, 1.62), 0.17, 0.55)


# ---------- 2: the mother of scales ----------
def mother():
    dress = mat('#31243a', 0.95, scale=12, vary=0.4, bump=0.7)
    lathe((0, 0, 0), [(0.62, 0.02), (0.42, 0.5), (0.2, 1.3), (0.13, 1.75), (0.2, 2.2), (0.11, 2.42), (0.04, 2.5)], dress,
          wrinkle=0.18, wscale=9, squash=0.75)
    for i in range(7):
        a = i / 7 * math.tau
        tube([(0.45 * math.cos(a), 0.35 * math.sin(a), 0.4), (0.78 * math.cos(a), 0.6 * math.sin(a), 0.03)],
             [0.06, 0.012], dress)
    beam = brass()
    tube([(-1.35, 0, 2.34), (-0.6, 0, 2.46), (0, 0, 2.4), (0.6, 0, 2.46), (1.35, 0, 2.34)], [0.03, 0.045, 0.07, 0.045, 0.03], beam)
    pale = mat('#a9a08f', 0.7, scale=10, vary=0.3)
    for s in (-1, 1):
        tube([(0.17 * s, 0, 2.2), (0.55 * s, -0.04, 2.0), (0.95 * s, -0.02, 2.45), (1.38 * s, -0.04, 2.36)],
             [0.07, 0.045, 0.035, 0.03], pale)
        hand((1.38 * s, -0.04, 2.36), (0.5 * s, -0.4, -0.6), 0.13, pale)
        pan((1.28 * s, -0.04, 2.27), 0.24, 1.05 if s > 0 else 0.75)
    tube([(0, 0, 2.45), (0, -0.14, 2.72), (0, -0.34, 2.82)], [0.07, 0.05, 0.05], pale)
    ball((0, -0.42, 2.84), 0.2, brass(), (0.85, 0.8, 1.35))
    tube([(0, -0.6, 3.02), (0, -0.62, 2.82), (0, -0.58, 2.65)], [0.012, 0.025, 0.008], brass())
    for i in range(5):
        box((0, -0.57, 2.7 - i * 0.027), (0.14 - i * 0.018, 0.02, 0.008), mat('#120c0a', vary=0, bump=0), 0)
    for s in (-1, 1):
        lathe_o = lathe((0.16 * s, -0.4, 2.9), [(0.035, 0), (0.06, 0.12), (0.2, 0.27)], brass(), solid=0.012)
        lathe_o.rotation_euler = (0.15, 1.35 * s, 0)
    hair = mat('#bfb8aa', 0.8)
    random.seed(3)
    for i in range(26):
        a = random.uniform(0.1, math.pi - 0.1)
        x, y = 0.18 * math.cos(a), -0.4 + 0.15 * math.sin(a)
        tube([(x, y, 3.05), (x * 1.9, y + 0.16, 2.8), (x * 2.2, y + 0.2, random.uniform(1.9, 2.5))], [0.006, 0.004, 0.001], hair, seg=6, caps=False)


# ---------- 3: the sack weigher with a horn for a face ----------
def weigher():
    burlap = mat('#8d7349', 1.0, scale=18, bump=1.0, vary=0.45)
    burlap2 = mat('#6b5a45', 1.0, scale=18, bump=1.0, vary=0.4)
    for s in (-1, 1):
        clay([tube([(0.42 * s, 0, 0.9), (0.52 * s, 0, 0.45), (0.5 * s, 0, 0.2)], [0.3, 0.24, 0.3], None)], burlap2, 0.03, 4, lumpy=0.05)
    clay([ball((0, 0.05, 1.35), 0.75, None, (1.1, 0.9, 0.95))], burlap, 0.03, 4, lumpy=0.11)
    clay([ball((-0.15, 0.1, 2.05), 0.52, None, (1.1, 0.9, 0.85))], burlap2, 0.025, 4, lumpy=0.08)
    clay([ball((0.5, 0.25, 2.1), 0.34, None), tube([(0.55, 0.25, 2.3), (0.65, 0.25, 2.65)], [0.16, 0.03], None)],
         burlap, 0.025, 4, lumpy=0.07)
    rope = mat('#c0a06a', scale=60, bump=1)
    for z, r in ((1.2, 0.84), (1.75, 0.66)):
        torus((0, 0.05, z), r, 0.035, rope, rot=(0.08, 0.06, 0), scale=(1, 0.83, 1))
    for i in range(12):
        z = 0.85 + i * 0.075
        x = 0.1 * math.sin(i * 0.9)
        tube([(x - 0.07, -0.67, z), (x + 0.07, -0.67, z + 0.04)], 0.012, mat('#241812'))
    horn = mat('#b57a30', 0.35, 0.95, scale=6, vary=0.5, bump=0.4)
    tube([(0, -0.15, 2.15), (0.02, -0.55, 2.35), (0, -0.75, 2.15)], [0.1, 0.1, 0.13], horn)
    bell = lathe((0, -0.74, 2.15), [(0.13, 0), (0.2, 0.2), (0.34, 0.36), (0.6, 0.5), (0.66, 0.52)], horn, solid=0.02)
    bell.rotation_euler = (math.pi / 2 + 0.12, 0, 0)
    for i in range(12):
        a = i / 12 * math.tau
        o = tube([(0.13 * math.cos(a), 0.13 * math.sin(a), 0.02), (0.64 * math.cos(a), 0.64 * math.sin(a), 0.52)], 0.012, horn, seg=8, caps=False)
        o.location, o.rotation_euler = (0, -0.74, 2.15), (math.pi / 2 + 0.12, 0, 0)
    for s in (-1, 1):
        tube([(0.7 * s, 0.05, 1.75), (1.15 * s, -0.1, 1.2), (1.1 * s, -0.35, 0.62)], [0.2, 0.15, 0.2], burlap2)
        lathe((1.1 * s, -0.37, 0.17), [(0.02, 0), (0.27, 0.01), (0.24, 0.33), (0.1, 0.38), (0.13, 0.46), (0.02, 0.5)],
              mat('#3a3a40', 0.5, 0.85, scale=9, vary=0.5))


# ---------- 4: the long-legged bell collector ----------
def collector():
    shell = mat('#33201c', 0.65, scale=9, vary=0.5, bump=0.8)
    limb = mat('#4a352c', 0.7, scale=14, vary=0.4, bump=0.6)
    clay([ball((0, 0.35, 1.75), 0.55, None, (1, 1.15, 0.85)), ball((0, -0.1, 1.55), 0.33, None)], shell, 0.025, 5, lumpy=0.07)
    for s in (-1, 1):
        for i, (dx, dy, kz) in enumerate(((1.25, -0.9, 2.15), (1.5, 0.15, 2.55), (1.15, 1.0, 2.3))):
            tube([(0.3 * s, -0.05 + i * 0.28, 1.55), (dx * 0.7 * s, dy * 0.55, kz), (dx * s, dy * 0.85, 1.0), (dx * 1.15 * s, dy, 0.03)],
                 [0.1, 0.07, 0.045, 0.012], limb)
    pale = mat('#b9a48c', 0.65, scale=12, vary=0.3, sss=0.1)
    tube([(0, -0.35, 1.55), (0, -0.7, 1.75), (0, -0.85, 1.55)], [0.12, 0.08, 0.09], limb)
    clay([ball((0, -0.92, 1.45), 0.24, None, (1, 0.9, 1.15)), ball((0, -1.0, 1.28), 0.13, None)], pale, 0.014, 4)
    for s in (-1, 1):
        clay([tube([(0.17 * s, -0.88, 1.52), (0.52 * s, -0.84, 1.9), (0.72 * s, -0.82, 2.12)], [0.07, 0.17, 0.015], None)],
             pale, 0.014, 3)
        ball((0.095 * s, -1.095, 1.51), 0.075, mat('#241410', 0.9, vary=0, bump=0), (1, 0.5, 1.1))
        ball((0.095 * s, -1.13, 1.505), 0.044, mat('#dfe6d8', 0.15, vary=0.05, bump=0, emit=0.5), (1, 0.6, 0.8))
        tube([(0.17 * s, -1.1, 1.6), (0.03 * s, -1.16, 1.55)], [0.012, 0.022], pale)
        tube([(0.14 * s, -0.5, 1.45), (0.45 * s, -0.95, 1.0), (0.28 * s, -1.28, 0.62)], [0.06, 0.04, 0.025], limb)
        hand((0.28 * s, -1.28, 0.62), (-0.2 * s, -0.5, -0.8), 0.09, pale)
    tube([(-0.12, -1.1, 1.34), (-0.05, -1.14, 1.27), (0.05, -1.14, 1.27), (0.12, -1.1, 1.34)], [0.01, 0.04, 0.04, 0.01], mat('#180a08'))
    for i in range(-3, 4):
        x = i * 0.026
        tube([(x, -1.178, 1.3 - abs(i) * -0.004), (x + 0.006, -1.185, 1.25 + 0.012 * (i % 2))], [0.009, 0.001], mat('#d8cfa8', 0.35))
    random.seed(5)
    for i in range(11):
        x, y, z = random.uniform(-0.45, 0.45), random.uniform(0, 0.8), random.uniform(0.75, 1.15)
        tube([(x * 0.8, y, 1.45), (x, y, z + 0.08)], 0.006, mat('#8d7a58'), seg=6)
        if i % 2:
            lathe((x, y, z - 0.06), [(0.1, 0), (0.075, 0.025), (0.06, 0.11), (0.012, 0.14)], brass(), solid=0.008)
        else:
            lathe((x, y, z - 0.06), [(0.005, 0), (0.07, 0.005), (0.06, 0.09), (0.025, 0.1), (0.032, 0.14)],
                  mat('#45454d', 0.45, 0.85))


ALL = [keeper, mother, weigher, collector]

if __name__ == '__main__':
    only = [int(a) for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else range(1, 5)
    out = os.path.join(ROOT, '02-concept', 'monsters')
    for n in only:
        reset()
        ALL[n - 1]()
        studio(n, 3.2, '#2b2230')
        render(os.path.join(out, f'monster-{n}.png'), 900, 900)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, '03-blender', f'monster-{n}.blend'))
