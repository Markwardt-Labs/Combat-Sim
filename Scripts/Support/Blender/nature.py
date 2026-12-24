# Supports Scripts/MakeAssets.cs and is not run directly. Grows the trees, the bamboo and the grass
# of the valley: trunks and limbs as tapering tubes, foliage as cards that carry the pictures that
# Scripts/Support/Textures/foliage.py composed, with normals that point out of each crown so that a
# crown is lit as one rounded mass.
# Usage: run.sh nature.py [model ...]
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh
import bpy
from mathutils import Matrix, Vector

import kit

UP = Vector((0.0, 0.0, 1.0))


def across(direction):
    """Returns some unit vector at a right angle to a direction."""
    axis = UP if abs(direction.z) < 0.9 else Vector((1.0, 0.0, 0.0))
    return direction.cross(axis).normalized()


def tilted(direction, away, around):
    """Tilts a direction by `away` degrees toward the side that lies `around` degrees about it."""
    side = Matrix.Rotation(math.radians(around), 3, direction) @ across(direction)
    return (Matrix.Rotation(math.radians(away), 3, direction.cross(side).normalized()) @ direction).normalized()


def outward(angle, lift):
    """Returns the unit vector at a compass angle that rises `lift` degrees above level."""
    turn, rise = math.radians(angle), math.radians(lift)
    return Vector((math.cos(turn) * math.cos(rise), math.sin(turn) * math.cos(rise), math.sin(rise)))


class Plant:
    """One plant as wood (tubes) and foliage (cards) that end up in a single mesh with two materials.
    A light plant grows exactly like the full one from the same seed, but leaves out its thin wood and
    lays one larger card for every three, which is what is drawn of it from afar."""

    def __init__(self, seed, bark, leaves, repeat=1.2, light=False):
        self.rand = random.Random(seed)
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new(kit.UV)
        self.bark, self.leaves, self.repeat = bark, leaves, repeat
        self.crowns = {}
        self.spin = self.rand.uniform(0.0, 360.0)
        self.floor = 0.0
        self.light = light
        self.laid = 0

    def path(self, start, direction, length, steps, wander=0.1, lift=0.0):
        """Returns the points of a limb that wanders and is pulled up (or down) as it grows."""
        points = [start.copy()]
        heading = direction.normalized()
        for _ in range(steps):
            heading = (heading + Vector((self.rand.uniform(-wander, wander), self.rand.uniform(-wander, wander),
                                         self.rand.uniform(-wander, wander) + lift))).normalized()
            points.append(points[-1] + heading * (length / steps))
        return points

    def limb(self, points, radii, sides=8, shape=None):
        """Sweeps a tube along points. Bark runs along it, a whole number of times around."""
        if self.light and max(radii) < 0.075:
            return
        if self.light:
            sides = max(4, sides - 3)
        normal = across((points[1] - points[0]).normalized())
        rings, lengths, length = [], [], 0.0
        for index, point in enumerate(points):
            tangent = (points[min(index + 1, len(points) - 1)] - points[max(index - 1, 0)]).normalized()
            normal = (normal - tangent * normal.dot(tangent)).normalized()
            binormal = tangent.cross(normal)
            ring = []
            for side in range(sides):
                angle = 2.0 * math.pi * side / sides
                radius = radii[index] * (shape(index, angle) if shape else 1.0)
                ring.append(self.bm.verts.new(point + (normal * math.cos(angle) + binormal * math.sin(angle)) * radius))
            rings.append(ring)
            lengths.append(length)
            if index + 1 < len(points):
                length += (points[index + 1] - point).length
        around = max(1, round(2.0 * math.pi * max(radii) / self.repeat)) * self.repeat
        for index in range(len(points) - 1):
            for side in range(sides):
                after = (side + 1) % sides
                face = self.bm.faces.new((rings[index][side], rings[index][after], rings[index + 1][after], rings[index + 1][side]))
                face.material_index = 0
                face.smooth = True
                spans = ((side, index), (side + 1, index), (side + 1, index + 1), (side, index + 1))
                for loop, (column, row) in zip(face.loops, spans):
                    loop[self.uv].uv = (around * column / sides, lengths[row])
        tip = self.bm.verts.new(points[-1] + (points[-1] - points[-2]).normalized() * radii[-1])
        for side in range(sides):
            face = self.bm.faces.new((rings[-1][side], rings[-1][(side + 1) % sides], tip))
            face.material_index = 0
            face.smooth = True
            for loop, spot in zip(face.loops, ((side, 0.0), (side + 1, 0.0), (side + 0.5, 1.0))):
                loop[self.uv].uv = (around * spot[0] / sides, length + spot[1] * radii[-1])

    def spot(self, points, share):
        """Returns the point and the heading at a share of the way along points."""
        place = share * (len(points) - 1)
        index = min(int(place), len(points) - 2)
        part = place - index
        return points[index].lerp(points[index + 1], part), (points[index + 1] - points[index]).normalized()

    def level(self, points, height):
        """Returns the point of a trunk at a height above the ground."""
        for index in range(len(points) - 1):
            if points[index + 1].z >= height:
                span = points[index + 1].z - points[index].z
                return points[index].lerp(points[index + 1], (height - points[index].z) / span if span > 0.0 else 0.0)
        return points[-1].copy()

    def card(self, at, direction, size, roll, crown, width=1.0, bend=14.0):
        """Lays a card of foliage: its picture stands on `at` and reaches along `direction`, folded once."""
        if at.z < self.floor:
            return
        self.laid += 1
        if self.light:
            if self.laid % 3 != 0:
                return
            size *= 1.65
        direction = direction.normalized()
        side = Matrix.Rotation(math.radians(roll), 3, direction) @ across(direction)
        face_normal = direction.cross(side).normalized()
        bent = (Matrix.Rotation(math.radians(bend), 3, side) @ direction).normalized()
        half = side * (size * width / 2.0)
        middle = at + direction * (size * 0.5)
        end = middle + bent * (size * 0.5)
        rows = ((at - half, at + half), (middle - half, middle + half), (end - half, end + half))
        verts = [[self.bm.verts.new(point) for point in row] for row in rows]
        for row in range(2):
            face = self.bm.faces.new((verts[row][0], verts[row][1], verts[row + 1][1], verts[row + 1][0]))
            face.material_index = 1
            face.smooth = True
            spans = ((0.0, row * 0.5), (1.0, row * 0.5), (1.0, row * 0.5 + 0.5), (0.0, row * 0.5 + 0.5))
            for loop, uv in zip(face.loops, spans):
                loop[self.uv].uv = uv
        for row in verts:
            for vert in row:
                self.crowns[vert] = (crown, face_normal)

    def foliage(self, points, count, size, crown, start=0.25, droop=0.0, spread=(25.0, 70.0), tip=True, width=1.0):
        """Lays cards along a twig, fanned out around it, and one at its end."""
        for index in range(count):
            share = start + (1.0 - start) * (index + self.rand.uniform(0.2, 0.8)) / count
            at, heading = self.spot(points, share)
            self.spin += 137.5 + self.rand.uniform(-30.0, 30.0)
            direction = tilted(heading, self.rand.uniform(*spread), self.spin) + Vector((0.0, 0.0, -droop))
            self.card(at, direction, size * self.rand.uniform(0.85, 1.15), self.rand.uniform(0.0, 360.0), crown, width)
        if tip:
            at, heading = self.spot(points, 1.0)
            self.card(at, heading + Vector((0.0, 0.0, -droop * 0.5)), size * self.rand.uniform(0.9, 1.15),
                      self.rand.uniform(0.0, 360.0), crown, width)

    def branch(self, start, direction, length, radius, levels, crown):
        """Grows a limb and, from it, the limbs of the next level down to the twigs with their leaves."""
        level = levels[0]
        points = self.path(start, direction, length, level['steps'], level.get('wander', 0.1), level.get('lift', 0.0))
        tip = level.get('tip', 0.35)
        radii = [radius * (1.0 - (1.0 - tip) * index / level['steps']) for index in range(len(points))]
        self.limb(points, radii, level['sides'])
        if 'leaves' in level:
            self.foliage(points, level['leaves'], level['size'], crown, level.get('start', 0.25), level.get('droop', 0.0))
        if len(levels) == 1:
            return
        count = level['children']
        first = level.get('first', 0.3)
        for index in range(count):
            share = first + (1.0 - first) * (index + self.rand.uniform(0.25, 0.75)) / count
            at, heading = self.spot(points, share)
            self.spin += 137.5 + self.rand.uniform(-25.0, 25.0)
            way = tilted(heading, self.rand.uniform(*level.get('angle', (35.0, 60.0))), self.spin)
            here = radius * (1.0 - (1.0 - tip) * share)
            self.branch(at, way, length * level.get('ratio', 0.5) * self.rand.uniform(0.8, 1.15) * (1.0 - 0.3 * share),
                        min(here * 0.7, radius * level.get('thin', 0.45)), levels[1:], crown)

    def trunk(self, radius, heights, lean=0.02, flare=0.75, lobes=5, top=0.8):
        """Grows the trunk through the given heights, wide and lobed where its roots spread, and returns its points and radii."""
        points, radii = [], []
        drift = Vector((self.rand.uniform(-lean, lean), self.rand.uniform(-lean, lean), 0.0))
        offset = Vector((0.0, 0.0, 0.0))
        for index, height in enumerate(heights):
            offset += drift * (height - heights[max(index - 1, 0)]) + Vector(
                (self.rand.uniform(-lean, lean), self.rand.uniform(-lean, lean), 0.0)) * 0.5
            points.append(Vector((offset.x, offset.y, height)))
            share = (height - heights[0]) / (heights[-1] - heights[0])
            radii.append(radius * (1.0 - (1.0 - top) * share) * (1.0 + flare * math.exp(-(height - heights[0]) / 0.55)))
        phase = self.rand.uniform(0.0, 6.28)
        low = heights[0]

        def shape(index, angle):
            strength = 0.2 * math.exp(-(heights[index] - low) / 0.7)
            return 1.0 + strength * (math.cos(lobes * angle + phase) + 0.5 * math.cos((lobes + 2) * angle + phase * 2.0))

        self.limb(points, radii, 12, shape)
        return points, radii

    def finish(self, name):
        """Turns what has grown into one object with bark and leaves, and gives the leaves their crown normals."""
        mesh = bpy.data.meshes.new(name)
        self.bm.verts.index_update()
        bmesh.ops.recalc_face_normals(self.bm, faces=[face for face in self.bm.faces if face.material_index == 0])
        crowns = {vert.index: value for vert, value in self.crowns.items()}
        self.bm.normal_update()
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(kit.material(self.bark))
        if self.leaves is not None:
            mesh.materials.append(kit.material(self.leaves))
        normals = []
        for vertex in mesh.vertices:
            if vertex.index in crowns:
                crown, flat = crowns[vertex.index]
                away = vertex.co - crown
                away = away.normalized() if away.length > 0.01 else UP
                if flat.dot(away) < 0.0:
                    flat = -flat
                normals.append(tuple((away * 0.8 + flat * 0.2).normalized()))
            else:
                normals.append(tuple(vertex.normal))
        mesh.use_auto_smooth = True
        mesh.normals_split_custom_set_from_vertices(normals)
        result = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(result)
        return result


    def finish_cards(self, name):
        """Turns cards alone into an object with the one foliage material, lit like the ground under them."""
        mesh = bpy.data.meshes.new(name)
        count = len(self.bm.verts)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.materials.append(kit.material(self.leaves))
        mesh.use_auto_smooth = True
        mesh.normals_split_custom_set_from_vertices([(0.0, 0.0, 1.0)] * count)
        result = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(result)
        return result


def broadleaf(seed, bark, leaves, radius, fork, height, limbs, card, floor, reach=1.0, low_limbs=2, droop=0.05, far=False,
              light=False):
    """Grows a spreading tree: a short stout trunk that forks into limbs, and a wide round crown."""
    plant = Plant(seed, bark, leaves, light=light)
    plant.floor = floor
    rand = plant.rand
    crown = Vector((0.0, 0.0, fork + (height - fork) * 0.35))
    heights = [-0.5, -0.15, 0.2, 0.6, 1.1] + [1.1 + (fork - 1.1) * (index + 1) / 3 for index in range(3)]
    points, radii = plant.trunk(radius, heights, 0.03)
    top = points[-1]
    levels = [
        {'steps': 7, 'sides': 8, 'wander': 0.1, 'lift': 0.07, 'children': 6, 'first': 0.25, 'angle': (38.0, 64.0),
         'ratio': 0.52, 'thin': 0.5, 'tip': 0.3},
        {'steps': 5, 'sides': 6, 'wander': 0.14, 'lift': 0.04, 'children': 5, 'first': 0.2, 'angle': (35.0, 68.0),
         'ratio': 0.52, 'thin': 0.4, 'tip': 0.3, 'leaves': 4, 'size': card, 'start': 0.4, 'droop': droop},
        {'steps': 2, 'sides': 3, 'wander': 0.2, 'lift': 0.02, 'tip': 0.3, 'leaves': 9, 'size': card, 'start': 0.1, 'droop': droop},
    ]
    if far:
        levels = [{'steps': 4, 'sides': 5, 'wander': 0.1, 'lift': 0.07, 'tip': 0.3, 'leaves': 7, 'size': card * 2.3,
                   'start': 0.3, 'droop': droop}]
        low_limbs = 0
        limbs += 3
    span = (height - fork) * 1.05 * reach
    turn = rand.uniform(0.0, 360.0)
    for index in range(limbs):
        lead = index == 0
        rise = rand.uniform(68.0, 80.0) if lead else rand.uniform(30.0, 52.0)
        angle = turn + index * 360.0 / max(1, limbs - 1) + rand.uniform(-20.0, 20.0)
        plant.branch(top - UP * rand.uniform(0.0, 0.35), outward(angle, rise), span * rand.uniform(0.85, 1.1) * (0.9 if lead else 1.0),
                     radii[-1] * rand.uniform(0.56, 0.68), levels, crown)
    for index in range(low_limbs):
        at = plant.level(points, fork * rand.uniform(0.74, 0.9))
        angle = turn + 60.0 + index * 180.0 + rand.uniform(-30.0, 30.0)
        plant.branch(at, outward(angle, rand.uniform(16.0, 30.0)), span * rand.uniform(0.7, 0.85), radii[-1] * 0.45, levels, crown)
    return plant


def conifer(seed, radius, height, crown_from, widest, gap=0.82, card=1.75, far=False, light=False):
    """Grows a tall cedar: a straight bare trunk and, high up, whorls of drooping boughs."""
    plant = Plant(seed, 'TrunkCedar', 'LeavesCedar', light=light)
    rand = plant.rand
    steps = 6 if far else 12
    heights = [-0.5, -0.1, 0.3, 0.8, 1.5] + [1.5 + (height - 1.5) * (index + 1) / steps for index in range(steps)]
    points, radii = plant.trunk(radius, heights, 0.012, 0.6, 6, 0.1)
    if not far:
        for _ in range(7):
            at = plant.level(points, rand.uniform(3.0, crown_from - 1.0))
            stub = plant.path(at, outward(rand.uniform(0.0, 360.0), rand.uniform(-10.0, 25.0)), rand.uniform(0.4, 1.1), 2, 0.15)
            plant.limb(stub, [0.05, 0.035, 0.02], 5)
    level = crown_from
    turn = rand.uniform(0.0, 360.0)
    while level < height - 0.6:
        share = (level - crown_from) / (height - crown_from)
        length = widest * (1.0 - share) ** 0.75 + 0.5
        at = plant.level(points, level)
        count = 5 if far else rand.randint(4, 5)
        for index in range(count):
            angle = turn + index * 360.0 / count + rand.uniform(-18.0, 18.0)
            rise = -12.0 + 55.0 * share + rand.uniform(-8.0, 8.0)
            way = outward(angle, rise)
            reach = length * rand.uniform(0.8, 1.15)
            bough = plant.path(at, way, reach, 4, 0.06, -0.05 + 0.1 * share)
            center = Vector((points[-1].x, points[-1].y, level - 2.0))
            if far:
                plant.card(at + way * 0.2, way + Vector((0.0, 0.0, -0.45)), reach * 1.35, rand.choice((0.0, 90.0)) + rand.uniform(-30.0, 30.0),
                           center, 1.0)
                continue
            plant.limb(bough, [0.03 + 0.012 * reach * (1.0 - step / 4.0) for step in range(5)], 5)
            cards = max(2, int(reach / 0.55))
            for step in range(cards):
                spot, heading = plant.spot(bough, 0.2 + 0.8 * (step + rand.uniform(0.2, 0.8)) / cards)
                side = 1.0 if step % 2 == 0 else -1.0
                lay = (heading + across(heading) * side * rand.uniform(0.5, 1.1) + Vector((0.0, 0.0, -rand.uniform(0.25, 0.7)))).normalized()
                plant.card(spot, lay, card * rand.uniform(0.8, 1.15) * (1.0 - 0.3 * share), rand.uniform(-30.0, 30.0) + 90.0, center, 0.8)
            plant.card(bough[-1], (bough[-1] - bough[-2]) + Vector((0.0, 0.0, -0.3)), card * (1.0 - 0.3 * share),
                       rand.uniform(60.0, 120.0), center, 0.8)
        turn += 47.0
        level += (gap * (1.7 if far else 1.0)) * rand.uniform(0.85, 1.15) * (1.0 - 0.35 * share)
    top = points[-1]
    for index in range(3 if far else 5):
        plant.card(top - UP * 0.4, outward(index * 72.0, 62.0), card * 0.8, rand.uniform(0.0, 360.0), top - UP * 2.0, 0.8)
    return plant


def bamboo(seed, culms, height, far=False, light=False):
    """Grows a clump of bamboo: jointed culms that arch outward, with sprays of narrow leaves high up."""
    plant = Plant(seed, 'BambooCulm', 'LeavesBamboo', light=light)
    rand = plant.rand
    for index in range(culms):
        angle = index * 360.0 / culms + rand.uniform(-25.0, 25.0)
        away = rand.uniform(0.08, 0.42)
        foot = Vector((math.cos(math.radians(angle)) * away, math.sin(math.radians(angle)) * away, -0.3))
        tall = height * rand.uniform(0.72, 1.08)
        radius = rand.uniform(0.036, 0.055) * (tall / height) ** 0.5
        lean = outward(angle + rand.uniform(-40.0, 40.0), 0.0) * rand.uniform(0.01, 0.045)
        joints = [0.0]
        while joints[-1] < tall:
            joints.append(joints[-1] + (rand.uniform(0.3, 0.4) if joints[-1] < 3.6 and not far else rand.uniform(0.9, 1.3)))
        points, radii = [], []
        for joint in joints:
            share = joint / tall
            bow = lean * (joint * joint) * 0.14
            spot = foot + Vector((bow.x, bow.y, joint - 0.9 * bow.length * share))
            thin = radius * (1.0 - 0.8 * share ** 1.5)
            if joint < 3.6 and not far and 0.0 < joint:
                points += [spot - UP * 0.012, spot, spot + UP * 0.012]
                radii += [thin, thin * 1.13, thin]
            else:
                points.append(spot)
                radii.append(thin)
        thin_wood, plant.light = plant.light, False
        plant.limb(points if not thin_wood else points[::3] + [points[-1]], radii if not thin_wood else radii[::3] + [radii[-1]],
                   5 if far or thin_wood else 7)
        plant.light = thin_wood
        center = Vector((0.0, 0.0, height * 0.55))
        for joint_index, joint in enumerate(joints):
            if joint < max(4.2, tall * 0.42) or joint > tall:
                continue
            share = joint / tall
            bow = lean * (joint * joint) * 0.14
            spot = foot + Vector((bow.x, bow.y, joint - 0.9 * bow.length * share))
            for twig in range(1 if far else 2):
                way = outward(angle + joint_index * 137.5 + twig * 180.0 + rand.uniform(-30.0, 30.0), rand.uniform(5.0, 35.0))
                reach = rand.uniform(0.7, 1.3) * (1.0 - 0.4 * share)
                stem = plant.path(spot, way, reach, 2, 0.1, -0.12)
                if not far:
                    plant.limb(stem, [0.008, 0.006, 0.004], 3)
                plant.card(stem[1], (stem[2] - stem[1]) + Vector((0.0, 0.0, -0.35)), rand.uniform(0.95, 1.35) * (1.6 if far else 1.0),
                           rand.uniform(0.0, 360.0), center)
                if not far:
                    plant.card(stem[2], way + Vector((0.0, 0.0, -0.6)), rand.uniform(0.9, 1.2), rand.uniform(0.0, 360.0), center)
    return plant


def tuft(seed, cards, width, height):
    """Builds a tuft of grass: crossed cards, lit like the ground they stand on."""
    plant = Plant(seed, None, 'Grass')
    rand = plant.rand
    for index in range(cards):
        angle = math.radians(index * 180.0 / cards + rand.uniform(-12.0, 12.0))
        side = Vector((math.cos(angle), math.sin(angle), 0.0))
        middle = Vector((rand.uniform(-0.06, 0.06), rand.uniform(-0.06, 0.06), -0.02))
        lean = Vector((-side.y, side.x, 0.0)) * rand.uniform(-0.1, 0.1)
        half = side * (width * rand.uniform(0.85, 1.1) / 2.0)
        tall = UP * height * rand.uniform(0.8, 1.15) + lean
        left = rand.choice((0.0, 0.5))
        verts = [plant.bm.verts.new(point) for point in (middle - half, middle + half, middle + half + tall, middle - half + tall)]
        face = plant.bm.faces.new(verts)
        face.material_index = 0
        for loop, uv in zip(face.loops, ((left, 0.0), (left + 0.5, 0.0), (left + 0.5, 1.0), (left, 1.0))):
            loop[plant.uv].uv = uv
        for vert in verts:
            plant.crowns[vert] = (vert.co - UP * 10.0, UP)
    return plant.finish_cards('Grass')


def grown(name, grow, **options):
    """Returns the builders of a plant and of its light twin for the distance."""
    return {name: lambda: grow(**options).finish(name), name + 'Low': lambda: grow(light=True, **options).finish(name + 'Low')}


MODELS = {
    **grown('Oak1', broadleaf, seed=101, bark='TrunkOak', leaves='LeavesOak', radius=0.45, fork=4.3, height=12.5, limbs=4,
            card=1.2, floor=3.9),
    **grown('Oak2', broadleaf, seed=102, bark='TrunkOak', leaves='LeavesOak', radius=0.45, fork=4.8, height=13.5, limbs=5,
            card=1.25, floor=3.9, reach=0.95),
    'OakFar': lambda: broadleaf(103, 'TrunkOak', 'LeavesOak', 0.45, 4.5, 12.5, 4, 1.6, 3.0, far=True).finish('OakFar'),
    **grown('Cherry1', broadleaf, seed=201, bark='TrunkCherry', leaves='Blossom', radius=0.4, fork=2.7, height=8.2, limbs=4,
            card=1.0, floor=3.5, reach=1.1, low_limbs=1),
    **grown('Cherry2', broadleaf, seed=202, bark='TrunkCherry', leaves='Blossom', radius=0.4, fork=2.9, height=8.6, limbs=5,
            card=1.0, floor=3.5, reach=1.05, low_limbs=1),
    **grown('Maple1', broadleaf, seed=203, bark='TrunkCherry', leaves='LeavesMaple', radius=0.4, fork=2.8, height=8.4, limbs=4,
            card=1.0, floor=3.5, reach=1.1, low_limbs=1, droop=0.12),
    **grown('Cedar1', conifer, seed=301, radius=0.6, height=23.0, crown_from=9.0, widest=4.2),
    **grown('Cedar2', conifer, seed=302, radius=0.6, height=27.0, crown_from=11.5, widest=4.6),
    'CedarFar': lambda: conifer(303, 0.6, 24.0, 7.0, 4.4, far=True).finish('CedarFar'),
    **grown('Bamboo1', bamboo, seed=401, culms=8, height=10.5),
    **grown('Bamboo2', bamboo, seed=402, culms=6, height=9.0),
    'BambooFar': lambda: bamboo(403, 5, 10.0, far=True).finish('BambooFar'),
    'Grass1': lambda: tuft(501, 3, 0.62, 0.5),
    'Grass2': lambda: tuft(502, 4, 0.8, 0.66),
}


def main():
    wanted = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for name, grow in MODELS.items():
        if wanted and name not in wanted:
            continue
        kit.reset()
        result = grow()
        result.name = name
        result.data.name = name
        size = result.dimensions
        print('%s: %.1f x %.1f x %.1f m' % (name, size.x, size.y, size.z))
        kit.export([result], 'Assets/Models/Nature/%s.glb' % name)
        tall = size.z > 3.0
        if not name.endswith('Low'):
            kit.render('Nature/' + name, [result], views=((30.0, 8.0), (120.0, 30.0)) if tall else ((30.0, 20.0),),
                       size=(720, 720) if tall else (640, 420), samples=32)


main()
