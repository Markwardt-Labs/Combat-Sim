"""Supports characters.py and is not run directly. Fur: tufts on cards with holes that are planted all over a
hide, each rising out of it and falling over the next, which gives a pelt its shaggy depth and its ragged edge.
A tuft follows the body as a whole, the way the hide does where it is rooted, so that it never stretches.
"""
import math
import random

import bmesh
from mathutils import Vector
from mathutils.kdtree import KDTree

import kit
from characters_body import clamp, look

DOWN = Vector((0.0, 0.0, -1.0))
SKYWARD = Vector((0.0, 0.0, 0.25))


def sites(body, obj, spacing, seed=0, keep=None):
    """Spreads places over the surface of a part whose modifiers are applied, about a spacing apart. Each is
    its point, the direction that leaves the surface there, what the part follows there (bones and their
    shares), how far it is from the edge of the part and the way to the nearest point of that edge."""
    source = random.Random(seed)
    names = [group.name for group in obj.vertex_groups]
    follows = []
    for vertex in obj.data.vertices:
        follows.append({names[item.group]: item.weight for item in vertex.groups if item.weight > 0.002 and names[item.group] in body.joints})
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    mesh.normal_update()
    rim = [vertex.co.copy() for vertex in mesh.verts if vertex.is_boundary]
    edge = KDTree(max(1, len(rim)))
    for index, point in enumerate(rim):
        edge.insert(point, index)
    edge.balance()
    taken = {}
    least = spacing * 0.72
    made = []
    for face in mesh.faces:
        corners = face.verts[:]
        for second, third in zip(corners[1:-1], corners[2:]):
            first = corners[0]
            area = (second.co - first.co).cross(third.co - first.co).length / 2.0
            wanted = area / (spacing * spacing) * 1.6
            for _ in range(int(wanted) + (1 if source.random() < wanted - int(wanted) else 0)):
                a, b = source.random(), source.random()
                if a + b > 1.0:
                    a, b = 1.0 - a, 1.0 - b
                shares = (1.0 - a - b, a, b)
                point = first.co * shares[0] + second.co * shares[1] + third.co * shares[2]
                cell = tuple(int(math.floor(value / least)) for value in point)
                near = [other for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1)
                        for other in taken.get((cell[0] + x, cell[1] + y, cell[2] + z), ())]
                if any((other - point).length < least for other in near):
                    continue
                normal = (first.normal * shares[0] + second.normal * shares[1] + third.normal * shares[2]).normalized()
                if keep is not None and not keep(point, normal):
                    continue
                taken.setdefault(cell, []).append(point)
                weights = {}
                for vertex, part in zip((first, second, third), shares):
                    for bone, value in follows[vertex.index].items():
                        weights[bone] = weights.get(bone, 0.0) + value * part
                strongest = sorted(weights.items(), key=lambda item: -item[1])[:4]
                total = sum(value for _, value in strongest) or 1.0
                nearest = edge.find(point) if rim else (point, 0, 1.0)
                made.append((point, normal, {bone: value / total for bone, value in strongest}, nearest[2], nearest[0] - point))
    mesh.free()
    return made


def tufts(places, lay, material, name='Tufts', long=(0.07, 0.1), wide=(0.045, 0.062), lift=(22.0, 46.0), roll=38.0, droop=0.45,
          fringe=(0.03, 1.3), sink=0.004, seed=0, weights=None, spill=0.0):
    """Plants a tuft on each place: a card of two faces that rises out of the hide along lay(point, normal),
    the way the fur lies there, and then falls. Lengths, widths and the angle a tuft rises by are picked
    between two bounds, and every tuft is rolled around its length by up to an angle, so that some of them
    show their face from every side. Within a distance of the edge (the first number of the fringe), tufts
    are longer by a factor (the second) and hang. With a spill, they also turn toward the edge there by that
    share, so that the fur lies over every edge of the hide and hides it, and where the edge is above them
    they are shorter instead of longer. Returns the part and what each of its points follows."""
    source = random.Random(seed)
    mesh = bmesh.new()
    layer = kit.uv_layer(mesh)
    normals, follows = [], []
    for point, normal, found, far, toward in places:
        along = Vector(lay(point, normal))
        along = along - normal * along.dot(normal)
        if along.length < 1e-5:
            along = DOWN - normal * DOWN.dot(normal)
        if along.length < 1e-5:
            along = Vector((1.0, 0.0, 0.0))
        along.normalize()
        loose = clamp(1.0 - far / fringe[0]) if fringe[0] > 0.0 else 0.0
        hang = 1.0
        over = toward - normal * toward.dot(normal)
        if spill > 0.0 and loose > 0.0 and over.length > 1e-5:
            over.normalize()
            hang = clamp(0.5 - over.z)
            along = along * (1.0 - spill * loose) + over * (spill * loose)
            along = along.normalized() if along.length > 1e-5 else over
        side = normal.cross(along)
        turn = math.radians(source.uniform(-roll, roll))
        across = side * math.cos(turn) + normal * math.sin(turn)
        length = source.uniform(*long) * (1.0 + (fringe[1] - 1.0) * loose * hang - 0.3 * loose * (1.0 - hang))
        half = source.uniform(*wide) / 2.0
        rise = math.radians(source.uniform(*lift)) * (1.0 - 0.5 * loose)
        first = along * math.cos(rise) + normal * math.sin(rise)
        second = first * (1.0 - droop) + DOWN * (droop + 0.35 * loose * hang) + along * 0.25
        if second.dot(normal) < 0.04:
            second += normal * (0.04 - second.dot(normal))
        second.normalize()
        root = point - normal * sink - along * 0.012
        middle = root + first * length * 0.5
        tip = middle + second * length * 0.5
        cell = source.randrange(8)
        left, right = (cell % 4) / 4.0 + 0.004, (cell % 4 + 1) / 4.0 - 0.004
        if source.random() < 0.5:
            left, right = right, left
        top = 1.0 - (cell // 4) * 0.5 - 0.002
        low = top - (0.488 if cell < 4 else 0.41)
        rows = [(root, top), (middle, (top + low) / 2.0), (tip, low)]
        verts = [(mesh.verts.new(at - across * half), mesh.verts.new(at + across * half)) for at, _ in rows]
        outward = across.cross(first).dot(normal) > 0.0
        for index in range(2):
            corners = [(verts[index][0], (left, rows[index][1])), (verts[index][1], (right, rows[index][1])),
                       (verts[index + 1][1], (right, rows[index + 1][1])), (verts[index + 1][0], (left, rows[index + 1][1]))]
            if not outward:
                corners.reverse()
            face = mesh.faces.new([vertex for vertex, _ in corners])
            for loop, (_, uv) in zip(face.loops, corners):
                loop[layer].uv = uv
        shade = (normal + SKYWARD).normalized()
        normals.extend([shade] * 6)
        follows.extend([weights if weights is not None else found] * 6)
    mesh.verts.index_update()
    obj = kit.to_object(mesh, name, None, 180.0)
    obj.data.materials.append(look(material))
    obj.data.normals_split_custom_set_from_vertices([tuple(normal) for normal in normals])
    return obj, follows


def plant(body, obj, follows):
    """Makes each point of a part follow the bones that a list tells for it, and adds the part to the body."""
    groups = {}
    for index, weights in enumerate(follows):
        for bone, value in weights.items():
            if value > 0.002:
                if bone not in groups:
                    groups[bone] = obj.vertex_groups.new(name=bone)
                groups[bone].add([index], value, 'REPLACE')
    body.parts.append(obj)
    return obj


def pelt(body, hide, spacing, lay, material, name='Pelt', seed=0, keep=None, weights=None, **more):
    """Plants tufts all over a hide that is part of the body already, and makes them follow what it follows."""
    places = sites(body, hide, spacing, seed, keep)
    obj, follows = tufts(places, lay, material, name, seed=seed + 1, weights=weights, **more)
    return plant(body, obj, follows)
