# Supports Scripts/MakeAssets.cs and is not run directly. Builds the village pieces of the west
# group: the two timber-framed cottages (thatched and shingled), the well, the broken cart and
# the wattle fence.
import math

import bmesh
from mathutils import Matrix, Vector

import kit
import west_parts as parts

OAK = 'WoodWeathered'
UP = Vector((0.0, 0.0, 1.0))


class Wall:
    """One outer wall plane of a house. Points are placed by the distance along it and the
    height; the wall runs counter clockwise around the house so that its normal looks outward."""

    def __init__(self, origin, along, index=0):
        self.origin = Vector((origin[0], origin[1], 0.0))
        self.along = Vector((along[0], along[1], 0.0)).normalized()
        self.normal = Vector((self.along.y, -self.along.x, 0.0))
        self.index = index

    def spot(self, u, height, inset=0.0):
        """A point at u along the wall and a height, inset behind the wall plane."""
        point = self.origin + self.along * u - self.normal * inset
        return (point.x, point.y, height)

    def seed(self, start, end):
        """A repeatable seed for a member from its place."""
        return self.index * 1000 + int(abs(start[0] * 131.0 + start[1] * 17.0 + end[0] * 71.0 + end[1] * 29.0))

    def member(self, start, end, width=0.2, depth=0.12, proud=0.0, bow=0.006, segments=2, mat=OAK, chamfer=0.012):
        """A timber on the wall from (u, height) to (u, height): width across its face, its face
        proud of the wall plane (or set back when negative)."""
        inset = depth / 2.0 - proud
        a, b = self.spot(start[0], start[1], inset), self.spot(end[0], end[1], inset)
        seed = self.seed(start, end)
        if abs(start[0] - end[0]) < 1e-4:
            roll = 0.0 if abs(self.normal.y) > 0.5 else 90.0
            return parts.timber(a, b, width, depth, mat, segments, bow, seed, chamfer, roll)
        return parts.timber(a, b, depth, width, mat, segments, bow, seed, chamfer)

    def peg(self, u, height, proud=0.0):
        """The end of an oak peg in a joint."""
        return parts.spike(self.spot(u, height, -proud), self.normal, 0.013, 0.014, OAK, sides=5, flat=0.8)

    def shifted(self, out):
        """The same wall moved outward, for things that stand in front of it."""
        moved = Wall((self.origin.x + self.normal.x * out, self.origin.y + self.normal.y * out),
                     (self.along.x, self.along.y), self.index)
        return moved

    def plate(self, u, height, size, proud, mat='IronRusty', turn=0.0):
        """A small flat fitting (a hinge strap) on the wall: size is (along, up, thickness)."""
        matrix = Matrix((self.along, Vector((0.0, 0.0, 1.0)), -self.normal)).transposed().to_4x4()
        matrix.translation = Vector(self.spot(u, height, -proud - size[2] / 2.0 + 0.001))
        matrix = matrix @ Matrix.Rotation(math.radians(turn), 4, 'Z')
        return kit.box((size[0], size[1], size[2]), mat=mat, bevel=0.0, matrix=matrix)


def turn_about(objects, pivot, axis, angle):
    """Turns objects about an axis through a pivot point."""
    matrix = (Matrix.Translation(Vector(pivot)) @ Matrix.Rotation(math.radians(angle), 4, Vector(axis))
              @ Matrix.Translation(-Vector(pivot)))
    for obj in objects:
        kit.apply_modifiers(obj)
        obj.data.transform(matrix)
    return objects


def shutter_window(wall, u, low, width, height, seed, crooked=0.0):
    """A small unglazed window with its frame and two plank shutters on strap hinges."""
    source = parts.rng(seed)
    made = []
    half = width / 2.0
    for start, end in (((u - half - 0.035, low - 0.07), (u - half - 0.035, low + height + 0.07)),
                       ((u + half + 0.035, low - 0.07), (u + half + 0.035, low + height + 0.07)),
                       ((u - half - 0.1, low - 0.035), (u + half + 0.1, low - 0.035)),
                       ((u - half - 0.07, low + height + 0.035), (u + half + 0.07, low + height + 0.035))):
        made.append(wall.member(start, end, 0.07, 0.11, proud=0.022, bow=0.002, segments=1, chamfer=0.008))
    for side in (-1, 1):
        leaf = []
        boards = 3
        span = half - 0.006
        for index in range(boards):
            at = u + side * (0.004 + (index + 0.5) * span / boards)
            drop = source.uniform(0.0, 0.015)
            leaf.append(parts.board(wall.spot(at, low + 0.004 + drop, 0.006),
                                    wall.spot(at, low + height - 0.004, 0.006),
                                    span / boards - 0.004, 0.024, OAK, roll=0.0 if abs(wall.normal.y) > 0.5 else 90.0,
                                    seed=seed + index + side * 5, segments=1))
        for share in (0.2, 0.8):
            start = (u + side * 0.02, low + height * share)
            end = (u + side * (half - 0.02), low + height * share)
            leaf.append(wall.member(start, end, 0.055, 0.02, proud=0.026, bow=0.0, segments=1, chamfer=0.004))
            leaf.append(wall.plate(u + side * (half - 0.05), low + height * share, (0.16, 0.028, 0.006), 0.027))
        if crooked and side == 1:
            turn_about(leaf, wall.spot(u + half, low + height, 0.0), wall.normal, crooked)
        made += leaf
    return made


def plank_door(wall, u, low, high, width, seed, mat=OAK, boards=5):
    """A plank door in a wall: upright boards with worn feet, two iron strap hinges with their
    nails and an iron ring."""
    source = parts.rng(seed)
    made = []
    span = width / boards
    roll = 0.0 if abs(wall.normal.y) > 0.5 else 90.0
    for index in range(boards):
        at = u - width / 2.0 + (index + 0.5) * span
        foot = low + source.uniform(0.0, 0.05)
        made.append(parts.board(wall.spot(at, foot, 0.035 + source.uniform(-0.003, 0.003)),
                                wall.spot(at, high, 0.035),
                                span - 0.006, 0.045, mat, roll=roll, seed=seed + index, segments=2, bow=0.004))
    for height in (low + 0.38, high - 0.42):
        made.append(wall.plate(u - 0.08, height, (width - 0.2, 0.06, 0.008), -0.012))
        made.append(wall.plate(u + width / 2.0 - 0.14, height, (0.12, 0.1, 0.007), -0.0125, turn=45.0))
        for step in range(4):
            at = u - width / 2.0 + 0.1 + step * (width - 0.3) / 3.0
            made.append(parts.spike(wall.spot(at, height, 0.0045), wall.normal, 0.013, 0.008, 'IronRusty'))
    ring_at = Vector(wall.spot(u + width / 2.0 - 0.16, (low + high) / 2.0 - 0.02, 0.012))
    made.append(wall.plate(u + width / 2.0 - 0.16, (low + high) / 2.0 + 0.04, (0.07, 0.07, 0.008), -0.012, turn=45.0))
    circle = [ring_at + wall.along * (0.055 * math.sin(math.radians(turn))) + wall.normal * 0.016
              + Vector((0.0, 0.0, -0.055 * math.cos(math.radians(turn)) + 0.0)) for turn in range(0, 360, 45)]
    made.append(kit.pipe(circle, 0.007, 'IronRusty', segments=6, closed=True))
    return made


def thatch_section(y, ridge, half, slope, thickness, eave_shift, bumps):
    """One cross section of a thatched roof as a closed loop of points: the top surface from the
    ridge down to the right eave, the cut eave, the underside back over to the left and up."""
    run = half + 0.5 + eave_shift[0]
    drop = thickness / math.cos(math.atan(slope))
    right = []
    for index, share in enumerate((0.0, 0.2, 0.42, 0.64, 0.84, 0.95)):
        x = run * share
        right.append(Vector((x, y, ridge - x * slope + bumps[index])))
    eave_top = ridge - run * slope
    right.append(Vector((run, y, eave_top + 0.03 + eave_shift[1])))
    right.append(Vector((run + 0.035, y, eave_top - 0.09 + eave_shift[1])))
    right.append(Vector((run - 0.07, y, eave_top - drop + 0.06 + eave_shift[1])))
    right.append(Vector((half + 0.02, y, ridge - (half + 0.02) * slope - drop)))
    return right


def thatch_roof(half, start, end, ridge, slope, thickness, seed, sag=0.14, step=0.4):
    """A thatched gable roof along Y: a thick coat with a sagging ridge and uneven eaves, a rounded
    ridge roll on top and hazel liggers that pin it down."""
    count = int(round((end - start) / step))
    sections, tops = [], []
    for index in range(count + 1):
        y = start + (end - start) * index / count
        t = index / count
        top = ridge - sag * math.sin(math.pi * t) ** 2 + parts.wave((0.0, y, 0.0), 0.5, seed) * 0.035
        tops.append((y, top))
        halves = []
        for side in (1.0, -1.0):
            eave_shift = (parts.wave((side * 5.0, y, 1.0), 0.6, seed + 1) * 0.06
                          + parts.wave((side * 5.0, y, 2.0), 0.2, seed + 6) * 0.05,
                          parts.wave((side * 5.0, y, 4.0), 0.5, seed + 2) * 0.05
                          + parts.wave((side * 5.0, y, 6.0), 0.18, seed + 7) * 0.06)
            bumps = [parts.wave((side * (2.0 + place), y, 7.0), 0.8, seed + 3) * (0.035 if place else 0.0)
                     for place in range(6)]
            halves.append(thatch_section(y, top, half, slope, thickness, eave_shift, bumps))
        right, left = halves
        under = Vector((0.0, y, top - thickness / math.cos(math.atan(slope))))
        sections.append(right + [under] + [Vector((-point.x, point.y, point.z)) for point in reversed(left[1:])])
    made = [parts.loft(sections, 'Thatch', closed=True, caps=True, along_v=False, smooth=65.0)]
    roll = []
    for index, (y, top) in enumerate(tops):
        y += -0.035 if index == 0 else 0.035 if index == count else 0.0
        points = []
        for x, lift in ((0.7, -0.06), (0.69, 0.13), (0.5, 0.15), (0.3, 0.19), (0.12, 0.24), (0.0, 0.27)):
            points.append(Vector((x, y, top - x * slope + lift + parts.wave((x, y, 9.0), 0.9, seed + 5) * 0.015)))
        loop = points + [Vector((-point.x, point.y, point.z)) for point in reversed(points[:-1])]
        loop += [Vector((-0.35, y, top - 0.35 * slope - 0.06)), Vector((0.0, y, top - 0.06)),
                 Vector((0.35, y, top - 0.35 * slope - 0.06))]
        roll.append(loop)
    made.append(parts.loft(roll, 'Thatch', closed=True, caps=True, along_v=False, smooth=65.0))
    for side in (-1.0, 1.0):
        for x, lift in ((0.22, 0.24), (0.55, 0.175)):
            line = [(side * x, y, top - x * slope + lift) for y, top in tops[::2]]
            made.append(parts.rod(line, 0.016))
    return made


def stone_chimney(seed, face=4.0, top=8.35):
    """A chimney of dressed stone against the back gable: a wide breast with sloped shoulders and
    a stack that rises past the ridge, its top course loose."""
    source = parts.rng(seed)
    outline = [(-0.75, -3.0), (0.75, -3.0), (0.76, 2.55), (0.47, 3.25), (0.455, top - 0.3), (-0.445, top - 0.3),
               (-0.46, 3.25), (-0.74, 2.55)]
    made = [parts.outline_solid(outline, face - 0.28, face + 0.3, 'StoneBlocks', bevel=0.02, seed=seed)]
    made.append(parts.stone((1.04, 0.72, 0.13), (0.0, face + 0.01, top - 0.3), mat='StoneBlocks', chamfer=0.02,
                            jitter=0.008, seed=seed + 1, foot=True))
    for index, (x, y) in enumerate(((-0.27, -0.13), (0.2, -0.14), (0.3, 0.14), (-0.2, 0.15))):
        if index == 2:
            continue
        made.append(parts.stone((0.42 + source.uniform(-0.04, 0.04), 0.27, 0.17 + source.uniform(-0.02, 0.02)),
                                (x, face + 0.01 + y, top - 0.175), (0.0, 0.0, source.uniform(-3.0, 3.0)),
                                'StoneBlocks',
                                0.02, 0.012, seed + 5 + index, foot=True))
    made.append(parts.rock((0.3, 0.22, 0.13), (0.32, face + 0.12, top - 0.12), (5.0, 8.0, 30.0), 'StoneBlocks',
                           seed + 20))
    return made


def base_course(path, height, seed, reach=0.045, depth=-3.0, closed=False):
    """A plinth wall of field stones under a timber frame, with its skirt."""
    profile = [(reach, depth), (reach + 0.012, height * 0.45), (reach, height - 0.07), (reach - 0.03, height),
               (-0.07, height)]
    return parts.sweep(profile, path, 'CastleWall', closed=closed, wobble=(0.018, 0.9, seed), caps=not closed)


def path_between(points, step=1.0):
    """A path through corner points with extra points along the straight runs."""
    path = []
    for start, end in zip(points, points[1:]):
        count = max(int(round((Vector(end) - Vector(start)).length / step)), 1)
        path += [(start[0] + (end[0] - start[0]) * index / count, start[1] + (end[1] - start[1]) * index / count)
                 for index in range(count)]
    return path + [points[-1]]


def cottage_a():
    """CottageA: a thatched, timber-framed cottage on a field stone base, 6 x 8 m, the door in the
    -Y gable, a stone chimney on the +Y gable."""
    made = []
    half_x, half_y, eaves, base = 3.0, 4.0, 4.0, 0.8
    slope = 0.986
    ridge = 7.46
    under = lambda x: eaves + 0.02 + (half_x - abs(x)) * slope
    core = [(-half_x + 0.03, base - 0.05), (half_x - 0.03, base - 0.05), (half_x - 0.03, eaves - 0.02),
            (0.0, under(0.0) - 0.08), (-half_x + 0.03, eaves - 0.02)]
    made.append(parts.outline_solid(core, -half_y + 0.03, half_y - 0.03, 'Plaster'))
    door_half = 0.5
    corners = [(door_half + 0.1, -half_y), (half_x, -half_y), (half_x, half_y), (-half_x, half_y), (-half_x, -half_y),
               (-door_half - 0.1, -half_y)]
    made.append(base_course(path_between(corners), base, 3))
    made.append(parts.stone((2.0 * door_half + 0.5, 0.5, 3.13), (0.0, -half_y + 0.1, -3.0), mat='StoneBlocks',
                            chamfer=0.025, jitter=0.01, seed=5, foot=True))
    source = parts.rng(9)
    for index, (x, y) in enumerate(((half_x, -half_y), (half_x, half_y), (-half_x, half_y), (-half_x, -half_y))):
        for level in range(2):
            made.append(parts.rock((source.uniform(0.4, 0.6), source.uniform(0.4, 0.55), source.uniform(0.26, 0.36)),
                                   (x - math.copysign(0.12, x), y - math.copysign(0.12, y), 0.17 + level * 0.36),
                                   (0.0, 0.0, source.uniform(-12.0, 12.0)), 'CastleWall', 20 + index * 2 + level,
                                   pull=0.18))
    front = Wall((-half_x, -half_y), (1.0, 0.0), 1)
    right = Wall((half_x, -half_y), (0.0, 1.0), 2)
    back = Wall((half_x, half_y), (-1.0, 0.0), 3)
    left = Wall((-half_x, half_y), (0.0, -1.0), 4)
    for x in (-1.0, 1.0):
        for y in (-1.0, 1.0):
            made.append(parts.timber((x * (half_x - 0.1), y * (half_y - 0.1), base),
                                     (x * (half_x - 0.1), y * (half_y - 0.1), eaves),
                                     0.2, 0.2, OAK, 3, 0.008, int(x * 3 + y * 7 + 50), 0.014))
    width = 2.0 * half_x
    for wall, gable in ((front, True), (back, True), (right, False), (left, False)):
        length = width if gable else 2.0 * half_y
        is_front = wall is front
        if gable:
            gap = (width / 2.0 - door_half - 0.22, width / 2.0 + door_half + 0.22) if is_front else (2.26, 3.74)
            studs = [1.3, 4.7]
            for u in studs:
                made.append(wall.member((u, base + 0.2), (u, eaves - 0.2)))
                made += [wall.peg(u - 0.05, 2.39), wall.peg(u + 0.05, 2.39)]
            if is_front:
                for u in (gap[0] + 0.1, gap[1] - 0.1):
                    made.append(wall.member((u, 0.1), (u, eaves - 0.2)))
                made.append(wall.member((gap[0] + 0.2, 2.2), (gap[1] - 0.2, 2.2), 0.18, proud=-0.004))
                made += [wall.peg(gap[0] + 0.1, 2.2), wall.peg(gap[1] - 0.1, 2.2)]
                made.append(wall.member((gap[0] + 0.2, 3.1), (gap[1] - 0.2, 3.1), 0.16, proud=-0.004))
            for start, end in ((0.2, gap[0]), (gap[1], length - 0.2)):
                made.append(wall.member((start, base + 0.1), (end, base + 0.1), proud=-0.004, segments=3))
            made.append(wall.member((0.2, eaves - 0.1), (length - 0.2, eaves - 0.1), proud=-0.004, segments=4))
            spans = [(0.2, studs[0] - 0.1), (studs[0] + 0.1, gap[0]), (gap[1], studs[1] - 0.1),
                     (studs[1] + 0.1, length - 0.2)]
            for start, end in spans:
                made.append(wall.member((start, 2.39), (end, 2.39), 0.18, proud=-0.004))
            for start, end in (((0.24, 2.22), (1.16, 1.06)), ((length - 0.24, 2.22), (length - 1.16, 1.06))):
                made.append(wall.member(start, end, 0.17, proud=-0.008, bow=0.03, segments=3))
                made += [wall.peg(start[0], start[1] - 0.02, -0.008), wall.peg(end[0], end[1] + 0.02, -0.008)]
            apex = under(0.0) - 0.14
            for side in (-1.0, 1.0):
                made.append(wall.member((width / 2.0 + side * (half_x - 0.12), eaves + 0.0), (width / 2.0, apex), 0.2,
                                        proud=-0.004, segments=3))
            collar = 5.5
            reach = (half_x - 0.12) - (collar - eaves) / slope
            made.append(wall.member((width / 2.0 - reach, collar), (width / 2.0 + reach, collar), 0.18, proud=-0.008))
            posts = (0.5,) if is_front else (1.05,)
            for offset in posts:
                for side in (-1.0, 1.0):
                    u = width / 2.0 + side * offset
                    made.append(wall.member((u, eaves), (u, collar - 0.09), 0.16, proud=-0.006))
                    made.append(wall.peg(u, collar, -0.008))
            made.append(wall.member((width / 2.0, collar + 0.09), (width / 2.0, apex - 0.1), 0.16, proud=-0.006))
        else:
            posts = [2.0, 4.0, 6.0]
            for u in posts:
                made.append(wall.member((u, base + 0.2), (u, eaves - 0.2)))
                made += [wall.peg(u - 0.05, 2.39), wall.peg(u + 0.05, 2.39), wall.peg(u, eaves - 0.1, -0.004)]
            made.append(wall.member((0.2, base + 0.1), (length - 0.2, base + 0.1), proud=-0.004, segments=5,
                                    bow=0.01))
            made.append(wall.member((-0.36, eaves - 0.1), (length + 0.36, eaves - 0.1), proud=-0.004, segments=5,
                                    bow=0.012))
            edges = [0.2] + posts + [length - 0.2]
            for index in range(len(edges) - 1):
                start = edges[index] + (0.1 if index else 0.0)
                end = edges[index + 1] - (0.1 if index + 2 < len(edges) else 0.0)
                made.append(wall.member((start, 2.39), (end, 2.39), 0.18, proud=-0.004))
            for start, end in (((0.24, 2.22), (1.3, 1.06)), ((length - 0.24, 2.22), (length - 1.3, 1.06)),
                               ((2.1, 3.72), (2.75, 2.56)), ((5.9, 3.72), (5.25, 2.56))):
                made.append(wall.member(start, end, 0.16, proud=-0.008, bow=0.03, segments=3))
                made += [wall.peg(start[0], start[1] - 0.03, -0.008), wall.peg(end[0], end[1] + 0.03, -0.008)]
    made += shutter_window(right, 3.3, 2.72, 0.66, 0.72, 61)
    made += shutter_window(left, 4.9, 2.72, 0.66, 0.72, 62, crooked=-5.0)
    made += shutter_window(front, width / 2.0, 4.42, 0.6, 0.66, 63)
    made += plank_door(front, width / 2.0, 0.15, 2.1, 2.0 * door_half + 0.04, 70)
    made += thatch_roof(half_x, -half_y - 0.42, half_y + 0.42, ridge, slope, 0.35, 11)
    for wall in (right, left):
        for index in range(13):
            u = 0.25 + index * 0.625
            foot = Vector(wall.spot(u, eaves + 0.04, 0.05))
            tip = foot + wall.normal * 0.4 + Vector((0.0, 0.0, -0.4 * slope))
            made.append(parts.timber(foot, tip, 0.09, 0.11, OAK, 1, 0.0, 300 + index + wall.index * 20, 0.008))
    for wall in (front, back):
        for u, height in ((width / 2.0, under(0.0) - 0.2), (width / 2.0 - 1.55, under(1.55) - 0.17),
                          (width / 2.0 + 1.55, under(1.55) - 0.17)):
            if wall is back and abs(u - width / 2.0) < 0.5:
                continue
            made.append(parts.timber(wall.spot(u, height, 0.1), wall.spot(u, height, -0.38), 0.13, 0.15, OAK, 1, 0.0,
                                     400 + int(u * 10), 0.01))
        for side in (-1.0, 1.0):
            low = (width / 2.0 + side * (half_x + 0.46), under(half_x + 0.46) - 0.07)
            high = (width / 2.0 + side * 0.02, under(0.0) + 0.1)
            if wall is back:
                high = (width / 2.0 + side * 0.44, under(0.44) - 0.07 + 0.1)
            board = parts.board(wall.spot(low[0], low[1], -0.4), wall.spot(high[0], high[1], -0.4), 0.035, 0.24, OAK,
                                seed=500 + int(side) + wall.index * 3, segments=3, bow=0.012)
            made.append(board)
    made += stone_chimney(81, half_y)
    return parts.assemble(made, 'CottageA')


RIDGE_B = 7.2
EAVE_B = 3.45
SLOPE_B = math.sqrt(0.5)
RUN_B = EAVE_B / SLOPE_B


def slope_point(x, v, side, lift=0.0):
    """A point of the shingle roof of the second cottage: x along the ridge, v up the slope from
    the eave on the -Y (side -1) or +Y (side 1) slope, lift above the top of the shingles. The
    roof sags toward the middle of the ridge."""
    y = side * (EAVE_B - v * SLOPE_B) + side * lift * SLOPE_B
    z = RIDGE_B - EAVE_B + v * SLOPE_B + lift * SLOPE_B
    z -= 0.08 * math.sin(math.pi * (x + 3.35) / 6.7) ** 2 * min(max(v / RUN_B, 0.0), 1.0) ** 1.5
    return (x, y, z)


def hole(x, v, side, seed=31):
    """Whether a spot of the shingle roof has fallen in."""
    ragged = 1.0 + 0.3 * parts.wave((x * 1.7, v * 1.7, side * 3.0), 1.0, seed)
    if side < 0:
        return ((x - 1.75) / 1.15) ** 2 + ((v - 3.55) / 2.05) ** 2 < ragged
    return ((x - 1.65) / 0.75) ** 2 + ((v - 4.75) / 0.95) ** 2 < ragged


def shingle_sheet(place, columns, rows, keep, thickness, seed, ragged=0.04, bump=0.012):
    """A sheet of shingles as one skin with a top, an underside and edges: place(u, v, lift)
    gives its points, keep(u, v) says which cells remain. The edges along missing cells and
    around the sheet are ragged. U runs along the courses and V up the slope."""
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    kept = {(i, j): keep((columns[i] + columns[i + 1]) / 2.0, (rows[j] + rows[j + 1]) / 2.0)
            for i in range(len(columns) - 1) for j in range(len(rows) - 1)}
    cache = {}

    def spot(i, j):
        around = [kept.get((i + di, j + dj), False) for di in (-1, 0) for dj in (-1, 0)]
        source = parts.rng(seed + i * 131 + j * 17)
        u, v = columns[i], rows[j]
        if not all(around):
            u += source.uniform(-ragged, ragged)
            v += source.uniform(-ragged, ragged)
        return u, v, parts.wave((u * 1.3, v * 1.3, 0.0), 1.0, seed) * bump

    def vert(i, j, under):
        key = (i, j, under)
        if key not in cache:
            u, v, lift = spot(i, j)
            cache[key] = (bm.verts.new(place(u, v, lift - (thickness if under else 0.0))), (u, v))
        return cache[key]

    def face(corners):
        made = bm.faces.new([item[0] for item in corners])
        for loop, item in zip(made.loops, corners):
            loop[layer].uv = item[1]

    for (i, j), there in kept.items():
        if not there:
            continue
        ring = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
        face([vert(a, b, False) for a, b in ring])
        face([vert(a, b, True) for a, b in reversed(ring)])
        for index, (di, dj) in enumerate(((0, -1), (1, 0), (0, 1), (-1, 0))):
            if kept.get((i + di, j + dj), False):
                continue
            a, b = ring[index], ring[(index + 1) % 4]
            top_a, top_b, low_a, low_b = vert(*a, False), vert(*b, False), vert(*a, True), vert(*b, True)
            face([(top_b[0], top_b[1]), (top_a[0], top_a[1]), (low_a[0], (top_a[1][0], top_a[1][1] - thickness)),
                  (low_b[0], (top_b[1][0], top_b[1][1] - thickness))])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit.to_object(bm, 'Shingles', 'RoofShingles', 35.0)


def cottage_b():
    """CottageB: a cottage with a stone ground storey, a close-studded upper storey and a shingle
    roof that has partly fallen in, 6 x 6 m, the door with its lean-to porch on the -Y side."""
    made = []
    half, eaves, storey = 3.0, 4.0, 1.9
    source = parts.rng(17)
    made.append(kit.box((2.0 * half - 0.06, 2.0 * half - 0.06, eaves - 0.34), (0.0, 0.0, 0.3), mat='Plaster',
                        bevel=0.0,
                        foot=True))
    made.append(kit.box((2.0 * half - 0.3, 2.0 * half - 0.3, 0.05), (0.0, 0.0, eaves - 0.045), mat='WeatheredPlanks',
                        bevel=0.0, foot=True))
    door_u, door_half = 2.0, 0.5
    door_x = -half + door_u
    corners = [(door_x + door_half + 0.08, -half), (half, -half), (half, half), (-half, half), (-half, -half),
               (door_x - door_half - 0.08, -half)]
    profile = [(0.07, -3.0), (0.075, 0.3), (0.05, storey - 0.08), (0.02, storey), (-0.08, storey)]
    made.append(parts.sweep(profile, path_between(corners), 'CastleWall', wobble=(0.02, 0.8, 6)))
    made.append(parts.stone((2.0 * door_half + 0.5, 0.5, 3.12), (door_x, -half + 0.12, -3.0), mat='CastleWall',
                            chamfer=0.03, jitter=0.012, seed=5, foot=True, shift=False))
    for index, (x, y) in enumerate(((half, -half), (half, half), (-half, half), (-half, -half))):
        for level in range(5):
            long_x = (level + index) % 2 == 0
            size = (source.uniform(0.5, 0.62) if long_x else source.uniform(0.3, 0.38),
                    source.uniform(0.3, 0.38) if long_x else source.uniform(0.5, 0.62), source.uniform(0.3, 0.36))
            made.append(parts.rock(size, (x - math.copysign(size[0] / 2.0 - 0.1, x),
                                          y - math.copysign(size[1] / 2.0 - 0.1, y),
                                          0.18 + level * 0.36), (0.0, 0.0, source.uniform(-4.0, 4.0)), 'CastleWall',
                                   40 + index * 5 + level, pull=0.14, extra=2))
    walls = [Wall((-half, -half), (1.0, 0.0), 1), Wall((half, -half), (0.0, 1.0), 2),
             Wall((half, half), (-1.0, 0.0), 3),
             Wall((-half, half), (0.0, -1.0), 4)]
    front, right, back, left = walls
    width = 2.0 * half
    for x in (-1.0, 1.0):
        for y in (-1.0, 1.0):
            made.append(parts.timber((x * (half - 0.1), y * (half - 0.1), storey),
                                     (x * (half - 0.1), y * (half - 0.1), eaves),
                                     0.2, 0.2, OAK, 2, 0.008, int(x * 3 + y * 7 + 50), 0.014))
    windows = {1: 4.34, 3: 1.9, 2: 3.0}
    for wall in walls:
        eave_side = wall in (front, back)
        made.append(wall.member((0.2, storey + 0.1), (width - 0.2, storey + 0.1), proud=0.004, segments=4, bow=0.01))
        reach = 0.38 if eave_side else 0.0
        made.append(wall.member((0.2 - reach - (0.2 if eave_side else 0.0), eaves - 0.1),
                                (width - 0.2 + reach + (0.2 if eave_side else 0.0), eaves - 0.1), proud=0.004,
                                segments=4,
                                bow=0.012))
        window = windows.get(wall.index)
        for index in range(8):
            u = 0.82 + index * 0.623
            if window is not None and abs(u - window) < 0.32:
                continue
            made.append(wall.member((u, storey + 0.2), (u, eaves - 0.2), 0.15, bow=0.008))
            made.append(wall.peg(u, storey + 0.1, 0.004))
        if window is not None:
            made.append(wall.member((window - 0.46, 2.62), (window + 0.46, 2.62), 0.13, proud=-0.004, segments=1))
            made.append(wall.member((window - 0.46, 3.38), (window + 0.46, 3.38), 0.13, proud=-0.004, segments=1))
            made += shutter_window(wall, window, 2.72, 0.6, 0.56, 80 + wall.index,
                                   crooked=6.0 if wall is back else 0.0)
        for start, end in (((0.26, 3.25), (1.2, 2.2)), ((width - 0.26, 3.25), (width - 1.2, 2.2))):
            made.append(wall.member(start, end, 0.14, proud=-0.014, bow=0.025, segments=3))
    for u in (door_u - door_half - 0.09, door_u + door_half + 0.09):
        made.append(front.member((u, 0.08), (u, storey), 0.17, 0.14, proud=0.03, bow=0.004))
    made += plank_door(front, door_u, 0.14, storey, 2.0 * door_half + 0.03, 90, mat='WeatheredPlanks')
    low_window = front.shifted(0.065)
    made += shutter_window(low_window, 4.5, 0.95, 0.56, 0.6, 95)
    made.append(low_window.member((4.02, 1.71), (4.98, 1.71), 0.16, 0.16, proud=0.02, segments=1))
    for wall, sign in ((right, 1.0), (left, -1.0)):
        outline = [(-half + 0.02, eaves - 0.02), (half - 0.02, eaves - 0.02), (0.0, RIDGE_B - 0.27)]
        low, high = sorted((sign * (half - 0.14), sign * (half - 0.015)))
        made.append(parts.outline_solid(outline, low, high, 'WeatheredPlanks', axis='x'))
        made.append(wall.member((half - 1.52, 5.42), (half + 1.52, 5.42), 0.12, 0.05, proud=0.03, segments=2,
                                bow=0.01))
        for index in range(7):
            u = half + (index - 3) * 0.78 + source.uniform(-0.05, 0.05)
            top = RIDGE_B - 0.36 - abs(u - half) - source.uniform(0.0, 0.12)
            made.append(parts.board(wall.spot(u, eaves + 0.02, -0.004), wall.spot(u, top, -0.004), 0.19, 0.022,
                                    'WeatheredPlanks', roll=90.0, seed=120 + index + wall.index * 9, segments=2,
                                    bow=0.006))
    hatch = right.shifted(0.012)
    made += plank_door(hatch, half, 4.25, 5.2, 0.66, 130, mat='WeatheredPlanks', boards=3)
    columns = parts.spread(-3.36, 3.36, 0.3)
    rows = parts.spread(0.0, RUN_B - 0.02, 0.28)
    for side in (-1.0, 1.0):
        made.append(shingle_sheet(lambda u, v, lift, side=side: slope_point(u, v, side, lift), columns, rows,
                                  lambda u, v, side=side: not hole(u, v, side), 0.05, 21 + int(side)))
        for index in range(12):
            x = -3.3 + index * 0.6
            open_here = 0.5 < x < 3.1
            if open_here:
                top = RUN_B - 0.08
                if side < 0 and index in (8,):
                    top = 2.1
                made.append(parts.timber(slope_point(x, 0.1, side, -0.15), slope_point(x, top, side, -0.15), 0.1,
                                         0.13,
                                         OAK, 4, 0.012, 600 + index + int(side) * 20, 0.01))
                if top < 3.0:
                    made += splinter_end(slope_point(x, top, side, -0.15), slope_point(x, top + 0.3, side, -0.13),
                                         0.1,
                                         650 + index)
            else:
                made.append(parts.timber(slope_point(x, 0.1, side, -0.15), slope_point(x, 0.95, side, -0.15), 0.1,
                                         0.13,
                                         OAK, 1, 0.0, 600 + index + int(side) * 20, 0.01))
        for row in range(4, 17):
            v = 0.3 + row * 0.27
            start, end = 0.42, 3.2
            broken = hole((start + end) / 2.0, v, side) and source.random() < 0.72
            if not any(hole(x, v, side) for x in (0.8, 1.4, 2.0, 2.6)) and side < 0:
                continue
            if side > 0 and v < 2.6:
                continue
            if broken:
                stub = source.uniform(0.25, 0.75)
                pieces = [(start, start + stub + (0.6 if source.random() < 0.5 else 0.0))]
                if source.random() < 0.6:
                    pieces.append((end - source.uniform(0.25, 0.8), end))
            else:
                pieces = [(start, end)]
            for first, last in pieces:
                droop = 0.0 if not broken else source.uniform(0.0, 0.05)
                made.append(parts.timber(slope_point(first, v, side, -0.068),
                                         slope_point(last, v - droop, side, -0.068 - droop),
                                         0.03, 0.055, OAK, 2, 0.006, 700 + row * 3 + int(side), 0.005))
    made.append(parts.timber((-3.38, 0.0, RIDGE_B - 0.2), (3.38, 0.0, RIDGE_B - 0.2), 0.14, 0.18, OAK, 6, 0.01, 77,
                             0.012,
                             sag=0.075))
    for start, end in ((-3.42, 0.62), (2.98, 3.42)):
        for side in (-1.0, 1.0):
            a = Vector(slope_point(start, RUN_B - 0.1, side, 0.024))
            b = Vector(slope_point(end, RUN_B - 0.1, side, 0.024))
            made.append(parts.board(a, b, 0.02, 0.2, OAK, roll=-side * 45.0, seed=140 + int(side) + int(start),
                                    segments=4))
    for sign in (-1.0, 1.0):
        for side in (-1.0, 1.0):
            a = Vector(slope_point(sign * 3.33, 0.02, side, -0.1))
            b = Vector(slope_point(sign * 3.33, RUN_B + 0.02, side, -0.1))
            made.append(parts.board(a, b, 0.03, 0.2, OAK, seed=150 + int(sign) * 2 + int(side), segments=3, bow=0.01))
    porch_x0, porch_x1 = door_x - 0.95, door_x + 0.95
    porch = lambda u, v, lift: (u, -half - 0.6 + v * 0.88, 2.42 + v * 0.47 + lift)
    made.append(shingle_sheet(porch, parts.spread(porch_x0 - 0.04, porch_x1 + 0.04, 0.28),
                              parts.spread(0.0, 0.68, 0.23),
                              lambda u, v: True, 0.04, 41, ragged=0.03, bump=0.006))
    made.append(parts.timber((porch_x0, -half - 0.06, 2.66), (porch_x1, -half - 0.06, 2.66), 0.1, 0.12, OAK, 2, 0.004,
                             160))
    made.append(parts.timber((porch_x0, -half - 0.53, 2.37), (porch_x1, -half - 0.53, 2.37), 0.09, 0.1, OAK, 2, 0.006,
                             161))
    for index in range(4):
        x = porch_x0 + 0.08 + index * (porch_x1 - porch_x0 - 0.16) / 3.0
        made.append(parts.timber((x, -half - 0.02, 2.71), (x, -half - 0.58, 2.41), 0.06, 0.07, OAK, 1, 0.0,
                                 162 + index, 0.006))
    for x in (porch_x0 + 0.05, porch_x1 - 0.05):
        made.append(parts.timber((x, -half - 0.09, 1.78), (x, -half - 0.5, 2.33), 0.08, 0.09, OAK, 2, 0.012,
                                 170 + int(x * 3), 0.008))
        made.append(parts.timber((x, -half - 0.085, 1.66), (x, -half - 0.085, 2.62), 0.09, 0.07, OAK, 1, 0.0,
                                 175 + int(x * 3),
                                 0.008))
    for index in range(9):
        x, v = source.uniform(0.5, 3.0), source.uniform(1.2, 4.6)
        if hole(x, v, -1.0):
            at = (x, source.uniform(-2.3, 0.6), eaves + 0.03)
            made.append(kit.box((0.13, 0.34, 0.014), at, (source.uniform(-6.0, 6.0), source.uniform(-6.0, 6.0),
                                                           source.uniform(0.0, 180.0)), 'RoofShingles', bevel=0.0))
    return parts.assemble(made, 'CottageB')


def splinter_end(at, toward, width, seed, count=3):
    """The torn end of a snapped rafter: a few long splinters."""
    source = parts.rng(seed)
    direction = (Vector(toward) - Vector(at)).normalized()
    made = []
    for index in range(count):
        side = Vector((source.uniform(-1.0, 1.0), source.uniform(-1.0, 1.0), source.uniform(-1.0, 1.0)))
        side -= direction * side.dot(direction)
        start = Vector(at) + side * width * 0.3 - direction * 0.04
        end = start + direction * source.uniform(0.1, 0.26)
        made.append(parts.timber(start, end, width * source.uniform(0.25, 0.4), width * source.uniform(0.25, 0.4),
                                 OAK,
                                 1,
                                 0.0, seed + index, 0.004, source.uniform(0.0, 90.0), taper=0.15))
    return made


def well():
    """Well: a round well with a stone wall 0.9 m in radius and 0.9 m high under coping stones,
    an oak frame on it with a windlass, its crank, rope and bucket, and a small shingle roof
    that reaches 2.8 m. The wall goes down to -1.5 m."""
    source = parts.rng(21)
    outer, inner, top, wrap = 0.9, 0.6, 0.78, 6.0 / (2.0 * math.pi)
    profile = [(outer + 0.03, -1.5), (outer + 0.03, -0.06), (outer, 0.02), (outer, 0.4), (outer, top), (inner, top),
               (inner, -0.4), (inner, -1.4), (0.0, -1.4)]
    wall = kit.roughen(kit.lathe(profile, 24, 'StoneBlocks', smooth=40.0), 0.012, 2.0, 5)
    parts.cut(wall, [parts.arc_block(outer - 0.06, outer + 0.1, start, start + wide, low, low + 0.19, 'StoneBlocks',
                                     2,
                                     0.0)
                     for start, wide, low in ((38.0, 26.0, 0.2), (150.0, 20.0, 0.48), (243.0, 30.0, 0.08),
                                              (300.0, 22.0, 0.52))])
    made = [parts.ring_uv_object(wall, wrap)]
    for index in range(12):
        if index == 4:
            continue
        start, lift = index * 30.0 + 0.7, source.uniform(-0.006, 0.006)
        coping = parts.arc_block(inner - 0.03, outer + 0.035, start, start + 28.6, top - 0.01 + lift, 0.9 + lift,
                                 'StoneBlocks', 2, 0.014, 60 + index, reference=wrap)
        made.append(kit.transform(coping, (-0.05, -0.02, -0.02), (4.0, -3.0, 2.0)) if index == 9 else coping)
    for side in (-1, 1):
        x = side * 0.75
        made.append(parts.timber((x, 0.0, 0.6), (x + side * 0.012, 0.01, 2.02), 0.13, 0.13, OAK, 3, 0.01, 70 + side,
                                 0.014))
        made.append(parts.timber((x, 0.0, 1.62), (side * 0.4, 0.0, 1.97), 0.07, 0.08, OAK, 1, 0.0, 72 + side, 0.01))
        made.append(parts.timber((x, -0.66, 2.1), (x, 0.66, 2.1), 0.1, 0.09, OAK, 1, 0.0, 74 + side, 0.012))
        made.append(parts.timber((x, 0.0, 2.14), (x, 0.0, 2.66), 0.08, 0.08, OAK, 1, 0.0, 76 + side, 0.01))
    made.append(parts.timber((-0.98, 0.0, 2.0), (0.98, 0.0, 2.0), 0.12, 0.12, OAK, 2, 0.006, 78, 0.014, sag=0.01))
    made.append(parts.timber((-1.0, 0.0, 2.68), (1.0, 0.0, 2.68), 0.07, 0.1, OAK, 2, 0.004, 79, 0.01, sag=0.012))
    run = math.hypot(0.8, 0.75)
    pitch = math.degrees(math.atan2(0.75, 0.8))

    def slope(u, v, lift, mirror):
        """A point of the roof: u along the ridge, v up the slope from the eave, lift above the
        shingles, on the -Y slope (mirror 1) or the +Y slope (mirror -1)."""
        return Vector((u, mirror * (-0.8 + (0.8 * v - 0.75 * lift) / run), 2.05 + (0.75 * v + 0.8 * lift) / run))

    def gone(u, v, mirror):
        """Whether the shingles have come off a spot of the roof."""
        ragged = 1.0 + 0.3 * parts.wave((u * 2.3, v * 2.3, mirror), 1.0, 9)
        if mirror > 0:
            return ((u - 0.78) / 0.4) ** 2 + ((v - 0.1) / 0.5) ** 2 < ragged
        return ((u + 0.45) / 0.3) ** 2 + ((v - 0.78) / 0.26) ** 2 < ragged

    for mirror in (1, -1):
        for x in (-0.75, 0.0, 0.75):
            made.append(parts.timber(slope(x, 0.05, -0.09, mirror), slope(x, run - 0.05, -0.09, mirror), 0.06, 0.08,
                                     OAK,
                                     1, 0.0, 80 + int(x * 4) + mirror, 0.008))
        for v in (0.1, 0.37, 0.64, 0.91):
            made.append(parts.board(slope(-1.02, v, -0.04, mirror), slope(1.02, v, -0.04, mirror), 0.05, 0.02, OAK,
                                    mirror * pitch, 90 + int(v * 10) + mirror))
        made.append(shingle_sheet(lambda u, v, lift, mirror=mirror: slope(u, v, lift, mirror),
                                  parts.spread(-1.05, 1.05, 0.21), parts.spread(0.0, run + 0.02, 0.22),
                                  lambda u, v, mirror=mirror: not gone(u, v, mirror), 0.03, 95 + mirror))
        made.append(parts.board(slope(-1.08, run - 0.07, 0.022, mirror), slope(1.08, run - 0.07, 0.022, mirror), 0.16,
                                0.02, OAK, mirror * pitch, 98 + mirror, 2, sag=0.01))
    made.append(kit.tube((-0.72, 0.0, 1.45), (0.72, 0.0, 1.45), 0.06, OAK, segments=10, bevel=0.006))
    made.append(kit.tube((-0.2, 0.0, 1.45), (0.22, 0.0, 1.45), 0.082, 'Rope', segments=10, bevel=0.012))
    made.append(parts.rod([(0.8, 0.0, 1.45), (0.86, 0.0, 1.45), (0.874, -0.012, 1.425), (0.878, -0.068, 1.295),
                           (0.892, -0.078, 1.272), (0.99, -0.078, 1.27)], 0.014, 'IronRusty', sides=5))
    made.append(kit.tube((0.9, -0.078, 1.27), (0.995, -0.078, 1.27), 0.021, OAK, segments=6, bevel=0.004))
    bucket = Vector((0.75 * math.cos(math.radians(252.0)), 0.75 * math.sin(math.radians(252.0)), 0.9))
    made.append(kit.lathe([(0.0, 0.0), (0.112, 0.0), (0.14, 0.26), (0.124, 0.26), (0.102, 0.03), (0.0, 0.03)], 12,
                          OAK,
                          bucket, smooth=40.0))
    for height in (0.05, 0.2):
        made.append(parts.torus(0.117 + 0.028 * height / 0.26, 0.006, 'IronRusty', 12, 4, bucket + UP * height,
                                squash=0.5))
    made.append(parts.rod([bucket + Vector((x, 0.0, z)) for x,
                           z in ((-0.136, 0.24), (-0.13, 0.32), (-0.07, 0.385), (0.0, 0.4), (0.07, 0.385),
                                 (0.13, 0.32), (0.136, 0.24))],
                          0.008, 'IronRusty', sides=4))
    tie, start = bucket + UP * 0.4, Vector((0.03, -0.075, 1.43))
    made.append(parts.rod([start + (tie - start) * share - UP * 0.88 * share * (1.0 - share)
                           for share in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0)], 0.012, 'Rope', sides=5, smooth=60.0))
    made.append(parts.ball(0.022, tie, 'Rope', 6, 4))
    return parts.assemble(made, 'Well')


def wheel(matrix, seed, gap=None):
    """A cart wheel 0.9 m across around the Z of a matrix: a hub, eight spokes, a rim of felloes
    and an iron tyre. With gap, (start, end) in degrees, the felloes there are gone and every
    second spoke in it has snapped."""
    source = parts.rng(seed)
    made = [kit.lathe([(0.04, -0.1), (0.07, -0.092), (0.092, -0.03), (0.092, 0.03), (0.07, 0.092), (0.04, 0.1)], 10,
                      OAK,
                      smooth=40.0)]
    low, high = (gap[1], gap[0] + 360.0) if gap else (0.0, 360.0)
    count = int(round((high - low) / 18.0))
    rim, tyre = [], []
    for index in range(count + 1 if gap else count):
        out = Vector((math.cos(math.radians(low + (high - low) * index / count)),
                      math.sin(math.radians(low + (high - low) * index / count)), 0.0))
        rim.append([out * 0.385 - UP * 0.027, out * 0.44 - UP * 0.03, out * 0.44 + UP * 0.03,
                    out * 0.385 + UP * 0.027])
    for index in range(20):
        out = Vector((math.cos(math.radians(index * 18.0)), math.sin(math.radians(index * 18.0)), 0.0))
        tyre.append([out * 0.434 - UP * 0.033, out * 0.452 - UP * 0.033, out * 0.452 + UP * 0.033,
                     out * 0.434 + UP * 0.033])
    made.append(parts.loft(rim, OAK, caps=gap is not None, ring=gap is None, smooth=50.0))
    made.append(parts.loft(tyre, 'IronRusty', caps=False, ring=True, smooth=50.0))
    for index in range(8):
        turn = index * 45.0 + 12.0
        out = Vector((math.cos(math.radians(turn)), math.sin(math.radians(turn)), 0.0))
        loose = gap is not None and gap[0] < turn < gap[1]
        reach = source.uniform(0.2, 0.28) if loose and index % 2 == 0 else 0.392
        made.append(parts.timber(out * 0.08, out * reach, 0.045, 0.04, OAK, 1, 0.0, seed + index, 0.008, wane=0.001,
                                 taper=0.82))
        if reach < 0.3:
            made += splinter_end(out * reach, out * (reach + 1.0), 0.045, seed + index, 2)
    for part in made:
        part.data.transform(matrix)
    return made


def cart():
    """Cart: a two-wheeled hand cart that has lost a wheel. It has dropped onto the bare end of
    its axle (-Y) and onto a handle (-X), and the wheel, itself broken, leans against its tail
    (+X). About 2.4 x 1.3 x 1.2 m, the origin under the middle of all of it."""
    source = parts.rng(41)
    body = [parts.timber((0.0, -0.46, 0.0), (0.0, 0.46, 0.0), 0.09, 0.09, OAK, 1, 0.0, 1, 0.01),
            kit.tube((0.0, -0.44, 0.0), (0.0, -0.66, 0.0), 0.04, OAK, segments=8, top=0.03, bevel=0.004),
            kit.tube((0.0, 0.44, 0.0), (0.0, 0.65, 0.0), 0.038, OAK, segments=8, top=0.032, bevel=0.004),
            parts.rod([(0.0, 0.625, -0.06), (0.0, 0.625, 0.065)], 0.008, 'IronRusty', sides=4)]
    for side in (-1, 1):
        y = side * 0.32
        body.append(parts.stone((0.12, 0.09, 0.07), (0.0, y, 0.075), mat=OAK, chamfer=0.008, seed=3 + side))
        body.append(parts.timber((0.66, y, 0.145), (-0.6, y, 0.145), 0.075, 0.07, OAK, 2, 0.004, 5 + side, 0.01))
        body.append(parts.timber((-0.6, y, 0.145), (-1.5, y * 0.92, 0.165), 0.075, 0.07, OAK, 2, 0.008, 7 + side,
                                 0.01,
                                 taper=0.62))
        for x in (-0.56, 0.05, 0.62):
            body.append(parts.timber((x, side * 0.375, 0.1),
                                     (x + source.uniform(-0.012, 0.012), side * (0.375 + source.uniform(0.0, 0.02)),
                                      0.72),
                                     0.045, 0.04, OAK, 1, 0.0, source.randrange(1000), 0.006))
        for height in (0.36, 0.58):
            snapped = side < 0 and height > 0.5
            end = 0.02 if snapped else 0.68
            body.append(parts.board((-0.62, side * 0.405, height + source.uniform(-0.01, 0.01)),
                                    (end, side * 0.405, height + source.uniform(-0.015, 0.015)), 0.085, 0.02,
                                    'WeatheredPlanks', 90.0, source.randrange(1000)))
            if snapped:
                body += splinter_end((end, side * 0.405, height), (1.0, side * 0.405, height), 0.08, 33, 2)
    for x in (-0.56, 0.05, 0.62):
        body.append(parts.timber((x, -0.3, 0.145), (x, 0.3, 0.145), 0.06, 0.06, OAK, 1, 0.0, 9 + int(x * 10), 0.008))
    for index in range(5):
        y = (index - 2) * 0.15
        end = 0.14 if index == 1 else -0.58 + source.uniform(-0.02, 0.02)
        body.append(parts.board((0.64 + source.uniform(-0.02, 0.02), y, 0.191), (end, y, 0.191), 0.14, 0.022,
                                'WeatheredPlanks', seed=20 + index))
        if index == 1:
            body += splinter_end((end, y, 0.191), (end - 1.0, y, 0.191), 0.1, 30, 3)
    for height in (0.3, 0.46, 0.63):
        body.append(parts.board((-0.593, -0.4, height + source.uniform(-0.008, 0.008)),
                                (-0.593, 0.4, height + source.uniform(-0.008, 0.008)), 0.13, 0.02, 'WeatheredPlanks',
                                90.0,
                                source.randrange(1000)))
    pose = (Matrix.Translation((0.0, 0.0, 0.254)) @ Matrix.Rotation(math.radians(20.0), 4, 'X')
            @ Matrix.Rotation(math.radians(-11.8), 4, 'Y'))
    for part in body:
        part.data.transform(pose)
    lean, yaw = math.radians(14.0), math.radians(7.0)
    axis = Vector((-math.cos(lean) * math.cos(yaw), -math.cos(lean) * math.sin(yaw), -math.sin(lean)))
    hub = Vector((0.775 - 0.452 * math.sin(lean), -0.12, 0.452 * math.cos(lean)))
    made = body + wheel(pose @ parts.aim((0.0, 0.5, 0.0), (0.0, 1.0, 0.0)), 51)
    made += wheel(parts.aim(hub, axis), 52, gap=(-10.0, 80.0))
    model = parts.assemble(made, 'Cart')
    low, high = parts.bounds(model)
    return kit.transform(model, (-(low.x + high.x) / 2.0, -(low.y + high.y) / 2.0, -low.z - 0.01))


def fence():
    """Fence: a wattle fence 3 m long and 1.1 m tall: eight leaning stakes driven a meter into the
    ground and withies woven between them, broken away at the top of two bays."""
    source = parts.rng(33)
    count, rows = 8, 21
    stakes = []
    for index in range(count):
        x = -1.43 + 2.86 * index / (count - 1) + (source.uniform(-0.03, 0.03) if 0 < index < count - 1 else 0.0)
        stakes.append((x, source.uniform(-0.035, 0.035), source.uniform(-0.06, 0.06), source.uniform(1.0, 1.1)))

    def spot(index, z):
        """Where a stake is at a height: it leans from where it enters the ground."""
        x, lean_x, lean_y, top = stakes[index]
        return Vector((x + lean_x * z / top, lean_y * z / top, z))

    made = []
    for index in range(count):
        bend = Vector((source.uniform(-0.01, 0.01), source.uniform(-0.01, 0.01), 0.0))
        made.append(parts.rod([spot(index, -1.0), spot(index, 0.0), spot(index, 0.55) + bend,
                               spot(index, stakes[index][3])],
                              0.036 if index in (0, count - 1) else 0.028, OAK, sides=6, taper=0.78, smooth=50.0))
    for row in range(rows):
        level = 0.07 + row * 0.042
        runs = [(0, count - 1)]
        if row == rows - 1:
            runs = [(0, 3)]
        elif row >= rows - 5:
            runs = [(0, 4), (6, count - 1)]
        for first, last in runs:
            radius = source.uniform(0.014, 0.019)
            points = []
            for index in range(first, last + 1):
                side = 1.0 if (index + row) % 2 == 0 else -1.0
                sag = (0.025 * math.sin(math.pi * (stakes[index][0] + 1.5) / 3.0) * row / rows
                       + parts.wave((stakes[index][0], row * 0.37, 0.0), 1.0, 7) * 0.018)
                points.append(spot(index, level - sag) + Vector((0.0, side * (0.026 + radius), 0.0)))
            for end, inner, torn in ((0, 1, first > 0), (-1, -2, last < count - 1)):
                reach = source.uniform(0.08, 0.2) if torn else source.uniform(0.03, 0.055)
                tip = points[end] + (points[end] - points[inner]).normalized() * reach
                points.insert(0 if end == 0 else len(points), tip)
            if source.random() < 0.5:
                points.reverse()
            made.append(parts.rod(points, radius, 'WoodDark', sides=5, taper=0.65, smooth=100.0))
    return parts.assemble(made, 'Fence')
