"""Supports characters.py and is not run directly. Hair that is cut, combed and braided: long hair cut off at a
height so that it ends in the ragged tips of its picture, hair that light breaks on in locks, braids of three
strands along a line, and the loose tuft below the tie of a braid.
"""
import math

import bmesh
from mathutils import Vector, noise

import kit
from characters_body import clamp, ease, mix
from characters_shapes import finish, sheet


def pieces(mesh):
    """The separate pieces of a mesh, each as its points."""
    seen = set()
    found = []
    for vertex in mesh.verts:
        if vertex in seen:
            continue
        piece, waiting = [], [vertex]
        seen.add(vertex)
        while waiting:
            item = waiting.pop()
            piece.append(item)
            for edge in item.link_edges:
                other = edge.other_vert(item)
                if other not in seen:
                    seen.add(other)
                    waiting.append(other)
        found.append(piece)
    return found


def crop(locks, low, ends=0.024, shape=None, tips=None):
    """Cuts hair that hangs long off at a height. Its last stretch above the cut shows the tips of its picture,
    so that it ends as raggedly as it did before. Each piece of the hair has them at its own lowest point,
    unless tips says where the picture has them: a list of its parts, each as ((u from, u to), (v where the
    tips begin, v where they end)). shape(place) then moves the points of what is left, such as to lay the ends
    over a collar."""
    mesh = bmesh.new()
    mesh.from_mesh(locks.data)
    layer = mesh.loops.layers.uv.active
    part = mesh.verts.layers.float.new('part')
    found = []
    for number, piece in enumerate(pieces(mesh)):
        foot = min(vertex.co.z for vertex in piece)
        heights = [loop[layer].uv.y for vertex in piece for loop in vertex.link_loops]
        ends_u = sorted(loop[layer].uv.x for vertex in piece if vertex.co.z < foot + 0.03 for loop in vertex.link_loops)
        spans = []
        for u in ends_u:
            if spans and u - spans[-1][1] < 0.03:
                spans[-1][1] = u
            else:
                spans.append([u, u])
        end = min(loop[layer].uv.y for vertex in piece if vertex.co.z < foot + 0.03 for loop in vertex.link_loops)
        found.append((end, 0.09 * (max(heights) - min(heights)), spans))
        for vertex in piece:
            vertex[part] = float(number)
    for height, clear in ((low + ends * 2.6, False), (low + ends, False), (low, True)):
        bmesh.ops.bisect_plane(mesh, geom=mesh.verts[:] + mesh.edges[:] + mesh.faces[:], dist=1e-5, plane_co=(0.0, 0.0, height),
                               plane_no=(0.0, 0.0, 1.0), clear_inner=clear)
    for vertex in mesh.verts:
        if vertex.co.z > low + ends + 1e-4:
            continue
        end, ragged, spans = found[int(round(vertex[part]))]
        above = clamp((vertex.co.z - low) / ends)
        for loop in vertex.link_loops:
            u = loop[layer].uv.x
            if tips is not None:
                _, (begin, last) = min(tips, key=lambda item: max(item[0][0] - u, u - item[0][1], 0.0))
                loop[layer].uv = (u, mix(last, begin, above))
                continue
            first, last = min(spans, key=lambda span: abs((span[0] + span[1]) / 2.0 - u))
            inset = min(0.006, (last - first) / 4.0)
            loop[layer].uv = (clamp(u, first + inset, last - inset), end + mix(0.004, ragged, above))
    if shape is not None:
        for vertex in mesh.verts:
            vertex.co = shape(vertex.co)
    mesh.verts.layers.float.remove(part)
    mesh.to_mesh(locks.data)
    mesh.free()
    return locks


def comb(locks, tilt=0.62, fine=45.0, coarse=None):
    """Tilts the directions in which hair is lit from side to side, in locks that run along its hairs, so that
    light breaks on it in streaks instead of lying on it as on one smooth shell. What the hair is still to be
    changed by is applied first. The hairs run along v of the picture, and a lock is about 1 / fine of the
    picture wide. Right of the u called coarse the picture is half as fine on the hair, so a lock is half as
    wide there."""
    for modifier in list(locks.modifiers):
        if modifier.type in ('ARMATURE', 'MASK'):
            locks.modifiers.remove(modifier)
    kit.apply_modifiers(locks)
    mesh = locks.data
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    mesh.use_auto_smooth = True
    mesh.auto_smooth_angle = math.pi
    places = mesh.uv_layers.active.data
    count = len(mesh.vertices)
    along, across = [Vector() for _ in range(count)], [None] * count
    for polygon in mesh.polygons:
        corners = [(mesh.loops[loop].vertex_index, places[loop].uv) for loop in polygon.loop_indices]
        (start, at), (ahead, after), (behind, before) = corners[0], corners[1], corners[-1]
        first, second = mesh.vertices[ahead].co - mesh.vertices[start].co, mesh.vertices[behind].co - mesh.vertices[start].co
        area = (after.x - at.x) * (before.y - at.y) - (before.x - at.x) * (after.y - at.y)
        way = (second * (after.x - at.x) - first * (before.x - at.x)) / area if abs(area) > 1e-12 else Vector()
        for index, place in corners:
            if way.length > 1e-9:
                along[index] += way.normalized()
            if across[index] is None:
                across[index] = place.x
    normals = []
    for vertex in mesh.vertices:
        normal = vertex.normal.copy()
        way = along[vertex.index] - normal * along[vertex.index].dot(normal)
        if way.length < 1e-6:
            normals.append(tuple(normal))
            continue
        u = across[vertex.index] * fine * (2.0 if coarse is not None and across[vertex.index] > coarse else 1.0)
        turn = tilt * clamp(2.2 * (0.7 * noise.noise(Vector((u, 0.37, 0.0))) + 0.5 * noise.noise(Vector((u * 0.31, 1.7, 0.0)))), -1.0, 1.0)
        normals.append(tuple((normal * math.cos(turn) + normal.cross(way.normalized()) * math.sin(turn)).normalized()))
    mesh.normals_split_custom_set_from_vertices(normals)
    return locks


def plait(line, away, wide, period, material, name='Braid', window=((0.095, 0.24), (0.42, 0.78)), sides=6, fine=9, grow=0.03,
          close=0.0, deep=0.6):
    """A braid of three strands along a line that lies on something. Each point of the line comes with the
    direction that leaves what it lies on, and the braid may be as wide as one number or as one per point. The
    strands pass over and under each other once in every period, spread out of one place over the first
    stretch (grow) and draw together over the last one (close), where a tie holds them. The UVs lie in a part
    of the picture of the hair that has no holes: a window from one u to another and from one v to another, in
    which the hairs of the picture run along v."""
    line = [Vector(point) for point in line]
    count = len(line)
    away = [Vector(away)] * count if isinstance(away, Vector) else [Vector(normal) for normal in away]
    wide = [wide] * count if not isinstance(wide, (list, tuple)) else list(wide)
    travel = [0.0]
    for index in range(1, count):
        travel.append(travel[-1] + (line[index] - line[index - 1]).length)
    rows = max(2, int(round(travel[-1] / period * fine)))
    spots = []
    index = 0
    for row in range(rows + 1):
        far = travel[-1] * row / rows
        while index < count - 2 and travel[index + 1] < far:
            index += 1
        share = clamp((far - travel[index]) / max(travel[index + 1] - travel[index], 1e-9))
        along = (line[min(index + 2, count - 1)] - line[max(index - 1, 0)]).normalized()
        out = away[index].lerp(away[index + 1], share)
        out = (out - along * out.dot(along)).normalized()
        spots.append((line[index].lerp(line[index + 1], share), out, out.cross(along).normalized(), mix(wide[index], wide[index + 1], share), far))
    (left, right), (low, high) = window
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    for strand in range(3):
        middles = []
        for place, out, across, width, far in spots:
            turn = 2.0 * math.pi * (far / period + strand / 3.0)
            swing = ease(0.0, grow, far) * (mix(0.4, 1.0, ease(travel[-1], travel[-1] - close, far)) if close > 0.0 else 1.0)
            middles.append(place + across * (0.25 * width * swing * math.sin(turn)) + out * (width * deep * (0.21 * swing * math.sin(2.0 * turn) + 0.5)))
        first, last = left + (right - left) * strand / 3.0, left + (right - left) * (strand + 1.0) / 3.0
        rings, places = [], []
        length = 0.0
        for row, (place, out, across, width, far) in enumerate(spots):
            along = (middles[min(row + 1, rows)] - middles[max(row - 1, 0)]).normalized()
            side = out.cross(along).normalized()
            rise = along.cross(side)
            if row > 0:
                length += (middles[row] - middles[row - 1]).length
            v = mix(low, high, 1.0 - abs((length / 0.3) % 2.0 - 1.0))
            rings.append([mesh.verts.new(middles[row] + side * (0.25 * width * math.cos(2.0 * math.pi * step / sides))
                                         + rise * (0.29 * deep * width * math.sin(2.0 * math.pi * step / sides))) for step in range(sides)])
            places.append([(mix(first, last, 1.0 - abs(2.0 * step / sides - 1.0)), v) for step in range(sides + 1)])
        for row in range(rows):
            for step in range(sides):
                after = (step + 1) % sides
                face = mesh.faces.new((rings[row][step], rings[row][after], rings[row + 1][after], rings[row + 1][step]))
                for loop, (a, b) in zip(face.loops, ((row, step), (row, step + 1), (row + 1, step + 1), (row + 1, step))):
                    loop[layer].uv = places[a][b]
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            face = mesh.faces.new(list(reversed(ring)) if flip else ring)
            for loop in face.loops:
                loop[layer].uv = (first, low)
    bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
    return finish(mesh, name, material, 80.0)


def tuft(at, down, long, wide, material, name='Tuft', window=((0.085, 0.255), (0.2, 0.022))):
    """The loose hair below the tie of a braid: a tuft that widens on its way down and ends in the ragged tips
    of the picture of the hair. The window is the part of the picture with those tips: from one u to another,
    and from the v where the tuft starts to the v of the very ends."""
    at, down = Vector(at), Vector(down).normalized()
    first = down.cross(Vector((1.0, 0.0, 0.0)))
    if first.length < 1e-4:
        first = down.cross(Vector((0.0, 1.0, 0.0)))
    first.normalize()
    second = down.cross(first)
    (left, right), (top, tips) = window

    def point(u, v):
        """A point of the tuft."""
        turn = 2.0 * math.pi * u
        girth = wide / 2.0 * mix(0.6, 1.0, ease(0.0, 0.5, v)) * (1.0 + 0.14 * math.sin(3.0 * turn + 1.0))
        return at + down * long * v + (first * math.cos(turn) + second * math.sin(turn)) * girth

    def uv(u, v):
        """The place in the picture: back and forth across the tips, so that the ends meet."""
        return (mix(left, right, 1.0 - abs(2.0 * u - 1.0)), mix(top, tips, v))

    return sheet(point, 8, [0.0, 0.3, 0.65, 1.0], material, name, closed=True, uv=uv, inside=at + down * long * 0.5, smooth=80.0)
