"""Shared helpers: primitives, clay materials, studio, rendering. Blender 4.5."""
import bpy, bmesh, math, random, sys, os
from mathutils import Vector, Matrix, noise

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
_mats = {}
DETAIL = {'steps': 8, 'seg': None, 'ball': None}   # art.py lowers these for the game


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()
    random.seed(7)


def srgb(h):
    h = h.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1.0,)


def mat(color, rough=0.75, metal=0.0, bump=0.25, scale=14, vary=0.28, emit=0.0, sss=0.0):
    key = (color, rough, metal, bump, scale, vary, emit, sss)
    if key in _mats:
        return _mats[key]
    m = bpy.data.materials.new(color)
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes['Principled BSDF']
    base = srgb(color)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    b.inputs['Base Color'].default_value = base
    if emit:
        b.inputs['Emission Color'].default_value = base
        b.inputs['Emission Strength'].default_value = emit
    else:
        tc = nt.nodes.new('ShaderNodeTexCoord')
        n = nt.nodes.new('ShaderNodeTexNoise')
        n.inputs['Scale'].default_value = scale
        n.inputs['Detail'].default_value = 6
        nt.links.new(tc.outputs['Object'], n.inputs['Vector'])
        ramp = nt.nodes.new('ShaderNodeValToRGB')
        e = ramp.color_ramp.elements
        e[0].position, e[1].position = 0.32, 0.68
        e[0].color = tuple(c * (1 - vary) for c in base[:3]) + (1,)
        e[1].color = tuple(min(1, c * (1 + vary)) for c in base[:3]) + (1,)
        nt.links.new(n.outputs['Fac'], ramp.inputs['Fac'])
        nt.links.new(ramp.outputs['Color'], b.inputs['Base Color'])
        if bump:
            n2 = nt.nodes.new('ShaderNodeTexNoise')
            n2.inputs['Scale'].default_value = scale * 4
            nt.links.new(tc.outputs['Object'], n2.inputs['Vector'])
            bp = nt.nodes.new('ShaderNodeBump')
            bp.inputs['Strength'].default_value = bump
            bp.inputs['Distance'].default_value = 0.02
            nt.links.new(n2.outputs['Fac'], bp.inputs['Height'])
            nt.links.new(bp.outputs['Normal'], b.inputs['Normal'])
    _mats[key] = m
    return m


def obj(name, bm, m, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if m:
        me.materials.append(m)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    return o


def ball(loc, r, m, scale=(1, 1, 1), rot=(0, 0, 0), seg=32):
    seg = min(seg, DETAIL['ball'] or seg)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=r)
    o = obj('ball', bm, m)
    o.location, o.scale, o.rotation_euler = loc, scale, rot
    return o


def box(loc, size, m, bevel=0.02, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    o = obj('box', bm, m, smooth=False)
    o.location, o.rotation_euler = loc, rot
    if bevel:
        md = o.modifiers.new('b', 'BEVEL')
        md.width, md.segments = min(bevel, min(size) * 0.45), 3
        for p in o.data.polygons:
            p.use_smooth = True
    return o


def tube(points, radii, m, seg=16, caps=True):
    """Smooth tapered tube through points (Catmull-Rom)."""
    pts = [Vector(p) for p in points]
    if not isinstance(radii, (list, tuple)):
        radii = [radii] * len(pts)
    P, R = [], []
    steps = DETAIL['steps']
    seg = min(seg, DETAIL['seg'] or seg)
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for s in range(steps):
            t = s / steps
            P.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                            + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
            R.append(radii[i] * (1 - t) + radii[i + 1] * t)
    P.append(pts[-1])
    R.append(radii[-1])
    bm = bmesh.new()
    rings = []
    ref = Vector((0, 1, 0))
    for i, p in enumerate(P):
        d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        a = d.orthogonal().normalized() if i == 0 else (ref - d * ref.dot(d)).normalized()
        ref = a
        b = d.cross(a)
        rings.append([bm.verts.new(p + (a * math.cos(k / seg * math.tau) + b * math.sin(k / seg * math.tau)) * R[i])
                      for k in range(seg)])
    for i in range(len(rings) - 1):
        for k in range(seg):
            bm.faces.new((rings[i][k], rings[i][(k + 1) % seg], rings[i + 1][(k + 1) % seg], rings[i + 1][k]))
    if caps:
        bm.faces.new(reversed(rings[0]))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if caps:
        for i in (0, -1):
            bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=R[i] * 0.98,
                                      matrix=Matrix.Translation(P[i]))
    return obj('tube', bm, m)


def lathe(loc, profile, m, seg=48, solid=0.0, wrinkle=0.0, wscale=6.0, squash=1.0, open_front=0.0):
    """Revolve [(radius, z), ...] around Z. wrinkle = cloth folds. open_front = gap angle (radians)."""
    bm = bmesh.new()
    P = []
    for i in range(len(profile) - 1):
        for s in range(6):
            t = s / 6
            P.append((profile[i][0] * (1 - t) + profile[i + 1][0] * t,
                      profile[i][1] * (1 - t) + profile[i + 1][1] * t))
    P.append(profile[-1])
    rings = []
    for r, z in P:
        ring = []
        for k in range(seg + 1):
            u = k / seg
            a = -math.pi / 2 + open_front / 2 + u * (math.tau - open_front)
            rr = r
            if wrinkle:
                rr *= 1 + wrinkle * noise.noise(Vector((math.cos(a) * wscale, math.sin(a) * wscale, z * wscale)))
            ring.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a) * squash, z)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(seg):
            bm.faces.new((rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k]))
    if not open_front:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
    o = obj('lathe', bm, m)
    o.location = loc
    if solid:
        md = o.modifiers.new('s', 'SOLIDIFY')
        md.thickness, md.offset = solid, 0
    return o


def torus(loc, R, r, m, rot=(0, 0, 0), scale=(1, 1, 1)):
    pts = [(R * math.cos(a / 24 * math.tau), R * math.sin(a / 24 * math.tau), 0) for a in range(25)]
    o = tube(pts, r, m, seg=10, caps=False)
    o.location, o.rotation_euler, o.scale = loc, rot, scale
    return o


def clay(parts, m, voxel=0.015, smooth=6, lumpy=0.0):
    """Fuse parts into one soft sculpted mesh."""
    dg = bpy.context.evaluated_depsgraph_get()
    bpy.context.view_layer.update()
    bm = bmesh.new()
    for p in parts:
        me = bpy.data.meshes.new_from_object(p.evaluated_get(dg))
        me.transform(p.matrix_world)
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    for p in parts:
        bpy.data.objects.remove(p)
    o = obj('clay', bm, m)
    r = o.modifiers.new('r', 'REMESH')
    r.mode, r.voxel_size, r.use_smooth_shade = 'VOXEL', voxel, True
    s = o.modifiers.new('s', 'SMOOTH')
    s.iterations, s.factor = smooth, 0.6
    if lumpy:
        tx = bpy.data.textures.new('c', 'CLOUDS')
        tx.noise_scale = voxel * 9
        d = o.modifiers.new('d', 'DISPLACE')
        d.texture, d.strength, d.mid_level = tx, lumpy, 0.5
    return o


def chain(a, b, m, link=0.045):
    a, b = Vector(a), Vector(b)
    n = max(2, int((b - a).length / (link * 1.5)))
    q = (b - a).to_track_quat('X', 'Z')
    for i in range(n):
        o = torus(a.lerp(b, (i + 0.5) / n), link, link * 0.22, m, scale=(1.3, 0.8, 1))
        o.rotation_euler = (q @ Matrix.Rotation(math.pi / 2 * (i % 2), 3, 'X').to_quaternion()).to_euler()


def light(loc, energy, color, size=1.0, kind='AREA', target=(0, 0, 0.7)):
    l = bpy.data.lights.new('l', kind)
    l.energy, l.color = energy, srgb(color)[:3]
    if kind == 'AREA':
        l.size = size
    elif kind in ('POINT', 'SPOT'):
        l.shadow_soft_size = size
    o = bpy.data.objects.new('l', l)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    return o


def camera(loc, target, lens=70):
    c = bpy.data.cameras.new('c')
    c.lens = lens
    o = bpy.data.objects.new('c', c)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = o
    return o


def world(color, strength=1.0):
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    bg = w.node_tree.nodes['Background']
    bg.inputs['Color'].default_value = srgb(color)
    bg.inputs['Strength'].default_value = strength
    bpy.context.scene.world = w


def label(text, loc, size, color='#e9ddc4'):
    c = bpy.data.curves.new('t', 'FONT')
    c.body, c.size, c.align_x = text, size, 'CENTER'
    o = bpy.data.objects.new('t', c)
    bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = loc, (math.pi / 2, 0, 0)
    c.materials.append(mat(color, emit=0.9))
    return o


def render(path, w, h, samples=48):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    e = sc.eevee
    e.taa_render_samples = samples
    e.use_raytracing = True
    e.use_shadows = True
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def sweep(m, back, width=40):
    """Seamless floor-to-wall backdrop."""
    prof = [(-20, 0)] + [(back + 1.5 * math.sin(a), 1.5 - 1.5 * math.cos(a))
                         for a in [i / 12 * math.pi / 2 for i in range(13)]] + [(back + 1.5, 20)]
    bm = bmesh.new()
    rows = [[bm.verts.new((x, y, z - 0.002)) for y, z in prof] for x in (-width / 2, width / 2)]
    for i in range(len(prof) - 1):
        bm.faces.new((rows[0][i], rows[1][i], rows[1][i + 1], rows[0][i + 1]))
    return obj('sweep', bm, m)


def studio(number, height, bg='#262436'):
    """Same lighting for every concept tile. Character stands at origin, faces -Y."""
    world(bg, 0.55)
    k = height
    sweep(mat(bg, 0.95, vary=0.14, scale=1.2, bump=0.05), 1.3 * k)
    light((-1.6 * k, -2.0 * k, 2.1 * k), 130 * k * k, '#ffd9ae', 1.0 * k, target=(0, 0, 0.55 * k))
    light((2.2 * k, -1.2 * k, 0.9 * k), 55 * k * k, '#a8c0ff', 1.5 * k, target=(0, 0, 0.5 * k))
    light((0.9 * k, 1.5 * k, 1.7 * k), 110 * k * k, '#7fd0ff', 0.6 * k, target=(0, 0, 0.7 * k))
    camera((0.8 * k, -3.5 * k, 1.0 * k), (0, 0, 0.52 * k), lens=95)
    label(str(number), (-0.43 * k, -0.25 * k, 0.02 * k), 0.15 * k)
