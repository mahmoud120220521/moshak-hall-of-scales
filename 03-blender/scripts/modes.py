"""Four looks/modes for the level, each shown from the in-game side camera."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import characters, monsters


def move(build, loc, scale=1.0, rz=0.0):
    """Build a model at the origin, then place it in the scene."""
    before = set(bpy.context.scene.collection.objects)
    build()
    e = bpy.data.objects.new('grp', None)
    bpy.context.scene.collection.objects.link(e)
    for o in set(bpy.context.scene.collection.objects) - before - {e}:
        if o.parent is None:
            o.parent = e
    e.location, e.scale, e.rotation_euler = loc, (scale,) * 3, (0, 0, rz)


def fog(density, color):
    m = bpy.data.materials.new('fog')
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.remove(nt.nodes['Principled BSDF'])
    v = nt.nodes.new('ShaderNodeVolumePrincipled')
    v.inputs['Density'].default_value = density
    v.inputs['Color'].default_value = srgb(color)
    nt.links.new(v.outputs['Volume'], nt.nodes['Material Output'].inputs['Volume'])
    box((0, 1.5, 4), (24, 11, 8.5), m, 0)


def floor_boards(color, rough=0.7, width=0.55):
    x = -9.0
    while x < 9:
        box((x, 1.0, -0.1 + random.uniform(-0.008, 0.008)), (width * 0.97, 9, 0.2), mat(color, rough, scale=3, vary=0.4, bump=0.4), 0.015)
        x += width


def jar(loc, s=1.0):
    col = random.choice(['#6a3a24', '#3d5048', '#7a6a3c', '#45354a', '#8a5a2c'])
    lathe(loc, [(0.005, 0), (0.13 * s, 0.01), (0.17 * s, 0.17 * s), (0.08 * s, 0.31 * s), (0.1 * s, 0.37 * s), (0.005, 0.38 * s)],
          mat(col, 0.3, vary=0.4), seg=20)


def sack_prop(loc, s=1.0):
    p = Vector(loc)
    clay([ball(p + Vector((0, 0, 0.32 * s)), 0.38 * s, None, (1.1, 0.9, 0.95)),
          tube([p + Vector((0, 0, 0.55 * s)), p + Vector((0.05, 0, 0.82 * s))], [0.16 * s, 0.06 * s], None)],
         mat('#87704a', 1.0, scale=20, bump=1, vary=0.4), 0.03, 3, lumpy=0.05 * s)


def barrel(loc, s=1.0):
    p = Vector(loc)
    lathe(p, [(0.005, 0), (0.36 * s, 0.01), (0.45 * s, 0.5 * s), (0.36 * s, 1.0 * s), (0.005, 1.0 * s)], mat('#4a3322', 0.7, scale=5, vary=0.5))
    for z in (0.14, 0.5, 0.86):
        torus(p + Vector((0, 0, z * s)), (0.39 + 0.07 * (z == 0.5)) * s, 0.02, mat('#3b3a3c', 0.5, 0.9))


def lamp(loc, energy=60, color='#ffae4a', drop_from=7):
    p = Vector(loc)
    chain((p.x, p.y, min(drop_from, p.z + 2.5)), p + Vector((0, 0, 0.3)), mat('#4a3c2a', 0.4, 0.9), 0.05)
    lathe(p + Vector((0, 0, 0.14)), [(0.2, 0), (0.12, 0.1), (0.02, 0.16)], mat(*monsters.BRASS), solid=0.012)
    ball(p, 0.12, mat('#ffb85c', emit=8), (1, 1, 1.2))
    light(p + Vector((0, 0, -0.12)), energy, color, 0.15, 'POINT')


def hero(loc=(-2.3, -0.9, 0), rz=1.0):
    move(characters.pot, loc, 1.0, rz)


def monster(loc=(2.0, 1.4, 0), s=1.2, rz=-0.5):
    move(monsters.keeper, loc, s, rz)


def view():
    camera((0.1, -10.2, 2.7), (0, 0.6, 1.65), lens=48)


# ---------- 1: the night herb shop ----------
def shop():
    world('#0c0a14')
    floor_boards('#5a3c28')
    box((0, 4.4, 3), (18, 0.2, 7), mat('#2b2a35', 0.9, scale=2), 0)
    wood = mat('#3f2a1c', 0.7, scale=4, vary=0.45)
    for x in (-5.4, -2.7, 0, 2.7, 5.4):
        box((x, 4.05, 2.4), (0.16, 0.5, 4.8), wood)
    for z in (1.0, 2.0, 3.0, 4.0):
        box((0, 4.05, z), (11, 0.55, 0.1), wood)
        x = -5.1
        while x < 5.1:
            if random.random() < 0.75:
                jar((x, 4.0, z + 0.05), random.uniform(0.8, 1.7))
            x += random.uniform(0.33, 0.55)
    box((-0.9, 1.5, 0.95), (2.7, 1.0, 0.16), wood)
    for x in (-2.1, 0.3):
        for y in (1.1, 1.9):
            box((x, y, 0.45), (0.16, 0.16, 0.9), wood)
    for i in range(4):
        jar((-1.9 + i * 0.5, 1.5, 1.03), 1.0)
    sack_prop((-3.9, 1.2, 0), 1.3)
    sack_prop((-4.7, 0.3, 0), 1.0)
    barrel((4.9, 1.8, 0), 1.2)
    herb = mat('#5c5a2e', 0.95)
    for i in range(16):
        x = random.uniform(-5, 5)
        z = random.uniform(3.9, 4.6)
        for j in range(7):
            tube([(x, 2.6, z), (x + random.uniform(-0.14, 0.14), 2.6, z - random.uniform(0.25, 0.55))], [0.018, 0.004], herb, seg=6)
    lamp((-2.2, 0.4, 2.9), 160)
    lamp((1.2, 2.4, 3.6), 90)
    hero()
    monster()
    light((-6, -3, 5), 120, '#5f78c8', 3, target=(0, 1, 1))
    light((4, 3, 4.5), 130, '#6fc0e8', 1.5, target=(1.5, 0, 1.5))
    light((1, -3.5, 3), 70, '#ffcf9a', 2, target=(2, 1, 2))
    fog(0.022, '#9a8fb8')


# ---------- 2: the old souq in the rain ----------
def souq():
    world('#0e1824')
    stone = mat('#4a5058', 0.7, scale=3, vary=0.4, bump=0.7)
    wet = mat('#262c34', 0.12, scale=2, vary=0.35, bump=0.08)
    box((0, 1, -0.1), (22, 10, 0.2), wet, 0)
    for _ in range(170):
        box((random.uniform(-7, 7), random.uniform(-2.5, 3.5), 0.0), (random.uniform(0.2, 0.45), random.uniform(0.2, 0.4), 0.05), stone, 0.02)
    for cx in (-4.0, 0.0, 4.0):
        for s in (-1, 1):
            for i in range(8):
                box((cx + s * 1.75, 4.0, 0.2 + i * 0.38), (0.55, 0.6, 0.36), stone, 0.03)
        for i in range(13):
            a = i / 12 * math.pi
            box((cx + 1.75 * math.cos(a), 4.0, 3.1 + 1.45 * math.sin(a)), (0.44, 0.62, 0.34), stone, 0.03, (0, math.pi / 2 - a, 0))
        light((cx, 6.0, 2.5), 220, '#4f8fc0', 1.5, target=(cx, 0, 0))
    box((0, 7.5, 3), (22, 0.2, 8), mat('#1c2836', 0.9), 0)
    for cx, col in ((-4.1, '#7a3030'), (3.9, '#2f5a60')):
        for i in range(8):
            box((cx - 1.05 + i * 0.3, 2.7, 2.55), (0.28, 1.5, 0.05), mat(col if i % 2 else '#b8a882', 0.8), 0.01, (0.35, 0, 0))
        for x in (cx - 1.15, cx + 1.15):
            box((x, 2.2, 1.2), (0.09, 0.09, 2.4), mat('#3a2a1e'))
        box((cx, 2.7, 0.7), (2.3, 0.9, 0.12), mat('#4a3322'))
        for i in range(5):
            jar((cx - 0.8 + i * 0.4, 2.6, 0.76), 1.0)
    barrel((-5.0, 0.6, 0))
    sack_prop((4.8, 0.2, 0), 1.1)
    lamp((-2.4, 1.8, 2.5), 80)
    lamp((5.0, 2.0, 2.8), 60)
    hero()
    monster((1.9, 1.2, 0))
    rain = mat('#b9d4f0', 0.2, emit=0.55)
    for _ in range(1100):
        x, y, z = random.uniform(-7, 7), random.uniform(-3, 4), random.uniform(0, 6)
        tube([(x, y, z), (x + 0.05, y, z + random.uniform(0.18, 0.34))], 0.0028, rain, seg=3, caps=False).visible_shadow = False
    light((-6, -3, 6), 230, '#8aa8e0', 3, target=(0, 1, 0.5))
    light((5, -1, 5), 160, '#bfe0ff', 1, target=(1, 1, 2))
    light((0, -4, 2.5), 50, '#a8c0e0', 3, target=(0, 1, 1.5))
    fog(0.03, '#7fa4c0')


# ---------- 3: the flooded cellar ----------
def cellar():
    world('#06100e')
    floor_boards('#2f3a30', 0.35, 0.7)
    brick = mat('#33463c', 0.85, scale=4, vary=0.5, bump=0.8)
    for row in range(18):
        x = -8 + (row % 2) * 0.35
        while x < 8:
            box((x, 4.4, 0.15 + row * 0.31), (0.66, 0.35 + random.uniform(-0.04, 0.04), 0.28), brick, 0.04)
            x += 0.7
    pipe = mat('#5a5240', 0.45, 0.85, scale=6, vary=0.6, bump=0.5)
    for path in ([(-8, 3.9, 4.2), (-1, 3.9, 4.2), (-0.5, 3.9, 3.7), (-0.5, 3.9, 0)],
                 [(8, 3.8, 3.4), (3.8, 3.8, 3.4), (3.4, 3.8, 4.6), (3.4, 3.8, 7)]):
        tube(path, 0.17, pipe, caps=False)
    for loc, s in (((-4.6, 2.4, 0), 1.3), ((-3.5, 2.9, 0), 1.0), ((-4.2, 2.5, 1.3), 0.9), ((4.8, 1.6, 0), 1.2), ((0.0, 3.0, 0), 1.0)):
        barrel(loc, s)
    sack_prop((-1.2, 2.5, 0), 1.2)
    sack_prop((-5.0, 0.5, 0), 1.1)
    for x in (-3.2, 0.6, 4.1):
        chain((x, 1.8, 6.5), (x, 1.8, random.uniform(2.6, 3.6)), mat('#4a4a44', 0.4, 0.9), 0.08)
        torus((x, 1.8, 2.7), 0.16, 0.03, mat('#4a4a44', 0.4, 0.9), rot=(math.pi / 2, 0, 0))
    hero()
    monster()
    lamp((-2.6, 0.2, 2.2), 55, '#d8ff9a')
    light((0.5, 2.6, 6.5), 650, '#a8ffd0', 0.5, 'AREA', (1.5, 1.2, 0))
    light((-6, -3, 4), 110, '#3f8f80', 3, target=(0, 1, 1))
    light((5, -2, 4), 100, '#9ad8c0', 1.5, target=(2, 1, 2))
    fog(0.032, '#6fb090')


# ---------- 4: the hall of giant scales ----------
def scales():
    world('#241a14')
    br = mat(*monsters.BRASS, scale=5, vary=0.55)
    iron = mat('#3d3430', 0.5, 0.85, scale=6, vary=0.5)
    box((0, 7, 3), (24, 0.2, 10), mat('#6a5238', 0.95, scale=1.5, vary=0.35), 0)
    for gx, gz, R in ((-4.6, 3.8, 1.9), (3.8, 4.4, 2.4), (0.2, 1.0, 1.3)):
        torus((gx, 6.3, gz), R, 0.16, iron, rot=(math.pi / 2, 0, 0))
        torus((gx, 6.3, gz), R * 0.25, 0.12, iron, rot=(math.pi / 2, 0, 0))
        for i in range(int(R * 11)):
            a = i / int(R * 11) * math.tau
            box((gx + (R + 0.2) * math.cos(a), 6.3, gz + (R + 0.2) * math.sin(a)), (0.3, 0.2, 0.22), iron, 0.03, (0, -a, 0))
        for i in range(6):
            a = i / 6 * math.tau
            tube([(gx, 6.3, gz), (gx + R * math.cos(a), 6.3, gz + R * math.sin(a))], 0.07, iron)
    box((0, 3.2, 2.4), (0.4, 0.4, 4.8), iron)
    tube([(-4.4, 3.0, 4.4), (0, 3.0, 4.9), (4.4, 3.0, 5.4)], [0.09, 0.18, 0.09], br)
    ball((0, 3.0, 4.9), 0.3, br)
    for x, zt, zb in ((-4.4, 4.4, 0.55), (4.4, 5.4, 2.3)):
        for dx, dy in ((-1.3, -0.5), (1.3, -0.5), (0, 0.9)):
            chain((x, 3.0, zt), (x + dx, 2.6 + dy, zb + 0.15), br, 0.09)
        lathe((x, 2.6, zb - 0.2), [(0.02, 0), (1.1, 0.08), (1.5, 0.27)], br, solid=0.04)
    wood = mat('#4a3322', 0.7, scale=4, vary=0.45)
    for x, z, w in ((-5.0, -0.1, 4.4), (-0.7, -0.1, 3.4), (3.0, -0.1, 3.6)):
        box((x, 0.3, z), (w, 3.2, 0.3), wood, 0.04)
        for i in range(int(w)):
            box((x - w / 2 + 0.5 + i, 0.3, z - 1.7), (0.18, 2.8, 3.0), iron)
    for x, y, r in ((-3.6, 0.9, 0.34), (-3.0, 0.5, 0.2), (0.4, 1.3, 0.26)):
        lathe((x, y, 0.05), [(0.005, 0), (r, 0.01), (r * 0.85, r * 1.5), (r * 0.35, r * 1.65), (r * 0.5, r * 2.0), (0.005, r * 2.1)], br)
    hero((-2.2, -0.6, 0.05))
    monster((2.6, 1.0, 0.05), 1.15)
    lamp((-1.6, 1.2, 3.3), 80)
    light((6, 2, 7), 900, '#ffc27a', 1.0, target=(0, 0, 0))
    light((-6, -3, 3), 100, '#8a6ab0', 3, target=(0, 1, 1))
    light((1, -4, 3), 90, '#ffd9a8', 2, target=(1, 1, 1.5))
    fog(0.018, '#d8b080')


ALL = [shop, souq, cellar, scales]

if __name__ == '__main__':
    only = [int(a) for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else range(1, 5)
    out = os.path.join(ROOT, '02-concept', 'modes')
    for n in only:
        reset()
        random.seed(11 + n)
        ALL[n - 1]()
        view()
        for l in bpy.data.lights:
            l.energy *= 1.8
        hx, hy = (-2.2, -0.6) if n == 4 else (-2.3, -0.9)
        for l in (light((hx + 0.7, hy - 1.4, 2.2), 55, '#ffe0b8', 0.5, target=(hx, hy, 0.6)),
                  light((hx - 0.9, hy + 1.0, 1.5), 45, '#7fd0ff', 0.3, target=(hx, hy, 0.7))):
            l.data.volume_factor = 0.0  # no glowing haze around the helper lights
        bpy.context.scene.view_settings.exposure = 0.55
        bpy.context.scene.eevee.volumetric_end = 40
        bpy.context.scene.eevee.volumetric_tile_size = '4'
        render(os.path.join(out, f'mode-{n}.png'), 1280, 720, 40)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, '03-blender', f'mode-{n}.blend'))
