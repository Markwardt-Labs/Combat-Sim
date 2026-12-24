# Supports Scripts/MakeAssets.cs and is not run directly. Shared helpers of the east group (the
# shrine and garden models): lofts, twisted rope, chipped stone, joining, export and previews.
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

import kit

GROUP = 'East'
OPTIONS = {'preview': False}
UP = Vector((0.0, 0.0, 1.0))


def rect(width, height, chamfer=0.0, low=None):
    """Returns the outline of a rectangle (counterclockwise, as (a, b) pairs), centered on a and
    standing on b = low (or centered on b), with its corners cut off by chamfer."""
    left, right = -width / 2.0, width / 2.0
    bottom = -height / 2.0 if low is None else low
    top = bottom + height
    if chamfer <= 0.0:
        return [(left, bottom), (right, bottom), (right, top), (left, top)]
    c = chamfer
    return [(left + c, bottom), (right - c, bottom), (right, bottom + c), (right, top - c),
            (right - c, top), (left + c, top), (left, top - c), (left, bottom + c)]


def circle(radius, count, phase=0.0):
    """Returns a counterclockwise circle outline as (a, b) pairs."""
    return [(radius * math.cos(phase + 2.0 * math.pi * index / count),
             radius * math.sin(phase + 2.0 * math.pi * index / count)) for index in range(count)]


def sweep(points, section, side=(0.0, 1.0, 0.0)):
    """Returns rings for loft(): the section (a list of (a, b) pairs, or a function of the point
    index that returns one) placed at every point of a path, with a along `side` and b along the
    direction that is square to both the path and `side` (path x side: up for a path along +X with
    side +Y, so a path that runs the other way needs the opposite side)."""
    points = [Vector(point) for point in points]
    side = Vector(side).normalized()
    rings = []
    for index, point in enumerate(points):
        before = points[max(index - 1, 0)]
        after = points[min(index + 1, len(points) - 1)]
        tangent = (after - before).normalized()
        across = (side - tangent * side.dot(tangent)).normalized()
        normal = tangent.cross(across)
        outline = section(index) if callable(section) else section
        rings.append([point + across * a + normal * b for a, b in outline])
    return rings


def planar_uv(face, layer):
    """Gives one face UVs in meters projected along its main axis, like kit.box_uv."""
    normal = face.normal
    axis = max(range(3), key=lambda index: abs(normal[index]))
    u_axis = Vector((0.0, 1.0, 0.0)) if axis == 0 else Vector((1.0, 0.0, 0.0))
    v_axis = Vector((0.0, 1.0, 0.0)) if axis == 2 else Vector((0.0, 0.0, 1.0))
    for loop in face.loops:
        loop[layer].uv = (loop.vert.co.dot(u_axis), loop.vert.co.dot(v_axis))


def loft(rings, mat=None, name='Loft', closed=True, caps=True, ends=0.0, smooth=50.0, weighted=True, flip=False,
         u_shift=0.0, v_shift=0.0, swap_uv=False, uv_scale=(1.0, 1.0)):
    """Skins rings of points (all with the same count) with quads. U runs around a ring and V from
    ring to ring, both in meters, so the grain of a lofted timber runs along it. With closed, every
    ring is a loop and the first and last one get a cap (their rims cut off by `ends`), or only one
    of them with caps 'first' or 'last'. An open loft is a sheet whose front is where U x V points
    (or the other way with flip)."""
    rings = [[Vector(point) for point in ring] for ring in rings]
    if closed and caps is True and ends > 0.0:
        rings = trimmed(rings, ends)
    count = len(rings[0])
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    verts = [[bm.verts.new(point) for point in ring] for ring in rings]
    reference = rings[len(rings) // 2]
    around = [0.0]
    for index in range(1, count + (1 if closed else 0)):
        around.append(around[-1] + (reference[index % count] - reference[index - 1]).length)
    along = [0.0]
    for index in range(1, len(rings)):
        step = sum((a - b).length for a, b in zip(rings[index], rings[index - 1])) / count
        along.append(along[-1] + step)
    for ring in range(len(rings) - 1):
        for index in range(count if closed else count - 1):
            following = (index + 1) % count
            corners = [(index, ring), (index + 1, ring), (index + 1, ring + 1), (index, ring + 1)]
            quad = [verts[ring][index], verts[ring][following], verts[ring + 1][following], verts[ring + 1][index]]
            if flip:
                corners.reverse()
                quad.reverse()
            if len(set(quad)) < 4:
                continue
            face = bm.faces.new(quad)
            for loop, (u, v) in zip(face.loops, corners):
                uv = ((around[u] + u_shift) * uv_scale[0], (along[v] + v_shift) * uv_scale[1])
                loop[layer].uv = (uv[1], uv[0]) if swap_uv else uv
    if closed and caps:
        for ring, reverse in ((verts[0], True), (verts[-1], False)):
            if caps in ('first', 'last') and reverse != (caps == 'first'):
                continue
            face = bm.faces.new(list(reversed(ring)) if reverse else ring)
            face.normal_update()
            planar_uv(face, layer)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    if closed:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = kit.to_object(bm, name, mat, smooth)
    return kit.weighted_normals(obj) if weighted else obj


def trimmed(rings, ends):
    """Returns rings with a small extra ring at both ends that cuts off the rim of the caps."""
    def shrunk(ring):
        center = sum(ring, Vector()) / len(ring)
        return [center + (point - center) * max(0.0, 1.0 - ends / max((point - center).length, 1e-6))
                for point in ring]

    def center(ring):
        return sum(ring, Vector()) / len(ring)

    first = (center(rings[1]) - center(rings[0])).normalized() * ends
    last = (center(rings[-2]) - center(rings[-1])).normalized() * ends
    return ([shrunk(rings[0]), [point + first for point in rings[0]]] + rings[1:-1]
            + [[point + last for point in rings[-1]], shrunk(rings[-1])])


def solid(bm, mat, chamfer=0.01, grain=None, matrix=None, name='Solid', smooth=50.0):
    """Finishes a closed bmesh as a part: normals out, one-step chamfer on its sharp edges, UVs in
    meters, weighted normals."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if chamfer > 0.0:
        kit.bevel_all(bm, chamfer, segments=1)
    if matrix is not None:
        bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts)
    bm.normal_update()
    kit.box_uv(bm, grain=grain)
    obj = kit.to_object(bm, name, mat, smooth)
    return kit.weighted_normals(obj) if chamfer > 0.0 else obj


def sheet(bm, mat, name='Sheet', grain=None, smooth=40.0):
    """Finishes an open bmesh whose faces already point the right way: UVs in meters and one
    material, without the guess at the outside that kit.from_bmesh makes."""
    bm.normal_update()
    kit.box_uv(bm, grain=grain)
    return kit.to_object(bm, name, mat, smooth)


def block(size, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat=None, chamfer=0.01, grain=None, foot=False,
          taper=None, name='Block'):
    """A box like kit.box but with a cheap one-step chamfer. With taper (x, y), the top is scaled
    by those factors."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if taper is not None:
        for vert in bm.verts:
            if vert.co.z > 0.0:
                vert.co.x *= taper[0]
                vert.co.y *= taper[1]
    if foot:
        bmesh.ops.translate(bm, vec=(0.0, 0.0, size[2] / 2.0), verts=bm.verts)
    return solid(bm, mat, min(chamfer, min(size) * 0.3), grain, kit.place(at, rot), name)


def extruded(near, far):
    """Returns the bmesh of the solid between two outlines with the same number of points: a face
    for each outline and a quad for every side. Its faces come in the same order in every session,
    which those of bmesh.ops.extrude_face_region do not."""
    bm = bmesh.new()
    rings = [[bm.verts.new(point) for point in ring] for ring in (near, far)]
    bm.faces.new(rings[0])
    bm.faces.new(rings[1])
    count = len(rings[0])
    for index in range(count):
        following = (index + 1) % count
        bm.faces.new((rings[0][index], rings[0][following], rings[1][following], rings[1][index]))
    return bm


def slab(outline, depth, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat=None, chamfer=0.01, grain=None, matrix=None,
         name='Slab'):
    """Extrudes an (x, z) outline along Y like kit.prism but with a cheap one-step chamfer."""
    bm = extruded([(x, -depth / 2.0, z) for x, z in outline], [(x, depth / 2.0, z) for x, z in outline])
    return solid(bm, mat, chamfer, grain, matrix if matrix is not None else kit.place(at, rot), name)


def turned(profile, segments=24, mat=None, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), phase=0.0, bulge=None,
           chamfer=0.0, cap=True, smooth=50.0, name='Turned'):
    """Like kit.lathe, for carved stone: the (radius, height) profile is turned in `segments` steps
    starting at the angle phase (so 6 gives a hexagonal stone), bulge(angle, ring) scales the radius
    (lotus petals, lobes, upturned corners return (radius factor, lift)), and the sharp edges can
    be chamfered."""
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    widest = max(radius for radius, _ in profile)
    rings = []
    for ring, (radius, height) in enumerate(profile):
        row = []
        for index in range(segments):
            angle = phase + 2.0 * math.pi * index / segments
            factor, lift = bulge(angle, ring) if bulge is not None else (1.0, 0.0)
            row.append(bm.verts.new((radius * factor * math.cos(angle), radius * factor * math.sin(angle),
                                     height + lift)))
        rings.append(row)
    travel = [0.0]
    for index in range(1, len(profile)):
        travel.append(travel[-1] + math.hypot(profile[index][0] - profile[index - 1][0],
                                              profile[index][1] - profile[index - 1][1]))
    around = 2.0 * math.pi * widest
    for ring in range(len(profile) - 1):
        for index in range(segments):
            following = (index + 1) % segments
            quad = (rings[ring][index], rings[ring][following], rings[ring + 1][following], rings[ring + 1][index])
            face = bm.faces.new(quad)
            corners = ((index, ring), (index + 1, ring), (index + 1, ring + 1), (index, ring + 1))
            for loop, (u, v) in zip(face.loops, corners):
                loop[layer].uv = (around * u / segments, travel[v])
    if cap:
        for row, radius, reverse in ((rings[0], profile[0][0], True), (rings[-1], profile[-1][0], False)):
            if radius > 1e-4:
                face = bm.faces.new(list(reversed(row)) if reverse else row)
                for loop in face.loops:
                    loop[layer].uv = (loop.vert.co.x, loop.vert.co.y)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if chamfer > 0.0:
        kit.bevel_all(bm, chamfer, segments=1)
    bmesh.ops.transform(bm, matrix=kit.place(at, rot), verts=bm.verts)
    obj = kit.to_object(bm, name, mat, smooth)
    return kit.weighted_normals(obj) if chamfer > 0.0 else obj


def plan_stone(points, low, high, mat, chamfer=0.01, grain=None, name='Stone'):
    """A stone or board cut to a plan: the outline of (x, y) points stands from low to high."""
    bm = extruded([(x, y, low) for x, y in points], [(x, y, high) for x, y in points])
    return solid(bm, mat, chamfer, grain, name=name)


def ball(radius, at=(0.0, 0.0, 0.0), mat=None, segments=24, rings=12, scale=(1.0, 1.0, 1.0), name='Ball'):
    """A sphere like kit.sphere, optionally squashed, whose faces come in the same order in every
    session (those of bmesh.ops.create_uvsphere do not)."""
    profile = [(radius * math.sin(math.pi * ring / rings), -radius * math.cos(math.pi * ring / rings))
               for ring in range(rings + 1)]
    obj = turned(profile, segments, mat, cap=False, smooth=80.0, name=name)
    kit.transform(obj, scale=scale)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.normal_update()
    kit.box_uv(bm)
    bm.to_mesh(obj.data)
    bm.free()
    return kit.transform(obj, at)


def frames(points):
    """Returns a (tangent, normal, binormal) frame for every point of a path, carried along the
    path without twisting."""
    points = [Vector(point) for point in points]
    result = []
    normal = None
    for index, point in enumerate(points):
        tangent = (points[min(index + 1, len(points) - 1)] - points[max(index - 1, 0)]).normalized()
        if normal is None:
            seed = UP if abs(tangent.dot(UP)) < 0.9 else Vector((1.0, 0.0, 0.0))
            normal = (seed - tangent * seed.dot(tangent)).normalized()
        else:
            normal = (normal - tangent * normal.dot(tangent)).normalized()
        result.append((tangent, normal, tangent.cross(normal)))
    return result


def rope(points, radius, mat='Rope', strands=3, pitch=0.6, per_strand=3, name='Rope', left=True, groove=0.45,
         uv_scale=(1.0, 1.0)):
    """A laid rope along a path: a lobed section (one lobe per strand) that turns along the way, so
    the strands show as real grooves. The radius is a number or a function of the distance along
    the path as a fraction, and one full turn takes pitch meters (0 for straight strands)."""
    points = [Vector(point) for point in points]
    lengths = [0.0]
    for index in range(1, len(points)):
        lengths.append(lengths[-1] + (points[index] - points[index - 1]).length)
    total = lengths[-1]
    size = radius if callable(radius) else (lambda fraction: radius)
    lobe = 2.0 * math.pi / strands
    rho = 1.0 / (1.0 + 1.0 / math.sin(lobe / 2.0))
    offset = 1.0 - rho
    section = []
    for strand in range(strands):
        for step in range(per_strand):
            delta = (step / (per_strand - 1) - 0.5) * 0.72 * lobe
            reach = offset * math.cos(delta) + math.sqrt(max(rho * rho - (offset * math.sin(delta)) ** 2, 0.0))
            section.append((strand * lobe + delta, reach))
        section.append((strand * lobe + lobe / 2.0, groove))
    rings = []
    carried = frames(points)
    for index, point in enumerate(points):
        here = size(lengths[index] / total)
        turn = 0.0 if pitch <= 0.0 else (1.0 if left else -1.0) * 2.0 * math.pi * lengths[index] / pitch
        _, normal, binormal = carried[index]
        rings.append([point + (normal * math.cos(angle + turn) + binormal * math.sin(angle + turn)) * reach * here
                      for angle, reach in section])
    obj = loft(rings, mat, name, ends=0.0, smooth=75.0, weighted=False, uv_scale=uv_scale)
    crease(obj, [index for index in range(len(section)) if index % (per_strand + 1) == per_strand], len(section))
    return obj


def cord(points, radius, mat='Rope', sides=5, closed=False, name='Cord', uv_scale=(1.0, 1.0)):
    """A thin cord or rod along a path of points, as a cheap tube without extra points. A closed
    one is a loop."""
    points = [Vector(point) for point in points]
    if closed:
        points = points + [points[0]]
    outline = circle(radius, sides)
    rings = []
    for point, (_, normal, binormal) in zip(points, frames(points)):
        rings.append([point + normal * a + binormal * b for a, b in outline])
    if closed:
        rings[-1] = rings[0]
    return loft(rings, mat, name, caps=not closed, smooth=75.0, weighted=False, uv_scale=uv_scale)


def crease(obj, columns, count):
    """Marks the lengthwise edges of a loft sharp that run through the given columns of its rings
    (the grooves between the strands of a rope)."""
    mesh = obj.data
    marked = set(columns)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for edge in bm.edges:
        a, b = edge.verts[0].index, edge.verts[1].index
        if a % count == b % count and a % count in marked and len(edge.link_faces) == 2:
            edge.smooth = False
    bm.to_mesh(mesh)
    bm.free()


def crease_rings(obj, rings, count):
    """Marks the edges around the given rings of a loft sharp (every ring has count points), for
    the joints of a bamboo cane."""
    mesh = obj.data
    marked = set(rings)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for edge in bm.edges:
        a, b = edge.verts[0].index // count, edge.verts[1].index // count
        if a == b and a in marked:
            edge.smooth = False
    bm.to_mesh(mesh)
    bm.free()


def catenary(a, b, sag, steps):
    """Returns the points of a hanging line from a to b that dips by sag in the middle."""
    a, b = Vector(a), Vector(b)
    return [a.lerp(b, index / steps) - UP * (sag * 4.0 * (index / steps) * (1.0 - index / steps))
            for index in range(steps + 1)]


def chip(obj, point, normal):
    """Breaks a piece off an object: everything beyond the plane through point is cut away and the
    wound is closed with a slightly uneven face."""
    kit.apply_modifiers(obj)
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    layer = kit.uv_layer(bm)
    normal = Vector(normal).normalized()
    cut = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector(point),
                                 plane_no=normal, clear_outer=True, clear_inner=False)
    edges = [item for item in cut['geom_cut'] if isinstance(item, bmesh.types.BMEdge)]
    if edges:
        filled = bmesh.ops.holes_fill(bm, edges=edges, sides=0)
        for face in filled['faces']:
            face.normal_update()
            planar_uv(face, layer)
            face.smooth = True
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    return obj


def steady_noise(point):
    """Returns smooth noise in three directions at a point. It replaces noise.noise_vector, which
    starts from another seed in every Blender session and so builds a different model each time."""
    return Vector((noise.noise(point), noise.noise(point + Vector((31.7, 17.3, 5.9))),
                   noise.noise(point + Vector((-12.4, 47.1, 23.6)))))


def lumpy(obj, strength=0.01, scale=3.0, seed=0, floor=None, top=None, cuts=0):
    """Like kit.roughen, but the same in every session: moves the points of an object by smooth
    noise, after dividing its edges with cuts. Points at or below floor and at or above top stay
    where they are, so that a skirt stays plain and a walked-on top stays flat."""
    kit.apply_modifiers(obj)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    if cuts > 0:
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    offset = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    for vert in bm.verts:
        if floor is not None and vert.co.z <= floor + 1e-4:
            continue
        if top is not None and vert.co.z >= top - 1e-4:
            continue
        vert.co += steady_noise(vert.co * scale + offset) * strength
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    return obj


def recolor(obj, mat, test):
    """Gives the faces of an object for which test(center, normal) holds a second material."""
    mesh = obj.data
    mesh.materials.append(kit.material(mat))
    slot = len(mesh.materials) - 1
    for polygon in mesh.polygons:
        if test(polygon.center, polygon.normal):
            polygon.material_index = slot
    return obj


def bake_sharp(obj):
    """Marks every edge sharp that the smoothing angle of the object splits, so that the shading
    survives joining with parts that use another angle."""
    kit.apply_modifiers(obj)
    mesh = obj.data
    angle = mesh.auto_smooth_angle
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for edge in bm.edges:
        if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > angle:
            edge.smooth = False
    bm.to_mesh(mesh)
    bm.free()
    mesh.auto_smooth_angle = math.pi
    return obj


def weld(parts, name):
    """Joins parts into the one mesh object of a model, keeping the shading of every part."""
    parts = [part for part in parts if part is not None]
    for part in parts:
        bake_sharp(part)
    result = kit.join(parts, name)
    result.data.auto_smooth_angle = math.pi
    return result


def measure(obj):
    """Returns the lowest and highest corner of an object."""
    low, high = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    for vert in obj.data.vertices:
        low = Vector(map(min, low, vert.co))
        high = Vector(map(max, high, vert.co))
    return low, high


def finish(name, parts, views=((30.0, 12.0), (205.0, 20.0)), closeups=(), floor=0.0, size=(960, 600), notes=(),
           margin=0.8):
    """Joins the parts of a model, writes its GLB, prints its size, triangles and materials, and
    renders previews when asked for. A closeup is (suffix, objects, views) and is rendered before
    the parts are joined; floor is the height where the previews put the ground."""
    if OPTIONS['preview']:
        for suffix, objects, shots in closeups:
            shoot('%s_%s' % (name, suffix), [item for item in objects if item is not None], shots, floor, size,
                  0.85)
    obj = weld(parts, name)
    kit.export([obj], 'Assets/Models/%s/%s.glb' % (GROUP, name))
    low, high = measure(obj)
    print('east: %s size %.2f x %.2f x %.2f, x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f, %d triangles, materials %s' % (
        name, high.x - low.x, high.y - low.y, high.z - low.z, low.x, high.x, low.y, high.y, low.z, high.z,
        kit.triangles([obj]), ', '.join(slot.name for slot in obj.data.materials)))
    for note in notes:
        print('east: %s %s' % (name, note))
    if OPTIONS['preview']:
        shoot(name, [obj], views, floor, size, margin)
    return obj


def shoot(name, objects, views, floor=0.0, size=(960, 600), margin=0.8):
    """Renders previews of objects standing on a ground at the height floor. What lies below the
    ground (the skirts) is left out of the framing."""
    low, high = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    for obj in objects:
        kit.apply_modifiers(obj)
        for vert in obj.data.vertices:
            low = Vector(map(min, low, vert.co))
            high = Vector(map(max, high, vert.co))
    if floor is not None:
        low.z = max(low.z, floor)
    proxy_mesh = bpy.data.meshes.new('PreviewFrame')
    proxy_mesh.from_pydata([low, high], [], [])
    proxy = bpy.data.objects.new('PreviewFrame', proxy_mesh)
    bpy.context.scene.collection.objects.link(proxy)
    extras = [proxy]
    if floor is not None:
        extras.append(ground(floor, (high - low).length * 15.0))
    bpy.context.view_layer.update()
    kit.render('%s/%s' % (GROUP, name), objects=[proxy], views=views, size=size, ground=False, margin=margin)
    for extra in extras:
        bpy.data.objects.remove(extra)


def ground(height, extent):
    """Returns a neutral ground plane for previews."""
    mesh = bpy.data.meshes.new('PreviewFloor')
    mesh.from_pydata([(-extent, -extent, height), (extent, -extent, height), (extent, extent, height),
                      (-extent, extent, height)], [], [(0, 1, 2, 3)])
    floor = bpy.data.objects.new('PreviewFloor', mesh)
    tone = bpy.data.materials.new('PreviewFloor')
    tone.use_nodes = True
    tone.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.16, 0.17, 0.16, 1.0)
    tone.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.6
    mesh.materials.append(tone)
    bpy.context.scene.collection.objects.link(floor)
    return floor


def shoot_from(name, eye, target, lens=22.0, floor=0.0, size=(960, 600), samples=64):
    """Renders one preview from a camera at eye that looks at target, for views that the turntable
    previews of kit.render cannot give (from inside a building, from eye height)."""
    scene = bpy.context.scene
    path = os.path.join(kit.DATA, 'Previews', GROUP, name + '.png')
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
    light = bpy.data.objects.new('PreviewSun', bpy.data.lights.new('PreviewSun', 'SUN'))
    light.data.energy = 3.0
    light.data.angle = math.radians(8.0)
    light.matrix_world = kit.frame((0.0, 0.0, 0.0), (0.45, -0.35, 0.8))
    scene.collection.objects.link(light)
    camera = bpy.data.objects.new('PreviewCamera', bpy.data.cameras.new('PreviewCamera'))
    camera.data.lens = lens
    camera.data.clip_start = 0.05
    camera.data.clip_end = 500.0
    eye, target = Vector(eye), Vector(target)
    camera.matrix_world = kit.frame(eye, eye + (eye - target), 0.0)
    scene.collection.objects.link(camera)
    scene.camera = camera
    extras = [light, camera]
    if floor is not None:
        extras.append(ground(floor, 300.0))
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for extra in extras:
        bpy.data.objects.remove(extra)
    print('rendered', os.path.relpath(path, kit.ROOT))


def tilt(parts, pivot, rot):
    """Turns parts by XYZ angles in degrees around a point, to set something a little crooked."""
    matrix = Matrix.Translation(Vector(pivot)) @ kit.place(rot=rot) @ Matrix.Translation(-Vector(pivot))
    for part in parts:
        kit.apply_modifiers(part)
        part.data.transform(matrix)
        part.data.update()


def rng(seed):
    """Returns a random number source with a fixed seed, so that every build gives the same model."""
    return random.Random(seed)
