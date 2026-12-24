# Supports Scripts/MakeAssets.cs and is not run directly. Shared building blocks of the west group
# (ruined castle and village): dressed stones, rubble, lofts, sweeps, timbers, boolean cuts and
# the finishing steps that every model of the group goes through.
import math
import random

import bmesh
import bpy
from mathutils import Vector, noise

import kit

FACE_NAMES = {(-1, 0, 0): 'x-', (1, 0, 0): 'x+', (0, -1, 0): 'y-', (0, 1, 0): 'y+', (0, 0, -1): 'z-', (0, 0, 1): 'z+'}


def rng(seed):
    """Returns a repeatable random source."""
    return random.Random(seed)


def steady():
    """Makes vector noise the same in every run: Blender starts it from the clock unless it is
    seeded, so that kit.roughen and wave_vector would shape a model differently each time."""
    noise.seed_set(1)


def wave(point, scale=1.0, seed=0):
    """Smooth noise in about -1..1 at a point."""
    offset = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    return noise.noise(Vector(point) * scale + offset)


def wave_vector(point, scale=1.0, seed=0):
    """Smooth vector noise at a point."""
    offset = Vector((seed * 13.1, seed * 7.7, seed * 3.3))
    return noise.noise_vector(Vector(point) * scale + offset)


def shift_uv(bm, seed):
    """Moves the UVs of a bmesh by a random whole offset so that neighbours do not share a pattern."""
    source = rng(seed)
    offset = Vector((source.uniform(0.0, 8.0), source.uniform(0.0, 8.0)))
    layer = kit.uv_layer(bm)
    for face in bm.faces:
        for loop in face.loops:
            loop[layer].uv += offset


def add_material(obj, name):
    """Adds a material slot to an object and returns its index."""
    for index, slot in enumerate(obj.data.materials):
        if slot.name == name:
            return index
    obj.data.materials.append(kit.material(name))
    return len(obj.data.materials) - 1


def stone(size, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat='StoneBlocks', chamfer=0.012, jitter=0.0, seed=0,
          drop=(), foot=False, matrix=None, name='Stone', shift=True):
    """A dressed stone: a box with chamfered edges and slightly uneven corners. Faces named in drop
    ('x-', 'x+', 'y-', 'y+', 'z-', 'z+') are left out where they are buried."""
    source = rng(seed)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bm.normal_update()
    doomed = [face for face in bm.faces
              if FACE_NAMES.get(tuple(int(round(value)) for value in face.normal)) in drop]
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if foot:
        bmesh.ops.translate(bm, vec=(0.0, 0.0, size[2] / 2.0), verts=bm.verts)
    if jitter > 0.0:
        for vert in bm.verts:
            vert.co += Vector([source.uniform(-jitter, jitter) for _ in range(3)])
    if doomed:
        bmesh.ops.delete(bm, geom=doomed, context='FACES')
    kit.bevel_all(bm, min(chamfer, min(size) * 0.3), segments=1)
    bmesh.ops.transform(bm, matrix=matrix if matrix is not None else kit.place(at, rot), verts=bm.verts)
    bm.normal_update()
    kit.box_uv(bm)
    if shift:
        shift_uv(bm, seed)
    return kit.weighted_normals(kit.to_object(bm, name, mat, 60.0))


def hexa(front, back, mat='StoneBlocks', chamfer=0.012, seed=0, drop_back=False, name='Stone', shift=True,
         grain=None):
    """A stone with eight free corners: four front points (in order around the face, seen from
    outside counter clockwise) and the four points behind them."""
    bm = bmesh.new()
    near = [bm.verts.new(point) for point in front]
    far = [bm.verts.new(point) for point in back]
    bm.faces.new(near)
    if not drop_back:
        bm.faces.new(list(reversed(far)))
    for index in range(4):
        following = (index + 1) % 4
        bm.faces.new((near[following], near[index], far[index], far[following]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    kit.bevel_all(bm, chamfer, segments=1)
    bm.normal_update()
    kit.box_uv(bm, grain=grain)
    if shift:
        shift_uv(bm, seed)
    return kit.weighted_normals(kit.to_object(bm, name, mat, 60.0))


def rock(size, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), mat='CastleWall', seed=0, extra=3, pull=0.28,
         name='Rock', smooth=28.0):
    """A rough broken stone: the hull of a box with its corners pulled in unevenly."""
    source = rng(seed)
    bm = bmesh.new()
    for x in (-0.5, 0.5):
        for y in (-0.5, 0.5):
            for z in (-0.5, 0.5):
                bm.verts.new((x * source.uniform(1.0 - pull, 1.0), y * source.uniform(1.0 - pull, 1.0),
                              z * source.uniform(1.0 - pull, 1.0)))
    for _ in range(extra):
        axis = source.randrange(3)
        point = [source.uniform(-0.3, 0.3) for _ in range(3)]
        point[axis] = source.choice((-0.5, 0.5)) * source.uniform(0.95, 1.08)
        bm.verts.new(point)
    hull = bmesh.ops.convex_hull(bm, input=bm.verts)
    spare = list({item for item in hull['geom_interior'] + hull['geom_unused']
                  if isinstance(item, bmesh.types.BMVert)})
    if spare:
        bmesh.ops.delete(bm, geom=spare, context='VERTS')
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.transform(bm, matrix=kit.place(at, rot), verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    kit.box_uv(bm)
    shift_uv(bm, seed)
    return kit.to_object(bm, name, mat, smooth)


def loft(sections, mat=None, closed=True, caps=True, along_v=True, name='Loft', smooth=40.0, flip=False,
         uv_scale=(1.0, 1.0), uv_offset=(0.0, 0.0), ring=False, recalc=None):
    """Skins cross sections (lists of points, all of the same length) into one mesh. With along_v
    the texture's V runs along the loft and U around the section (grain along a beam); without it
    U runs along the loft and V around the section (level courses, fibers down a roof). A closed
    section is a loop, caps close the two ends, ring joins the last section to the first. Normals
    are worked out for closed shapes (or with recalc); an open sheet keeps its winding or flips."""
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    sections = [[Vector(point) for point in section] for section in sections]
    count = len(sections[0])
    total = len(sections)
    verts = [[bm.verts.new(point) for point in section] for section in sections]
    around = []
    for section in sections:
        travel = [0.0]
        for index in range(1, count + 1):
            travel.append(travel[-1] + (section[index % count] - section[index - 1]).length)
        around.append(travel)
    centers = [sum(section, Vector()) / count for section in sections]
    along = [0.0]
    for index in range(1, total + 1):
        along.append(along[-1] + (centers[index % total] - centers[index - 1]).length)
    spans = count if closed else count - 1
    for section in range(total if ring else total - 1):
        following = (section + 1) % total
        for point in range(spans):
            after = (point + 1) % count
            face = bm.faces.new((verts[section][point], verts[section][after], verts[following][after],
                                 verts[following][point]))
            pairs = ((around[section][point], along[section]), (around[section][point + 1], along[section]),
                     (around[following][point + 1], along[section + 1]),
                     (around[following][point], along[section + 1]))
            for loop, (u, v) in zip(face.loops, pairs):
                if not along_v:
                    u, v = v, u
                loop[layer].uv = (u * uv_scale[0] + uv_offset[0], v * uv_scale[1] + uv_offset[1])
    if caps and not ring:
        for points in (verts[0], verts[-1]):
            face = bm.faces.new(points)
            face.normal_update()
            normal = face.normal
            axis = max(range(3), key=lambda index: abs(normal[index]))
            u_axis = Vector((0.0, 1.0, 0.0)) if axis == 0 else Vector((1.0, 0.0, 0.0))
            v_axis = Vector((0.0, 1.0, 0.0)) if axis == 2 else Vector((0.0, 0.0, 1.0))
            for loop in face.loops:
                loop[layer].uv = (loop.vert.co.dot(u_axis), loop.vert.co.dot(v_axis))
    if recalc or (recalc is None and closed and (caps or ring)):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    elif flip:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return kit.to_object(bm, name, mat, smooth)


def sweep(profile, path, mat=None, closed=False, caps=True, wobble=None, name='Sweep', smooth=40.0,
          uv_offset=(0.0, 0.0)):
    """Runs a profile of (out, z) points along a path of (x, y) points with mitred corners. Out is
    to the right of the direction of travel, so a counter clockwise path faces outward. U follows
    the path and V the profile, which keeps masonry courses level. Wobble is (strength, scale,
    seed) of a smooth sideways noise that keeps the result from being ruler straight."""
    path = [Vector((x, y)) for x, y in path]
    count = len(path)
    sections = []
    for index, point in enumerate(path):
        before = path[index - 1] if (closed or index > 0) else None
        after = path[(index + 1) % count] if (closed or index < count - 1) else None
        directions = []
        if before is not None:
            directions.append((point - before).normalized())
        if after is not None:
            directions.append((after - point).normalized())
        normals = [Vector((direction.y, -direction.x)) for direction in directions]
        outward = sum(normals, Vector((0.0, 0.0))).normalized()
        stretch = 1.0 / max(outward.dot(normals[0]), 0.3)
        section = []
        for out, height in profile:
            spot = Vector((point.x + outward.x * out * stretch, point.y + outward.y * out * stretch, height))
            if wobble is not None:
                strength, scale, seed = wobble
                push = wave((spot.x, spot.y, spot.z), scale, seed) * strength
                spot += Vector((outward.x, outward.y, 0.0)) * push
            section.append(spot)
        sections.append(section)
    return loft(sections, mat, closed=False, caps=caps and not closed, along_v=False, name=name, smooth=smooth,
                ring=closed, recalc=True, uv_offset=uv_offset)


def timber(a, b, width, depth=None, mat='WoodWeathered', segments=2, bow=0.0, seed=0, chamfer=0.012, roll=0.0,
           wane=0.004, name='Timber', taper=1.0, sag=0.0):
    """A hewn timber from a to b: a chamfered section with slightly wandering edges, a little bow
    and optional sag (downward in the middle), the grain along its length."""
    source = rng(seed)
    a, b = Vector(a), Vector(b)
    depth = width if depth is None else depth
    matrix = kit.frame(a, b, math.radians(roll))
    length = (b - a).length
    chamfer = min(chamfer, width * 0.3, depth * 0.3)
    half_w, half_d = width / 2.0, depth / 2.0
    outline = [(-half_w + chamfer, -half_d), (half_w - chamfer, -half_d), (half_w, -half_d + chamfer),
               (half_w, half_d - chamfer), (half_w - chamfer, half_d), (-half_w + chamfer, half_d),
               (-half_w, half_d - chamfer), (-half_w, -half_d + chamfer)]
    phase = source.uniform(0.0, 50.0)
    sections = []
    for step in range(segments + 1):
        t = step / segments
        fade = math.sin(math.pi * t)
        shift_x = wave((phase, t * length * 0.7, 0.0)) * bow * fade
        shift_y = wave((phase + 9.0, t * length * 0.7, 3.0)) * bow * fade
        scale = 1.0 + (taper - 1.0) * t
        section = []
        for x, y in outline:
            point = Vector((x * scale + shift_x + source.uniform(-wane, wane),
                            y * scale + shift_y + source.uniform(-wane, wane), t * length))
            point = matrix @ point
            point.z -= sag * fade
            section.append(point)
        sections.append(section)
    obj = loft(sections, mat, name=name, smooth=60.0)
    return kit.weighted_normals(obj)


def board(a, b, width, thickness, mat='WeatheredPlanks', roll=0.0, seed=0, segments=1, bow=0.0, chamfer=0.006,
          name='Board', sag=0.0):
    """A sawn or riven board from a to b: width across, thin the other way."""
    return timber(a, b, width, thickness, mat, segments, bow, seed, chamfer, roll, 0.002, name, sag=sag)


def spike(at, normal, radius=0.012, height=0.008, mat='IronRusty', sides=4, name='Nail', flat=0.4):
    """A forged nail head or peg end: a low faceted stud on a surface."""
    matrix = kit.frame(at, Vector(at) + Vector(normal))
    bm = bmesh.new()
    base = [bm.verts.new((radius * math.cos(2.0 * math.pi * (index + 0.5) / sides),
                          radius * math.sin(2.0 * math.pi * (index + 0.5) / sides), 0.0)) for index in range(sides)]
    top = [bm.verts.new((radius * flat * math.cos(2.0 * math.pi * (index + 0.5) / sides),
                         radius * flat * math.sin(2.0 * math.pi * (index + 0.5) / sides), height))
           for index in range(sides)]
    for index in range(sides):
        following = (index + 1) % sides
        bm.faces.new((base[index], base[following], top[following], top[index]))
    bm.faces.new(top)
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts)
    bm.normal_update()
    kit.box_uv(bm)
    return kit.to_object(bm, name, mat, 30.0)


def arc_block(inner, outer, start, end, low, high, mat='StoneBlocks', segments=4, chamfer=0.012, seed=0,
              drop=(), name='ArcBlock', center=(0.0, 0.0), reference=None, top_slope=0.0):
    """A curved stone: a piece of a ring between two radii, two angles (degrees) and two heights.
    Faces named in drop ('inner', 'outer', 'top', 'bottom', 'ends') are left out. With top_slope
    the top falls outward by that much. UVs go around the ring (see ring_uv)."""
    bm = bmesh.new()
    columns = []
    for step in range(segments + 1):
        angle = math.radians(start + (end - start) * step / segments)
        cos, sin = math.cos(angle), math.sin(angle)
        columns.append([bm.verts.new((center[0] + radius * cos, center[1] + radius * sin, height))
                        for radius, height in ((inner, low), (outer, low), (outer, high - top_slope), (inner, high))])
    sides = ('bottom', 'outer', 'top', 'inner')
    for step in range(segments):
        for side in range(4):
            if sides[side] in drop:
                continue
            after = (side + 1) % 4
            bm.faces.new((columns[step][side], columns[step + 1][side], columns[step + 1][after],
                          columns[step][after]))
    if 'ends' not in drop:
        bm.faces.new(list(reversed(columns[0])))
        bm.faces.new(columns[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    kit.bevel_all(bm, chamfer, segments=1)
    bm.normal_update()
    ring_uv(bm, reference if reference is not None else outer, center, rng(seed).uniform(0.0, 6.0) if seed else 0.0)
    return kit.weighted_normals(kit.to_object(bm, name, mat, 60.0))


def ring_uv(bm, reference, center=(0.0, 0.0), offset=0.0):
    """Gives a bmesh UVs that run around a vertical axis: U is the angle times the reference
    radius and V the height on faces that look in or out, the distance from the axis and the
    height on faces that look along the ring, plain X and Y on level ones."""
    layer = kit.uv_layer(bm)
    for face in bm.faces:
        if abs(face.normal.z) > 0.7:
            for loop in face.loops:
                loop[layer].uv = (loop.vert.co.x + offset, loop.vert.co.y)
            continue
        middle = face.calc_center_median()
        spoke = Vector((middle.x - center[0], middle.y - center[1], 0.0))
        if spoke.length > 1e-6 and abs(face.normal.dot(spoke.normalized())) < 0.5:
            for loop in face.loops:
                reach = math.hypot(loop.vert.co.x - center[0], loop.vert.co.y - center[1])
                loop[layer].uv = (reach + offset, loop.vert.co.z)
            continue
        middle_angle = math.atan2(middle.y - center[1], middle.x - center[0])
        for loop in face.loops:
            angle = math.atan2(loop.vert.co.y - center[1], loop.vert.co.x - center[0])
            while angle - middle_angle > math.pi:
                angle -= 2.0 * math.pi
            while angle - middle_angle < -math.pi:
                angle += 2.0 * math.pi
            loop[layer].uv = (angle * reference + offset, loop.vert.co.z)


def ring_uv_object(obj, reference, center=(0.0, 0.0), offset=0.0):
    """Applies ring_uv to an object."""
    kit.apply_modifiers(obj)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.normal_update()
    ring_uv(bm, reference, center, offset)
    bm.to_mesh(obj.data)
    bm.free()
    return obj


def grid_box(xs, ys, zs):
    """A box whose sides are divided at the given coordinates, as a bmesh with shared points."""
    bm = bmesh.new()
    verts = {}

    def vert(i, j, k):
        key = (i, j, k)
        if key not in verts:
            verts[key] = bm.verts.new((xs[i], ys[j], zs[k]))
        return verts[key]

    nx, ny, nz = len(xs) - 1, len(ys) - 1, len(zs) - 1
    for i in range(nx):
        for j in range(ny):
            bm.faces.new((vert(i, j, 0), vert(i, j + 1, 0), vert(i + 1, j + 1, 0), vert(i + 1, j, 0)))
            bm.faces.new((vert(i, j, nz), vert(i + 1, j, nz), vert(i + 1, j + 1, nz), vert(i, j + 1, nz)))
    for i in range(nx):
        for k in range(nz):
            bm.faces.new((vert(i, 0, k), vert(i + 1, 0, k), vert(i + 1, 0, k + 1), vert(i, 0, k + 1)))
            bm.faces.new((vert(i, ny, k), vert(i, ny, k + 1), vert(i + 1, ny, k + 1), vert(i + 1, ny, k)))
    for j in range(ny):
        for k in range(nz):
            bm.faces.new((vert(0, j, k), vert(0, j, k + 1), vert(0, j + 1, k + 1), vert(0, j + 1, k)))
            bm.faces.new((vert(nx, j, k), vert(nx, j + 1, k), vert(nx, j + 1, k + 1), vert(nx, j, k + 1)))
    return bm


def spread(low, high, step):
    """Returns evenly spaced values from low to high with a spacing close to step."""
    count = max(int(round((high - low) / step)), 1)
    return [low + (high - low) * index / count for index in range(count + 1)]


def outline_solid(outline, low, high, mat=None, axis='y', name='Solid', far_outline=None, bevel=0.0, seed=None):
    """A closed solid from a flat outline of (a, b) points pushed along an axis from low to high:
    axis 'y' takes (x, z) points, axis 'z' takes (x, y) points, axis 'x' takes (y, z) points.
    With far_outline the far end has its own outline (same count). Plain it serves as a boolean
    cutter; with a bevel it is a chamfered block of stone or wood."""
    def spot(point, depth):
        if axis == 'y':
            return (point[0], depth, point[1])
        if axis == 'z':
            return (point[0], point[1], depth)
        return (depth, point[0], point[1])

    bm = bmesh.new()
    near = [bm.verts.new(spot(point, low)) for point in outline]
    far = [bm.verts.new(spot(point, high)) for point in (far_outline or outline)]
    bm.faces.new(near)
    bm.faces.new(list(reversed(far)))
    count = len(outline)
    for index in range(count):
        following = (index + 1) % count
        bm.faces.new((near[following], near[index], far[index], far[following]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0.0:
        kit.bevel_all(bm, bevel, segments=1)
    bm.normal_update()
    kit.box_uv(bm)
    if seed is not None:
        shift_uv(bm, seed)
    if bevel > 0.0:
        return kit.weighted_normals(kit.to_object(bm, name, mat, 60.0))
    return kit.to_object(bm, name, mat)


def cut(obj, cutters, smooth=40.0, scar=None):
    """Cuts the cutters out of an object (their faces keep their own material) and removes them.
    With scar, a (marker, material) pair, the faces left by cutters of the marker material are
    shaded flat like broken stone and given the other material."""
    kit.apply_modifiers(obj)
    cutter = kit.join(list(cutters), 'Cutter')
    modifier = obj.modifiers.new('Cut', 'BOOLEAN')
    modifier.operation = 'DIFFERENCE'
    modifier.object = cutter
    modifier.solver = 'EXACT'
    modifier.material_mode = 'TRANSFER'
    modifier.use_self = True
    kit.apply_modifiers(obj)
    bpy.data.objects.remove(cutter)
    kit.shade(obj, smooth)
    if scar is not None:
        marker, wanted = scar
        names = [slot.name for slot in obj.data.materials]
        if marker in names:
            target = add_material(obj, wanted)
            for polygon in obj.data.polygons:
                if polygon.material_index == names.index(marker):
                    polygon.material_index = target
                    polygon.use_smooth = False
    return obj


def crack_outline(points, seed, wide=0.035, tip=0.006):
    """The outline of a crack along (x, z) points: wide at the first point, closing to the width
    of its tip at the last."""
    source = rng(seed)
    count = len(points)
    lefts, rights = [], []
    for index, (x, z) in enumerate(points):
        half = (wide * (1.0 - index / (count - 1)) + tip) * source.uniform(0.7, 1.2)
        lefts.append((x - half, z))
        rights.append((x + half, z))
    return lefts + list(reversed(rights))


def crack_path(x, top, bottom, seed, step=0.32, wander=0.16):
    """A crack line that wanders down a surface, stepping sideways as it goes."""
    source = rng(seed)
    points = [(x, top)]
    z = top
    while z > bottom:
        z -= step * source.uniform(0.7, 1.3)
        x += source.uniform(-wander, wander)
        points.append((x, z))
    return points


def rod(points, radius, mat='WoodWeathered', sides=4, name='Rod', taper=1.0, smooth=30.0):
    """A thin rod through points (a ligger on a thatch, a withy, a pole), cheap and as crooked as
    its points. Taper scales the radius toward the last point."""
    points = [Vector(point) for point in points]
    sections = []
    for index, point in enumerate(points):
        before = points[max(index - 1, 0)]
        after = points[min(index + 1, len(points) - 1)]
        matrix = kit.frame(before, after)
        matrix.translation = point
        reach = radius * (1.0 + (taper - 1.0) * index / (len(points) - 1))
        sections.append([matrix @ Vector((reach * math.cos(2.0 * math.pi * (side + 0.5) / sides),
                                          reach * math.sin(2.0 * math.pi * (side + 0.5) / sides), 0.0))
                         for side in range(sides)])
    return loft(sections, mat, name=name, smooth=smooth)


def torus(radius, section, mat=None, segments=16, sides=4, at=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0), squash=1.0,
          name='Ring', matrix=None):
    """A ring around Z (or around the Z of a matrix): a hoop, a band, a rope tie. Squash flattens
    its section across."""
    profile = [(radius + section * squash * math.cos(2.0 * math.pi * (side + 0.5) / sides),
                section * math.sin(2.0 * math.pi * (side + 0.5) / sides)) for side in range(sides)]
    return kit.lathe(profile + profile[:1], segments, mat, at, rot, name, matrix, 50.0, False)


def aim(point, axis, roll=0.0):
    """A placement at a point whose +Z runs along an axis, its X kept level and then turned by
    roll (degrees)."""
    point = Vector(point)
    return kit.frame(point, point + Vector(axis), math.radians(roll))


def ball(radius, at=(0.0, 0.0, 0.0), mat=None, segments=8, rings=5, name='Ball'):
    """A small ball (a knob, a finial, a knot). It is turned on the lathe because kit.sphere
    orders its faces differently in every run, which would change the file each time."""
    profile = [(radius * math.sin(math.pi * index / rings), -radius * math.cos(math.pi * index / rings))
               for index in range(rings + 1)]
    return kit.lathe(profile, segments, mat, at, name=name, smooth=80.0)


def stud(at, normal, radius=0.012, height=0.008, mat='IronRusty', name='Stud'):
    """A forged nail head: a low four-sided point, four triangles."""
    matrix = kit.frame(at, Vector(at) + Vector(normal))
    bm = bmesh.new()
    base = [bm.verts.new((radius * math.cos(math.pi * (index + 0.5) / 2.0),
                          radius * math.sin(math.pi * (index + 0.5) / 2.0),
                          0.0)) for index in range(4)]
    peak = bm.verts.new((0.0, 0.0, height))
    for index in range(4):
        bm.faces.new((base[index], base[(index + 1) % 4], peak))
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts)
    bm.normal_update()
    kit.box_uv(bm)
    return kit.to_object(bm, name, mat, 20.0)


def bake_shading(obj):
    """Turns the smoothing angle of an object into sharp edges, so that joining it with parts that
    use another angle does not change how it is shaded (kit.join keeps only one angle)."""
    mesh = obj.data
    limit = mesh.auto_smooth_angle if mesh.use_auto_smooth else math.pi
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for edge in bm.edges:
        if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > limit:
            edge.smooth = False
    bm.to_mesh(mesh)
    bm.free()
    mesh.use_auto_smooth = True
    mesh.auto_smooth_angle = math.pi
    return obj


def assemble(parts, name):
    """Joins parts into the one mesh of a model, each part keeping its own shading."""
    parts = [part for part in parts if part is not None]
    for part in parts:
        bake_shading(part)
    result = kit.join(parts, name)
    for index in reversed(range(len(result.data.materials))):
        if not any(polygon.material_index == index for polygon in result.data.polygons):
            result.data.materials.pop(index=index)
    return result


def bounds(obj):
    """Returns the lowest and highest corner of an object."""
    low, high = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    for vert in obj.data.vertices:
        low = Vector(map(min, low, vert.co))
        high = Vector(map(max, high, vert.co))
    return low, high


def figure(at=(0.0, 0.0, 0.0)):
    """A 1.8 m tall stand-in for a person, for previews only."""
    body = kit.box((0.46, 0.26, 1.5), at, foot=True, bevel=0.03, name='PreviewFigure')
    head = kit.box((0.22, 0.24, 0.28), (at[0], at[1], at[2] + 1.52), foot=True, bevel=0.03, name='PreviewFigure')
    return [body, head]


def view_box(low, high):
    """An unseen box that a preview can be framed on (kit.render frames the objects it is given
    and puts the ground at their lowest point)."""
    size = Vector(high) - Vector(low)
    middle = (Vector(high) + Vector(low)) / 2.0
    holder = kit.box(size, middle, bevel=0.0, name='PreviewFrame')
    holder.hide_render = True
    return holder
