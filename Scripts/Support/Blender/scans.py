# Supports Scripts/MakeAssets.cs and is not run directly. Turns the CC0 scans from Poly Haven that
# Scripts/Support/Textures/scans.py fetched (mossy rocks, ferns, stumps, a rock face) into models of
# the game: one GLB per rock or plant, standing on the ground at its own origin, and the pictures of
# each scan as a texture set that a material of Assets/Materials/Nature.json names.
# Usage: run.sh scans.py [scan ...]
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
from mathutils import Vector
from PIL import Image, ImageStat

import kit

CACHE = os.path.join(kit.DATA, 'Sources', 'Scans')
RES = '2k'

# scan: (texture set, material, [(object suffix, model name, triangle budget or None)], whether it has holes)
SCANS = {
    'rock_moss_set_01': ('RockMossA', 'RockMossA', [('rock01', 'Rock01', 7000), ('rock02', 'Rock02', 7000),
                                                    ('rock03', 'Rock03', None), ('rock04', 'Rock04', 7000),
                                                    ('rock05', 'Rock05', 7000), ('rock06', 'Rock06', 6000)], False),
    'rock_moss_set_02': ('RockMossB', 'RockMossB', [('rock07', 'Rock07', 5000), ('rock08', 'Rock08', 4000),
                                                    ('rock09', 'Rock09', 4000), ('rock10', 'Rock10', 5000),
                                                    ('rock11', 'Rock11', 5000), ('rock12', 'Rock12', 4000),
                                                    ('rock13', 'Rock13', 5000)], False),
    'tree_stump_01': ('StumpA', 'StumpA', [('', 'Stump1', 6000)], False),
    'tree_stump_02': ('StumpB', 'StumpB', [('', 'Stump2', 6000)], False),
    'rock_face_02': ('CliffRock', 'CliffRock', [('', 'Cliff', 12000)], False),
    'fern_02': ('Fern', 'Fern', [('_a', 'Fern1', 600), ('_b', 'Fern2', 700), ('_c', 'Fern3', 700), ('_d', 'Fern4', 600)], True),
    'shrub_03': ('Shrub', 'Shrub', [('_a', 'Shrub1', 700), ('_b', 'Shrub2', 700)], True),
}


def pictures(scan, name, holes):
    """Writes the pictures of a scan as a texture set: color (with its holes), normal and ORM."""
    source = os.path.join(CACHE, scan, 'textures')
    target = os.path.join(kit.ASSETS, 'Textures', name)
    os.makedirs(target, exist_ok=True)
    color = Image.open(os.path.join(source, '%s_diff_%s.jpg' % (scan, RES))).convert('RGB')
    if holes:
        alpha = Image.open(os.path.join(source, '%s_alpha_%s.png' % (scan, RES))).convert('L').resize(color.size)
        # What is see-through takes the mean color of what is not, or the smaller copies of the picture darken at every edge.
        mean = ImageStat.Stat(color, alpha.point(lambda value: 255 if value > 127 else 0)).mean
        under = Image.new('RGB', color.size, tuple(int(value) for value in mean))
        under.paste(color, mask=alpha)
        under.putalpha(alpha)
        under.save(os.path.join(target, name + '_Color.png'), optimize=True)
    else:
        color.save(os.path.join(target, name + '_Color.jpg'), quality=92)
    Image.open(os.path.join(source, '%s_nor_gl_%s.jpg' % (scan, RES))).convert('RGB').save(
        os.path.join(target, name + '_Normal.jpg'), quality=92)
    packed = os.path.join(source, '%s_arm_%s.jpg' % (scan, RES))
    if os.path.exists(packed):
        orm = Image.open(packed).convert('RGB')
    else:
        rough = Image.open(os.path.join(source, '%s_rough_%s.jpg' % (scan, RES))).convert('L')
        orm = Image.merge('RGB', (Image.new('L', rough.size, 255), rough, Image.new('L', rough.size, 0)))
    orm.save(os.path.join(target, name + '_ORM.jpg'), quality=90)


def convert(scan):
    """Builds the models of one scan."""
    name, material, parts, holes = SCANS[scan]
    pictures(scan, name, holes)
    kit.reset()
    bpy.ops.import_scene.gltf(filepath=os.path.join(CACHE, scan, scan + '.gltf'))
    look = kit.material(material)
    for suffix, model, budget in parts:
        found = [obj for obj in bpy.data.objects if obj.type == 'MESH' and (obj.name == scan + suffix or
                 obj.name.startswith(scan + suffix + '_LOD0') or obj.name == '%s_%s' % (scan, suffix))]
        if not found:
            raise KeyError('%s has no part %s' % (scan, suffix))
        obj = found[0]
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        mesh = obj.data
        count = sum(len(polygon.vertices) - 2 for polygon in mesh.polygons)
        if budget is not None and count > budget:
            modifier = obj.modifiers.new('Fewer', 'DECIMATE')
            modifier.ratio = budget / count
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        corners = [Vector(corner) for corner in obj.bound_box]
        middle = Vector(((min(c.x for c in corners) + max(c.x for c in corners)) / 2.0,
                         (min(c.y for c in corners) + max(c.y for c in corners)) / 2.0, 0.0))
        for vertex in mesh.vertices:
            vertex.co -= middle
        mesh.materials.clear()
        mesh.materials.append(look)
        obj.name = model
        mesh.name = model
        size = obj.dimensions
        low = min(vertex.co.z for vertex in mesh.vertices)
        print('%s: %.2f x %.2f x %.2f m, %.2f m of it below the ground' % (model, size.x, size.y, size.z, -low))
        kit.export([obj], 'Assets/Models/Nature/%s.glb' % model)
        kit.render('Nature/' + model, [obj], views=((30.0, 16.0),), size=(640, 420), samples=24)


def main():
    wanted = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for scan in SCANS:
        if not wanted or scan in wanted:
            convert(scan)


main()
