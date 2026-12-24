# Supports Scripts/MakeAssets.cs and is not run directly. Shared helpers of weapons.py: lofts and
# sweeps with tube UVs in meters, a pole with bands, wraps and studs, and the steps that join,
# export and preview one weapon model.
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit

GROUP = 'Weapons'
SEAM = math.pi / 2.0
SAMPLES = 32
QUICK = [False]


def lerp(low, high, part):
    """Returns the value a part of the way from low to high."""
    return low + (high - low) * part


def ease(part):
    """Returns a part of the way that starts and ends gently, kept between 0 and 1."""
    part = min(max(part, 0.0), 1.0)
    return part * part * (3.0 - 2.0 * part)


def ramp(pairs):
    """Returns a function that follows (position, value) pairs in straight pieces."""
    pairs = sorted(pairs)

    def value(position):
        """Returns the value at a position, held at the first and the last pair beyond them."""
        if position <= pairs[0][0]:
            return pairs[0][1]
        for (start, low), (end, high) in zip(pairs, pairs[1:]):
            if position <= end:
                return lerp(low, high, (position - start) / (end - start))
        return pairs[-1][1]
    return value


def planar_uv(face, layer):
    """Gives one face UVs in meters, projected along its main axis."""
    face.normal_update()
    axis = max(range(3), key=lambda index: abs(face.normal[index]))
    first, second = [index for index in range(3) if index != axis]
    for loop in face.loops:
        loop[layer].uv = (loop.vert.co[first], loop.vert.co[second])


def loft(rings, mat, name='Loft', caps=(True, True), closed=True, sharp=(), creases=(), smooth=40.0, recalc=True,
         project=None):
    """Skins rings of points (the same count in each) into one mesh with UVs in meters, U around and
    V along, or the ones that project(point) gives. Points of a ring that meet share one vertex, so
    a ring may shrink to a line or to a point. `sharp` lists the ring points whose lengthwise edges
    stay hard, `creases` the rings whose own edges do. An open sheet is built without recalc, its
    faces then look along the cross product of the ring direction and the loft direction."""
    rings = [[Vector(point) for point in ring] for ring in rings]
    count = len(rings[0])
    spans = count if closed else count - 1
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    verts = []
    for ring in rings:
        made = []
        for index, point in enumerate(ring):
            same = next((made[other] for other in range(index) if (ring[other] - point).length < 1e-7), None)
            made.append(same if same is not None else bm.verts.new(point))
        verts.append(made)
    around = []
    for ring in rings:
        travel = [0.0]
        for index in range(spans):
            travel.append(travel[-1] + (ring[(index + 1) % count] - ring[index]).length)
        around.append(travel)
    along = [0.0]
    for index in range(1, len(rings)):
        along.append(along[-1] + sum((a - b).length for a, b in zip(rings[index], rings[index - 1])) / count)

    def face(corners):
        """Adds the face through (ring, point) corners, leaving out corners that share a vertex."""
        kept = []
        for row, column in corners:
            vert = verts[row][column % count]
            if all(vert is not verts[other_row][other_column % count] for other_row, other_column in kept):
                kept.append((row, column))
        if len(kept) < 3:
            return
        made = bm.faces.new([verts[row][column % count] for row, column in kept])
        for loop, (row, column) in zip(made.loops, kept):
            loop[layer].uv = project(loop.vert.co) if project else (around[row][column], along[row])

    for row in range(len(rings) - 1):
        for column in range(spans):
            face(((row, column), (row, column + 1), (row + 1, column + 1), (row + 1, column)))

    def harden(first, second):
        """Marks the edge between two vertices as hard, if there is one."""
        edge = bm.edges.get((first, second)) if first is not second else None
        if edge is not None:
            edge.smooth = False

    for column in sharp:
        for row in range(len(rings) - 1):
            harden(verts[row][column], verts[row + 1][column])
    for row in creases:
        for column in range(spans):
            harden(verts[row][column], verts[row][(column + 1) % count])
    if closed:
        for ring, wanted in ((verts[0], caps[0]), (verts[-1], caps[1])):
            unique = [vert for index, vert in enumerate(ring) if vert not in ring[:index]]
            if wanted and len(unique) >= 3:
                planar_uv(bm.faces.new(unique), layer)
    if recalc:
        return kit.from_bmesh(bm, mat, name, smooth=smooth, uv=False)
    return kit.to_object(bm, name, mat, smooth)


def spline(points, steps=6):
    """Returns a smooth line through points (Catmull-Rom) with steps pieces between each two."""
    points = [Vector(point) for point in points]
    padded = [points[0] * 2.0 - points[1]] + points + [points[-1] * 2.0 - points[-2]]
    result = []
    for index in range(1, len(padded) - 2):
        before, start, end, after = padded[index - 1:index + 3]
        for step in range(steps):
            part = step / steps
            result.append(0.5 * (start * 2.0 + (end - before) * part
                                 + (before * 2.0 - start * 5.0 + end * 4.0 - after) * part ** 2
                                 + (start * 3.0 - before - end * 3.0 + after) * part ** 3))
    result.append(points[-1])
    return result


def path(points, steps=8):
    """Returns a function that gives the point at a part (0 to 1) of the length of a smooth line
    through points."""
    line = spline(points, steps)
    travel = [0.0]
    for index in range(1, len(line)):
        travel.append(travel[-1] + (line[index] - line[index - 1]).length)

    def point(part):
        """Returns the point at a part of the length of the line."""
        wanted = min(max(part, 0.0), 1.0) * travel[-1]
        for index in range(1, len(line)):
            if wanted <= travel[index]:
                gap = travel[index] - travel[index - 1]
                return line[index - 1].lerp(line[index], (wanted - travel[index - 1]) / gap if gap > 0.0 else 0.0)
        return line[-1].copy()
    return point


def frames(points, up=(0.0, 0.0, 1.0)):
    """Returns a (point, tangent, side, lift) frame for every point of a path, carried along it
    without twisting. The first lift is as close to `up` as the path allows."""
    points = [Vector(point) for point in points]
    last = len(points) - 1
    tangents = [(points[min(index + 1, last)] - points[max(index - 1, 0)]).normalized() for index in range(last + 1)]
    lift = Vector(up) - tangents[0] * Vector(up).dot(tangents[0])
    lift = lift.normalized() if lift.length > 1e-6 else tangents[0].orthogonal().normalized()
    result = []
    for index, tangent in enumerate(tangents):
        if index > 0:
            lift = tangents[index - 1].rotation_difference(tangent) @ lift
            lift = (lift - tangent * lift.dot(tangent)).normalized()
        result.append((points[index], tangent, tangent.cross(lift), lift))
    return result


def oval(half_side, half_lift=None, segments=8, turn=0.0):
    """Returns the (side, lift) outline of an oval, for sweep."""
    half_lift = half_side if half_lift is None else half_lift
    return [(half_side * math.cos(turn + 2.0 * math.pi * index / segments),
             half_lift * math.sin(turn + 2.0 * math.pi * index / segments)) for index in range(segments)]


def sweep(points, shape, mat, name='Sweep', up=(0.0, 0.0, 1.0), **options):
    """Lofts the outlines given by shape(index, count), lists of (side, lift) offsets, along a path."""
    rings = []
    for index, (point, _, side, lift) in enumerate(frames(points, up)):
        rings.append([point + side * across + lift * above for across, above in shape(index, len(points))])
    return loft(rings, mat, name, **options)


def tube(points, radius, mat, segments=8, name='Tube', up=(0.0, 0.0, 1.0), squash=1.0, ends=('flat', 'flat'),
         smooth=60.0):
    """A pipe along a path with one radius or one per point, squashed along its lift direction if
    wanted. An end is 'flat', 'round', 'point' or 'open'."""
    points = [Vector(point) for point in points]
    radii = list(radius) if isinstance(radius, (list, tuple)) else [radius] * len(points)
    for end, (index, away) in zip(ends, ((0, -1.0), (-1, 1.0))):
        direction = (points[index] - points[index + (1 if index == 0 else -1)]).normalized()
        extra = []
        if end == 'round':
            extra = [(points[index] + direction * radii[index] * 0.55, radii[index] * 0.8),
                     (points[index] + direction * radii[index] * 0.9, radii[index] * 0.4),
                     (points[index] + direction * radii[index], 0.0)]
        elif end == 'point':
            extra = [(points[index] + direction * radii[index] * 2.5, 0.0)]
        for point, size in extra:
            if away < 0.0:
                points.insert(0, point)
                radii.insert(0, size)
            else:
                points.append(point)
                radii.append(size)
    caps = (ends[0] == 'flat', ends[1] == 'flat')
    return sweep(points, lambda index, count: oval(radii[index], radii[index] * squash, segments), mat, name, up,
                 caps=caps, smooth=smooth)


def rivet(at, normal, radius, mat, height=None, segments=6, name='Rivet'):
    """A domed rivet or nail head sitting on a surface. Its foot is sunk deep enough to stay closed
    on a round or many-sided surface."""
    at, normal = Vector(at), Vector(normal).normalized()
    height = radius * 0.6 if height is None else height
    side = normal.orthogonal().normalized()
    other = normal.cross(side)
    rings = []
    for scale, rise in ((1.0, -max(height * 0.2, radius * 0.32)), (0.74, height * 0.68), (0.0, height)):
        rings.append([at + (side * math.cos(2.0 * math.pi * index / segments)
                            + other * math.sin(2.0 * math.pi * index / segments)) * radius * scale
                      + normal * rise for index in range(segments)])
    return loft(rings, mat, name, caps=(False, False), smooth=70.0)


def ball(size, at, mat, segments=8, rings=5, name='Ball'):
    """A squashed sphere with the half axes of size. The faces of kit.sphere come out in another
    order in every Blender session, so they are put in a fixed order here."""
    obj = kit.sphere(1.0, at, mat, segments, rings, size, name)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    ordered = sorted(bm.faces, key=lambda face: tuple(round(value, 6) for value in face.calc_center_median()))
    for index, face in enumerate(ordered):
        face.index = index
    bm.faces.sort()
    bm.to_mesh(obj.data)
    bm.free()
    return obj


class Pole:
    """A pole along +Y with an oval section that can taper and bend: the base of shafts, grips,
    bands, wraps and studs. Angles run from +X toward +Z, lifts are distances out of its surface.
    `warp(y, angle)` scales the section where it should be lobed or knotted."""

    def __init__(self, half_x, half_z=None, bend=None, power=2.0, warp=None):
        """Takes the half sizes as numbers or as functions of the height, and the optional
        bend(y) offset of the axis, the power of the oval (2 is an ellipse) and the warp."""
        half_z = half_x if half_z is None else half_z
        self.half_x = half_x if callable(half_x) else (lambda y: half_x)
        self.half_z = half_z if callable(half_z) else (lambda y: half_z)
        self.bend = bend or (lambda y: (0.0, 0.0))
        self.power = power
        self.warp = warp or (lambda y, angle: 1.0)

    def normal(self, y, angle):
        """Returns the direction out of the surface at a height and an angle."""
        cos, sin = math.cos(angle), math.sin(angle)
        exponent = 2.0 - 2.0 / self.power
        return Vector((math.copysign(abs(cos) ** exponent, cos) / self.half_x(y), 0.0,
                       math.copysign(abs(sin) ** exponent, sin) / self.half_z(y))).normalized()

    def point(self, y, angle, lift=0.0, scale=1.0):
        """Returns the point of the surface at a height and an angle, pushed out by lift."""
        cos, sin = math.cos(angle), math.sin(angle)
        exponent = 2.0 / self.power
        across, above = self.bend(y)
        scale *= self.warp(y, angle)
        return Vector((across + self.half_x(y) * scale * math.copysign(abs(cos) ** exponent, cos), y,
                       above + self.half_z(y) * scale * math.copysign(abs(sin) ** exponent, sin))) \
            + self.normal(y, angle) * lift

    def ring(self, y, segments, lift=0.0, scale=1.0):
        """Returns the points around the pole at a height."""
        return [self.point(y, SEAM + 2.0 * math.pi * index / segments, lift, scale) for index in range(segments)]

    def skin(self, profile, mat, segments=12, name='Skin', caps=(False, False), smooth=40.0, sharp=(), creases=()):
        """Lofts the section of the pole through (height, lift) or (height, lift, scale) steps: the
        pole itself, a band, a ferrule, a cap or a grip with risers."""
        rings = [self.ring(step[0], segments, step[1], step[2] if len(step) > 2 else 1.0) for step in profile]
        return loft(rings, mat, name, caps=caps, smooth=smooth, sharp=sharp, creases=creases)

    def band(self, start, end, lift, mat, segments=12, bevel=0.0015, name='Band', smooth=40.0):
        """A plain band around the pole with beveled rims."""
        bevel = min(bevel, (end - start) * 0.4, lift)
        return self.skin([(start, -0.0006), (start, lift - bevel), (start + bevel, lift), (end - bevel, lift),
                          (end, lift - bevel), (end, -0.0006)], mat, segments, name, smooth=smooth)

    def wrap(self, start, end, pitch, profile, mat, segments=12, name='Wrap', smooth=40.0):
        """Winds a strip or a cord around the pole from start to end as a real helix. `profile` lists
        the (part of the pitch, lift) steps of one turn. Both ends dive into the pole."""
        steps = len(profile)
        rows = [((turn + part) * pitch, lift) for turn in range(-1, int(math.ceil((end - start) / pitch)) + 1)
                for part, lift in profile]
        bm = bmesh.new()
        layer = kit.uv_layer(bm)
        around = 2.0 * math.pi * max(self.half_x((start + end) / 2.0), self.half_z((start + end) / 2.0))
        verts, uvs = [], []
        for offset, lift in rows:
            line, line_uvs = [], []
            for column in range(segments + 1):
                y = start + offset + pitch * column / segments
                inside = start < y < end
                angle = SEAM + 2.0 * math.pi * column / segments
                line.append(self.point(min(max(y, start), end), angle, lift if inside else -0.0006))
                line_uvs.append((around * column / segments, y))
            verts.append(line)
            uvs.append(line_uvs)
        made = {}

        def vert(row, column):
            """Returns the vertex of a row and a column: the last column is the first of the next turn."""
            if column == segments:
                row, column = row + steps, 0
            if row >= len(rows):
                return None
            if (row, column) not in made:
                made[(row, column)] = bm.verts.new(verts[row][column])
            return made[(row, column)]

        for row in range(len(rows) - 1):
            for column in range(segments):
                corners = ((row, column), (row, column + 1), (row + 1, column + 1), (row + 1, column))
                if all((verts[r][c] - verts[row][column]).length < 1e-7 for r, c in corners):
                    continue
                found = [vert(r, c) for r, c in corners]
                if any(item is None for item in found):
                    continue
                face = bm.faces.new(found)
                for loop, (r, c) in zip(face.loops, corners):
                    loop[layer].uv = uvs[r][c]
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
        return kit.from_bmesh(bm, mat, name, smooth=smooth, uv=False)

    def stud(self, y, angle, radius, mat, height=None, segments=6, lift=0.0):
        """A rivet head on the surface of the pole, or on a fitting that stands a lift above it."""
        return rivet(self.point(y, angle, lift), self.normal(y, angle), radius, mat, height, segments)


def harden(obj):
    """Turns the smoothing angle of a part into hard edges, so that it survives joining."""
    kit.apply_modifiers(obj)
    mesh = obj.data
    limit = mesh.auto_smooth_angle
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for edge in bm.edges:
        if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > limit:
            edge.smooth = False
    bm.to_mesh(mesh)
    bm.free()
    mesh.auto_smooth_angle = math.pi
    return obj


def finish(parts, name):
    """Joins the parts of a model into its one mesh, keeping the hard edges of every part."""
    result = kit.join([harden(part) for part in parts], name)
    result.data.use_auto_smooth = True
    result.data.auto_smooth_angle = math.pi
    return result


def extent(obj):
    """Returns the lowest and the highest corner of an object."""
    points = [obj.matrix_world @ vert.co for vert in obj.data.vertices]
    return (Vector([min(point[axis] for point in points) for axis in range(3)]),
            Vector([max(point[axis] for point in points) for axis in range(3)]))


def preview_ground(height, reach):
    """Returns a neutral ground at a height for the preview pictures, like the one of kit.render."""
    mesh = bpy.data.meshes.new('PreviewGround')
    mesh.from_pydata([(-reach, -reach, height), (reach, -reach, height), (reach, reach, height),
                      (-reach, reach, height)], [], [(0, 1, 2, 3)])
    tone = bpy.data.materials.new('PreviewGround')
    tone.use_nodes = True
    shader = tone.node_tree.nodes['Principled BSDF']
    shader.inputs['Base Color'].default_value = (0.16, 0.17, 0.16, 1.0)
    shader.inputs['Roughness'].default_value = 0.6
    mesh.materials.append(tone)
    ground = bpy.data.objects.new('PreviewGround', mesh)
    bpy.context.scene.collection.objects.link(ground)
    return ground


def deliver(obj, shots):
    """Exports the model, prints its size and renders its preview pictures. A shot is (suffix,
    views, box, margin): the box is the pair of corners to frame, or None for the whole model, and
    a margin below 1 moves the camera closer, for a long model that lies across the picture.
    Every picture gets one ground under the lowest point of the model, because the ground that
    kit.render lays under a framed box would cut through the model."""
    kit.export([obj], 'Assets/Models/%s/%s.glb' % (GROUP, obj.name))
    low, high = extent(obj)
    print('extent %s: x %.3f %.3f, y %.3f %.3f, z %.3f %.3f, materials %s' % (
        obj.name, low.x, high.x, low.y, high.y, low.z, high.z, ' '.join(slot.name for slot in obj.material_slots)))
    if QUICK[0]:
        return
    ground = preview_ground(low.z, (high - low).length * 15.0)
    for suffix, views, box, margin in shots:
        target = None
        if box is not None:
            mesh = bpy.data.meshes.new('Focus')
            mesh.from_pydata([Vector(box[0]), Vector(box[1])], [], [])
            target = bpy.data.objects.new('Focus', mesh)
            bpy.context.scene.collection.objects.link(target)
        kit.render('%s/%s%s' % (GROUP, obj.name, suffix), objects=[target] if target else [obj], views=views,
                   samples=SAMPLES, margin=margin, ground=False)
        if target is not None:
            bpy.data.objects.remove(target)
    bpy.data.objects.remove(ground)
