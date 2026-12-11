"""Export approved models to Unity. Material names carry colour|rough|metal|emission."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import characters, monsters

DEST = os.path.join(ROOT, '04-unity', 'Moshak', 'Assets', 'Models')


def pot_rigged():
    """Design 2, rebuilt with knees, elbows, a head and a chest that Unity can pose."""
    scene = bpy.context.scene.collection

    # Clean hierarchy: every transform is a pure offset, with no parent-inverse matrices.
    at = {}   # pivot -> its position in the character

    def pivot(name, loc, parent=None):
        e = bpy.data.objects.new(name, None)
        scene.objects.link(e)
        at[e] = Vector(loc)
        if parent:
            e.parent = parent
        e.location = at[e] - at.get(parent, Vector())
        return e

    def attach(objs, parent):
        bpy.context.view_layer.update()
        worlds = [(o, o.matrix_world.copy()) for o in objs]
        for o, world in worlds:
            o.data.transform(Matrix.Translation(-at[parent]) @ world)
            o.parent = parent
            o.matrix_parent_inverse = Matrix()
            o.matrix_basis = Matrix()

    def made(fn):
        before = set(scene.objects)
        fn()
        return [o for o in scene.objects if o not in before]

    chest = pivot('chest', (0, 0, 0.40))
    head = pivot('head', (0, 0, 0.66), chest)
    scarf = pivot('scarf', (0.05, -0.09, 0.63), chest)

    saved = characters.legs, characters.arms
    characters.legs = characters.arms = lambda *a, **k: None
    body = made(characters.pot)
    characters.legs, characters.arms = saved

    for o in body:
        bpy.context.view_layer.update()
        c = sum((o.matrix_world @ Vector(v) for v in o.bound_box), Vector()) / 8
        red = o.data.materials and o.data.materials[0].name.startswith('#8c2f28')
        attach([o], head if c.z > 0.67 else scarf if red and c.z < 0.6 else chest)

    skin, pants, sleeve = mat('#d09a70', vary=0.08), mat('#2c3450'), mat('#6d7fae')
    for s, side in ((-1, 'L'), (1, 'R')):
        # leg: hip -> knee -> foot
        hip, knee, ankle = (0.075 * s, 0, 0.40), (0.095 * s, 0, 0.22), (0.098 * s, 0, 0.05)
        leg = pivot('leg' + side, hip)
        kne = pivot('knee' + side, knee, leg)
        attach(made(lambda: tube([hip, knee], [0.072, 0.052], pants)), leg)
        attach(made(lambda: (tube([knee, (0.097 * s, 0, 0.13)], [0.052, 0.038], pants),
                             tube([(0.097 * s, 0, 0.15), ankle], [0.03, 0.027], skin),
                             ball((0.1 * s, -0.035, 0.03), 0.046, skin, (1, 1.55, 0.7)))), kne)
        # arm: shoulder -> elbow -> hand (a bit longer and lighter so it reads)
        sh, el, hand = (0.12 * s, 0, 0.585), (0.19 * s, 0.01, 0.455), (0.235 * s, -0.01, 0.315)
        arm = pivot('arm' + side, sh, chest)
        elbow = pivot('elbow' + side, el, arm)
        attach(made(lambda: tube([sh, el], [0.058, 0.044], sleeve)), arm)
        h = Vector(hand)
        attach(made(lambda: (tube([el, h.lerp(Vector(el), 0.22)], [0.044, 0.04], sleeve),
                             tube([h.lerp(Vector(el), 0.28), h], [0.029, 0.027], skin),
                             ball(h, 0.048, skin, (1, 0.85, 1.1)),
                             tube([h, h + Vector((-0.04 * s, -0.035, -0.015))], [0.02, 0.016], skin))), elbow)


def export(build, name):
    reset()
    build()
    for m in list(bpy.data.materials):  # renaming re-sorts the collection
        b = m.node_tree.nodes.get('Principled BSDF')
        if not b:
            continue
        m.name = '%s_%d_%d_%d' % (m.name[1:7], round(b.inputs['Roughness'].default_value * 100),
                                  round(b.inputs['Metallic'].default_value * 100),
                                  round(b.inputs['Emission Strength'].default_value * 10)
                                  if b.inputs['Emission Strength'].default_value and m.name else 0)
    tris = 0
    dg = bpy.context.evaluated_depsgraph_get()
    for o in bpy.context.scene.collection.objects:
        if o.type != 'MESH':
            continue
        n = len(o.evaluated_get(dg).data.loop_triangles) if False else len(o.data.polygons) * 2
        if any(md.type == 'REMESH' for md in o.modifiers):
            o.modifiers.new('dec', 'DECIMATE').ratio = 0.2
        tris += n
    bpy.ops.export_scene.fbx(filepath=os.path.join(DEST, name + '.fbx'), use_mesh_modifiers=True,
                             apply_scale_options='FBX_SCALE_ALL', bake_space_transform=name != 'moshak',  # baking breaks nested joints
                             object_types={'MESH', 'EMPTY'}, add_leaf_bones=False)
    print('EXPORTED', name, tris)


export(pot_rigged, 'moshak')
export(monsters.collector, 'collector')

import modes
export(lambda: (random.seed(4), modes.jar((0, 0, 0), 1.0)), 'jar')
