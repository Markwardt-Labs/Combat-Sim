# Supports Scripts/MakeAssets.cs and is not run directly. Shared helpers for the Blender scripts
# that build the models of the game: primitives that come with bevels and with UVs in meters,
# materials taken by name from Assets/Materials/*.json, GLB export and preview renders.
#
# Conventions of every model: meters, Blender +Z up and -Y forward (exported as glTF +Y up, so
# Blender -Y becomes Godot +Z), origin at the middle of the foot, UVs in meters (1 UV = 1 m; the
# material library scales them per material), wood grain and planks along V, and only material
# names from Assets/Materials/*.json, since the game replaces every material by name.
import json
import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
ASSETS = os.path.join(ROOT, 'Assets')
DATA = os.path.join(ROOT, 'Scripts', 'Support', 'Data')
UV = 'UVMap'


def reset():
    """Empties the scene."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    return scene


def library():
    """Returns the material definitions of the game."""
    merged = {}
    folder = os.path.join(ASSETS, 'Materials')
    for name in sorted(os.listdir(folder)):
        if name.endswith('.json'):
            with open(os.path.join(folder, name), encoding='utf8') as file:
                merged.update(json.load(file))
    return merged


def hex_color(text):
    """Turns 'rrggbb' (sRGB) into a linear RGBA tuple."""
    def channel(value):
        value /= 255.0
        return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4
    return tuple(channel(int(text[i:i + 2], 16)) for i in (0, 2, 4)) + (1.0,)


def material(name):
    """Returns the material with this name, made with a preview of its texture set on first use."""
    found = bpy.data.materials.get(name)
    if found is not None:
        return found
    entry = library().get(name)
    if entry is None:
        raise KeyError('Material %s is not in Assets/Materials/*.json' % name)
    result = bpy.data.materials.new(name)
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    shader = nodes['Principled BSDF']
    tint = hex_color(entry['tint']) if 'tint' in entry else (1.0, 1.0, 1.0, 1.0)
    if 'paint' in entry:
        tint = hex_color(entry['paint'])
    shader.inputs['Base Color'].default_value = tint
    shader.inputs['Roughness'].default_value = entry.get('rough', 0.7)
    shader.inputs['Metallic'].default_value = entry.get('metal', 0.0)
    if 'glow' in entry:
        shader.inputs['Emission Color'].default_value = hex_color(entry['glow'])
        shader.inputs['Emission Strength'].default_value = entry.get('energy', 2.0)
    result.diffuse_color = tint
    if entry.get('kind') == 'foliage':
        leaves = nodes.new('ShaderNodeTexImage')
        leaves.image = bpy.data.images.load(os.path.join(ASSETS, entry['color']), check_existing=True)
        links.new(leaves.outputs['Color'], shader.inputs['Base Color'])
        links.new(leaves.outputs['Alpha'], shader.inputs['Alpha'])
        shader.inputs['Roughness'].default_value = 0.5
        result.blend_method = 'CLIP'
        result.shadow_method = 'CLIP'
        result.use_backface_culling = False
        return result
    folder = os.path.join(ASSETS, 'Textures', entry.get('set', ''))
    if 'set' not in entry or not os.path.isdir(folder):
        return result
    coordinates = nodes.new('ShaderNodeTexCoord')
    mapping = nodes.new('ShaderNodeMapping')
    scale = 1.0 / entry.get('size', 1.0)
    mapping.inputs['Scale'].default_value = (scale, scale, scale)
    links.new(coordinates.outputs['UV'], mapping.inputs['Vector'])

    def image(suffix, data):
        path = os.path.join(folder, '%s_%s.jpg' % (entry['set'], suffix))
        if not os.path.exists(path):
            return None
        node = nodes.new('ShaderNodeTexImage')
        node.image = bpy.data.images.load(path, check_existing=True)
        if data:
            node.image.colorspace_settings.name = 'Non-Color'
        links.new(mapping.outputs['Vector'], node.inputs['Vector'])
        return node

    color = image('Color', False)
    if color is not None and 'paint' not in entry:
        mix = nodes.new('ShaderNodeMix')
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs['Factor'].default_value = 1.0
        links.new(color.outputs['Color'], mix.inputs['A'])
        mix.inputs['B'].default_value = tint
        links.new(mix.outputs['Result'], shader.inputs['Base Color'])
    orm = image('ORM', True)
    if orm is not None:
        split = nodes.new('ShaderNodeSeparateColor')
        links.new(orm.outputs['Color'], split.inputs['Color'])
        links.new(split.outputs['Green'], shader.inputs['Roughness'])
        if 'metal' not in entry:
            links.new(split.outputs['Blue'], shader.inputs['Metallic'])
    normal = image('Normal', True)
    if normal is not None:
        bump = nodes.new('ShaderNodeNormalMap')
        links.new(normal.outputs['Color'], bump.inputs['Color'])
        links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return result


def uv_layer(bm):
    """Returns the UV layer of a bmesh."""
    return bm.loops.layers.uv.get(UV) or bm.loops.layers.uv.new(UV)


def to_object(bm, name, mat=None, smooth=40.0):
    """Turns a bmesh into an object of the scene with one material and smooth shading."""
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    result = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(result)
    if mat is not None:
        mesh.materials.append(material(mat) if isinstance(mat, str) else mat)
    shade(result, smooth)
    return result


def shade(obj, angle=40.0):
    """Shades an object smooth below an angle between faces and flat above it."""
    mesh = obj.data
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    mesh.use_auto_smooth = True
    mesh.auto_smooth_angle = math.radians(angle)
    return obj


def weighted_normals(obj):
    """Adds face weighted normals, which keep the flat sides of a beveled shape flat."""
    modifier = obj.modifiers.new('Weighted', 'WEIGHTED_NORMAL')
    modifier.keep_sharp = True
    modifier.weight = 60
    return obj


def frame(a, b, roll=0.0):
    """Returns a matrix at a whose +Z points to b, with +X kept level and turned by roll."""
    a, b = Vector(a), Vector(b)
    z = (b - a).normalized()
    up = Vector((0.0, 0.0, 1.0))
    x = up.cross(z)
    if x.length < 1e-5:
        x = Vector((1.0, 0.0, 0.0))
    x.normalize()
    y = z.cross(x)
    matrix = Matrix((x, y, z)).transposed().to_4x4()
    matrix.translation = a
    return matrix @ Matrix.Rotation(roll, 4, 'Z')


def place(at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0)):
    """Returns a matrix for a position and XYZ Euler angles in degrees."""
    from mathutils import Euler
    matrix = Euler([math.radians(value) for value in rot], 'XYZ').to_matrix().to_4x4()
    matrix.translation = Vector(at)
    return matrix


def box_uv(bm, scale=1.0, grain=None):
    """Gives every face of a bmesh UVs in meters projected along its main axis. With grain (a
    direction), V runs along that direction on every face that is not across it."""
    layer = uv_layer(bm)
    grain = Vector(grain).normalized() if grain is not None else None
    for face in bm.faces:
        normal = face.normal
        if grain is not None and abs(normal.dot(grain)) < 0.8:
            v_axis = (grain - normal * grain.dot(normal)).normalized()
            u_axis = v_axis.cross(normal).normalized()
        else:
            axis = max(range(3), key=lambda index: abs(normal[index]))
            u_axis = Vector((0.0, 1.0, 0.0)) if axis == 0 else Vector((1.0, 0.0, 0.0))
            v_axis = Vector((0.0, 1.0, 0.0)) if axis == 2 else Vector((0.0, 0.0, 1.0))
        for loop in face.loops:
            loop[layer].uv = (loop.vert.co.dot(u_axis) * scale, loop.vert.co.dot(v_axis) * scale)


def bevel_all(bm, width, segments=2, angle=30.0):
    """Bevels every edge of a bmesh that is sharper than an angle."""
    if width <= 0.0:
        return
    edges = [edge for edge in bm.edges
             if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > math.radians(angle)]
    if edges:
        bmesh.ops.bevel(bm, geom=edges, offset=width, offset_type='OFFSET', segments=segments, profile=0.5,
                        affect='EDGES', clamp_overlap=True)


def lay(bm, matrix):
    """Moves a bmesh by a matrix. One that mirrors would leave the faces looking inward, so they are turned back."""
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts)
    if matrix.determinant() < 0.0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)


def box(size, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat=None, bevel=0.01, name='Box', grain=None, matrix=None,
        foot=False):
    """A box of size (x, y, z) around `at`, or standing on `at` with foot. Beveled, UVs in meters."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if foot:
        bmesh.ops.translate(bm, vec=(0.0, 0.0, size[2] / 2.0), verts=bm.verts)
    bevel_all(bm, min(bevel, min(size) * 0.3))
    lay(bm, matrix if matrix is not None else place(at, rot))
    bm.normal_update()
    box_uv(bm, grain=grain)
    obj = to_object(bm, name, mat)
    return weighted_normals(obj) if bevel > 0.0 else obj


def beam(a, b, width, height=None, mat=None, bevel=0.01, roll=0.0, name='Beam'):
    """A box from a to b with a cross section of width x height, the grain along its length."""
    a, b = Vector(a), Vector(b)
    height = width if height is None else height
    length = (b - a).length
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(width, height, length), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(0.0, 0.0, length / 2.0), verts=bm.verts)
    bevel_all(bm, min(bevel, min(width, height) * 0.3))
    bm.normal_update()
    box_uv(bm, grain=(0.0, 0.0, 1.0))
    bmesh.ops.transform(bm, matrix=frame(a, b, math.radians(roll)), verts=bm.verts)
    obj = to_object(bm, name, mat)
    return weighted_normals(obj) if bevel > 0.0 else obj


def lathe(profile, segments=24, mat=None, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), name='Lathe', matrix=None,
          smooth=50.0, cap=True):
    """Turns a profile of (radius, height) points around Z. U runs around (in meters at the widest
    radius), V along the profile, so the grain of a turned post runs up it."""
    bm = bmesh.new()
    layer = uv_layer(bm)
    widest = max(radius for radius, _ in profile)
    rings = []
    for radius, height in profile:
        rings.append([bm.verts.new((radius * math.cos(2.0 * math.pi * index / segments),
                                    radius * math.sin(2.0 * math.pi * index / segments), height))
                      for index in range(segments)])
    travel = [0.0]
    for index in range(1, len(profile)):
        travel.append(travel[-1] + math.hypot(profile[index][0] - profile[index - 1][0],
                                              profile[index][1] - profile[index - 1][1]))
    around = 2.0 * math.pi * widest
    for ring in range(len(profile) - 1):
        for index in range(segments):
            following = (index + 1) % segments
            face = bm.faces.new((rings[ring][index], rings[ring][following], rings[ring + 1][following],
                                 rings[ring + 1][index]))
            corners = ((index, ring), (index + 1, ring), (index + 1, ring + 1), (index, ring + 1))
            for loop, (u, v) in zip(face.loops, corners):
                loop[layer].uv = (around * u / segments, travel[v])
    if cap:
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            radius = (ring[0].co.x ** 2 + ring[0].co.y ** 2) ** 0.5
            if radius > 1e-4:
                face = bm.faces.new(list(reversed(ring)) if flip else ring)
                for loop in face.loops:
                    loop[layer].uv = (loop.vert.co.x, loop.vert.co.y)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    lay(bm, matrix if matrix is not None else place(at, rot))
    return to_object(bm, name, mat, smooth)


def cylinder(radius, height, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat=None, segments=24, bevel=0.01,
             top=None, name='Cylinder', matrix=None):
    """A cylinder (or cone frustum with top) standing on `at`, with rounded rims."""
    top = radius if top is None else top
    bevel = min(bevel, radius * 0.3, height * 0.3)
    profile = [(0.0, 0.0), (max(radius - bevel, 0.0), 0.0), (radius, bevel), (top, height - bevel),
               (max(top - bevel, 0.0), height), (0.0, height)]
    return lathe(profile, segments, mat, at, rot, name, matrix)


def tube(a, b, radius, mat=None, segments=16, top=None, bevel=0.005, name='Tube'):
    """A cylinder from a to b."""
    return cylinder(radius, (Vector(b) - Vector(a)).length, mat=mat, segments=segments, bevel=bevel, top=top,
                    name=name, matrix=frame(a, b))


def sphere(radius, at=(0.0, 0.0, 0.0), mat=None, segments=24, rings=12, scale=(1.0, 1.0, 1.0), name='Sphere'):
    """A UV sphere, optionally squashed."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=radius)
    bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts)
    bm.normal_update()
    box_uv(bm)
    bmesh.ops.translate(bm, vec=Vector(at), verts=bm.verts)
    return to_object(bm, name, mat, 80.0)


def prism(outline, depth, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat=None, bevel=0.01, name='Prism',
          grain=None, matrix=None):
    """Extrudes a flat outline of (x, z) points along +Y by depth, centered on Y. Good for gables,
    brackets, blades and anything with a constant cross section."""
    bm = bmesh.new()
    verts = [bm.verts.new((x, -depth / 2.0, z)) for x, z in outline]
    face = bm.faces.new(verts)
    bm.normal_update()
    if face.normal.y > 0.0:
        bmesh.ops.reverse_faces(bm, faces=[face])
    extruded = bmesh.ops.extrude_face_region(bm, geom=[face])
    bmesh.ops.translate(bm, vec=(0.0, depth, 0.0),
                        verts=[item for item in extruded['geom'] if isinstance(item, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_all(bm, bevel)
    bmesh.ops.transform(bm, matrix=matrix if matrix is not None else place(at, rot), verts=bm.verts)
    bm.normal_update()
    box_uv(bm, grain=grain)
    obj = to_object(bm, name, mat)
    return weighted_normals(obj) if bevel > 0.0 else obj


def surface(function, columns, rows, mat=None, thickness=0.0, name='Surface', uv_scale=(1.0, 1.0), smooth=60.0):
    """A grid surface through function(u, v) -> point for u, v in 0..1, with UVs from the lengths
    measured along it (U across columns, V across rows), optionally given a thickness."""
    bm = bmesh.new()
    layer = uv_layer(bm)
    points = [[Vector(function(column / columns, row / rows)) for column in range(columns + 1)]
              for row in range(rows + 1)]
    verts = [[bm.verts.new(point) for point in line] for line in points]
    middle_row, middle_column = rows // 2, columns // 2
    u_at = [0.0]
    for column in range(1, columns + 1):
        u_at.append(u_at[-1] + (points[middle_row][column] - points[middle_row][column - 1]).length)
    v_at = [0.0]
    for row in range(1, rows + 1):
        v_at.append(v_at[-1] + (points[row][middle_column] - points[row - 1][middle_column]).length)
    for row in range(rows):
        for column in range(columns):
            face = bm.faces.new((verts[row][column], verts[row][column + 1], verts[row + 1][column + 1],
                                 verts[row + 1][column]))
            corners = ((column, row), (column + 1, row), (column + 1, row + 1), (column, row + 1))
            for loop, (u, v) in zip(face.loops, corners):
                loop[layer].uv = (u_at[u] * uv_scale[0], v_at[v] * uv_scale[1])
    obj = to_object(bm, name, mat, smooth)
    if thickness > 0.0:
        modifier = obj.modifiers.new('Solid', 'SOLIDIFY')
        modifier.thickness = thickness
        modifier.offset = -1.0
    return obj


def pipe(points, radius, mat=None, segments=10, closed=False, name='Pipe', smooth=True):
    """A round pipe along a line of points (a rope, a rail, a ring), smoothed into a curve."""
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = max(segments // 4, 1)
    curve.use_fill_caps = True
    curve.resolution_u = 6 if smooth else 1
    spline = curve.splines.new('NURBS' if smooth else 'POLY')
    spline.points.add(len(points) - 1)
    for point, position in zip(spline.points, points):
        point.co = (*position, 1.0)
    spline.use_cyclic_u = closed
    spline.use_endpoint_u = not closed
    spline.order_u = min(4, len(points))
    holder = bpy.data.objects.new(name, curve)
    bpy.context.scene.collection.objects.link(holder)
    graph = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(holder.evaluated_get(graph))
    bpy.data.objects.remove(holder)
    bpy.data.curves.remove(curve)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bpy.data.meshes.remove(mesh)
    bm.normal_update()
    box_uv(bm)
    return to_object(bm, name, mat, 80.0)


def from_bmesh(bm, mat=None, name='Mesh', grain=None, bevel=0.0, smooth=40.0, uv=True):
    """Finishes a bmesh built by hand: normals out, optional bevel, UVs in meters, one material."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_all(bm, bevel)
    bm.normal_update()
    if uv:
        box_uv(bm, grain=grain)
    obj = to_object(bm, name, mat, smooth)
    return weighted_normals(obj) if bevel > 0.0 else obj


def apply_modifiers(obj):
    """Applies every modifier of an object."""
    graph = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(graph), preserve_all_data_layers=True, depsgraph=graph)
    old = obj.data
    obj.modifiers.clear()
    obj.data = mesh
    if old.users == 0:
        bpy.data.meshes.remove(old)
    return obj


def join(objects, name):
    """Joins objects into one, keeping the material of every part."""
    objects = [obj for obj in objects if obj is not None]
    for obj in objects:
        apply_modifiers(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    result = bpy.context.view_layer.objects.active
    result.name = name
    result.data.name = name
    return result


def roughen(obj, strength=0.02, scale=1.5, seed=0, cuts=0, keep_foot=False):
    """Moves the points of an object by smooth noise so that it stops looking machine made: sagging
    beams, uneven stones. With cuts, long edges are divided first. UVs are kept."""
    apply_modifiers(obj)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    if cuts > 0:
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    offset = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    for vert in bm.verts:
        if keep_foot and vert.co.z < 0.01:
            continue
        vert.co += noise.noise_vector(vert.co * scale + offset) * strength
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    return obj


def transform(obj, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0)):
    """Moves the points of an object (its origin stays), so that UVs in meters stay valid when the
    scale is 1."""
    matrix = place(at, rot) @ Matrix.Diagonal((*scale, 1.0))
    obj.data.transform(matrix)
    obj.data.update()
    return obj


def copy(obj, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0)):
    """Returns a moved copy of an object."""
    apply_modifiers(obj)
    result = obj.copy()
    result.data = obj.data.copy()
    bpy.context.scene.collection.objects.link(result)
    return transform(result, at, rot, scale)


def triangles(objects):
    """Counts the triangles of objects."""
    return sum(len(polygon.vertices) - 2 for obj in objects for polygon in obj.data.polygons)


def export(objects, path, skins=False, animations=False):
    """Writes objects as one GLB without textures: the game gives every material its look by name."""
    path = path if os.path.isabs(path) else os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_materials='EXPORT', export_image_format='NONE',
                              export_cameras=False, export_lights=False, export_animations=animations,
                              export_skins=skins, export_extras=False, export_colors=False)
    meshes = [obj for obj in objects if obj.type == 'MESH']
    print('exported %s: %d triangles, %.1f kB' % (os.path.relpath(path, ROOT), triangles(meshes),
                                                 os.path.getsize(path) / 1024.0))


def render(path, objects=None, views=((35.0, 18.0), (215.0, 25.0)), size=(960, 600), ground=True, samples=64,
           margin=1.15, sun=3.0):
    """Renders preview pictures of objects (all meshes if none are given) from the given views
    (turn around Z and height angle in degrees), as <path>_<index>.png under the preview folder
    unless the path is absolute. Overcast light, a dim sun and a neutral ground."""
    scene = bpy.context.scene
    objects = objects or [obj for obj in scene.objects if obj.type == 'MESH']
    path = path if os.path.isabs(path) else os.path.join(DATA, 'Previews', path)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'Filmic'
    world = scene.world or bpy.data.worlds.new('World')
    scene.world = world
    world.use_nodes = True
    background = world.node_tree.nodes['Background']
    background.inputs['Color'].default_value = (0.55, 0.6, 0.66, 1.0)
    background.inputs['Strength'].default_value = 0.9
    low, high = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    for obj in objects:
        for corner in obj.bound_box:
            point = obj.matrix_world @ Vector(corner)
            low = Vector(map(min, low, point))
            high = Vector(map(max, high, point))
    center = (low + high) / 2.0
    radius = max((high - low).length / 2.0, 0.05)
    extras = []
    light = bpy.data.objects.new('PreviewSun', bpy.data.lights.new('PreviewSun', 'SUN'))
    light.data.energy = sun
    light.data.angle = math.radians(8.0)
    light.matrix_world = frame((0.0, 0.0, 0.0), (0.45, -0.35, 0.8))
    scene.collection.objects.link(light)
    extras.append(light)
    if ground:
        floor_mesh = bpy.data.meshes.new('PreviewGround')
        extent = radius * 30.0
        floor_mesh.from_pydata([(-extent, -extent, low.z), (extent, -extent, low.z), (extent, extent, low.z),
                                (-extent, extent, low.z)], [], [(0, 1, 2, 3)])
        floor = bpy.data.objects.new('PreviewGround', floor_mesh)
        tone = bpy.data.materials.new('PreviewGround')
        tone.use_nodes = True
        tone.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.16, 0.17, 0.16, 1.0)
        tone.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.6
        floor_mesh.materials.append(tone)
        scene.collection.objects.link(floor)
        extras.append(floor)
    camera = bpy.data.objects.new('PreviewCamera', bpy.data.cameras.new('PreviewCamera'))
    camera.data.lens = 50.0
    scene.collection.objects.link(camera)
    extras.append(camera)
    scene.camera = camera
    field = 2.0 * math.atan(min(36.0, 36.0 * size[1] / size[0]) / (2.0 * camera.data.lens))
    distance = radius * margin / math.sin(field / 2.0)
    camera.data.clip_start = max(distance / 500.0, 0.001)
    camera.data.clip_end = distance * 50.0
    written = []
    for index, (turn, lift) in enumerate(views):
        turn, lift = math.radians(turn), math.radians(lift)
        direction = Vector((math.sin(turn) * math.cos(lift), -math.cos(turn) * math.cos(lift), math.sin(lift)))
        position = center + direction * distance
        camera.matrix_world = frame(position, position + direction, 0.0)
        scene.render.filepath = '%s_%d.png' % (path, index)
        bpy.ops.render.render(write_still=True)
        written.append(scene.render.filepath)
    for extra in extras:
        bpy.data.objects.remove(extra)
    print('rendered', ', '.join(os.path.relpath(item, ROOT) for item in written))
    return written
