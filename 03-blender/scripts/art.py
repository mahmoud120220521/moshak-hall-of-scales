"""Painted-style hero, spider and hall of scales, exported straight to Unity.

Material names carry colour|rough|metal|emission; vertex colours carry the hand-painted
variation and ambient shade. Run:  blender -b -P art.py
"""
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lib
from lib import *
from mathutils.bvhtree import BVHTree

DEST = os.path.join(ROOT, '04-unity', 'Moshak', 'Assets', 'Models')
scene = None
at = {}          # pivot -> position in model space


def torus(loc, R, r, m, rot=(0, 0, 0), scale=(1, 1, 1), major=14, minor=6):
    """Low-poly ring (chains have hundreds of them)."""
    bm = bmesh.new()
    rings = []
    for i in range(major):
        a = i / major * math.tau
        rings.append([bm.verts.new(((R + r * math.cos(k / minor * math.tau)) * math.cos(a),
                                    (R + r * math.cos(k / minor * math.tau)) * math.sin(a),
                                    r * math.sin(k / minor * math.tau))) for k in range(minor)])
    for i in range(major):
        a, b = rings[i], rings[(i + 1) % major]
        for k in range(minor):
            bm.faces.new((a[k], b[k], b[(k + 1) % minor], a[(k + 1) % minor]))
    o = obj('torus', bm, m)
    o.location, o.rotation_euler, o.scale = loc, rot, scale
    return o


lib.torus = torus      # lib.chain builds its links through this


def begin():
    global scene
    reset()
    scene = bpy.context.scene.collection
    at.clear()


def pivot(name, loc, parent=None):
    e = bpy.data.objects.new(name, None)
    scene.objects.link(e)
    at[e] = Vector(loc)
    if parent:
        e.parent = parent
    e.location = at[e] - at.get(parent, Vector())
    return e


def made(fn):
    before = set(scene.objects)
    fn()
    return [o for o in scene.objects if o not in before]


def bake(objs):
    """Apply modifiers and object transforms so every mesh is plain geometry in model space."""
    for o in objs:
        if any(md.type == 'REMESH' for md in o.modifiers):
            o.modifiers.new('dec', 'DECIMATE').ratio = 0.22
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    plain = [(o, bpy.data.meshes.new_from_object(o.evaluated_get(dg)), o.matrix_world.copy()) for o in objs]
    for o, me, world in plain:
        me.transform(world)
        o.modifiers.clear()
        o.data = me
        o.matrix_world = Matrix()


def join(objs, name, offset=Vector()):
    bm = bmesh.new()
    mats = []
    for o in objs:
        start = len(bm.faces)
        m = o.data.materials[0]
        if m not in mats:
            mats.append(m)
        bm.from_mesh(o.data)
        bm.faces.ensure_lookup_table()
        for i in range(start, len(bm.faces)):
            bm.faces[i].material_index = mats.index(m)
    bmesh.ops.translate(bm, vec=-offset, verts=bm.verts)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    o = bpy.data.objects.new(name, me)
    scene.objects.link(o)
    for old in objs:
        bpy.data.objects.remove(old)
    return o


def paint(objs, ao_dist=0.0, rays=10, shift=0.22, freq=5.0, floor_fade=None):
    """Vertex colours: ambient shade, warm/cool brush patches and a darker base."""
    tree = None
    if ao_dist:
        verts, polys = [], []
        for o in objs:
            base = len(verts)
            verts += [v.co.copy() for v in o.data.vertices]
            polys += [[base + i for i in p.vertices] for p in o.data.polygons]
        tree = BVHTree.FromPolygons(verts, polys)
    random.seed(21)
    dirs = [Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized() for _ in range(rays)]
    for o in objs:
        me = o.data
        col = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        normals = [Vector(n.vector) for n in me.vertex_normals]
        out = []
        for v, n in zip(me.vertices, normals):
            p = v.co
            ao = 1.0
            if tree:
                hits = 0
                for d in dirs:
                    if d.dot(n) < 0:
                        d = -d
                    if tree.ray_cast(p + n * 0.006, d, ao_dist)[0] is not None:
                        hits += 1
                ao = 1.0 - 0.62 * hits / rays
            a = noise.noise(p * freq)
            b = noise.noise(p * freq * 2.7 + Vector((7, 3, 1)))
            value = max(0.35, min(1.0, 0.86 + a * shift + b * shift * 0.7))
            warm = noise.noise(p * freq * 0.6 + Vector((2, 9, 4)))
            tint = Vector((1 + warm * 0.18, 1.0, 1 - warm * 0.18))
            if floor_fade is not None:
                value *= 0.55 + 0.45 * max(0.0, min(1.0, (p.z - floor_fade[0]) / (floor_fade[1] - floor_fade[0])))
            out += [min(1.0, tint[0] * value * ao), min(1.0, tint[1] * value * ao), min(1.0, tint[2] * value * ao), 1.0]
        col.data.foreach_set('color', out)


def finish(name, bake_space):
    for m in list(bpy.data.materials):
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        if not bsdf or not m.name.startswith('#'):
            continue
        e = bsdf.inputs['Emission Strength'].default_value
        m.name = '%s_%d_%d_%d' % (m.name[1:7], round(bsdf.inputs['Roughness'].default_value * 100),
                                  round(bsdf.inputs['Metallic'].default_value * 100), round(e * 10))
    bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, name + '.fbx'), apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=bake_space, object_types={'MESH', 'EMPTY'},
                             add_leaf_bones=False, colors_type='LINEAR')
    tris = sum(len(p.vertices) - 2 for o in scene.objects if o.type == 'MESH' for p in o.data.polygons)
    print('EXPORTED', name, tris)


def assemble(groups):
    """groups: {pivot: [objects]}. Paints everything together, then one mesh per pivot."""
    everything = [o for objs in groups.values() for o in objs]
    bake(everything)
    paint(everything, ao_dist=0.12 if len(everything) else 0)
    for parent, objs in groups.items():
        o = join(objs, parent.name + '_mesh', at[parent])
        o.parent = parent


def shred(o, depth, seed=3, band=0.04):
    """Tear the hem of a cloth mesh into points."""
    rnd = random.Random(seed)
    low = min(v.co.z for v in o.data.vertices)
    for v in o.data.vertices:
        if v.co.z < low + band:
            v.co.z += rnd.uniform(-depth, depth * 0.25)


def blade(points, widths, m, thickness=0.008):
    """A flat jagged strip (torn ears, tattered cloth)."""
    bm = bmesh.new()
    rows = []
    for i, p in enumerate(points):
        p = Vector(p)
        d = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
        side = d.cross(Vector((0, 1, 0))).normalized()
        rows.append((bm.verts.new(p - side * widths[i]), bm.verts.new(p + side * widths[i])))
    for a, b in zip(rows, rows[1:]):
        bm.faces.new((a[0], a[1], b[1], b[0]))
    o = obj('blade', bm, m, smooth=False)
    md = o.modifiers.new('s', 'SOLIDIFY')
    md.thickness, md.offset = thickness, 0
    return o


# ====================================================================== hero
def hero():
    begin()
    lib.DETAIL.update(steps=4, seg=12, ball=16)
    cloak = mat('#2c5560', 0.95)
    tunic = mat('#3a2f45', 0.95)
    skin = mat('#b08566', 0.8)
    pants = mat('#2b2937', 0.95)
    wrap = mat('#7a684c', 0.95)
    scarf_m = mat('#b0262c', 0.9)
    leather = mat('#4c3020', 0.7)
    copper = mat('#a85a30', 0.45, 0.85)
    verdigris = mat('#3f6a5c', 0.8, 0.3)
    brass = mat('#c29a52', 0.4, 0.9)
    void = mat('#0a070b', 1.0)

    chest = pivot('chest', (0, 0, 0.43))
    head = pivot('head', (0, 0, 0.69), chest)
    scarf = pivot('scarf', (0.04, 0.07, 0.66), chest)

    def body():
        lathe((0, 0, 0), [(0.125, 0.33), (0.09, 0.45), (0.088, 0.55), (0.108, 0.63), (0.06, 0.685), (0.01, 0.7)],
              tunic, squash=0.72, wrinkle=0.12, wscale=16)
        # ragged hooded cloak, open at the front
        c = lathe((0, 0.022, 0), [(0.215, 0.27), (0.18, 0.40), (0.155, 0.54), (0.14, 0.62), (0.09, 0.68), (0.045, 0.71)],
                  cloak, squash=0.82, wrinkle=0.2, wscale=11, solid=0.009, open_front=2.2, seg=64)
        shred(c, 0.07, band=0.05)
        torus((0, 0, 0.455), 0.095, 0.012, leather, scale=(1, 0.74, 1))
        box((-0.05, -0.078, 0.43), (0.045, 0.028, 0.055), leather, 0.008, (0, 0.2, 0))
        tube([(-0.085, -0.055, 0.64), (0.0, -0.092, 0.54), (0.09, -0.065, 0.455)], 0.007, leather)
        ball((0.0, -0.095, 0.54), 0.014, brass)
        for z, r, t in ((0.665, 0.072, 0.027), (0.69, 0.062, 0.022)):
            torus((0, 0, z), r, t, scarf_m, scale=(1.08, 0.95, 1))

    def tail():
        o = blade([(0.04, 0.07, 0.665), (0.05, 0.16, 0.61), (0.07, 0.2, 0.52), (0.06, 0.25, 0.43), (0.09, 0.28, 0.35)],
                  [0.03, 0.042, 0.046, 0.04, 0.008], scarf_m)
        o.rotation_euler = (0, 0, 0)
        blade([(-0.02, 0.075, 0.665), (-0.05, 0.14, 0.59), (-0.045, 0.17, 0.5)], [0.026, 0.032, 0.006], scarf_m)

    def noggin():
        ball((0, 0.008, 0.755), 0.078, void)
        ball((0, -0.045, 0.718), 0.036, skin, (1.1, 0.8, 0.7))
        for s in (-1, 1):
            ball((0.03 * s, -0.074, 0.752), 0.0105, mat('#ffd08a', emit=4.0), (1, 0.6, 1.25))
        pot = lathe((0, 0.004, 0.768), [(0.128, 0), (0.14, 0.012), (0.122, 0.028), (0.132, 0.12), (0.12, 0.165),
                                        (0.07, 0.178), (0.012, 0.18)], copper, solid=0.008, seg=64)
        for v in pot.data.vertices:          # dents
            k = 1 + 0.07 * noise.noise(v.co * 23)
            v.co.x *= k
            v.co.y *= k
        for s in (-1, 1):
            torus((0.14 * s, 0.004, 0.875), 0.028, 0.007, copper, rot=(math.pi / 2, 0, 0))
        for i in range(11):
            a = i / 11 * math.tau
            ball((0.134 * math.cos(a), 0.004 + 0.134 * math.sin(a), 0.815), 0.0065, brass)
        box((0.07, -0.108, 0.87), (0.05, 0.016, 0.062), verdigris, 0.004, (0, 0.3, 0.55))
        for x, z, h in ((-0.07, 0.80, 0.045), (-0.045, 0.795, 0.025), (0.095, 0.805, 0.035)):
            tube([(x, -0.118, z), (x + 0.004, -0.124, z - h)], [0.008, 0.002], verdigris, seg=6)

    groups = {chest: made(body), scarf: made(tail), head: made(noggin)}
    for s, side in ((-1, 'L'), (1, 'R')):
        hip, knee, ankle = (0.058 * s, 0, 0.43), (0.07 * s, 0, 0.235), (0.074 * s, 0.004, 0.045)
        leg = pivot('leg' + side, hip)
        kne = pivot('knee' + side, knee, leg)
        groups[leg] = made(lambda: tube([hip, (0.067 * s, 0, 0.33), knee], [0.05, 0.046, 0.032], pants))

        def shin():
            tube([knee, (0.072 * s, 0, 0.14), ankle], [0.034, 0.028, 0.019], skin)
            for i in range(3):
                torus((0.072 * s, 0.002, 0.085 + i * 0.026), 0.024 + i * 0.002, 0.008, wrap)
            tube([knee, (0.071 * s, 0, 0.17)], [0.038, 0.031], pants)
            ball((0.076 * s, -0.028, 0.025), 0.033, skin, (0.95, 1.7, 0.7))
        groups[kne] = made(shin)

        sh, el, hand = (0.095 * s, 0, 0.635), (0.155 * s, 0.008, 0.49), (0.19 * s, -0.008, 0.345)
        arm = pivot('arm' + side, sh, chest)
        elbow = pivot('elbow' + side, el, arm)

        def upper():
            tube([sh, el], [0.042, 0.027], cloak)

        def lower():
            e, h = Vector(el), Vector(hand)
            tube([e, e.lerp(h, 0.45)], [0.031, 0.034], cloak)
            tube([e.lerp(h, 0.4), h], [0.019, 0.016], skin)
            for i in range(3):
                torus(e.lerp(h, 0.62 + i * 0.1), 0.018, 0.006, wrap, rot=(0, -0.24 * s, 0))
            ball(h + Vector((0, -0.004, -0.014)), 0.027, skin, (1, 0.75, 1.15))
            for i in (-1, 0, 1):
                b = h + Vector((0.012 * i, -0.012, -0.028))
                tube([b, b + Vector((0.006 * i, -0.012, -0.034))], [0.0085, 0.0045], skin, seg=8)
        groups[arm] = made(upper)
        groups[elbow] = made(lower)

    assemble(groups)
    finish('moshak', False)


# ====================================================================== spider
def spider():
    begin()
    lib.DETAIL.update(steps=3, seg=8, ball=12)
    shell = mat('#3b2c3c', 0.6)
    ridge = mat('#6a4a58', 0.7)
    limb = mat('#463643', 0.7)
    claw = mat('#a89a86', 0.45)
    bone = mat('#c9bda4', 0.65)
    flesh = mat('#7a4f52', 0.8)
    void = mat('#0b0609', 1.0)
    brass = mat('#ad8138', 0.4, 0.9)
    iron = mat('#55515e', 0.5, 0.8)
    hair = mat('#8d8698', 0.8)
    rnd = random.Random(9)

    body = pivot('body', (0, 0.1, 1.5))
    head = pivot('head', (0, -0.55, 1.55), body)
    bells = pivot('bells', (0, 0.35, 1.45), body)

    def torso():
        clay([ball((0, 0.55, 1.72), 0.47, None, (0.95, 1.2, 0.8)), ball((0, 0.0, 1.55), 0.28, None, (1, 1.2, 0.8)),
              tube([(0, -0.2, 1.55), (0, -0.55, 1.62)], [0.17, 0.1], None)], shell, 0.022, 3, lumpy=0.09)
        for i in range(9):                      # spine ridge
            y = -0.15 + i * 0.13
            z = 1.78 + 0.34 * math.sin(max(0, min(1, (y + 0.2) / 1.35)) * math.pi)
            tube([(0, y, z - 0.08), (0, y + 0.05, z + 0.07), (0, y + 0.16, z + 0.13)], [0.045, 0.022, 0.003], ridge, seg=8)
        for s in (-1, 1):
            for i in range(5):                  # ribs
                y = 0.2 + i * 0.17
                tube([(0.08 * s, y, 2.06 - 0.02 * i), (0.37 * s, y + 0.03, 1.86), (0.45 * s, y + 0.02, 1.6)],
                     [0.026, 0.02, 0.005], ridge, seg=8)
        for i in range(120):
            a, b = rnd.uniform(0, math.tau), rnd.uniform(-0.2, 1.2)
            p = Vector((0.43 * math.cos(a) * math.sin(b + 0.5), 0.55 + 0.52 * math.cos(b + 0.5),
                        1.72 + 0.36 * math.sin(a) * math.sin(b + 0.5)))
            n = (p - Vector((0, 0.55, 1.72))).normalized()
            tube([p, p + n * 0.1 + Vector((0, 0.05, -0.02))], [0.004, 0.001], hair, seg=3, caps=False)

    def face():
        clay([ball((0, -0.78, 1.66), 0.17, None, (0.95, 0.85, 1.05)),
              tube([(0, -0.82, 1.62), (0, -0.92, 1.38), (0, -0.9, 1.2)], [0.13, 0.085, 0.05], None),
              tube([(-0.15, -0.86, 1.7), (0, -0.94, 1.66), (0.15, -0.86, 1.7)], [0.035, 0.03, 0.035], None)],
             bone, 0.009, 3, lumpy=0.018)
        for s in (-1, 1):
            ball((0.072 * s, -0.915, 1.605), 0.058, void, (1, 0.5, 1.15), (0, 0.35 * s, 0))
            ball((0.07 * s, -0.948, 1.6), 0.0085, mat('#bff0ff', emit=6.0))
            tube([(0.02 * s, -0.97, 1.52), (0.015 * s, -0.985, 1.43)], [0.006, 0.012], void, seg=6)
            # torn bat-like ears
            blade([(0.12 * s, -0.74, 1.74), (0.34 * s, -0.7, 2.02), (0.52 * s, -0.66, 2.22), (0.62 * s, -0.62, 2.52)],
                  [0.07, 0.11, 0.07, 0.004], flesh, 0.016)
            blade([(0.36 * s, -0.7, 2.0), (0.56 * s, -0.68, 2.05), (0.66 * s, -0.66, 2.16)], [0.05, 0.03, 0.002], flesh, 0.012)
            tube([(0.13 * s, -0.76, 1.74), (0.42 * s, -0.71, 2.13), (0.62 * s, -0.62, 2.52)], [0.025, 0.015, 0.002], bone, seg=8)
        ball((0, -0.93, 1.34), 0.085, void, (1.05, 0.45, 0.62))
        for i in range(-4, 5):
            x = i * 0.019
            top = 1.378 - abs(i) * 0.003
            tube([(x, -0.968, top), (x + rnd.uniform(-0.006, 0.006), -0.978, top - rnd.uniform(0.035, 0.085))],
                 [0.0075, 0.0007], claw, seg=6)
            if i % 2 == 0:
                tube([(x, -0.955, 1.29), (x, -0.972, 1.29 + rnd.uniform(0.025, 0.05))], [0.0065, 0.0007], claw, seg=6)
        for i in range(34):
            a = rnd.uniform(0.15, math.pi - 0.15)
            x, y = 0.17 * math.cos(a), -0.74 + 0.1 * math.sin(a)
            tube([(x, y, 1.8), (x * 1.8, y + 0.04, 1.62), (x * 2.1, y + 0.06, rnd.uniform(0.95, 1.4))],
                 [0.0045, 0.003, 0.0008], hair, seg=3, caps=False)

    def cargo():
        for i in range(10):
            x, y, z = rnd.uniform(-0.34, 0.34), rnd.uniform(0.15, 0.95), rnd.uniform(0.72, 1.05)
            chain((x * 0.7, y, 1.48), (x, y, z + 0.1), iron, 0.03)
            if i % 2:
                lathe((x, y, z - 0.07), [(0.1, 0), (0.073, 0.028), (0.058, 0.115), (0.012, 0.15)], brass, solid=0.008, seg=24)
            else:
                lathe((x, y, z - 0.07), [(0.005, 0), (0.07, 0.005), (0.06, 0.1), (0.024, 0.11), (0.033, 0.155), (0.004, 0.16)],
                      iron, seg=16)

    groups = {body: made(torso), head: made(face), bells: made(cargo)}

    n = 0
    for s in (-1, 1):
        for dx, dy, kz in ((1.15, -0.85, 2.35), (1.55, 0.2, 2.75), (1.2, 1.25, 2.45)):
            hip = Vector((0.2 * s, -0.05 + (n % 3) * 0.27, 1.55))
            knee = Vector((dx * 0.68 * s, dy * 0.6, kz))
            mid = Vector((dx * s, dy * 0.9, 1.0))
            tip = Vector((dx * 1.12 * s, dy * 1.05, 0.02))
            leg = pivot('leg%d' % n, hip, body)
            kne = pivot('knee%d' % n, knee, leg)

            def thigh():
                tube([hip, hip.lerp(knee, 0.5) + Vector((0, 0, 0.12)), knee], [0.085, 0.05, 0.052], limb, seg=10)

            def shin():
                ball(knee, 0.075, ridge)
                tube([knee, knee + Vector((0.06 * s, 0, 0.2))], [0.025, 0.002], claw, seg=6)
                tube([knee, knee.lerp(mid, 0.55) + Vector((0.07 * s, 0, 0.05)), mid], [0.045, 0.028, 0.038], limb, seg=10)
                ball(mid, 0.048, ridge)
                tube([mid, tip], [0.032, 0.006], limb, seg=8)
                tube([tip + Vector((0, 0, 0.16)), tip + Vector((-0.02 * s, -0.02, -0.01))], [0.016, 0.002], claw, seg=6)
                for k in (0.3, 0.55, 0.75):
                    p = knee.lerp(mid, k)
                    tube([p, p + Vector((0.09 * s, 0, 0.06))], [0.008, 0.001], hair, seg=3, caps=False)
            groups[leg] = made(thigh)
            groups[kne] = made(shin)
            n += 1

    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el, wr = Vector((0.14 * s, -0.4, 1.46)), Vector((0.44 * s, -0.86, 1.06)), Vector((0.26 * s, -1.16, 0.7))
        arm = pivot('arm' + side, sh, body)

        def reach():
            tube([sh, el, wr], [0.05, 0.032, 0.02], limb, seg=10)
            ball(el, 0.036, ridge)
            for i in range(-1, 3):
                b = wr + Vector((0.03 * i * s, -0.02, -0.02))
                tube([wr, b, b + Vector((0.028 * i * s, -0.1, -0.1)), b + Vector((0.034 * i * s, -0.09, -0.24))],
                     [0.017, 0.013, 0.008, 0.001], bone, seg=6)
        groups[arm] = made(reach)

    assemble(groups)
    finish('collector', False)


# ====================================================================== hall
def hall():
    """x = along the level, y = depth (+ is away from the camera), z = up."""
    begin()
    lib.DETAIL.update(steps=3, seg=8, ball=10)
    random.seed(31)
    stone = mat('#6d6478', 0.9)
    stone2 = mat('#574f66', 0.9)
    deep = mat('#2f2a45', 0.95)
    brass = mat('#c08c3e', 0.4, 0.9)
    old_brass = mat('#8d6a34', 0.55, 0.8)
    iron = mat('#403b4c', 0.55, 0.8)
    wood = mat('#6b422a', 0.8)
    red = mat('#8c2433', 0.9)
    teal = mat('#1f5560', 0.9)
    paper = mat('#c9b58c', 0.9)
    wax = mat('#d8c9a0', 0.7)
    flame = mat('#ffb04a', emit=7.0)
    moon = mat('#7fc7d8', emit=1.5)
    amber = mat('#ffc66e', emit=1.2)

    def floor(x0, x1):
        for row, (y, depth) in enumerate(((-1.35, 1.3), (0.0, 1.35), (1.35, 1.3), (2.65, 1.25), (3.9, 1.2))):
            x = x0
            while x < x1 - 0.01:
                w = min(random.uniform(0.8, 1.35), x1 - x)
                if x1 - x - w < 0.4:
                    w = x1 - x
                box((x + w / 2, y, -0.13 + random.uniform(-0.008, 0.008)), (w - 0.035, depth - 0.035, 0.26),
                    stone if (row + int(x)) % 3 else stone2, 0.03)
                x += w
        box(((x0 + x1) / 2, -2.02, -0.1), (x1 - x0, 0.08, 0.09), brass, 0.02)
        x = x0 + 0.5
        while x < x1:
            ball((x, -2.08, -0.1), 0.045, old_brass, seg=12)
            x += 0.8
        box(((x0 + x1) / 2, 1.2, -2.6), (x1 - x0 - 0.1, 6.2, 4.5), deep, 0.05)
        x = x0 + 0.9
        while x < x1 - 0.5:                     # carved niches in the foundations
            box((x, -1.93, -1.5), (0.75, 0.1, 1.5), stone2, 0.12)
            box((x, -1.98, -1.55), (0.45, 0.06, 1.15), deep, 0.2)
            x += 1.7

    floor(-9.5, 7.0)
    floor(8.5, 23.0)
    for i in range(14):                         # something burns far below the gap
        box((7.75 + random.uniform(-0.55, 0.55), random.uniform(-1.4, 3), random.uniform(-4.6, -3.9)),
            (random.uniform(0.1, 0.5), random.uniform(0.1, 0.5), 0.08), amber, 0.02)

    # step 1: a stack of giant ledgers (top at 0.7)
    z = 0.0
    for i, (h, col) in enumerate(((0.25, red), (0.22, teal), (0.23, wood))):
        off = (-0.02, 0.025, 0.0)[i]
        for y in (-1.25, 0.2, 1.4):
            box((3.0 + off, y, z + h / 2), (1.48, 1.12, h - 0.012), col, 0.035)
            box((3.0 + off, y - 0.012, z + h / 2), (1.40, 1.115, h - 0.08), paper, 0.01)
            box((2.4 + off, y - 0.575, z + h / 2), (0.1, 0.02, h - 0.02), brass, 0.006)
        z += h
    # step 2: carved plinth (top at 1.4)
    box((4.8, 0.0, 0.68), (1.46, 3.96, 1.32), stone2, 0.04)
    for zz in (0.1, 1.34):
        box((4.8, 0.0, zz), (1.54, 4.02, 0.12), stone, 0.03)
    box((4.8, -2.0, 0.72), (1.0, 0.07, 0.9), stone, 0.1)
    torus((4.8, -2.05, 0.72), 0.27, 0.04, brass, rot=(math.pi / 2, 0, 0))
    for a in range(8):
        tube([(4.8, -2.05, 0.72), (4.8 + 0.25 * math.cos(a * math.pi / 4), -2.05, 0.72 + 0.25 * math.sin(a * math.pi / 4))],
             0.018, brass, seg=6)
    # climbable giant weight (top at 1.3)
    box((-0.2, 0.9, 0.64), (1.18, 1.58, 1.28), iron, 0.14)
    for zz in (0.18, 1.12):
        box((-0.2, 0.9, zz), (1.22, 1.62, 0.09), old_brass, 0.025)
    torus((-0.2, 0.09, 0.66), 0.2, 0.045, brass, rot=(math.pi / 2, 0, 0))
    ball((-0.2, 0.09, 0.87), 0.06, brass)

    # the two hanging pans (tops at 0.5 and 1.1) and the beam above them
    for x, top in ((11.5, 0.5), (15.5, 1.1)):
        box((x, 0, top - 0.06), (2.0, 3.9, 0.11), brass, 0.05)
        box((x, 0, top - 0.17), (1.7, 3.5, 0.13), old_brass, 0.06)
        box((x, 0, top - 0.29), (1.1, 2.4, 0.13), old_brass, 0.06)
        for dx in (-0.96, 0.96):
            for dy in (-1.9, 1.9):
                box((x + dx, dy, top - 0.03), (0.08, 0.12, 0.1), brass, 0.02)
            chain((x + dx, 1.9, top), (x, 1.3, 5.0), old_brass, 0.085)
        torus((x, 1.3, 5.1), 0.14, 0.04, brass, rot=(math.pi / 2, 0, 0))
    box((13.5, 2.9, 2.7), (0.34, 0.34, 5.4), old_brass, 0.08)
    tube([(11.4, 1.5, 5.2), (13.5, 2.9, 5.6), (15.6, 1.5, 5.2)], [0.07, 0.17, 0.07], brass)
    ball((13.5, 2.9, 5.75), 0.32, brass)
    tube([(13.5, 2.9, 6.0), (13.5, 2.9, 6.9)], [0.1, 0.005], brass)

    # colonnade with pointed arches
    x = -9.0
    while x < 24:
        for k, (r, zz, h) in enumerate(((0.42, 0.2, 0.4), (0.27, 2.2, 3.7), (0.38, 4.2, 0.35))):
            lathe((x, 5.6, zz - h / 2), [(0.01, 0), (r, 0.01), (r * 0.92, h), (0.01, h + 0.01)], stone if k else stone2, seg=14)
        for a in range(6):
            tube([(x + 0.25 * math.cos(a * math.pi / 3), 5.6 + 0.25 * math.sin(a * math.pi / 3), 0.4),
                  (x + 0.25 * math.cos(a * math.pi / 3), 5.6 + 0.25 * math.sin(a * math.pi / 3), 4.0)], 0.05, stone2, seg=6)
        for s, side in ((1, 0), (-1, 4.4)):
            pts = [(x + side + s * v[0], 5.6, v[1]) for v in ((0, 4.35), (0.25, 5.5), (1.05, 6.5), (2.2, 7.15))]
            tube(pts, [0.24, 0.19, 0.17, 0.15], stone, seg=10)
            tube([(p[0] + s * 0.2, p[1] - 0.15, p[2] - 0.22) for p in pts], 0.06, old_brass, seg=8)
        x += 4.4

    # far wall, rose windows, gears and the colossal balance
    for xx in range(-14, 32, 2):
        box((xx, 11.0, 3.5 + random.uniform(-0.2, 0.2)), (1.96, 0.5, 13), deep, 0.1)
    for cx, cz, R, glass in ((2.4, 4.6, 2.1, moon), (19.8, 4.2, 1.7, amber)):
        ball((cx, 10.7, cz), R, glass, (1, 0.04, 1), seg=48)
        for r in (R, R * 0.55, R * 0.2):
            torus((cx, 10.55, cz), r, 0.09, iron, rot=(math.pi / 2, 0, 0))
        for i in range(12):
            a = i / 12 * math.tau
            tube([(cx + R * 0.2 * math.cos(a), 10.55, cz + R * 0.2 * math.sin(a)),
                  (cx + R * math.cos(a), 10.55, cz + R * math.sin(a))], 0.055, iron, seg=6)
    for gx, gz, R, gy in ((-5.5, 2.4, 2.0, 8.6), (8.0, 1.3, 1.5, 8.2), (9.9, 3.5, 0.85, 8.4), (23.5, 2.0, 2.3, 8.8)):
        torus((gx, gy, gz), R, 0.17, old_brass, rot=(math.pi / 2, 0, 0))
        torus((gx, gy, gz), R * 0.28, 0.13, old_brass, rot=(math.pi / 2, 0, 0))
        teeth = int(R * 12)
        for i in range(teeth):
            a = i / teeth * math.tau
            box((gx + (R + 0.22) * math.cos(a), gy, gz + (R + 0.22) * math.sin(a)), (0.3, 0.22, 0.2), old_brass, 0.04, (0, -a, 0))
        for i in range(6):
            a = i / 6 * math.tau + 0.2
            tube([(gx, gy, gz), (gx + R * math.cos(a), gy, gz + R * math.sin(a))], 0.08, old_brass, seg=8)
    tube([(13.2, 8.8, 0), (13.2, 8.8, 7.2)], [0.45, 0.22], old_brass)
    tube([(9.0, 8.8, 5.9), (13.2, 8.8, 7.0), (17.4, 8.8, 6.6)], [0.1, 0.22, 0.1], brass)
    for px, zt, zp in ((9.0, 5.9, 2.5), (17.4, 6.6, 3.2)):
        for dx in (-1.5, 1.5):
            chain((px, 8.8, zt), (px + dx, 8.8, zp + 0.15), old_brass, 0.13)
        lathe((px, 8.8, zp - 0.35), [(0.02, 0), (1.2, 0.1), (1.65, 0.4)], brass, solid=0.06)

    # banners, chains, scrolls
    for bx, col in ((-6.6, red), (1.7, teal), (6.6, red), (10.6, teal), (19.4, red)):
        tube([(bx - 0.55, 5.0, 5.4), (bx + 0.55, 5.0, 5.4)], 0.05, brass, seg=8)
        o = blade([(bx, 5.0, 5.4), (bx + 0.05, 4.98, 4.4), (bx - 0.03, 5.0, 3.4), (bx + 0.04, 4.98, 2.7), (bx, 5.0, 2.35)],
                  [0.46, 0.45, 0.43, 0.36, 0.03], col, 0.02)
        torus((bx, 4.93, 4.2), 0.2, 0.03, brass, rot=(math.pi / 2, 0, 0))
    for cx in (-7.8, -1.8, 1.0, 5.8, 9.4, 17.8, 22.0):
        low = random.uniform(2.6, 4.2)
        y = random.uniform(2.6, 3.8)
        chain((cx, y, 8.0), (cx, y, low), iron, 0.09)
        lathe((cx, y, low - 0.45), [(0.005, 0), (0.17, 0.01), (0.15, 0.3), (0.05, 0.33), (0.07, 0.42), (0.005, 0.43)],
              old_brass, seg=20)

    def candles(cx, cy, cz, n):
        for i in range(n):
            x, y = cx + random.uniform(-0.28, 0.28), cy + random.uniform(-0.2, 0.2)
            h = random.uniform(0.1, 0.38)
            tube([(x, y, cz), (x, y, cz + h)], [0.035, 0.03], wax, seg=8)
            ball((x, y, cz + h + 0.055), 0.022, flame, (1, 1, 2.1), seg=8)

    for cx, cy, cz in ((-5.9, 2.4, 0), (-2.6, 3.3, 0), (1.5, 2.7, 0), (6.2, 2.2, 0), (9.2, 3.2, 0),
                       (13.2, 2.4, 0), (18.4, 2.3, 0), (4.8, 1.4, 1.4), (20.3, 1.0, 0)):
        candles(cx, cy, cz, 6)
    for lx, ly, lz in ((-3.4, 1.4, 2.7), (2.2, 2.2, 3.2), (9.6, 1.6, 2.9), (17.6, 1.5, 3.1)):
        chain((lx, ly, 8.0), (lx, ly, lz + 0.35), iron, 0.06)
        lathe((lx, ly, lz + 0.12), [(0.24, 0), (0.15, 0.13), (0.03, 0.22)], brass, solid=0.015, seg=24)
        ball((lx, ly, lz), 0.1, flame, (1, 1, 1.3), seg=16)
        for a in range(4):
            d = Vector((0.16 * math.cos(a * math.pi / 2 + 0.6), 0.16 * math.sin(a * math.pi / 2 + 0.6), 0))
            tube([Vector((lx, ly, lz + 0.18)) + d, Vector((lx, ly, lz - 0.2)) + d * 0.6], 0.012, old_brass, seg=6)
        lathe((lx, ly, lz - 0.28), [(0.005, 0), (0.11, 0.04), (0.1, 0.08)], brass, seg=20)

    # weights and coins lying about
    for wx, wy, r in ((-6.4, 1.2, 0.34), (-5.8, 0.4, 0.2), (1.2, 2.0, 0.26), (6.4, 3.0, 0.4), (9.1, 2.0, 0.22),
                      (18.9, 1.0, 0.36), (19.6, 1.7, 0.24)):
        lathe((wx, wy, 0), [(0.005, 0), (r, 0.01), (r * 0.85, r * 1.5), (r * 0.34, r * 1.65), (r * 0.5, r * 2.0), (0.005, r * 2.1)],
              brass if r > 0.25 else old_brass, seg=24)
    for _ in range(90):
        cx = random.choice((-4.8, 1.8, 9.9, 17.5)) + random.gauss(0, 0.5)
        cy = random.gauss(1.7, 0.35)
        if cx < 7 or cx > 8.6:
            lathe((cx, cy, 0.004), [(0.002, 0), (0.07, 0.002), (0.06, 0.016), (0.002, 0.018)], brass, seg=12)

    # gate at the right end, great doors at the left
    for gx in (-7.55, 21.05):
        for y in (-1.7, 2.1):
            box((gx, y, 2.0), (0.6, 0.55, 4.0), stone2, 0.1)
            ball((gx, y, 4.25), 0.28, brass)
        box((gx, 0.2, 4.0), (0.5, 4.3, 0.35), stone, 0.08)
        for i in range(6):
            tube([(gx, -1.3 + i * 0.6, 0), (gx, -1.3 + i * 0.6, 3.8)], 0.05, iron, seg=8)
    # the way out: a great arched door in the back wall, light leaking round it
    dx, dy = 19.6, 7.6
    box((dx, dy + 0.25, 2.2), (3.6, 0.5, 5.0), stone2, 0.08)
    box((dx, dy, 1.8), (2.3, 0.3, 3.6), moon, 0.0)
    pts = [(dx + 1.35 * math.cos(a), dy - 0.12, 3.6 + 1.35 * math.sin(a)) for a in [i / 10 * math.pi for i in range(11)]]
    tube(pts, 0.14, brass, seg=8)
    tube([(dx - 1.35, dy - 0.12, 0), (dx - 1.35, dy - 0.12, 3.6)], 0.14, brass, seg=8)
    tube([(dx + 1.35, dy - 0.12, 0), (dx + 1.35, dy - 0.12, 3.6)], 0.14, brass, seg=8)
    for s in (-1, 1):
        box((dx + 0.57 * s, dy - 0.2, 1.8), (1.05, 0.12, 3.5), wood, 0.03)
        for z in (0.7, 1.8, 2.9):
            box((dx + 0.57 * s, dy - 0.28, z), (1.05, 0.05, 0.14), iron, 0.01)
        torus((dx + 0.2 * s, dy - 0.31, 1.7), 0.14, 0.03, brass, rot=(math.pi / 2, 0, 0))
    ball((dx, dy - 0.2, 4.5), 0.3, amber, (1, 0.3, 1))
    # near silhouettes for depth
    for fx in (-5.6, 7.75, 19.0):
        chain((fx, -3.6, 8.0), (fx + 0.1, -3.6, 3.3), iron, 0.11)
        chain((fx + 0.55, -3.4, 8.0), (fx + 0.45, -3.4, 4.1), iron, 0.09)

    meshes = [o for o in scene.objects if o.type == 'MESH']
    bake(meshes)
    paint(meshes, shift=0.3, freq=1.7)
    chunks = {}                                  # small chunks so each gets its own nearby lights
    for o in meshes:
        x = sum(v.co.x for v in o.data.vertices) / len(o.data.vertices)
        chunks.setdefault(int((x + 20) // 5), []).append(o)
    for key, objs in chunks.items():
        join(objs, 'hall%d' % key)
    finish('hall', True)


# ====================================================================== jar
def jar():
    begin()
    lib.DETAIL.update(steps=3, seg=24, ball=14)
    clay_m = mat('#8c4a2c', 0.62)
    dark = mat('#5b2e1e', 0.7)
    teal = mat('#2f6f72', 0.6)
    gold = mat('#c9a050', 0.4, 0.85)
    cream = mat('#d9c7a0', 0.7)
    cork = mat('#7a5a38', 0.9)
    wax = mat('#9c2a2e', 0.5)
    profile = [(0.06, 0.0), (0.092, 0.006), (0.098, 0.03), (0.13, 0.07), (0.165, 0.13), (0.172, 0.185), (0.15, 0.255),
               (0.1, 0.31), (0.072, 0.335), (0.068, 0.352), (0.088, 0.364), (0.096, 0.374), (0.07, 0.38)]
    lathe((0, 0, 0), profile, clay_m, seg=28, solid=0.007, wrinkle=0.012, wscale=18)
    torus((0, 0, 0.034), 0.105, 0.011, dark)
    torus((0, 0, 0.118), 0.157, 0.011, teal)
    torus((0, 0, 0.236), 0.16, 0.011, teal)
    torus((0, 0, 0.355), 0.078, 0.01, gold)
    for i in range(14):                      # painted dots round the belly
        a = i / 14 * math.tau
        ball((0.171 * math.cos(a), 0.171 * math.sin(a), 0.178), 0.0095, cream)
        ball((0.166 * math.cos(a + 0.22), 0.166 * math.sin(a + 0.22), 0.205 + 0.011 * (i % 2)), 0.0065, gold)
    for s in (-1, 1):                        # handles
        tube([(0.07 * s, 0, 0.335), (0.145 * s, 0, 0.345), (0.188 * s, 0, 0.29), (0.168 * s, 0, 0.22)],
             [0.014, 0.016, 0.016, 0.014], dark, seg=10)
    lathe((0, 0, 0.368), [(0.005, 0.0), (0.062, 0.0), (0.058, 0.022), (0.005, 0.03)], cork, seg=16)
    ball((0.0, -0.03, 0.396), 0.026, wax, (1.2, 0.6, 0.8))
    meshes = [o for o in scene.objects if o.type == 'MESH']
    bake(meshes)
    paint(meshes, ao_dist=0.04, rays=8, shift=0.2, freq=9.0)
    join(meshes, 'jar')
    finish('jar', True)


which = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['hero', 'spider', 'hall', 'jar']
for w in which:
    globals()[w]()
