"""Supports characters.py and is not run directly. The shapes that garments, armor and gear are made of: sheets
through a function, bands and cords along a line, studs, rings and small solids. All of them come with UVs in
meters and without weights, which the body gives them afterward.
"""
import math

import bmesh
from mathutils import Matrix, Vector, noise

import kit
from characters_body import look, mix


def finish(mesh, name, material, smooth):
    """Turns a bmesh into an object with one or several materials."""
    names = material if isinstance(material, (list, tuple)) else [material]
    obj = kit.to_object(mesh, name, None, smooth)
    for item in names:
        obj.data.materials.append(look(item) if isinstance(item, str) else item)
    return obj


def steps(count):
    """The places from 0 to 1 that divide it into count parts, or the places themselves if they are given."""
    return list(count) if isinstance(count, (list, tuple)) else [index / count for index in range(count + 1)]


def sheet(point, columns, rows, material, name='Sheet', closed=False, rim=0.0, both=False, inside=None, uv=None,
          slot=None, smooth=50.0, scale=1.0, lining=None, creases=((), ())):
    """A grid of faces through point(u, v) for u and v from 0 to 1, where u goes all the way around if it is
    closed. The faces look away from the point inside. A rim is the thickness shown at the edges, which both
    sides get if asked (then with a lining, if one is named). UVs are the lengths measured along the middle of
    the sheet, or what uv(u, v) says. With several materials, slot(u, v) picks the one of each face. Creases
    are the values of u and of v along which the sheet is shaded as folded sharply."""
    us, vs = steps(columns), steps(rows)
    grid = [[Vector(point(u, v)) for u in (us[:-1] if closed else us)] for v in vs]
    wide = len(grid[0])
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    verts = [[mesh.verts.new(at) for at in line] for line in grid]
    middle = grid[len(vs) // 2]
    u_at = [0.0]
    for column in range(1, len(us)):
        u_at.append(u_at[-1] + (middle[column % wide] - middle[column - 1]).length)
    v_at = [0.0]
    for row in range(1, len(vs)):
        v_at.append(v_at[-1] + (grid[row][wide // 2] - grid[row - 1][wide // 2]).length)
    faces = []
    for row in range(len(vs) - 1):
        for column in range(len(us) - 1):
            following = (column + 1) % wide
            corners = (verts[row][column], verts[row][following], verts[row + 1][following], verts[row + 1][column])
            if len(set(corners)) < 4:
                continue
            try:
                face = mesh.faces.new(corners)
            except ValueError:
                continue
            places = ((column, row), (column + 1, row), (column + 1, row + 1), (column, row + 1))
            for loop, (a, b) in zip(face.loops, places):
                loop[layer].uv = uv(us[a], vs[b]) if uv is not None else (u_at[a] * scale, v_at[b] * scale)
            if slot is not None:
                face.material_index = slot((us[column] + us[column + 1]) / 2.0, (vs[row] + vs[row + 1]) / 2.0)
            faces.append(face)
    for column, u in enumerate(us[:-1] if closed else us):
        if any(abs(u - crease) < 1e-6 for crease in creases[0]):
            for row in range(len(vs) - 1):
                edge = mesh.edges.get((verts[row][column], verts[row + 1][column]))
                if edge is not None:
                    edge.smooth = False
    for row, v in enumerate(vs):
        if any(abs(v - crease) < 1e-6 for crease in creases[1]):
            for column in range(len(us) - 1):
                edge = mesh.edges.get((verts[row][column], verts[row][(column + 1) % wide]))
                if edge is not None:
                    edge.smooth = False
    mesh.normal_update()
    if inside is not None:
        inside = Vector(inside)
        if sum(face.normal.dot(face.calc_center_median() - inside) for face in faces) < 0.0:
            bmesh.ops.reverse_faces(mesh, faces=faces)
    bmesh.ops.remove_doubles(mesh, verts=mesh.verts, dist=1e-6)
    obj = finish(mesh, name, material, smooth)
    if rim > 0.0:
        solid = obj.modifiers.new('Solid', 'SOLIDIFY')
        solid.thickness = rim
        solid.offset = -1.0
        solid.use_rim_only = not both
        if both and lining is not None:
            obj.data.materials.append(look(lining))
            solid.material_offset = len(obj.data.materials) - 1
    return obj


def frames(points, closed=False):
    """A direction along a line at each of its points."""
    count = len(points)
    result = []
    for index in range(count):
        if closed:
            before, after = points[index - 1], points[(index + 1) % count]
        else:
            before, after = points[max(index - 1, 0)], points[min(index + 1, count - 1)]
        along = after - before
        result.append(along.normalized() if along.length > 1e-9 else Vector((0.0, 0.0, 1.0)))
    return result


def band(points, normals, width, thick, material, name='Band', closed=False, smooth=40.0, scale=1.0, bevel=0.0):
    """A flat strap along a line of points that lies on a surface: each point comes with the direction that
    leaves the surface there. The width may be one number or one per point."""
    points = [Vector(point) for point in points]
    count = len(points)
    normals = [Vector(normals)] * count if isinstance(normals, Vector) else [Vector(normal) for normal in normals]
    widths = [width] * count if not isinstance(width, (list, tuple)) else width
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    rings = []
    travel = [0.0]
    for index, along in enumerate(frames(points, closed)):
        across = along.cross(normals[index])
        across = across.normalized() if across.length > 1e-9 else Vector((1.0, 0.0, 0.0))
        up = across.cross(along).normalized()
        half = widths[index] / 2.0
        at = points[index]
        inner = half - min(bevel, half * 0.6)
        rings.append([mesh.verts.new(at - across * half), mesh.verts.new(at - across * half + up * (thick - bevel)),
                      mesh.verts.new(at - across * inner + up * thick), mesh.verts.new(at + across * inner + up * thick),
                      mesh.verts.new(at + across * half + up * (thick - bevel)), mesh.verts.new(at + across * half)])
        if index > 0:
            travel.append(travel[-1] + (at - points[index - 1]).length)
    if closed:
        travel.append(travel[-1] + (points[0] - points[-1]).length)
    marks = [0.0, thick, thick + bevel, thick + bevel + widths[0], thick + 2.0 * bevel + widths[0], 2.0 * thick + 2.0 * bevel + widths[0]]
    for index in range(count if closed else count - 1):
        following = (index + 1) % count
        for side in range(5):
            if bevel <= 0.0 and side in (1, 3):
                continue
            face = mesh.faces.new((rings[index][side], rings[index][side + 1], rings[following][side + 1], rings[following][side]))
            for loop, (a, b) in zip(face.loops, ((index, side), (index, side + 1), (index + 1, side + 1), (index + 1, side))):
                loop[layer].uv = (travel[a] * scale, marks[b] * scale)
    if not closed:
        for ring, flip in ((rings[0], False), (rings[-1], True)):
            face = mesh.faces.new(ring if flip else list(reversed(ring)))
            for loop in face.loops:
                loop[layer].uv = (0.0, 0.0)
    bmesh.ops.remove_doubles(mesh, verts=mesh.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
    return finish(mesh, name, material, smooth)


def cord(points, radius, material, name='Cord', sides=5, closed=False, smooth=80.0, scale=1.0):
    """A round cord along a line of points. The radius may be one number or one per point."""
    points = [Vector(point) for point in points]
    count = len(points)
    radii = [radius] * count if not isinstance(radius, (list, tuple)) else radius
    along = frames(points, closed)
    side = along[0].cross(Vector((0.0, 0.0, 1.0)))
    if side.length < 1e-4:
        side = along[0].cross(Vector((1.0, 0.0, 0.0)))
    side.normalize()
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    rings = []
    travel = [0.0]
    for index in range(count):
        side = (side - along[index] * side.dot(along[index])).normalized()
        other = along[index].cross(side)
        rings.append([mesh.verts.new(points[index] + (side * math.cos(2.0 * math.pi * step / sides) + other * math.sin(2.0 * math.pi * step / sides)) * radii[index])
                      for step in range(sides)])
        if index > 0:
            travel.append(travel[-1] + (points[index] - points[index - 1]).length)
    if closed:
        travel.append(travel[-1] + (points[0] - points[-1]).length)
    around = 2.0 * math.pi * max(radii)
    for index in range(count if closed else count - 1):
        following = (index + 1) % count
        for step in range(sides):
            after = (step + 1) % sides
            face = mesh.faces.new((rings[index][step], rings[index][after], rings[following][after], rings[following][step]))
            for loop, (a, b) in zip(face.loops, ((index, step), (index, step + 1), (index + 1, step + 1), (index + 1, step))):
                loop[layer].uv = (travel[a] * scale, around * b / sides * scale)
    if not closed:
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            face = mesh.faces.new(list(reversed(ring)) if flip else ring)
            for loop in face.loops:
                loop[layer].uv = (0.0, 0.0)
    bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
    return finish(mesh, name, material, smooth)


def circle(middle, normal, radius, count=16, start=None):
    """Points on a circle around a direction."""
    normal = Vector(normal).normalized()
    first = Vector(start) if start is not None else normal.cross(Vector((0.0, 0.0, 1.0)))
    if first.length < 1e-4:
        first = normal.cross(Vector((1.0, 0.0, 0.0)))
    first = (first - normal * first.dot(normal)).normalized()
    second = normal.cross(first)
    return [Vector(middle) + (first * math.cos(2.0 * math.pi * index / count) + second * math.sin(2.0 * math.pi * index / count)) * radius
            for index in range(count)]


def ring(middle, normal, radius, thick, material, name='Ring', count=14, sides=5, start=None):
    """A round ring, such as the link of a harness or an arm ring."""
    return cord(circle(middle, normal, radius, count, start), thick, material, name, sides, closed=True)


def studs(places, radius, material, name='Studs', sides=6, tall=0.55):
    """Rounded rivet heads at places, each a point on a surface with the direction that leaves it."""
    mesh = bmesh.new()
    for at, normal in places:
        at, normal = Vector(at), Vector(normal).normalized()
        low = circle(at - normal * radius * 0.15, normal, radius, sides)
        high = circle(at + normal * radius * tall * 0.7, normal, radius * 0.66, sides)
        base = [mesh.verts.new(point) for point in low]
        upper = [mesh.verts.new(point) for point in high]
        top = mesh.verts.new(at + normal * radius * tall)
        for index in range(sides):
            following = (index + 1) % sides
            mesh.faces.new((base[index], base[following], upper[following], upper[index]))
            mesh.faces.new((upper[index], upper[following], top))
    bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
    mesh.normal_update()
    kit.box_uv(mesh)
    return finish(mesh, name, material, 80.0)


def cards(quads, material, name='Cards', inside=None):
    """Flat cards for a picture with holes. Each is its four corners (lower left, lower right, upper right,
    upper left) and the UVs of its lower left and its upper right corner. They look away from a point inside."""
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    for corners, ((left, low), (right, high)) in quads:
        verts = [mesh.verts.new(Vector(corner)) for corner in corners]
        places = dict(zip(verts, ((left, low), (right, low), (right, high), (left, high))))
        face = mesh.faces.new(verts)
        face.normal_update()
        if inside is not None and face.normal.dot(face.calc_center_median() - Vector(inside)) < 0.0:
            face.normal_flip()
        for loop in face.loops:
            loop[layer].uv = places[loop.vert]
    mesh.normal_update()
    return finish(mesh, name, material, 80.0)


def laces(point, places, wide, material, name='Laces', inside=None, gap=0.0009, low=0.0, high=1.0):
    """Pairs of cords that run down a surface through point(u, v), as cards with a picture of them: one at each
    place across it, as wide as told, from one v to another and just above the surface."""
    quads = []
    for u in places:
        across = Vector(point(u + 0.01, 0.5)) - Vector(point(u - 0.01, 0.5))
        down = Vector(point(u, high)) - Vector(point(u, low))
        out = across.cross(down).normalized()
        if inside is not None and out.dot(Vector(point(u, 0.5)) - Vector(inside)) < 0.0:
            out = -out
        half = wide / 2.0 / max(across.length / 0.02, 1e-6)
        corners = [Vector(point(u + side, v)) + out * gap for side, v in ((-half, high), (half, high), (half, low), (-half, low))]
        quads.append((corners, ((0.0, 0.0), (1.0, down.length / wide))))
    return cards(quads, material, name, inside)


def ribbon(points, normals, width, material, name='Ribbon', tile=4.0, lift=0.0009, closed=False):
    """A strip of cards along a line that lies on a surface, for a picture with holes that repeats along it, such
    as embroidery on a band. Each point comes with the direction that leaves the surface there, and the picture
    is tile times as long as it is wide."""
    points = [Vector(point) for point in points]
    count = len(points)
    normals = [Vector(normals)] * count if isinstance(normals, Vector) else [Vector(normal).normalized() for normal in normals]
    along = frames(points, closed)
    sides = [normals[index].cross(along[index]).normalized() * width / 2.0 for index in range(count)]
    quads = []
    travel = 0.0
    for index in range(count if closed else count - 1):
        following = (index + 1) % count
        a, b = points[index] + normals[index] * lift, points[following] + normals[following] * lift
        start = travel / (width * tile)
        travel += (b - a).length
        quads.append(([a - sides[index], b - sides[following], b + sides[following], a + sides[index]], ((start, 0.0), (travel / (width * tile), 1.0))))
    return cards(quads, material, name)


def block(size, matrix, material, name='Block', bevel=0.0):
    """A box in the frame of a matrix: x across, y deep, z along."""
    return kit.box(size, mat=look(material), bevel=bevel, name=name, matrix=matrix)


def facing(at, normal, up=(0.0, 0.0, 1.0)):
    """A matrix at a point whose +Y leaves a surface and whose +Z stays as upright as it can."""
    normal = Vector(normal).normalized()
    up = Vector(up)
    across = normal.cross(up)
    if across.length < 1e-4:
        across = Vector((1.0, 0.0, 0.0))
    across.normalize()
    upright = across.cross(normal)
    matrix = Matrix((across, normal, upright)).transposed().to_4x4()
    matrix.translation = Vector(at)
    return matrix


def buckle(at, normal, along, material, name='Buckle', wide=0.026, high=0.02, thick=0.0035):
    """The frame and the prong of a buckle on a strap that runs along a direction over a surface."""
    matrix = facing(at, normal, Vector(along).cross(Vector(normal)))
    parts = []
    for x, z, size in ((0.0, high / 2.0, (wide, thick, thick)), (0.0, -high / 2.0, (wide, thick, thick)),
                       (wide / 2.0, 0.0, (thick, thick, high + thick)), (-wide / 2.0, 0.0, (thick, thick, high + thick)),
                       (0.0, 0.0, (wide * 0.95, thick * 0.7, thick * 0.7))):
        parts.append(block(size, matrix @ Matrix.Translation((x, thick * 0.9, z)), material, name))
    return kit.join(parts, name)


def wobble(point, amount, scale=9.0, seed=0.0):
    """A smooth random number between -amount and amount that depends on a place."""
    return noise.noise(Vector(point) * scale + Vector((seed * 7.3, seed * 3.1, seed * 5.7))) * amount


def spread(count, low, high):
    """Count numbers evenly from low to high."""
    return [mix(low, high, index / max(1, count - 1)) for index in range(count)]


def arc(start, end, sag, count=10, down=(0.0, 0.0, -1.0)):
    """Points along a line that hangs between two points."""
    start, end, down = Vector(start), Vector(end), Vector(down)
    return [start.lerp(end, index / (count - 1)) + down * sag * math.sin(math.pi * index / (count - 1)) for index in range(count)]
