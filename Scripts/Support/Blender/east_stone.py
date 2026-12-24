# Supports Scripts/MakeAssets.cs and is not run directly. Builds the stonework of the shrine: the
# kasuga stone lantern, the podium of the shrine with its stair, and the low garden terrace.
import math

import bmesh
from mathutils import Vector, noise

import east_common as common
import kit

SIXTH = math.pi / 3.0


def petals(count, depth, rings):
    """Returns a bulge function for common.turned that swells the given rings into lotus petals."""
    def bulge(angle, ring):
        wave = abs(math.cos(angle * count / 2.0)) ** 0.45
        return 1.0 + depth * rings.get(ring, 0.0) * (wave - 0.6), 0.0
    return bulge


def window_panel(bm, center, across, width, height, hole, depth):
    """Adds one wall of a fire box to a bmesh: a flat panel around a window opening (a list of
    (a, b) points around the middle of the panel) with the reveal of the opening behind it."""
    center, across = Vector(center), Vector(across).normalized()
    inward = across.cross(common.UP)
    if inward.dot(center) > 0.0:
        inward = -inward
    count = len(hole)
    rim = []
    for index, (a, b) in enumerate(hole):
        if count == 4:
            rim.append((math.copysign(width / 2.0, a), math.copysign(height / 2.0, b)))
        elif index % 3 == 1:
            rim.append((math.copysign(width / 2.0, a), math.copysign(height / 2.0, b)))
        else:
            scale = min(width / 2.0 / max(abs(a), 1e-6), height / 2.0 / max(abs(b), 1e-6))
            rim.append((a * scale, b * scale))

    def point(a, b, back=0.0):
        return bm.verts.new(center + across * a + common.UP * b + inward * back)

    outer = [point(a, b) for a, b in rim]
    inner = [point(a, b) for a, b in hole]
    deep = [point(a, b, depth) for a, b in hole]
    for index in range(count):
        following = (index + 1) % count
        bm.faces.new((outer[index], outer[following], inner[following], inner[index]))
        bm.faces.new((inner[index], inner[following], deep[following], deep[index]))


def lantern_fire_box(low, high, radius):
    """Returns the hexagonal fire box: six walls with square and round windows, corner posts and
    the glowing panes set back inside."""
    apothem = radius * math.cos(SIXTH / 2.0)
    height = high - low
    bm = bmesh.new()
    square = [(-0.058, -0.068), (0.058, -0.068), (0.058, 0.068), (-0.058, 0.068)]
    disc = [(0.056 * math.cos(math.radians(15.0 + 30.0 * index)), 0.056 * math.sin(math.radians(15.0 + 30.0 * index)))
            for index in range(12)]
    for face in range(6):
        angle = SIXTH * (face + 0.5)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        across = Vector((-math.sin(angle), math.cos(angle), 0.0))
        window_panel(bm, out * apothem + common.UP * (low + height / 2.0), across, radius, height,
                     square if face % 2 == 0 else disc, 0.034)
    walls = common.sheet(bm, 'CarvedStone', 'FireBox', smooth=35.0)
    parts = [walls]
    for corner in range(6):
        angle = SIXTH * corner
        parts.append(common.block((0.05, 0.05, height + 0.02), ((radius + 0.004) * math.cos(angle),
                                                                (radius + 0.004) * math.sin(angle), low - 0.01),
                                  (0.0, 0.0, math.degrees(angle) + 45.0), 'CarvedStone', 0.007, foot=True))
    panes = kit.lathe([(radius - 0.04, low), (radius - 0.04, high)], 6, 'LanternGlow', cap=False, name='Panes')
    return parts + [panes]


def lantern_roof(low, eave=0.405, neck=0.085, rise=0.2, mat='CarvedStone'):
    """Returns a hexagonal lantern roof: concave slopes, a thick eave whose corners turn up, ribs
    down the hips that end in scrolls."""
    stations = [1.0, 0.8, 0.58, 0.38, 0.0]

    def top_height(station):
        return low + 0.075 + rise * (1.0 - station) ** 1.7

    def reach(station):
        return neck + (eave - neck) * station

    profile = [(0.19, low), (0.3, low + 0.012), (eave, low + 0.028)]
    profile += [(reach(station), top_height(station)) for station in stations]
    profile.append((neck - 0.025, top_height(0.0)))

    def corner(angle, ring):
        turn = abs(math.cos(angle * 3.0))
        if ring < 2 or ring > 6:
            return 1.0, 0.0
        station = 1.0 if ring == 2 else stations[ring - 3]
        straight = math.cos(SIXTH / 2.0) / math.cos(SIXTH / 2.0 * turn)
        return straight * (1.0 - 0.03 * (1.0 - turn) * station), 0.05 * turn ** 2 * station ** 2

    roof = common.turned(profile, 12, mat, bulge=corner, cap=True, smooth=28.0, name='Roof')
    parts = [roof]
    for index in range(6):
        angle = SIXTH * index
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        across = Vector((-math.sin(angle), math.cos(angle), 0.0))
        rings = []
        for station in (0.02, 0.38, 0.58, 0.8, 0.96):
            base = out * reach(station) + common.UP * (top_height(station) + 0.05 * station ** 2 - 0.004)
            width = 0.02 + 0.012 * station
            rings.append([base - across * width, base + across * width, base + common.UP * (0.022 + 0.01 * station)])
        parts.append(common.loft(rings, mat, 'Rib', ends=0.0, smooth=30.0, weighted=False))
        curl = []
        inner = []
        for step in range(9):
            turn = math.radians(-70.0 + 250.0 * step / 8.0)
            size = 0.056 - 0.032 * step / 8.0
            thick = 0.021 - 0.009 * step / 8.0
            mid = Vector((size * math.cos(turn), size * math.sin(turn)))
            away = Vector((math.cos(turn), math.sin(turn)))
            curl.append(mid + away * thick)
            inner.append(mid - away * thick)
        outline = [(point.x, point.y) for point in curl + inner[::-1]]
        matrix = kit.place(out * (eave - 0.02) + common.UP * (top_height(1.0) + 0.095), (0.0, 0.0, math.degrees(angle)))
        parts.append(common.slab(outline, 0.06, mat=mat, chamfer=0.0, matrix=matrix, name='Scroll'))
    return parts


def build_stone_lantern():
    """The kasuga stone lantern: base stone, lotus pedestal, ringed post, platform, fire box with
    glowing panes, upturned roof and jewel, all a little out of true."""
    kit.reset()
    base = common.turned([(0.4, -1.0), (0.4, 0.12), (0.34, 0.12), (0.34, 0.165), (0.3, 0.165)], 6, 'CarvedStone',
                         chamfer=0.012, cap=False, name='Base')
    common.lumpy(base, 0.008, 4.0, seed=2, cuts=1)
    common.chip(base, (0.36, 0.1, 0.1), (0.8, 0.3, 0.55))
    common.chip(base, (-0.25, -0.3, 0.11), (-0.5, -0.7, 0.6))
    lotus = common.turned([(0.3, 0.15), (0.33, 0.185), (0.32, 0.225), (0.25, 0.27), (0.17, 0.295), (0.1, 0.3)],
                          48, 'CarvedStone', bulge=petals(12, 0.2, {0: 0.3, 1: 1.0, 2: 1.0, 3: 0.6, 4: 0.15}),
                          cap=False, name='Lotus')
    post = kit.lathe([(0.132, 0.24), (0.132, 0.325), (0.112, 0.34), (0.104, 0.42), (0.1, 0.565), (0.124, 0.578),
                      (0.128, 0.6), (0.124, 0.622), (0.1, 0.635), (0.1, 0.78), (0.106, 0.87), (0.128, 0.885),
                      (0.13, 0.925)], 18, 'CarvedStone', cap=False, name='Post')
    cup = common.turned([(0.12, 0.915), (0.2, 0.945), (0.29, 0.985), (0.335, 1.02), (0.33, 1.035)], 48,
                        'CarvedStone', bulge=petals(12, 0.18, {1: 0.5, 2: 1.0, 3: 1.0, 4: 0.3}), name='Cup')
    platform = common.turned([(0.3, 1.02), (0.37, 1.03), (0.37, 1.075), (0.25, 1.075), (0.25, 1.095), (0.2, 1.095)],
                             6, 'CarvedStone', chamfer=0.008, name='Platform')
    common.lumpy(platform, 0.005, 5.0, seed=4, cuts=1)
    common.chip(platform, (0.167, -0.29, 1.05), (0.45, -0.8, 0.3))
    box = lantern_fire_box(1.078, 1.34, 0.215)
    roof = lantern_roof(1.33)
    common.lumpy(roof[0], 0.006, 5.0, seed=6, cuts=1)
    common.chip(roof[0], (-0.2, 0.31, 1.4), (-0.45, 0.8, -0.25))
    jewel = kit.lathe([(0.07, 1.585), (0.1, 1.6), (0.1, 1.622), (0.062, 1.632), (0.05, 1.645), (0.074, 1.668),
                       (0.08, 1.69), (0.066, 1.715), (0.034, 1.738), (0.0, 1.752)], 12, 'CarvedStone', cap=False,
                      name='Jewel')
    upper = [post, cup, platform] + box + roof + [jewel]
    for part in (lotus, post, cup, jewel):
        common.lumpy(part, 0.004, 9.0, seed=8)
    for part in upper:
        kit.transform(part, (0.004, -0.003, 0.0), (0.9, -0.7, 0.0))
    for part in roof + [jewel]:
        kit.transform(part, (0.006, 0.004, 0.0), (0.0, 0.0, 2.5))
    parts = [base, lotus] + upper
    return common.finish('StoneLantern', parts, views=((25.0, 8.0), (205.0, 22.0)),
                         closeups=(('head', box + roof + [jewel], ((40.0, 4.0), (10.0, -12.0))),
                                   ('foot', [lotus, post], ((30.0, 14.0),))),
                         size=(640, 800), notes=['lamp centre at (0.00, 0.00, 1.21)'])


PODIUM_HALF = 7.0
PODIUM_TOP = 1.3
WALL_TOP = 1.08
BATTER = 0.055
RISERS = 6
RISE = PODIUM_TOP / RISERS
GOING = 2.8 / RISERS


def wall_face(height):
    """Returns how far the battered wall of the podium stands from its middle at a height."""
    return PODIUM_HALF - 0.06 + (WALL_TOP - height) * BATTER


def split(start, end, low, high, random):
    """Returns the joints that cut a length into stones between low and high long."""
    joints = [start]
    while end - joints[-1] > high + low:
        joints.append(joints[-1] + random.uniform(low, high))
    if end - joints[-1] > high:
        joints.append((joints[-1] + end) / 2.0 + random.uniform(-0.1, 0.1))
    return joints + [end]


def knock_corner(stone, corner, along, across, deep):
    """Breaks a corner off a stone. The three vectors run from the corner along its edges and are as
    long as the break reaches along each of them, so that the damage cannot grow larger than that."""
    corner = Vector(corner)
    first, second, third = (corner + Vector(edge) for edge in (along, across, deep))
    normal = (second - first).cross(third - first)
    if normal.dot(corner - first) < 0.0:
        normal.negate()
    return common.chip(stone, first, normal)


def podium_walls():
    """Returns the battered retaining walls as one band around the podium, uneven above ground and
    plain below it."""
    levels = [-4.0, -0.5, 0.0, 0.27, 0.54, 0.81, WALL_TOP]
    per_side = 34
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    rings = []
    for level, height in enumerate(levels):
        half = wall_face(height)
        ring = []
        for side in range(4):
            start = Vector(corners[side]) * half
            end = Vector(corners[(side + 1) % 4]) * half
            direction = (end - start).normalized()
            out = Vector((direction.y, -direction.x))
            for step in range(per_side):
                flat = start.lerp(end, step / per_side)
                push = out if step > 0 else (Vector(corners[side]) / math.sqrt(2.0))
                bump = 0.0
                if 1 < level < len(levels) - 1:
                    travel = side * 31.7 + step / per_side * 2.0 * half
                    bump = 0.034 * noise.noise(Vector((travel * 0.85, height * 2.1, 4.2)))
                    bump += 0.012 * noise.noise(Vector((travel * 2.6, height * 5.0, 9.7)))
                flat += push * bump
                ring.append(Vector((flat.x, flat.y, height)))
        rings.append(ring)
    return common.loft(rings, 'ShrineStone', 'Walls', caps=False, smooth=45.0, weighted=False)


def podium_quoins(random):
    """Returns the dressed corner stones of the podium, long and short sides in turn."""
    parts = []
    courses = [(-0.3, 0.4), (0.4, 0.76), (0.76, WALL_TOP)]
    for corner, (sign_x, sign_y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        for course, (low, high) in enumerate(courses):
            long_x = (corner + course) % 2 == 0
            length_x = random.uniform(1.0, 1.3) if long_x else random.uniform(0.5, 0.64)
            length_y = random.uniform(0.5, 0.64) if long_x else random.uniform(1.0, 1.3)
            proud = 0.03 + random.uniform(0.0, 0.012)
            foot = wall_face(low) + proud
            bm = bmesh.new()
            verts = []
            for height in (low + 0.004, high - 0.004):
                face = wall_face(height) + proud
                verts.append([bm.verts.new((sign_x * x, sign_y * y, height))
                              for x, y in ((face, face), (foot - length_x, face), (foot - length_x, foot - length_y),
                                           (face, foot - length_y))])
            bm.faces.new(verts[0])
            bm.faces.new(verts[1])
            for index in range(4):
                bm.faces.new((verts[0][index], verts[0][(index + 1) % 4], verts[1][(index + 1) % 4], verts[1][index]))
            stone = common.solid(bm, 'CarvedStone', 0.016, name='Quoin')
            parts.append(common.lumpy(stone, 0.005, 3.0, seed=corner * 3 + course))
    return parts


def podium_coping(random):
    """Returns the projecting coping stones around the top of the podium. Their tops are flat at
    the height of the floor, and some have lost a lower corner. A core behind them closes the
    joints."""
    parts = []
    thick = 0.26
    low = PODIUM_TOP - thick
    for along_y in (True, False):
        reach = PODIUM_HALF if along_y else PODIUM_HALF - 0.5
        side = Vector((0.0, 1.0, 0.0)) if along_y else Vector((1.0, 0.0, 0.0))
        for sign in (-1, 1):
            out = Vector((sign, 0.0, 0.0)) if along_y else Vector((0.0, sign, 0.0))
            joints = split(-reach, reach, 1.15, 1.9, random)
            for start, end in zip(joints, joints[1:]):
                extra = random.uniform(-0.004, 0.008)
                width = 0.5 + extra
                middle = sign * (PODIUM_HALF - 0.25 + extra / 2.0)
                size = (width, end - start - 0.006, thick) if along_y else (end - start - 0.006, width, thick)
                at = (middle, (start + end) / 2.0, PODIUM_TOP - thick / 2.0) if along_y else (
                    (start + end) / 2.0, middle, PODIUM_TOP - thick / 2.0)
                stone = common.block(size, at, mat='CarvedStone', chamfer=0.012, name='Coping')
                if random.random() < 0.3:
                    toward = random.choice((-1.0, 1.0))
                    corner = out * (PODIUM_HALF + extra) + side * (start + 0.003 if toward > 0.0 else end - 0.003)
                    knock_corner(stone, corner + common.UP * low, side * toward * random.uniform(0.2, 0.5),
                                 -out * random.uniform(0.03, 0.05), common.UP * random.uniform(0.08, 0.18))
                parts.append(stone)
            outline = [(PODIUM_HALF - 0.515, low + 0.01), (PODIUM_HALF - 0.09, low + 0.01),
                       (PODIUM_HALF - 0.09, PODIUM_TOP - 0.05), (PODIUM_HALF - 0.015, PODIUM_TOP - 0.05),
                       (PODIUM_HALF - 0.015, PODIUM_TOP - 0.012), (PODIUM_HALF - 0.515, PODIUM_TOP - 0.012)]
            parts.append(common.slab([(x * sign, z) for x, z in outline], 2.0 * reach - 0.03,
                                     rot=(0.0, 0.0, 0.0 if along_y else 90.0), mat='CarvedStone', chamfer=0.0,
                                     name='CopingCore'))
    return parts


def podium_floor(random):
    """Returns the floor of the podium: a band of dressed sill stones on the lines between the
    columns of the hall, and paving inside and outside it. All of it lies flat at the top height."""
    inner, outer, edge = 4.8, 5.2, PODIUM_HALF - 0.5
    paving = bmesh.new()
    bedding = bmesh.new()

    def quad(bm, points, height, turn=0):
        cos, sin = round(math.cos(turn * math.pi / 2.0)), round(math.sin(turn * math.pi / 2.0))
        bm.faces.new([bm.verts.new((x * cos - y * sin, x * sin + y * cos, height)) for x, y in points])

    quad(paving, [(-inner, -inner), (inner, -inner), (inner, inner), (-inner, inner)], PODIUM_TOP)
    for turn in range(4):
        quad(paving, [(-edge, -edge), (edge, -edge), (outer, -outer), (-outer, -outer)], PODIUM_TOP, turn)
        quad(bedding, [(-outer - 0.03, -outer - 0.03), (outer + 0.03, -outer - 0.03), (inner - 0.03, -inner + 0.03),
                       (-inner + 0.03, -inner + 0.03)], PODIUM_TOP - 0.012, turn)
    parts = [common.sheet(paving, 'StoneTiles', 'Paving'), common.sheet(bedding, 'CarvedStone', 'Bedding')]
    for along_y in (True, False):
        reach = outer if along_y else inner
        for sign in (-1, 1):
            joints = split(-reach, reach, 1.3, 2.1, random)
            for start, end in zip(joints, joints[1:]):
                size = (0.4, end - start - 0.005, 0.1) if along_y else (end - start - 0.005, 0.4, 0.1)
                at = (sign * 5.0, (start + end) / 2.0, PODIUM_TOP - 0.05) if along_y else (
                    (start + end) / 2.0, sign * 5.0, PODIUM_TOP - 0.05)
                parts.append(common.block(size, at, mat='CarvedStone', chamfer=0.007, name='Sill'))
    return parts


def build_shrine_platform():
    """The podium of the shrine: battered walls of fitted stones, dressed corner stones and coping,
    and a flat paved top at z = 1.3."""
    kit.reset()
    random = common.rng(31)
    walls = podium_walls()
    quoins = podium_quoins(random)
    coping = podium_coping(random)
    floor = podium_floor(random)
    return common.finish('ShrinePlatform', [walls] + quoins + coping + floor, views=((28.0, 14.0), (215.0, 35.0)),
                         closeups=(('corner', quoins[:3], ((-38.0, 8.0),)),))


def step_stone(index, start, end, random):
    """Returns one stone of a step of the stair: a long block across the stair whose nosing is
    worn round, most of all in the middle of the stair where people walk."""
    last = index == RISERS - 1
    front = -2.8 + index * GOING + random.uniform(-0.004, 0.004)
    back = 0.0 if last else front + GOING + 0.07
    top = (index + 1) * RISE
    bottom = top - RISE - 0.05
    count = max(3, round((end - start) / 0.32))
    rings = []
    for step in range(count + 1):
        y = start + (end - start) * step / count
        wear = math.exp(-(y / 1.2) ** 2) * (0.8 + 0.3 * noise.noise(Vector((y * 1.7, index * 3.1, 0.0))))
        radius = 0.014 + 0.034 * max(wear, 0.0)
        dip = 0.0 if last else 0.011 * max(wear, 0.0)
        section = [(back, bottom), (front, bottom), (front, top - radius - dip),
                   (front + radius * 0.3, top - radius * 0.3 - dip), (front + radius, top - dip),
                   (front + 0.3, top), (back, top)]
        rings.append([Vector((x, y, z)) for x, z in section])
    return common.loft(rings, 'CarvedStone', 'Step', ends=0.008, smooth=40.0, swap_uv=True)


def stair_cheek(side, random):
    """Returns the stones of one side of the stair: sloping side blocks and a low newel stone."""
    def crest(x):
        return RISE + 0.15 + (x + 2.8) * RISE / GOING

    middle = side * 2.665
    outlines = [
        [(-2.5, -4.0), (-1.46, -4.0), (-1.46, crest(-1.46)), (-2.5, crest(-2.5))],
        [(-1.452, -4.0), (-0.47, -4.0), (-0.47, crest(-0.47)), (-1.452, crest(-1.452))],
        [(-0.462, -4.0), (0.07, -4.0), (0.07, WALL_TOP - 0.02), (0.0, WALL_TOP - 0.02), (0.0, PODIUM_TOP + 0.15),
         (-0.462, PODIUM_TOP + 0.15)],
    ]
    parts = []
    for index, outline in enumerate(outlines):
        stone = common.slab(outline, 0.33 + random.uniform(-0.008, 0.0), (0.0, middle, 0.0), mat='CarvedStone',
                            chamfer=0.016, name='Cheek')
        parts.append(common.lumpy(stone, 0.004, 2.5, seed=index + 5 * (side + 1), floor=-0.5))
    newel = common.turned([(0.25, -4.0), (0.25, 0.47), (0.225, 0.49), (0.225, 0.515), (0.27, 0.53), (0.27, 0.585),
                           (0.2, 0.635), (0.09, 0.68), (0.0, 0.69)], 4, 'CarvedStone', (-2.72, side * 2.69, 0.0),
                          phase=math.pi / 4.0, chamfer=0.012, cap=False, name='Newel')
    common.lumpy(newel, 0.004, 4.0, seed=9 + side, floor=-0.5)
    parts.append(newel)
    return parts


def build_shrine_steps():
    """The stair of the podium: six risers of long worn stones between solid side blocks."""
    kit.reset()
    random = common.rng(37)
    parts = []
    for index in range(RISERS):
        joints = [-2.5, random.uniform(-1.3, -0.5), random.uniform(0.4, 1.3), 2.5]
        for start, end in zip(joints, joints[1:]):
            parts.append(step_stone(index, start + 0.003, end - 0.003, random))
        if index == 1:
            knock_corner(parts[-2], (-2.8 + GOING, joints[1] + 0.003, 2.0 * RISE), (0.0, 0.3, 0.0), (0.07, 0.0, 0.0),
                         (0.0, 0.0, -0.09))
    profile = [(-2.78, -4.0), (-2.78, RISE - 0.06)]
    for index in range(1, RISERS):
        profile += [(-2.74 + index * GOING, index * RISE - 0.06), (-2.74 + index * GOING, (index + 1) * RISE - 0.06)]
    profile += [(-0.01, PODIUM_TOP - 0.06), (-0.01, WALL_TOP - 0.02), (0.07, WALL_TOP - 0.02), (0.07, -4.0)]
    parts.append(common.slab(profile, 5.0, mat='CarvedStone', chamfer=0.0, name='Core'))
    for side in (-1, 1):
        parts += stair_cheek(side, random)
    return common.finish('ShrineSteps', parts, views=((-60.0, 16.0), (-120.0, 30.0), (-90.0, 3.0)),
                         closeups=(('nosing', parts[3:9], ((-75.0, 25.0),)),))


def build_garden_deck():
    """The low garden terrace: kerb stones around paving that is laid as a diamond of dressed
    stones with a square stone in its middle. Its top is flat at z = 0.45."""
    kit.reset()
    random = common.rng(41)
    half, top, kerb = 2.5, 0.45, 0.32
    parts = [kit.box((2.0 * half - 0.03, 2.0 * half - 0.03, 3.0 + top - 0.02), (0.0, 0.0, -3.0), mat='CarvedStone',
                     bevel=0.0, foot=True, name='Skirt')]
    for along_x in (True, False):
        reach = half if along_x else half - kerb
        for sign in (-1, 1):
            joints = split(-reach, reach, 0.9, 1.5, random)
            for start, end in zip(joints, joints[1:]):
                extra = random.uniform(-0.004, 0.007)
                middle = sign * (half - kerb / 2.0 + extra / 2.0)
                long, wide = end - start - 0.006, kerb + extra
                size = (long, wide, 0.6) if along_x else (wide, long, 0.6)
                at = ((start + end) / 2.0, middle, top - 0.3) if along_x else (middle, (start + end) / 2.0, top - 0.3)
                stone = common.block(size, at, mat='CarvedStone', chamfer=0.012, name='Kerb')
                if random.random() < 0.4:
                    out = Vector((0.0, sign, 0.0)) if along_x else Vector((sign, 0.0, 0.0))
                    side = Vector((1.0, 0.0, 0.0)) if along_x else Vector((0.0, 1.0, 0.0))
                    toward = random.choice((-1.0, 1.0))
                    corner = out * (half + extra) + side * (start + 0.003 if toward > 0.0 else end - 0.003)
                    knock_corner(stone, corner + common.UP * top, side * toward * random.uniform(0.15, 0.4),
                                 -out * random.uniform(0.03, 0.06), common.UP * -0.02)
                parts.append(stone)
    field, inner, middle = half - kerb, 1.84, 0.5
    paving = bmesh.new()

    def turn(points, quarter):
        cos, sin = round(math.cos(quarter * math.pi / 2.0)), round(math.sin(quarter * math.pi / 2.0))
        return [(x * cos - y * sin, x * sin + y * cos) for x, y in points]

    for quarter in range(4):
        for points in ([(field, 0.0), (field, field), (0.0, field)], [(inner, 0.0), (0.0, inner), (0.0, middle),
                                                                     (middle, 0.0)]):
            paving.faces.new([paving.verts.new((x, y, top)) for x, y in turn(points, quarter)])
        cuts = [0.0, 0.33 + random.uniform(-0.05, 0.05), 0.67 + random.uniform(-0.05, 0.05), 1.0]
        for start, end in zip(cuts, cuts[1:]):
            outline = [(field * (1.0 - start), field * start), (field * (1.0 - end), field * end),
                       (inner * (1.0 - end), inner * end), (inner * (1.0 - start), inner * start)]
            center = Vector((sum(x for x, _ in outline) / 4.0, sum(y for _, y in outline) / 4.0))
            outline = [tuple(Vector(point).lerp(center, 0.012)) for point in outline]
            parts.append(common.plan_stone(turn(outline, quarter), top - 0.09, top, 'CarvedStone', 0.006, name='Band'))
    parts.append(common.sheet(paving, 'StoneTiles', 'Paving'))
    parts.append(common.plan_stone([(middle - 0.004, 0.0), (0.0, middle - 0.004), (-middle + 0.004, 0.0),
                                    (0.0, -middle + 0.004)], top - 0.09, top, 'CarvedStone', 0.006, name='Middle'))
    return common.finish('GardenDeck', parts, views=((30.0, 22.0), (200.0, 50.0)))
