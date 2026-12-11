"""Six Moshak designs. Each is about 1 unit tall, standing at the origin, facing -Y."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

SKIN = '#b9815c'


def legs(cloth, boot=None, baggy=0.075, hip=0.40):
    for s in (-1, 1):
        x = 0.085 * s
        tube([(x * 0.8, 0, hip), (x * 1.2, -0.005, 0.27), (x * 1.15, 0, 0.14)], [0.07, baggy, 0.042], mat(cloth))
        if boot:
            tube([(x * 1.15, 0, 0.17), (x * 1.18, 0, 0.05)], [0.048, 0.052], mat(boot, 0.55))
            ball((x * 1.22, -0.035, 0.04), 0.06, mat(boot, 0.55), (0.95, 1.4, 0.7))
        else:
            tube([(x * 1.15, 0, 0.16), (x * 1.18, 0, 0.04)], [0.03, 0.026], mat(SKIN, sss=0.1, vary=0.08))
            ball((x * 1.22, -0.035, 0.028), 0.042, mat(SKIN, vary=0.08), (1, 1.5, 0.7))


def arms(sleeve, hands=None, z=0.64, spread=0.2):
    """hands: [(x,y,z) left, (x,y,z) right]"""
    hands = hands or [(-0.25, -0.02, 0.34), (0.25, -0.02, 0.34)]
    for s, h in zip((-1, 1), hands):
        h = Vector(h)
        sh = Vector((0.11 * s, 0, z))
        el = (sh + h) / 2 + Vector((0.07 * s, 0.015, 0))
        wr = el.lerp(h, 0.75)
        tube([sh, el, wr], [0.055, 0.042, 0.036], mat(sleeve))
        tube([wr, h], [0.025, 0.022], mat(SKIN, vary=0.08))
        parts = [ball(h, 0.036, None, (1, 0.8, 1.15))]
        parts += [tube([h, h + Vector((0.016 * i * s, -0.025, -0.052))], [0.015, 0.011], None) for i in (-1, 0, 1)]
        clay(parts,
             mat(SKIN, vary=0.08, bump=0.1), 0.007, 3)


def torso(color, top=0.70, hem=0.33, r=0.15, flare=1.15, wr=0.07):
    lathe((0, 0, 0), [(r * flare, hem), (r * 0.9, 0.45), (r * 0.92, 0.55), (r * 0.98, 0.63), (r * 0.62, top),
                      (0.02, top + 0.02)], mat(color), squash=0.72, wrinkle=wr, wscale=14)


def eyes(z, y, dx=0.045, r=0.018, glow=False):
    for s in (-1, 1):
        if glow:
            ball((dx * s, y, z), r, mat('#ffe9b8', emit=5.0), (1, 0.6, 1.15))
        else:
            ball((dx * s, y, z), r, mat('#efe6da', 0.25, vary=0.02, bump=0))
            ball((dx * s * 0.96, y - r * 0.82, z), r * 0.52, mat('#1a100c', 0.12, vary=0, bump=0))


def head_face(z=0.84, r=0.135):
    parts = [ball((0, 0, z + 0.01), r, None, (0.95, 0.95, 1.02)),
             ball((0, -0.025, z - 0.055), r * 0.68, None, (1, 0.95, 0.85)),
             tube([(0, -r * 0.86, z + 0.015), (0, -r * 1.07, z - 0.03)], [0.012, 0.022], None)]
    for s in (-1, 1):
        parts.append(ball((r * 0.95 * s, 0.005, z - 0.01), 0.032, None, (0.45, 0.8, 1.1)))
    clay(parts, mat(SKIN, 0.55, vary=0.08, bump=0.12, sss=0.1), 0.008, 5)
    tube([(0, 0, z - 0.17), (0, 0, z - 0.08)], 0.04, mat(SKIN, vary=0.08))


# ---------- 1: the guide (same identity as the Moshak pose sheet) ----------
def guide():
    legs('#6d7043', '#8e3b2a', baggy=0.085)
    torso('#2b2d52', hem=0.30)
    torus((0, 0, 0.47), 0.142, 0.022, mat('#7e2f2a'), scale=(1, 0.74, 1))
    tube([(-0.04, -0.11, 0.47), (-0.06, -0.14, 0.36), (-0.05, -0.15, 0.28)], [0.02, 0.018, 0.01], mat('#7e2f2a'))
    arms('#2b2d52')
    head_face()
    eyes(0.862, -0.117, 0.044, 0.019)
    hair = mat('#17100d', 0.6, scale=60, bump=0.5)
    for s in (-1, 1):
        tube([(0.018 * s, -0.135, 0.892), (0.052 * s, -0.132, 0.903), (0.085 * s, -0.11, 0.893)], [0.009, 0.01, 0.006], hair)
        tube([(0, -0.14, 0.785), (0.028 * s, -0.138, 0.782), (0.052 * s, -0.122, 0.79)], [0.008, 0.008, 0.003], hair)
    tube([(-0.035, -0.128, 0.755), (0, -0.136, 0.746), (0.035, -0.128, 0.755)], [0.004, 0.008, 0.004], mat('#e8ddd0', vary=0, bump=0))
    parts = [ball((0, 0.028, 0.915), 0.133, None, (1.0, 1.0, 0.75))]
    parts += [tube([(-0.09 + i * 0.03, -0.075, 0.955), (-0.03 + i * 0.045, -0.085, 1.005 - i * 0.004),
                    (0.04 + i * 0.03, 0.0, 0.985)], [0.026, 0.04, 0.02], None) for i in range(4)]
    clay(parts, hair, 0.009, 2, lumpy=0.014)
    # asymmetric ochre cloak + brass ring
    c = mat('#b8741f', 0.85, scale=20, bump=0.4)
    lathe((0, 0.035, 0), [(0.29, 0.31), (0.255, 0.46), (0.215, 0.60), (0.15, 0.69), (0.07, 0.725)], c,
          squash=0.78, wrinkle=0.16, wscale=9, solid=0.016, open_front=2.1)
    tube([(-0.13, -0.06, 0.69), (0.02, -0.125, 0.645), (0.13, -0.07, 0.69)], [0.035, 0.045, 0.035], c)
    torus((0.085, -0.15, 0.665), 0.032, 0.009, mat('#c08a3a', 0.35, 0.9), rot=(math.pi / 2, 0, 0))
    ball((0.15, -0.115, 0.40), 0.052, mat('#cdbb96', 0.35))
    lathe((0.15, -0.115, 0.44), [(0.026, 0), (0.02, 0.02), (0.027, 0.032)], mat('#cdbb96', 0.35))
    chain((0.10, -0.11, 0.47), (0.15, -0.12, 0.46), mat('#c08a3a', 0.4, 0.9), 0.012)


# ---------- 2: the copper pot ----------
def pot():
    legs('#34405e', None, baggy=0.062, hip=0.36)
    torso('#4a5578', top=0.64, hem=0.28, r=0.135, wr=0.12)
    arms('#4a5578', z=0.58)
    ball((0, 0.01, 0.75), 0.115, mat('#0d0a0c', 1.0, vary=0, bump=0))
    eyes(0.725, -0.115, 0.043, 0.022, glow=True)
    cu = mat('#b0582c', 0.32, 0.95, scale=9, bump=0.35, vary=0.45)
    lathe((0, 0, 0.752), [(0.185, 0), (0.2, 0.012), (0.18, 0.03), (0.192, 0.17), (0.17, 0.235), (0.02, 0.25)], cu, solid=0.012)
    for s in (-1, 1):
        torus((0.205 * s, 0, 0.9), 0.045, 0.012, cu, rot=(math.pi / 2, 0, 0))
    for i in range(10):
        a = i / 10 * math.tau
        ball((0.192 * math.cos(a), 0.192 * math.sin(a), 0.82), 0.011, mat('#d8a060', 0.3, 0.9))
    red = mat('#8c2f28', scale=40, bump=0.5)
    torus((0, 0, 0.642), 0.09, 0.032, red, scale=(1, 0.85, 1))
    tube([(0.05, -0.09, 0.64), (0.09, -0.12, 0.53), (0.12, -0.125, 0.44)], [0.028, 0.03, 0.018], red)
    box((-0.055, -0.108, 0.46), (0.07, 0.012, 0.075), mat('#8a7350', scale=40), 0.004, (0, 0.15, 0))


# ---------- 3: the mouse hood ----------
def mouse():
    legs('#2a2630', '#4a342a', baggy=0.06, hip=0.36)
    h = mat('#5d5468', 0.9, scale=35, bump=0.45)
    torso('#5d5468', top=0.66, hem=0.27, r=0.14, flare=1.3, wr=0.1)
    arms('#5d5468', z=0.59)
    outer = [ball((0, 0.015, 0.80), 0.175, None, (1.02, 1, 1)), ball((0, -0.1, 0.77), 0.09, None, (1, 0.9, 0.8))]
    head = clay(outer, h, 0.01, 4)
    cut = ball((0, -0.17, 0.795), 0.11, None, (1, 0.9, 1.05))
    md = head.modifiers.new('cut', 'BOOLEAN')
    md.object, md.operation, md.solver = cut, 'DIFFERENCE', 'FAST'
    cut.hide_render = True
    ball((0, -0.02, 0.79), 0.125, mat('#100b10', 1.0, vary=0, bump=0))
    eyes(0.805, -0.14, 0.04, 0.02, glow=True)
    torus((0, -0.125, 0.795), 0.103, 0.017, h, rot=(math.pi / 2, 0, 0), scale=(1, 1.05, 1))
    for s in (-1, 1):
        ball((0.14 * s, 0.01, 0.975), 0.095, h, (1, 0.35, 1), (0, 0.35 * s, 0))
        ball((0.14 * s, -0.025, 0.975), 0.062, mat('#b57a72'), (1, 0.2, 1), (0, 0.35 * s, 0))
    tube([(0, 0.13, 0.32), (0.14, 0.2, 0.12), (0.3, 0.08, 0.05), (0.34, -0.08, 0.12), (0.3, -0.12, 0.2)],
         [0.026, 0.024, 0.02, 0.016, 0.007], mat('#9a7a5c', scale=60, bump=0.6))
    tube([(-0.13, -0.08, 0.64), (0.0, -0.125, 0.50), (0.14, -0.08, 0.38)], 0.014, mat('#5a3c24', 0.6))
    box((0.16, -0.1, 0.35), (0.09, 0.05, 0.09), mat('#6e4a2a', 0.6), 0.02)


# ---------- 4: the lantern and the long scarf ----------
def lantern():
    legs('#3a3f3a', '#5a3a28', baggy=0.06, hip=0.36)
    torso('#6b6248', top=0.65, hem=0.29, r=0.135, wr=0.08)
    arms('#6b6248', hands=[(-0.23, -0.03, 0.36), (0.3, -0.12, 0.47)], z=0.59)
    head_face(0.775, 0.128)
    eyes(0.795, -0.11, 0.045, 0.023)
    wool = mat('#274a55', 0.95, scale=70, bump=0.9)
    lathe((0, 0.012, 0.815), [(0.145, 0), (0.15, 0.04), (0.128, 0.105), (0.07, 0.16), (0.015, 0.185)], wool, solid=0.014,
          wrinkle=0.05, wscale=20)
    torus((0, 0.012, 0.825), 0.145, 0.025, wool)
    clay([ball((0.02, 0.05, 1.02), 0.055, None)], mat('#c9b48a', scale=80, bump=1), 0.008, 0, lumpy=0.025)
    red = mat('#a8322a', 0.95, scale=50, bump=0.8)
    for z, rr in ((0.655, 0.1), (0.69, 0.085)):
        torus((0, 0, z), rr, 0.036, red, scale=(1.05, 0.92, 1))
    tube([(-0.05, 0.09, 0.67), (-0.22, 0.14, 0.62), (-0.42, 0.08, 0.66), (-0.58, 0.05, 0.57), (-0.68, 0.02, 0.62)],
         [0.04, 0.052, 0.045, 0.05, 0.022], red)
    br = mat('#a9803a', 0.4, 0.9)
    c = Vector((0.31, -0.13, 0.33))
    torus((c.x, c.y, 0.445), 0.028, 0.006, br, rot=(math.pi / 2, 0, 0))
    lathe((c.x, c.y, c.z - 0.085), [(0.01, 0), (0.07, 0.005), (0.06, 0.03)], br)
    lathe((c.x, c.y, c.z + 0.05), [(0.062, 0), (0.07, 0.012), (0.03, 0.055), (0.008, 0.075)], br)
    ball(c, 0.043, mat('#ffb347', emit=9.0), (1, 1, 1.25))
    for i in range(4):
        a = i / 4 * math.tau + 0.4
        d = Vector((0.056 * math.cos(a), 0.056 * math.sin(a), 0))
        tube([c + d + Vector((0, 0, -0.06)), c + d + Vector((0, 0, 0.055))], 0.006, br)
    light(c + Vector((0, -0.09, 0)), 4, '#ffab40', 0.04, 'POINT')


# ---------- 5: the burlap sack ----------
def sack():
    legs('#4a3b2c', None, baggy=0.058, hip=0.36)
    torso('#54483a', top=0.63, hem=0.27, r=0.13, wr=0.14)
    arms('#54483a', z=0.57)
    burlap = mat('#a98c5c', 1.0, scale=55, bump=1.0, vary=0.35)
    parts = [ball((0, 0, 0.80), 0.17, None, (1, 0.92, 1.05)),
             tube([(0, 0, 0.70), (0, 0, 0.62)], [0.1, 0.12], None),
             tube([(0.07, 0, 0.9), (0.17, 0.01, 1.03)], [0.08, 0.015], None),
             tube([(-0.07, 0, 0.9), (-0.15, 0.01, 0.99)], [0.075, 0.012], None)]
    clay(parts, burlap, 0.011, 4, lumpy=0.018)
    for s, r in ((-1, 0.046), (1, 0.036)):
        ball((0.058 * s, -0.148, 0.815), r, mat('#0b0807', 1.0, vary=0, bump=0), (1, 0.3, 1))
        torus((0.058 * s, -0.158, 0.815), r, 0.007, mat('#3c2c1c'), rot=(math.pi / 2, 0, 0))
        ball((0.058 * s, -0.162, 0.815), 0.009, mat('#fff2cc', emit=4.0))
    thread = mat('#33241a')
    for i in range(7):
        x = -0.06 + i * 0.02
        tube([(x, -0.163, 0.752), (x + 0.008, -0.163, 0.722)], 0.004, thread)
    rope = mat('#8d6f46', scale=80, bump=0.8)
    torus((0, 0, 0.665), 0.115, 0.018, rope, scale=(1, 0.92, 1))
    tube([(0.03, -0.11, 0.66), (0.01, -0.14, 0.57), (0.0, -0.135, 0.52)], 0.009, rope)
    br = mat('#c29140', 0.35, 0.95)
    lathe((0.0, -0.14, 0.43), [(0.005, 0), (0.055, 0.005), (0.048, 0.07), (0.02, 0.082), (0.028, 0.1), (0.005, 0.112)], br)


# ---------- 6: the big bundle ----------
def bundle():
    legs('#5a4a63', '#3f2c22', baggy=0.068, hip=0.34)
    torso('#9a5a32', top=0.61, hem=0.27, r=0.128, wr=0.07)
    arms('#9a5a32', hands=[(-0.12, -0.14, 0.47), (0.12, -0.14, 0.47)], z=0.55)
    head_face(0.73, 0.12)
    eyes(0.752, -0.103, 0.042, 0.022)
    hair = mat('#1b120e', 0.65, scale=60, bump=0.5)
    parts = [ball((0, 0.03, 0.80), 0.125, None, (1.03, 1, 0.8))]
    parts += [ball((-0.08 + i * 0.04, -0.07, 0.845 + 0.012 * (i % 2)), 0.045, None) for i in range(5)]
    clay(parts, hair, 0.009, 2, lumpy=0.02)
    cloth = mat('#2f6a68', 0.95, scale=22, bump=0.6)
    clay([ball((0, 0.25, 0.80), 0.27, None, (1.1, 0.95, 1)), ball((0.08, 0.22, 0.66), 0.19, None),
          tube([(0, 0.2, 1.02), (0.04, 0.18, 1.18)], [0.07, 0.02], None)], cloth, 0.014, 5, lumpy=0.035)
    torus((0.012, 0.19, 1.07), 0.052, 0.016, mat('#c9a86a'), rot=(0.1, 0.25, 0))
    leather = mat('#4a2f1c', 0.55)
    for s in (-1, 1):
        tube([(0.07 * s, 0.07, 0.68), (0.1 * s, -0.09, 0.58), (0.12 * s, -0.14, 0.47)], 0.018, leather)
    cu = mat('#b0582c', 0.35, 0.9)
    lathe((0.3, 0.19, 0.53), [(0.005, 0), (0.07, 0.01), (0.075, 0.1), (0.06, 0.11)], cu, solid=0.006)
    tube([(0.37, 0.19, 0.6), (0.45, 0.17, 0.62)], 0.012, cu)
    chain((0.27, 0.2, 0.74), (0.31, 0.19, 0.64), mat('#7a6a50', 0.4, 0.9), 0.016)


ALL = [guide, pot, mouse, lantern, sack, bundle]

if __name__ == '__main__':
    only = [int(a) for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else range(1, 7)
    out = os.path.join(ROOT, '02-concept', 'characters')
    for n in only:
        reset()
        ALL[n - 1]()
        studio(n, 1.15)
        render(os.path.join(out, f'moshak-{n}.png'), 720, 900)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, '03-blender', f'moshak-{n}.blend'))
