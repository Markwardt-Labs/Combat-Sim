# Supports Scripts/MakeAssets.cs and is not run directly. Builds the castle pieces of the west
# group: curtain walls, round towers, the keep platform with its steps and the old pillars.
import math

import bmesh
import bpy
from mathutils import Vector

import kit
import west_parts as parts

WALL_HALF = 0.7
WALK = 5.0
PARAPET = 0.45
MERLON = 1.0
SILL = 0.3
GAP = 0.8


def wall_body(x0, x1, seed, jamb=None):
    """The core of a curtain wall from inside the plinth to the wall walk, with slightly uneven
    faces. With jamb (a height) the +X end is dressed stone up to there. Returns it closed, ready
    for cuts."""
    xs = parts.spread(x0, x1, 1.1)
    zs = [0.5, 1.4, 2.3, 3.2, 4.1, WALK] if jamb is None else [0.5, 1.4, 2.2, jamb, 3.7, 4.35, WALK]
    bm = parts.grid_box(xs, [-WALL_HALF, WALL_HALF], zs)
    for vert in bm.verts:
        edge = min(vert.co.x - x0, x1 - vert.co.x)
        calm = min(max(edge / 1.2, 0.0), 1.0) * min((WALK - vert.co.z) / 0.9, 1.0)
        side = 1.0 if vert.co.y > 0.0 else -1.0
        vert.co.y += side * parts.wave((vert.co.x, side * 4.0, vert.co.z), 0.3, seed) * 0.022 * calm
    bm.normal_update()
    for face in bm.faces:
        if face.normal.z > 0.7:
            face.material_index = 1
        elif jamb is not None and face.normal.x > 0.7 and face.calc_center_median().z < jamb:
            face.material_index = 2
    kit.box_uv(bm)
    body = kit.to_object(bm, 'Body', 'CastleWall')
    body.data.materials.append(kit.material('StoneTiles'))
    body.data.materials.append(kit.material('StoneBlocks'))
    return body


def patch_outline(x, z, courses, width, source, course=0.11):
    """The stepped outline of a place where facing stones fell out, following the courses."""
    lefts, rights = [], []
    for index in range(courses):
        swell = 0.4 + 0.6 * math.sin(math.pi * (index + 0.5) / courses)
        lefts.append(x - width / 2.0 * swell * source.uniform(0.6, 1.2))
        rights.append(x + width / 2.0 * swell * source.uniform(0.6, 1.2))
    outline = []
    for index in range(courses):
        outline.append((rights[index], z + index * course))
        outline.append((rights[index], z + (index + 1) * course))
    for index in reversed(range(courses)):
        outline.append((lefts[index], z + (index + 1) * course))
        outline.append((lefts[index], z + index * course))
    return outline


def face_cutters(side, putlogs, patches, seed):
    """Cutters for one face of a wall: putlog holes (x, z) and lost facing (x, z, courses, width)."""
    source = parts.rng(seed)
    cutters = []
    for x, z in putlogs:
        size = (source.uniform(0.13, 0.17), 0.7, source.uniform(0.14, 0.19))
        cutters.append(kit.box(size, (x, side * WALL_HALF, z), mat='CastleWall', bevel=0.0))
    for x, z, courses, width in patches:
        depth = source.uniform(0.07, 0.11)
        low, high = sorted((side * (WALL_HALF + 0.2), side * (WALL_HALF - depth)))
        cutters.append(parts.outline_solid(patch_outline(x, z, courses, width, source), low, high, 'CastleWall'))
    return cutters


def loop_cutters(x, low=1.7, high=3.05):
    """Cutters for an arrow loop through the wall: a slit in the front (-Y) face that splays out to
    an embrasure in the back face."""
    slit = kit.box((0.14, 0.64, high - low), (x, -WALL_HALF + 0.02, (low + high) / 2.0), mat='CastleWall', bevel=0.0)
    near = [(x - 0.07, low - 0.03), (x + 0.07, low - 0.03), (x + 0.07, high + 0.03), (x - 0.07, high + 0.03)]
    far = [(x - 0.55, low - 0.35), (x + 0.55, low - 0.35), (x + 0.55, high + 0.27), (x - 0.55, high + 0.27)]
    splay = parts.outline_solid(near, -WALL_HALF + 0.3, WALL_HALF + 0.3, 'CastleWall', far_outline=far)
    return [slit, splay]


def loop_dressing(x, seed, low=1.7, high=3.05):
    """The dressed stones around an arrow loop on the front face and the lintel of its embrasure."""
    source = parts.rng(seed)
    made = []
    front = -WALL_HALF - 0.03 + 0.1
    made.append(parts.stone((0.86, 0.2, 0.2), (x + source.uniform(-0.02, 0.02), front - 0.015, low - 0.1),
                            mat='StoneBlocks',
                            jitter=0.008, seed=seed, drop=('y+',)))
    made.append(parts.stone((0.8, 0.2, 0.24), (x + source.uniform(-0.02, 0.02), front, high + 0.12),
                            mat='StoneBlocks',
                            jitter=0.008, seed=seed + 1, drop=('y+',)))
    courses = 3
    height = (high - low) / courses
    for course in range(courses):
        for direction in (-1, 1):
            wide = (course + (direction + 1) // 2) % 2 == 0
            width = (0.36 if wide else 0.23) + source.uniform(-0.02, 0.02)
            middle = x + direction * (0.05 + width / 2.0)
            made.append(parts.stone((width, 0.2, height - 0.008), (middle, front, low + (course + 0.5) * height),
                                    mat='StoneBlocks', jitter=0.007, seed=seed + 5 + course * 2 + direction,
                                    drop=('y+',), chamfer=0.016))
    made.append(parts.stone((1.5, 0.24, 0.3), (x, WALL_HALF + 0.035 - 0.12, high + 0.27 * 0.79 + 0.17),
                            mat='StoneBlocks',
                            jitter=0.01, seed=seed + 20, drop=('y-',), chamfer=0.02))
    return made


def quoins(x, direction, side, seed, low=0.96, high=4.7, count=12):
    """Alternating dressed corner stones at one upright corner of a wall end. Direction is +1 at
    the +X end of the wall, side is +1 on the +Y face."""
    source = parts.rng(seed)
    made = []
    height = (high - low) / count
    for index in range(count):
        along = index % 2 == (0 if side > 0 else 1)
        size_x, size_y = (0.52, 0.3) if along else (0.3, 0.52)
        size_x += source.uniform(-0.04, 0.04)
        size_y += source.uniform(-0.03, 0.03)
        proud = 0.022 + source.uniform(0.0, 0.01)
        at = (x - direction * (size_x / 2.0 - proud), side * (WALL_HALF + proud - size_y / 2.0),
              low + (index + 0.5) * height)
        drop = ('x-' if direction > 0 else 'x+', 'y-' if side > 0 else 'y+')
        made.append(parts.stone((size_x, size_y, height - 0.01), at, mat='StoneBlocks', jitter=0.006,
                                seed=seed + index, drop=drop, chamfer=0.014))
    return made


def string_course(x0, x1, side, seed, skip=(), low=4.74):
    """A projecting course of dressed stones with a sloped top and a drip, stone by stone."""
    source = parts.rng(seed)
    made = []
    x = x0
    while x < x1 - 0.05:
        length = min(source.uniform(0.6, 0.95), x1 - x)
        if x1 - (x + length) < 0.3:
            length = x1 - x
        middle = x + length / 2.0
        if not any(start < middle < end for start, end in skip) and source.random() > 0.05:
            out = source.uniform(-0.006, 0.008)
            lift = source.uniform(-0.005, 0.005)
            profile = [(-0.04, low), (0.045 + out, low + 0.02), (0.085 + out, low + 0.06), (0.085 + out, low + 0.16),
                       (0.0, low + 0.23), (-0.04, low + 0.23)]
            sections = [[(end, side * (WALL_HALF + reach), height + lift) for reach, height in profile]
                        for end in (x + 0.004, x + length - 0.004)]
            made.append(parts.loft(sections, 'StoneBlocks', along_v=False,
                                   uv_offset=(source.uniform(0.0, 4.0), source.uniform(0.0, 4.0))))
        x += length
    return made


def cap_stone(x0, x1, side, base, seed, inner=0.15, outer=0.055, reach=0.035, turn=0.0):
    """A coping stone of a merlon: it falls toward the outer face and overhangs a little."""
    source = parts.rng(seed)
    y_out = side * (WALL_HALF + reach + source.uniform(-0.006, 0.006))
    y_in = side * (WALL_HALF - PARAPET - reach + source.uniform(-0.006, 0.006))
    lift = source.uniform(-0.005, 0.005)
    skew = turn * (x1 - x0) / 2.0
    front = [(x0, y_out - skew, base), (x1, y_out + skew, base), (x1, y_out + skew, base + outer + lift),
             (x0, y_out - skew, base + outer + lift)]
    back = [(x0, y_in - skew, base), (x1, y_in + skew, base), (x1, y_in + skew, base + inner + lift),
            (x0, y_in - skew, base + inner + lift)]
    return parts.hexa(front, back, 'StoneBlocks', chamfer=0.014, seed=seed)


def merlon(x0, x1, side, state, seed):
    """One merlon of a parapet in a state of repair: 'ok', 'nocap', 'onecap', 'right' or 'left'
    (broken down toward that side), 'stump', 'kerb' or 'gone'."""
    source = parts.rng(seed)
    y = side * (WALL_HALF - PARAPET / 2.0)
    width = x1 - x0
    foot = WALK - 0.02
    made = []
    if state in ('ok', 'nocap', 'onecap'):
        lean = source.uniform(-0.8, 0.8)
        made.append(parts.stone((width, PARAPET, MERLON + 0.02), ((x0 + x1) / 2.0, y, foot),
                                (side * lean, 0.0, source.uniform(-0.4, 0.4)), 'CastleWall', 0.022, 0.012, seed,
                                drop=('z-',), foot=True, shift=False))
        top = WALK + MERLON - 0.005
        middle = (x0 + x1) / 2.0 + source.uniform(-0.08, 0.08)
        pieces = [(x0 - 0.03, middle - 0.005), (middle + 0.005, x1 + 0.03)]
        if state == 'onecap':
            pieces = [pieces[source.randrange(2)]]
        if state != 'nocap':
            for index, (start, end) in enumerate(pieces):
                made.append(cap_stone(start, end, side, top, seed + 3 + index, turn=source.uniform(-0.02, 0.02)))
        if state != 'ok':
            for index in range(3 if state == 'nocap' else 1):
                at_x = source.uniform(x0 + 0.15, x1 - 0.15)
                if state == 'onecap':
                    at_x = (x0 + 0.3) if pieces[0][0] > x0 else (x1 - 0.3)
                made.append(parts.rock((source.uniform(0.2, 0.34), source.uniform(0.16, 0.26),
                                        source.uniform(0.08, 0.14)),
                                       (at_x, y + source.uniform(-0.08, 0.08), top + 0.045),
                                       (0.0, 0.0, source.uniform(0.0, 180.0)), 'CastleWall', seed + 11 + index))
        return made
    if state in ('right', 'left'):
        heights = [1.0, 0.78, 0.55, 0.36]
        shares = [0.36, 0.22, 0.2, 0.22]
    elif state == 'stump':
        heights = [source.uniform(0.38, 0.6), source.uniform(0.3, 0.5), source.uniform(0.42, 0.62)]
        shares = [0.3, 0.38, 0.32]
    elif state == 'kerb':
        heights = [source.uniform(0.16, 0.3), source.uniform(0.2, 0.34), source.uniform(0.12, 0.26)]
        shares = [0.34, 0.3, 0.36]
    else:
        return made
    if state == 'left':
        heights.reverse()
        shares.reverse()
    x = x0
    for index, (height, share) in enumerate(zip(heights, shares)):
        piece = width * share
        tall = height * MERLON + source.uniform(-0.04, 0.04)
        made.append(parts.stone((piece - 0.004, PARAPET + source.uniform(-0.02, 0.01), tall + 0.02),
                                (x + piece / 2.0, y + side * source.uniform(-0.012, 0.004), foot),
                                (source.uniform(-1.0, 1.0), source.uniform(-1.5, 1.5), source.uniform(-1.2, 1.2)),
                                'CastleWall', 0.025, 0.02, seed + index, drop=('z-',), foot=True, shift=False))
        if source.random() < 0.75 and height < 0.95:
            made.append(parts.rock((source.uniform(0.2, 0.32), source.uniform(0.18, 0.3), source.uniform(0.09, 0.15)),
                                   (x + piece / 2.0 + source.uniform(-0.05, 0.05), y + source.uniform(-0.06, 0.06),
                                    WALK + tall + 0.04),
                                   (source.uniform(-8.0, 8.0), source.uniform(-8.0, 8.0), source.uniform(0.0, 180.0)),
                                   'CastleWall', seed + 20 + index))
        x += piece
    if state in ('right', 'left') and heights[0 if state == 'right' else -1] >= 1.0:
        full = width * shares[0 if state == 'right' else -1]
        start, end = (x0 - 0.03, x0 + full) if state == 'right' else (x1 - full, x1 + 0.03)
        made.append(cap_stone(start, end, side, WALK + MERLON - 0.02, seed + 40))
    return made


def crenel(x0, x1, side, state, seed):
    """The low wall in the gap between two merlons with its sloped sill stone: 'ok', 'bare'
    (sill stone gone) or 'gone'."""
    source = parts.rng(seed)
    y = side * (WALL_HALF - PARAPET / 2.0)
    made = []
    if state == 'gone':
        return made
    height = SILL if state == 'ok' else SILL * source.uniform(0.55, 0.9)
    made.append(parts.stone((x1 - x0 + 0.03, PARAPET - 0.01, height + 0.02), ((x0 + x1) / 2.0, y, WALK - 0.02),
                            mat='CastleWall', chamfer=0.02, jitter=0.008 if state == 'ok' else 0.02, seed=seed,
                            drop=('z-', 'x-', 'x+'), foot=True, shift=False))
    if state == 'ok':
        base = WALK + SILL - 0.005
        y_out = side * (WALL_HALF + 0.03)
        y_in = side * (WALL_HALF - PARAPET - 0.02)
        front = [(x0 + 0.006, y_out, base), (x1 - 0.006, y_out, base), (x1 - 0.006, y_out, base + 0.045),
                 (x0 + 0.006, y_out, base + 0.045)]
        back = [(x0 + 0.006, y_in, base), (x1 - 0.006, y_in, base), (x1 - 0.006, y_in, base + 0.085),
                (x0 + 0.006, y_in, base + 0.085)]
        made.append(parts.hexa(front, back, 'StoneBlocks', chamfer=0.012, seed=seed + 1))
    else:
        made.append(parts.rock((0.26, 0.2, 0.1), ((x0 + x1) / 2.0 + source.uniform(-0.15, 0.15), y,
                                                  WALK + height + 0.03),
                               (0.0, 0.0, source.uniform(0.0, 180.0)), 'CastleWall', seed + 2))
    return made


def parapet(spans, side, merlon_states, crenel_states, seed):
    """A crenellated parapet along one face from a list of (x0, x1) merlon spans."""
    made = []
    for index, (start, end) in enumerate(spans):
        made += merlon(start, end, side, merlon_states[index], seed + index * 50)
        if index + 1 < len(spans):
            made += crenel(end, spans[index + 1][0], side, crenel_states[index], seed + index * 50 + 25)
    return made


def breach_cutter(treads, seed, top=5.7):
    """A cutter for a stepped breach in the top of a wall from (x0, x1, z) treads, left to right.
    The far side of the cut is shifted against the near one so that the break is not square."""
    source = parts.rng(seed)

    def outline(shift, lift):
        knots = [treads[0][0] + shift[0]] + [tread[1] + shift[index + 1] for index, tread in enumerate(treads)]
        points = [(knots[0], top)]
        for index, tread in enumerate(treads):
            points.append((knots[index], tread[2] + lift[index]))
            points.append((knots[index + 1], tread[2] + lift[index]))
        points.append((knots[-1], top))
        return points

    count = len(treads)
    near = outline([source.uniform(-0.06, 0.06) for _ in range(count + 1)],
                   [source.uniform(-0.03, 0.03) for _ in range(count)])
    far = outline([source.uniform(-0.12, 0.12) for _ in range(count + 1)],
                  [source.uniform(-0.05, 0.03) for _ in range(count)])
    return parts.outline_solid(near, -1.3, 1.3, 'CastleWall', far_outline=far)


def breach_rubble(treads, seed):
    """Loose stones lying on the steps of a breach."""
    source = parts.rng(seed)
    made = []
    for index, (start, end, height) in enumerate(treads):
        for item in range(max(1, int((end - start) / 0.28))):
            size = (source.uniform(0.2, 0.36), source.uniform(0.16, 0.28), source.uniform(0.09, 0.17))
            at = (source.uniform(start + 0.1, end - 0.1), source.uniform(-0.5, 0.5), height + size[2] * 0.42)
            made.append(parts.rock(size, at, (source.uniform(-10.0, 10.0), source.uniform(-10.0, 10.0),
                                             source.uniform(0.0, 180.0)), 'CastleWall', seed + index * 10 + item))
    return made


def plinth_profile():
    """The battered plinth of dressed stone at the foot of a wall, with its skirt."""
    return [(-0.04, -4.0), (0.24, -4.0), (0.24, 0.27), (0.215, 0.33), (0.085, 0.86), (0.07, 0.91), (0.03, 0.95),
            (-0.04, 0.95)]


def end_plate(x, direction):
    """Closes the foot of a wall end between its two plinths, below the core of the wall."""
    return kit.box((0.2, 2.0 * (WALL_HALF - 0.04), 4.5), (x - direction * 0.1, 0.0, -1.75), mat='StoneBlocks',
                   bevel=0.0)


def crack_cutters(points, seed, depth=0.15):
    """Cutters for a crack that runs down both faces of a wall along (x, z) points."""
    outline = parts.crack_outline(points, seed)
    return [parts.outline_solid(outline, *sorted((side * (WALL_HALF + 0.2), side * (WALL_HALF - depth))),
                                'CastleWall') for side in (-1.0, 1.0)]


def drain(x, side, seed, height=4.6):
    """A stone spout that throws the water of the wall walk clear of the face."""
    source = parts.rng(seed)
    return parts.stone((0.2, 0.5, 0.15), (x, side * (WALL_HALF + 0.1), height),
                       (side * source.uniform(7.0, 12.0), 0.0, source.uniform(-4.0, 4.0)), 'StoneBlocks', 0.02, 0.012,
                       seed)


def merlon_spans(x0, x1, count):
    """Spans of count merlons with gaps between them, merlons at both ends."""
    width = (x1 - x0 - GAP * (count - 1)) / count
    return [(x0 + index * (width + GAP), x0 + index * (width + GAP) + width) for index in range(count)]


def wall_long():
    """CastleWallLong: a 23.6 m curtain wall with a breach in its top."""
    x0, x1 = -11.8, 11.8
    body = wall_body(x0, x1, 3)
    loops = [-7.7, -1.5, 8.7]
    treads = [(3.95, 4.3, 4.78), (4.3, 4.75, 4.52), (4.75, 5.4, 4.3), (5.4, 5.8, 4.5), (5.8, 6.2, 4.72),
              (6.2, 6.6, 4.9)]
    front_putlogs = [(x, z) for z, start in ((1.55, -10.6), (3.45, -9.4))
                     for x in parts.spread(start, start + 20.0, 2.5)
                     if all(abs(x - loop) > 0.75 for loop in loops) and not (3.6 < x < 6.9 and z > 3.0)]
    back_putlogs = [(x, z) for z, start in ((1.5, -9.9), (3.5, -10.9)) for x in parts.spread(start, start + 20.0, 2.5)
                    if all(abs(x - loop) > 0.95 for loop in loops) and not (3.6 < x < 6.9 and z > 3.0)]
    cutters = face_cutters(-1.0, front_putlogs, [(-10.0, 2.2, 4, 1.0), (-4.6, 3.75, 3, 0.8), (1.6, 1.2, 5, 1.2),
                                                  (10.4, 2.9, 4, 0.9), (6.9, 2.05, 2, 0.5)], 11)
    cutters += face_cutters(1.0, back_putlogs, [(-5.2, 2.0, 5, 1.3), (2.6, 3.9, 3, 0.7), (10.1, 1.3, 4, 1.0),
                                                 (-10.3, 3.6, 3, 0.8)], 12)
    for loop in loops:
        cutters += loop_cutters(loop)
    cutters.append(breach_cutter(treads, 5))
    cutters += crack_cutters(parts.crack_path(5.05, 4.4, 1.3, 8), 9)
    parts.cut(body, cutters)
    made = [body]
    for index, loop in enumerate(loops):
        made += loop_dressing(loop, 100 + index * 30)
    profile = plinth_profile()
    made.append(parts.sweep(profile, [(x, -WALL_HALF) for x in parts.spread(x0, x1, 1.2)], 'StoneBlocks',
                            wobble=(0.012, 0.5, 4)))
    made.append(parts.sweep(profile, [(x, WALL_HALF) for x in parts.spread(x1, x0, 1.2)], 'StoneBlocks',
                            wobble=(0.012, 0.5, 5)))
    for direction, x in ((-1, x0), (1, x1)):
        made.append(end_plate(x, direction))
        for side in (-1, 1):
            made += quoins(x, direction, side, 300 + direction * 20 + side * 7)
    breach = (treads[0][0] - 0.1, treads[-1][1] + 0.1)
    made += string_course(x0 + 0.02, x1 - 0.02, -1.0, 21, skip=(breach,))
    made += string_course(x0 + 0.02, x1 - 0.02, 1.0, 22, skip=(breach,))
    made += [drain(x, -1.0, 60 + index) for index, x in enumerate((-9.7, -3.5, 1.9, 9.9))]
    made += [drain(x, 1.0, 70 + index) for index, x in enumerate((-6.6, 0.4, 8.2))]
    spans = merlon_spans(x0, x1, 12)
    front_merlons = ['ok', 'ok', 'onecap', 'ok', 'stump', 'ok', 'ok', 'right', 'gone', 'left', 'ok', 'nocap']
    front_crenels = ['ok', 'ok', 'ok', 'bare', 'bare', 'ok', 'ok', 'gone', 'gone', 'ok', 'ok']
    back_merlons = ['nocap', 'ok', 'ok', 'kerb', 'left', 'ok', 'onecap', 'right', 'gone', 'kerb', 'ok', 'ok']
    back_crenels = ['ok', 'ok', 'bare', 'bare', 'ok', 'ok', 'ok', 'gone', 'gone', 'bare', 'ok']
    made += parapet(spans, -1.0, front_merlons, front_crenels, 1000)
    made += parapet(spans, 1.0, back_merlons, back_crenels, 3000)
    made += breach_rubble(treads, 50)
    return parts.assemble(made, 'CastleWallLong')


def arch_point(center, radius, angle, y):
    """A point of the gate arch: the angle is measured at the centre from the jamb upward."""
    turn = math.radians(angle)
    return (center[0] - radius * math.cos(turn), y, center[1] + radius * math.sin(turn))


def springers(x, spring, seed, radius=1.9, ring=0.42):
    """The first stones of a broken gate arch on the +X end of a wall: an impost and voussoirs
    that reach out over the gateway, the last ones snapped off."""
    source = parts.rng(seed)
    made = []
    for index, (low, high) in enumerate(((-WALL_HALF - 0.035, -0.006), (0.006, WALL_HALF + 0.035))):
        made.append(parts.stone((0.6, high - low, 0.17), (x + 0.065 - 0.3, (low + high) / 2.0, spring - 0.085),
                                mat='StoneBlocks', chamfer=0.022, jitter=0.006, seed=seed + index))
    center = (x + radius, spring)
    steps = [(0.0, 11.0), (11.0, 22.5), (22.5, 33.0), (33.0, 43.0)]
    for index, (start, end) in enumerate(steps):
        for half, (low, high) in enumerate(((-WALL_HALF - 0.025, -0.005), (0.005, WALL_HALF + 0.025))):
            last = index == len(steps) - 1
            if last and half == 1:
                end -= 5.5
            inner, outer = radius + source.uniform(-0.006, 0.006), radius + ring + source.uniform(-0.02, 0.02)
            front = [arch_point(center, inner, start + 0.25, low), arch_point(center, inner, end - 0.25, low),
                     arch_point(center, outer, end - 0.25, low), arch_point(center, outer, start + 0.25, low)]
            back = [arch_point(center, inner, start + 0.25, high), arch_point(center, inner, end - 0.25, high),
                    arch_point(center, outer, end - 0.25, high), arch_point(center, outer, start + 0.25, high)]
            made.append(parts.hexa(front, back, 'StoneBlocks', chamfer=0.022, seed=seed + 10 + index * 2 + half))
    return made


def toothing(x, low, high, seed, count=9):
    """Stones left sticking out of a broken wall end, where the lost masonry was bonded in."""
    source = parts.rng(seed)
    made = []
    for index in range(count):
        size = (source.uniform(0.25, 0.45), source.uniform(0.25, 0.5), source.uniform(0.12, 0.2))
        at = (x + source.uniform(-0.05, 0.1), source.uniform(-WALL_HALF + 0.25, WALL_HALF - 0.25),
              low + (high - low) * (index + source.uniform(0.2, 0.8)) / count)
        made.append(parts.rock(size, at, (source.uniform(-6.0, 6.0), source.uniform(-6.0, 6.0),
                                         source.uniform(-20.0, 20.0)), 'CastleWall', seed + index))
    return made


def wall_short():
    """CastleWallShort: an 8 m curtain wall whose +X end is the jamb of a gateway with the
    springers of its broken arch."""
    x0, x1 = -4.0, 4.0
    spring = 3.02
    body = wall_body(x0, x1, 7, jamb=spring)
    loops = [-0.9]
    treads = [(3.2, 3.5, 4.76), (3.5, 3.82, 4.52), (3.82, 4.5, 4.33)]
    front_putlogs = [(-3.1, 1.55), (1.2, 1.55), (-2.4, 3.45), (1.9, 3.45)]
    back_putlogs = [(-2.9, 1.5), (1.7, 1.5), (-3.3, 3.5), (2.2, 3.5)]
    cutters = face_cutters(-1.0, front_putlogs, [(-2.9, 2.3, 4, 0.9), (2.3, 2.3, 3, 0.7)], 31)
    cutters += face_cutters(1.0, back_putlogs, [(0.9, 2.5, 4, 1.0), (-3.0, 2.4, 2, 0.6)], 32)
    cutters += loop_cutters(loops[0])
    cutters.append(breach_cutter(treads, 35))
    cutters.append(kit.box((0.24, 0.2, 2.6), (x1, -0.22, 0.5 + 1.3), mat='StoneBlocks', bevel=0.0))
    cutters.append(kit.box((0.3, 0.16, 0.16), (x1, 0.3, 1.75), mat='StoneBlocks', bevel=0.0))
    parts.cut(body, cutters)
    made = [body]
    made += loop_dressing(loops[0], 400)
    path = ([(x, -WALL_HALF) for x in parts.spread(x0, x1, 1.2)] + [(x, WALL_HALF) for x in parts.spread(x1, x0, 1.2)])
    made.append(parts.sweep(plinth_profile(), path, 'StoneBlocks', wobble=(0.01, 0.5, 6)))
    made.append(end_plate(x0, -1))
    for side in (-1, 1):
        made += quoins(x0, -1, side, 500 + side * 7)
        made += quoins(x1, 1, side, 540 + side * 7, high=spring - 0.18, count=6)
    made += springers(x1, spring, 600)
    made += toothing(x1, spring + 0.9, 4.3, 620)
    breach = (treads[0][0] - 0.1, treads[-1][1] + 0.1)
    made += string_course(x0 + 0.02, x1 - 0.02, -1.0, 41, skip=(breach,))
    made += string_course(x0 + 0.02, x1 - 0.02, 1.0, 42, skip=(breach,))
    made += [drain(-2.0, -1.0, 80), drain(0.6, 1.0, 81)]
    spans = [(-4.0, -2.8), (-2.0, -0.8), (0.0, 1.2), (2.0, 3.2)]
    made += parapet(spans, -1.0, ['ok', 'nocap', 'ok', 'right'], ['ok', 'bare', 'ok'], 5000)
    made += parapet(spans, 1.0, ['ok', 'ok', 'onecap', 'stump'], ['bare', 'ok', 'gone'], 6000)
    made += breach_rubble(treads[:2], 90)
    return parts.assemble(made, 'CastleWallShort')


TOWER = 2.4
WRAP = {'StoneBlocks': 16.0, 'CastleWall': 15.0}
DOOR = 270.0


def tower_radius(height):
    """The radius of the tower face at a height: battered out to 2.75 at the ground."""
    if height <= 0.0:
        return 2.75
    if height < 1.5:
        return 2.75 - 0.32 * height / 1.5
    return TOWER


def polar(radius, angle, height=0.0):
    """A point at a radius and an angle (degrees, from +X toward +Y) around the tower axis."""
    turn = math.radians(angle)
    return (radius * math.cos(turn), radius * math.sin(turn), height)


def face_point(angle, x, height, out=0.0):
    """A point on the tower face near an angle: x to the side (toward growing angle), at a
    height, out from the surface. Sideways is flat, so openings cut square stay square."""
    radius = tower_radius(height) + out
    turn = math.radians(angle)
    depth = math.sqrt(max(radius * radius - x * x, 0.01))
    return (math.cos(turn) * depth - math.sin(turn) * x, math.sin(turn) * depth + math.cos(turn) * x, height)


def face_stone(angle, corners, proud, seed, embed=0.14, chamfer=0.014, mat='StoneBlocks'):
    """A dressed stone lying on the tower face: corners are four (x, z) points around it."""
    front = [face_point(angle, x, height, proud) for x, height in corners]
    back = [face_point(angle, x, height, -embed) for x, height in corners]
    return parts.hexa(front, back, mat, chamfer=chamfer, seed=seed, drop_back=True)


def face_block(angle, x0, x1, low, high, proud, seed, mat='StoneBlocks', chamfer=0.014):
    """A squared stone on the tower face."""
    return face_stone(angle, [(x0, low), (x1, low), (x1, high), (x0, high)], proud, seed, chamfer=chamfer, mat=mat)


def shaft(profile, seed, segments=48, rough=0.02, calm=(0.0, 8.3)):
    """The body of a round tower from (radius, height, material above) points: closed, with level
    courses (U goes around in whole repeats of each texture, V is the height) and a slightly
    uneven face between the two calm heights."""
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    names = []
    for _, _, name in profile[:-1]:
        if name not in names:
            names.append(name)
    rings = []
    for radius, height, _ in profile:
        ring = []
        for index in range(segments):
            turn = 2.0 * math.pi * index / segments
            point = Vector((radius * math.cos(turn), radius * math.sin(turn), height))
            fade = min(max((height - calm[0]) / 0.6, 0.0), 1.0) * min(max((calm[1] - height) / 0.6, 0.0), 1.0)
            push = parts.wave(point, 0.55, seed) * rough * fade
            ring.append(bm.verts.new((point.x * (1.0 + push / radius), point.y * (1.0 + push / radius), height)))
        rings.append(ring)
    for level in range(len(profile) - 1):
        name = profile[level][2]
        for index in range(segments):
            following = (index + 1) % segments
            face = bm.faces.new((rings[level][index], rings[level][following], rings[level + 1][following],
                                 rings[level + 1][index]))
            face.material_index = names.index(name)
            corners = ((index, level), (index + 1, level), (index + 1, level + 1), (index, level + 1))
            for loop, (around, up) in zip(face.loops, corners):
                loop[layer].uv = (WRAP[name] * around / segments, profile[up][1])
    for ring, flip in ((rings[0], True), (rings[-1], False)):
        face = bm.faces.new(list(reversed(ring)) if flip else ring)
        face.material_index = names.index(profile[-2][2]) if not flip else 0
        for loop in face.loops:
            loop[layer].uv = (loop.vert.co.x, loop.vert.co.y)
    body = kit.to_object(bm, 'Shaft', names[0], 50.0)
    for name in names[1:]:
        body.data.materials.append(kit.material(name))
    return body


def radial_box(angle, width, inner, outer, low, high, mat='StoneBlocks'):
    """A cutter box that points out of the tower at an angle."""
    return kit.box((outer - inner, width, high - low), polar((inner + outer) / 2.0, angle, (low + high) / 2.0),
                   (0.0, 0.0, angle), mat, bevel=0.0)


def face_cutter(angle, outline, depth, mat='CastleWall', radius=TOWER):
    """A cutter that takes a flat-backed bite with an (x, z) outline out of the tower face."""
    solid = parts.outline_solid(outline, -(radius + 0.5), -(radius - depth), mat)
    return kit.transform(solid, rot=(0.0, 0.0, angle - DOOR))


def pointed_arch(half, spring, radius, steps, inset=0.0):
    """Points of a pointed arch over an opening of a half width, from the right springing over
    the apex to the left one. Its two arcs have the given radius; inset moves it inward."""
    offset = radius - half
    apex = math.degrees(math.acos(offset / radius))
    right = []
    for step in range(steps + 1):
        turn = math.radians(apex * step / steps)
        right.append((-offset + (radius - inset) * math.cos(turn), spring + (radius - inset) * math.sin(turn)))
    left = [(-x, height) for x, height in reversed(right[:-1])]
    return right + left


def door_cutter(half=0.6, spring=1.5, radius=0.78, depth=0.62):
    """The cutter of the arched doorway recess on the -Y side."""
    outline = [(-half, 0.0), (half, 0.0)] + pointed_arch(half, spring, radius, 6)
    return parts.outline_solid(outline, -3.4, -(TOWER - depth) - 0.05, 'StoneBlocks')


def door_dressing(seed, half=0.6, spring=1.5, radius=0.78, ring=0.3):
    """The stones around the doorway: jambs that follow the batter, the voussoirs of a pointed
    arch, a hood mould that throws the rain off and a worn threshold."""
    source = parts.rng(seed)
    made = []
    courses = 4
    height = spring / courses
    for course in range(courses):
        for direction in (-1, 1):
            wide = (course + (direction + 1) // 2) % 2 == 0
            width = (0.44 if wide else 0.3) + source.uniform(-0.02, 0.02)
            x0, x1 = sorted((direction * (half - 0.012), direction * (half + width)))
            made.append(face_block(DOOR, x0, x1, course * height + 0.004, (course + 1) * height - 0.004,
                                   0.035 + source.uniform(0.0, 0.01), seed + course * 2 + direction, chamfer=0.018))
    offset = radius - half
    apex = math.degrees(math.acos(offset / radius))
    count = 4
    for direction in (-1, 1):
        for index in range(count):
            start, end = apex * index / count + 0.6, apex * (index + 1) / count - 0.6
            corners = []
            for reach, turn in ((radius - 0.012, start), (radius - 0.012, end), (radius + ring, end),
                                (radius + ring, start)):
                corners.append((direction * (-offset + reach * math.cos(math.radians(turn))),
                                spring + reach * math.sin(math.radians(turn))))
            made.append(face_stone(DOOR, corners, 0.04 + source.uniform(0.0, 0.008),
                                   seed + 20 + index * 2 + direction,
                                   chamfer=0.018))
            hood = []
            for reach, turn in ((radius + ring + 0.012, start), (radius + ring + 0.012, end),
                                (radius + ring + 0.115, end), (radius + ring + 0.115, start)):
                hood.append((direction * (-offset + reach * math.cos(math.radians(turn))),
                             spring + reach * math.sin(math.radians(turn))))
            made.append(face_stone(DOOR, hood, 0.1 + source.uniform(-0.006, 0.006), seed + 40 + index * 2 + direction,
                                   chamfer=0.02))
        stop = direction * (half + ring + 0.07)
        made.append(face_block(DOOR, stop - 0.09, stop + 0.09, spring - 0.2, spring - 0.005, 0.12,
                               seed + 60 + direction, chamfer=0.025))
    made.append(parts.stone((1.56, 0.62, 0.17), (0.0, -2.72, 0.0), (source.uniform(-1.0, 1.0), 0.0, 0.0),
                            'StoneBlocks', 0.03, 0.012, seed + 70, foot=True))
    return made


def plank_door(seed, half=0.6, top=2.35, face=-1.86, boards=5):
    """A plank door set back in the doorway: upright boards with rotten feet, two iron strap
    hinges, studs and a ring pull."""
    source = parts.rng(seed)
    made = []
    width = (2.0 * half + 0.1) / boards
    for index in range(boards):
        x = -half - 0.05 + (index + 0.5) * width
        foot = 0.14 + source.uniform(0.0, 0.07)
        made.append(parts.board((x, face + 0.03 + source.uniform(-0.004, 0.004), foot), (x, face + 0.03, top),
                                width - 0.006, 0.055, 'WeatheredPlanks', seed=seed + index, segments=2, bow=0.004))
        for height in (0.42, 0.98, 1.32, 1.72):
            made.append(parts.spike((x + source.uniform(-0.02, 0.02), face, height + source.uniform(-0.012, 0.012)),
                                    (0.0, -1.0, 0.0), 0.017, 0.012, 'IronDark'))
    for index, height in enumerate((0.55, 1.5)):
        front = [(-half + 0.01, face - 0.014, height - 0.045), (half - 0.22, face - 0.014, height - 0.02),
                 (half - 0.22, face - 0.014, height + 0.02), (-half + 0.01, face - 0.014, height + 0.045)]
        back = [(x, face + 0.006, z) for x, _, z in front]
        made.append(parts.hexa(front, back, 'IronDark', chamfer=0.004, seed=seed + 30 + index))
        tip = [(half - 0.225, face - 0.014, height - 0.05), (half - 0.1, face - 0.012, height),
               (half - 0.1, face - 0.012, height + 0.002), (half - 0.225, face - 0.014, height + 0.05)]
        made.append(parts.hexa(tip, [(x, face + 0.006, z) for x, _, z in tip], 'IronDark', chamfer=0.003,
                               seed=seed + 34 + index))
        made.append(kit.tube((-half + 0.02, face - 0.03, height - 0.075), (-half + 0.02, face - 0.03, height + 0.075),
                             0.022, 'IronDark', segments=8, bevel=0.004))
        for x in (-0.42, -0.2, 0.02, 0.22):
            made.append(parts.spike((x, face - 0.014, height), (0.0, -1.0, 0.0), 0.014, 0.009, 'IronDark'))
    made.append(kit.cylinder(0.05, 0.012, (half - 0.2, face, 1.05), (90.0, 0.0, 0.0), 'IronDark', segments=10,
                             bevel=0.003))
    ring = [(half - 0.2 + 0.062 * math.sin(math.radians(turn)),
             face - 0.02 - 0.012 * abs(math.sin(math.radians(turn))),
             0.985 - 0.062 * math.cos(math.radians(turn)) + 0.062) for turn in range(0, 360, 45)]
    made.append(kit.pipe(ring, 0.008, 'IronDark', segments=6, closed=True))
    return made


def loop_slit(angle, low, high):
    """The cutter of an arrow loop in the tower: a narrow slit with a wider foot."""
    return [radial_box(angle, 0.11, TOWER - 0.75, TOWER + 0.5, low, high),
            radial_box(angle, 0.3, TOWER - 0.75, TOWER + 0.5, low - 0.02, low + 0.14)]


def loop_stones(angle, low, high, seed):
    """Dressed stones around an arrow loop of the tower."""
    source = parts.rng(seed)
    made = [face_block(angle, -0.36, 0.36, low - 0.2, low - 0.006, 0.045, seed, chamfer=0.018),
            face_block(angle, -0.33, 0.33, high + 0.006, high + 0.22, 0.035, seed + 1, chamfer=0.018)]
    courses = 3
    height = (high - low) / courses
    for course in range(courses):
        for direction in (-1, 1):
            wide = (course + (direction + 1) // 2) % 2 == 0
            width = (0.3 if wide else 0.2) + source.uniform(-0.015, 0.015)
            inner = 0.04 if course else 0.135
            x0, x1 = sorted((direction * inner, direction * (inner + width)))
            made.append(face_block(angle, x0, x1, low + course * height + 0.004, low + (course + 1) * height - 0.004,
                                   0.03 + source.uniform(0.0, 0.008), seed + 5 + course * 2 + direction))
    return made


def stone_ring(inner, outer, low, high, count, seed, skip=(), drop=('inner',), slope=0.0, segments=3, gap=0.12,
               chamfer=0.014, mat='StoneBlocks', sector=(0.0, 360.0), lost=0.0):
    """A course of curved stones around the tower. Skip is a list of (from, to) angles left open,
    lost the share of stones that are missing."""
    source = parts.rng(seed)
    made = []
    span = (sector[1] - sector[0]) / count
    for index in range(count):
        start, end = sector[0] + index * span, sector[0] + (index + 1) * span
        middle = (start + end) / 2.0
        if any(low_angle < middle % 360.0 < high_angle for low_angle, high_angle in skip):
            continue
        if source.random() < lost:
            continue
        push = source.uniform(-0.008, 0.008)
        lift = source.uniform(-0.006, 0.006)
        made.append(parts.arc_block(inner, outer + push, start + gap, end - gap, low + lift, high + lift, mat,
                                    segments=segments, chamfer=chamfer, seed=seed + index + 1, drop=drop,
                                    reference=WRAP['StoneBlocks'] / (2.0 * math.pi), top_slope=slope))
    return made


def corbels(seed, count=32, sector=(0.0, 360.0), low=8.2):
    """The ring of corbels that carries the parapet out beyond the tower face."""
    source = parts.rng(seed)
    outline = [(-0.12, 0.0), (0.0, 0.0), (0.1, 0.05), (0.155, 0.17), (0.165, 0.26), (0.26, 0.31), (0.3, 0.42),
               (0.3, 0.56), (-0.12, 0.56)]
    made = []
    for index in range(count):
        angle = (index + 0.5) * 360.0 / count
        if not sector[0] <= angle <= sector[1]:
            continue
        half = 0.12 + source.uniform(-0.0075, 0.0075)
        corbel = parts.outline_solid(outline, -half, half, 'StoneBlocks', seed=seed + index)
        made.append(kit.transform(corbel, polar(TOWER, angle, low), (0.0, 0.0, angle)))
    return made


def tower_parapet(states, seed, inner=2.3, outer=2.72, base=8.99, stubs=True):
    """The crenellated parapet of the tower from a state per merlon (eight of them, the first
    centred on 22.5 degrees): 'ok', 'nocap', 'half', 'kerb' or 'gone'. A crenel keeps its sill
    stone when both merlons beside it stand."""
    source = parts.rng(seed)
    reference = WRAP['StoneBlocks'] / (2.0 * math.pi)
    made = []
    period = 360.0 / len(states)
    merlon_span = 26.0
    for index, state in enumerate(states):
        middle = 22.5 + index * period
        start, end = middle - merlon_span / 2.0, middle + merlon_span / 2.0
        following = states[(index + 1) % len(states)]
        push = source.uniform(-0.008, 0.008)
        if state in ('ok', 'nocap'):
            made.append(parts.arc_block(inner, outer + push, start, end, base, 10.2, 'StoneBlocks', segments=4,
                                        chamfer=0.02, seed=seed + index * 9 + 1, drop=('bottom',),
                                        reference=reference))
            if state == 'ok':
                made.append(parts.arc_block(inner - 0.04, outer + 0.04, start - 0.7, end + 0.7, 10.19, 10.33,
                                            'StoneBlocks', segments=4, chamfer=0.016, seed=seed + index * 9 + 2,
                                            reference=reference, top_slope=0.07))
        elif state in ('half', 'kerb'):
            cuts = [0.0, 0.3, 0.55, 0.78, 1.0]
            heights = [1.05, 0.8, 0.62, 0.4] if state == 'half' else [0.3, 0.42, 0.22, 0.34]
            if source.random() < 0.5:
                heights.reverse()
            for piece in range(4):
                made.append(parts.arc_block(inner + source.uniform(0.0, 0.03), outer + source.uniform(-0.03, 0.0),
                                            start + merlon_span * cuts[piece] + 0.1,
                                            start + merlon_span * cuts[piece + 1] - 0.1, base,
                                            9.0 + heights[piece] + source.uniform(-0.04, 0.04), 'StoneBlocks',
                                            segments=1, chamfer=0.022, seed=seed + index * 9 + 3 + piece,
                                            drop=('bottom',), reference=reference))
                angle = start + merlon_span * (cuts[piece] + cuts[piece + 1]) / 2.0
                if heights[piece] < 1.0:
                    made.append(parts.rock((0.3, 0.24, 0.13),
                                           polar((inner + outer) / 2.0, angle, 9.0 + heights[piece] + 0.05),
                                           (source.uniform(-8.0, 8.0), 0.0, angle + source.uniform(-30.0, 30.0)),
                                           'StoneBlocks', seed + index * 9 + 30 + piece))
        if state == 'gone' or following == 'gone':
            if stubs and (state != 'gone' or following != 'gone'):
                for piece in range(2):
                    angle = end + 3.0 + piece * 6.5
                    made.append(parts.arc_block(inner, outer, angle - 3.0, angle + 3.0, base,
                                                9.0 + source.uniform(0.15, 0.4), 'StoneBlocks', segments=1,
                                                chamfer=0.022, seed=seed + index * 9 + 40 + piece, drop=('bottom',),
                                                reference=reference))
            continue
        crenel_start, crenel_end = end, middle + period - merlon_span / 2.0
        whole = state in ('ok', 'nocap') and following in ('ok', 'nocap')
        top = 9.55 if whole else 9.0 + source.uniform(0.3, 0.48)
        made.append(parts.arc_block(inner + 0.005, outer - 0.005, crenel_start - 0.2, crenel_end + 0.2, base, top,
                                    'StoneBlocks', segments=3, chamfer=0.018, seed=seed + index * 9 + 5,
                                    drop=('bottom', 'ends'), reference=reference))
        if whole:
            made.append(parts.arc_block(inner - 0.025, outer + 0.035, crenel_start + 0.15, crenel_end - 0.15, 9.545,
                                        9.64, 'StoneBlocks', segments=3, chamfer=0.012, seed=seed + index * 9 + 6,
                                        reference=reference, top_slope=0.045))
    return made


def tower_profile(top):
    """The outline of the tower body up to a height: skirt, battered foot, shaft with a band of
    rubble under the corbels."""
    points = [(2.75, -4.0, 'StoneBlocks'), (2.75, 0.0, 'StoneBlocks')]
    points += [(tower_radius(height), height, 'StoneBlocks') for height in (0.5, 1.0, 1.5)]
    points.append((TOWER, 1.56, 'StoneBlocks'))
    for height in (2.1, 2.7, 3.3, 3.9, 4.35, 4.9, 5.5, 6.0, 6.5, 7.0, 7.5, 8.3, 9.0):
        if height >= top - 0.2:
            break
        points.append((TOWER, height, 'CastleWall' if 6.45 < height < 7.45 else 'StoneBlocks'))
    points.append((TOWER, top, 'StoneBlocks'))
    return points


LOWER_LOOPS = ((40.0, 2.4, 3.7), (100.0, 2.45, 3.75), (160.0, 2.4, 3.7))
UPPER_LOOPS = ((10.0, 5.15, 6.35), (70.0, 5.2, 6.4), (130.0, 5.15, 6.35), (190.0, 5.2, 6.4), (DOOR, 4.95, 5.95))
TOWER_PATCHES = ((330.0, 3.0, 5, 1.1), (215.0, 5.3, 4, 0.9), (75.0, 4.6, 3, 0.7), (250.0, 2.6, 3, 0.6),
                 (20.0, 1.9, 4, 0.8), (130.0, 1.2, 3, 0.9))


def tower_body(top, seed, extra=()):
    """The cut body of a tower with its doorway, loops, putlog holes and lost facing."""
    body = shaft(tower_profile(top), seed, calm=(0.0, min(8.3, top - 0.1)))
    source = parts.rng(seed)
    cutters = [door_cutter()]
    for angle, low, high in LOWER_LOOPS + UPPER_LOOPS:
        cutters += loop_slit(angle, low, high)
    for angle, height, courses, width in TOWER_PATCHES:
        outline = patch_outline(0.0, height, courses, width, source, course=0.16)
        cutters.append(face_cutter(angle, outline, source.uniform(0.07, 0.11)))
    for height, start in ((2.0, 15.0), (4.75, 37.0), (6.85, 5.0)):
        for index in range(7):
            angle = start + index * 51.4
            if (abs((angle % 360.0) - DOOR) < 24.0 and height < 3.0) or height > top - 0.3:
                continue
            cutters.append(radial_box(angle, source.uniform(0.13, 0.16), TOWER - 0.3, TOWER + 0.5, height,
                                      height + source.uniform(0.14, 0.18), 'CastleWall'))
    cutters += list(extra)
    parts.cut(body, cutters, 50.0)
    return body


def tower_dressing(seed):
    """Everything on the tower face below the corbels: door, loops, the offset course above the
    batter and the string course between the two levels of loops."""
    made = door_dressing(seed + 100)
    made += plank_door(seed + 200)
    for index, (angle, low, high) in enumerate(LOWER_LOOPS + UPPER_LOOPS):
        made += loop_stones(angle, low, high, seed + 300 + index * 20)
    made += stone_ring(TOWER - 0.1, TOWER + 0.075, 1.43, 1.62, 20, seed + 500, skip=((DOOR - 27.0, DOOR + 27.0),),
                       slope=0.07)
    made += stone_ring(TOWER - 0.1, TOWER + 0.07, 4.27, 4.47, 20, seed + 540, skip=((DOOR - 9.0, DOOR + 9.0),),
                       slope=0.06, lost=0.06)
    return made


def tower():
    """CastleTower: a round corner tower with a corbelled, crenellated parapet."""
    made = [tower_body(9.0, 2)]
    made += tower_dressing(10)
    made += corbels(20)
    made += stone_ring(TOWER - 0.03, 2.74, 8.75, 9.0, 16, 30, drop=('inner',), chamfer=0.02)
    made += tower_parapet(['ok', 'ok', 'nocap', 'ok', 'half', 'ok', 'ok', 'ok'], 40)
    return parts.assemble(made, 'CastleTower')


def quad(bm, points, toward, layer, uvs, material=0):
    """Adds a four-sided face that looks toward a direction, with its UVs."""
    verts = [bm.verts.new(point) for point in points]
    face = bm.faces.new(verts)
    face.normal_update()
    pairs = list(zip(face.loops, uvs))
    if face.normal.dot(Vector(toward)) < 0.0:
        face.normal_flip()
    for loop, uv in pairs:
        loop[layer].uv = uv
    face.material_index = material
    return face


def break_height(angle, knots):
    """The height of the broken wall top at an angle, between (angle, height) knots."""
    angle %= 360.0
    for (start, low), (end, high) in zip(knots, knots[1:]):
        if start <= angle <= end:
            return low + (high - low) * (angle - start) / (end - start)
    return knots[-1][1]


def broken_ring(knots, seed, base=7.5, radii=(1.45, 1.95, TOWER), segments=48, course=0.22, top=9.0):
    """The broken wall top of the ruined tower: a ring wall that stands on the body and whose
    height steps up and down stone by stone, the core and the facing breaking differently.
    Returns the mesh and the height of every cell, as [inner, outer] per segment."""
    source = parts.rng(seed)
    heights = []
    for index in range(segments):
        angle = (index + 0.5) * 360.0 / segments
        target = break_height(angle, knots)
        if target >= top - 0.01:
            heights.append([top, top])
            continue
        outer = base + max(round((target - base + source.uniform(-0.12, 0.12)) / course), 0.4) * course
        inner = outer + source.choice((-1, 0, 0, 1, 1, 2)) * course
        heights.append([min(max(inner, base + 0.1), top) + source.uniform(-0.03, 0.03),
                        min(max(outer, base + 0.1), top) + source.uniform(-0.03, 0.03)])
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    wrap = WRAP['StoneBlocks']
    for index in range(segments):
        start, end = index * 360.0 / segments, (index + 1) * 360.0 / segments
        middle = polar(1.0, (start + end) / 2.0)
        inner, outer = heights[index]
        following = heights[(index + 1) % segments]
        quad(bm, [polar(radii[2], start, base), polar(radii[2], end, base), polar(radii[2], end, outer),
                  polar(radii[2], start, outer)], middle, layer,
             [(wrap * index / segments, base), (wrap * (index + 1) / segments, base),
              (wrap * (index + 1) / segments, outer), (wrap * index / segments, outer)], 0)
        arc = math.radians(start) * radii[0], math.radians(end) * radii[0]
        quad(bm, [polar(radii[0], start, base), polar(radii[0], end, base), polar(radii[0], end, inner),
                  polar(radii[0], start, inner)], (-middle[0], -middle[1], 0.0), layer,
             [(arc[0], base), (arc[1], base), (arc[1], inner), (arc[0], inner)], 1)
        for cell, height in enumerate((inner, outer)):
            corners = [polar(radii[cell], start, height), polar(radii[cell + 1], start, height),
                       polar(radii[cell + 1], end, height), polar(radii[cell], end, height)]
            quad(bm, corners, (0.0, 0.0, 1.0), layer, [(x, y) for x, y, _ in corners], 1)
            other = following[cell]
            if abs(other - height) > 1e-4:
                low, high = min(height, other), max(height, other)
                tangent = (-middle[1], middle[0], 0.0) if height > other else (middle[1], -middle[0], 0.0)
                quad(bm, [polar(radii[cell], end, low), polar(radii[cell + 1], end, low),
                          polar(radii[cell + 1], end, high), polar(radii[cell], end, high)], tangent, layer,
                     [(radii[cell], low), (radii[cell + 1], low), (radii[cell + 1], high), (radii[cell], high)], 1)
        if abs(inner - outer) > 1e-4:
            low, high = min(inner, outer), max(inner, outer)
            toward = (-middle[0], -middle[1], 0.0) if outer > inner else middle
            arc = math.radians(start) * radii[1], math.radians(end) * radii[1]
            quad(bm, [polar(radii[1], start, low), polar(radii[1], end, low), polar(radii[1], end, high),
                      polar(radii[1], start, high)], toward, layer,
                 [(arc[0], low), (arc[1], low), (arc[1], high), (arc[0], high)], 1)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    ring = kit.to_object(bm, 'BrokenRing', 'StoneBlocks', 50.0)
    ring.data.materials.append(kit.material('CastleWall'))
    return ring, heights


def splinters(at, direction, width, seed, count=4, mat='WoodWeathered'):
    """The torn end of a broken timber: a few long splinters."""
    source = parts.rng(seed)
    direction = Vector(direction).normalized()
    made = []
    for index in range(count):
        side = Vector((source.uniform(-1.0, 1.0), source.uniform(-1.0, 1.0), source.uniform(-1.0, 1.0)))
        side -= direction * side.dot(direction)
        start = Vector(at) + side * width * 0.3 - direction * 0.05
        end = start + direction * source.uniform(0.12, 0.3) + side * 0.02
        made.append(parts.timber(start, end, width * source.uniform(0.25, 0.4), width * source.uniform(0.2, 0.35),
                                 mat,
                                 segments=1, seed=seed + index, chamfer=0.004, taper=0.15,
                                 roll=source.uniform(0.0, 90.0)))
    return made


def tower_ruined():
    """CastleTowerRuined: the round tower with its top third broken away, cracked down one side,
    the stumps of its roof beams over the break."""
    base = 7.5
    crack_angle = 318.0
    outline = parts.crack_outline(parts.crack_path(0.0, base + 0.2, 2.9, 15, step=0.4), 16, wide=0.06)
    made = [tower_body(base, 2, extra=[face_cutter(crack_angle, outline, 0.35)])]
    made += tower_dressing(10)
    knots = [(0.0, 8.35), (15.0, 9.0), (165.0, 9.0), (188.0, 8.5), (208.0, 8.85), (230.0, 8.3), (255.0, 8.0),
             (280.0, 8.25), (300.0, 7.9), (318.0, 7.6), (332.0, 8.15), (346.0, 8.5), (360.0, 8.35)]
    ring, heights = broken_ring(knots, 21, base)
    made.append(ring)
    source = parts.rng(23)
    for index, (inner, outer) in enumerate(heights):
        angle = (index + 0.5) * 7.5
        for cell, height in enumerate((inner, outer)):
            if height < 8.95 and source.random() < 0.5:
                size = (source.uniform(0.26, 0.42), source.uniform(0.22, 0.34), source.uniform(0.12, 0.2))
                made.append(parts.rock(size, polar(1.7 + cell * 0.47 + source.uniform(-0.06, 0.06), angle,
                                                   height + 0.05),
                                       (source.uniform(-10.0, 10.0), source.uniform(-10.0, 10.0),
                                        angle + source.uniform(-25.0, 25.0)),
                                       'StoneBlocks' if cell and source.random() < 0.6 else 'CastleWall',
                                       300 + index * 2 + cell))
    made += corbels(20, sector=(17.0, 163.0))
    made += stone_ring(TOWER - 0.03, 2.74, 8.75, 9.0, 7, 30, drop=(), chamfer=0.02, sector=(16.0, 164.0))
    made += tower_parapet(['kerb', 'ok', 'nocap', 'half', 'gone', 'gone', 'gone', 'gone'], 40, stubs=False)
    for index, (x, reach, drop) in enumerate(((-0.95, 0.7, 0.0), (-0.35, 1.7, 0.05), (0.3, 1.15, 0.0),
                                              (0.92, 0.5, 0.02))):
        socket = math.sqrt(1.45 ** 2 - x ** 2) + 0.25
        start = (x, socket, 8.62)
        end = (x + source.uniform(-0.05, 0.05), socket - 0.25 - reach, 8.62 - drop - reach * 0.03)
        made.append(parts.timber(start, end, 0.2, 0.23, 'WoodWeathered', segments=3, bow=0.02, seed=60 + index,
                                 chamfer=0.016, sag=0.02 * reach))
        made += splinters(end, Vector(end) - Vector(start), 0.2, 70 + index * 5)
    fallen_start, fallen_end = (0.55, 1.15, 8.5), (0.2, -1.75, 8.06)
    made.append(parts.timber(fallen_start, fallen_end, 0.2, 0.22, 'WoodWeathered', segments=3, bow=0.025, seed=66,
                             chamfer=0.016, roll=12.0))
    made += splinters(fallen_end, Vector(fallen_end) - Vector(fallen_start), 0.2, 95)
    made.append(parts.timber((-1.1, -0.4, base + 0.12), (0.6, -0.9, base + 0.16), 0.19, 0.21, 'WoodWeathered',
                             segments=2, bow=0.02, seed=67, chamfer=0.016, roll=30.0))
    for index in range(16):
        size = (source.uniform(0.25, 0.5), source.uniform(0.2, 0.4), source.uniform(0.12, 0.24))
        made.append(parts.rock(size, polar(source.uniform(0.2, 1.25), source.uniform(0.0, 360.0),
                                           base + size[2] * 0.4),
                               (source.uniform(-12.0, 12.0), source.uniform(-12.0, 12.0), source.uniform(0.0, 180.0)),
                               'CastleWall' if index % 3 else 'StoneBlocks', 400 + index))
    return parts.assemble(made, 'CastleTowerRuined')


PLATFORM = (4.5, 5.0, 1.4)
COPING_REACH = 0.07


def platform_side(index):
    """Returns the middle, the direction along and the outward direction of a platform side."""
    half_x, half_y, _ = PLATFORM
    return (((0.0, -half_y), (1.0, 0.0), (0.0, -1.0), half_x), ((half_x, 0.0), (0.0, 1.0), (1.0, 0.0), half_y),
            ((0.0, half_y), (-1.0, 0.0), (0.0, 1.0), half_x),
            ((-half_x, 0.0), (0.0, -1.0), (-1.0, 0.0), half_y))[index]


def keep_platform():
    """KeepPlatform: the base of a vanished keep, a paved platform behind dressed retaining walls
    with a coping course and shallow buttresses."""
    half_x, half_y, top = PLATFORM
    source = parts.rng(71)
    bm = parts.grid_box(parts.spread(-half_x, half_x, 1.5), parts.spread(-half_y, half_y, 1.5),
                        [-4.0, 0.25, 0.75, 1.22])
    for vert in bm.verts:
        if 0.0 < vert.co.z < 1.2:
            away = Vector((vert.co.x / half_x if abs(abs(vert.co.x) - half_x) < 1e-4 else 0.0,
                           vert.co.y / half_y if abs(abs(vert.co.y) - half_y) < 1e-4 else 0.0, 0.0))
            if 0.5 < away.length < 1.2:
                vert.co += away * parts.wave(vert.co, 0.4, 3) * 0.012
    bm.normal_update()
    kit.box_uv(bm)
    body = kit.to_object(bm, 'Body', 'StoneBlocks')
    cutters = []
    for side, along, height, courses, width in ((0, -2.6, 0.45, 3, 0.9), (0, 2.9, 0.62, 2, 0.6),
                                                (1, -0.4, 0.5, 3, 1.0),
                                                (2, 2.6, 0.4, 4, 1.1), (3, 3.3, 0.55, 2, 0.7),
                                                (3, -2.9, 0.38, 3, 0.8)):
        middle, direction, outward, half = platform_side(side)
        outline = patch_outline(along, height, courses, width, source, course=0.17)
        solid = parts.outline_solid(outline, -half_y - 0.3, -half_y + source.uniform(0.07, 0.1), 'CastleWall')
        if side == 0:
            cutters.append(solid)
        else:
            reach = (half_y if side == 2 else half_x) - half_y
            kit.transform(solid, at=(0.0, -reach, 0.0))
            cutters.append(kit.transform(solid, rot=(0.0, 0.0, side * 90.0)))
    parts.cut(body, cutters)
    made = [body]
    corners = [(-half_x, -half_y), (half_x, -half_y), (half_x, half_y), (-half_x, half_y)]
    path = []
    for index, (start, end) in enumerate(zip(corners, corners[1:] + corners[:1])):
        steps = 6
        path += [(start[0] + (end[0] - start[0]) * step / steps, start[1] + (end[1] - start[1]) * step / steps)
                 for step in range(steps)]
    plinth = [(0.085, -4.0), (0.085, 0.2), (0.065, 0.25), (0.0, 0.285), (-0.05, 0.285)]
    made.append(parts.sweep(plinth, path, 'StoneBlocks', closed=True, wobble=(0.006, 0.6, 2)))
    for side in range(4):
        middle, direction, outward, half = platform_side(side)
        count = 4
        for index in range(count):
            along = -half + 0.62 + index * (2.0 * half - 1.24) / (count - 1)
            width = 0.86 + source.uniform(-0.05, 0.05)
            profile = [(-0.06, -4.0), (0.2, -4.0), (0.2, 0.2), (0.175, 0.27), (0.15, 0.3),
                       (0.15, 0.98 + source.uniform(-0.03, 0.03)), (-0.06, 1.15)]
            near = [(profile_out, height) for profile_out, height in profile]
            buttress = parts.outline_solid(near, along - width / 2.0, along + width / 2.0, 'StoneBlocks', axis='x',
                                           bevel=0.016, seed=700 + side * 10 + index)
            kit.transform(buttress, at=(0.0, half_y if side in (0, 2) else half_x, 0.0))
            kit.transform(buttress, rot=(0.0, 0.0, 90.0))
            kit.transform(buttress, rot=(0.0, 0.0, 90.0 + side * 90.0))
            made.append(buttress)
    for index, (x, y) in enumerate(corners):
        for course in range(4):
            long_x = (course + index) % 2 == 0
            size = (0.5 if long_x else 0.3, 0.3 if long_x else 0.5, 0.2)
            proud = 0.018
            at = (x - math.copysign(size[0] / 2.0 - proud, x), y - math.copysign(size[1] / 2.0 - proud, y),
                  0.3 + 0.02 + course * 0.215 + 0.1)
            drop = ('x-' if x > 0 else 'x+', 'y-' if y > 0 else 'y+')
            made.append(parts.stone(size, at, mat='StoneBlocks', jitter=0.005, seed=750 + index * 4 + course,
                                    drop=drop,
                                    chamfer=0.014))
    width = 0.5
    for side in range(4):
        middle, direction, outward, half = platform_side(side)
        along = -half + width - COPING_REACH
        end = half - (width - COPING_REACH)
        while along < end - 0.01:
            length = min(source.uniform(0.85, 1.3), end - along)
            if end - (along + length) < 0.45:
                length = end - along
            broken = source.random() < 0.12
            reach = (0.0 if broken else COPING_REACH) + source.uniform(-0.004, 0.004)
            center = along + length / 2.0
            at = (middle[0] + direction[0] * center + outward[0] * (reach - width / 2.0),
                  middle[1] + direction[1] * center + outward[1] * (reach - width / 2.0), top - 0.1)
            size = (length - 0.007, width, 0.2)
            made.append(parts.stone(size, at, (0.0, 0.0, side * 90.0 + source.uniform(-0.25, 0.25)), 'CarvedStone',
                                    0.014 if not broken else 0.028, 0.0, 800 + side * 40 + int(center * 7.0)))
            along += length
    for index, (x, y) in enumerate(corners):
        size = width + COPING_REACH + 0.004
        at = (x - math.copysign(size / 2.0 - COPING_REACH - 0.004, x),
              y - math.copysign(size / 2.0 - COPING_REACH - 0.004, y),
              top - 0.1)
        made.append(parts.stone((size, size, 0.2), at, mat='CarvedStone', chamfer=0.016, seed=790 + index))
    inset = width - COPING_REACH + 0.002
    bm = bmesh.new()
    xs = parts.spread(-half_x + inset, half_x - inset, 2.0)
    ys = parts.spread(-half_y + inset, half_y - inset, 2.0)
    grid = [[bm.verts.new((x, y, top)) for x in xs] for y in ys]
    for row in range(len(ys) - 1):
        for column in range(len(xs) - 1):
            bm.faces.new((grid[row][column], grid[row][column + 1], grid[row + 1][column + 1], grid[row + 1][column]))
    bm.normal_update()
    kit.box_uv(bm)
    made.append(kit.to_object(bm, 'Paving', 'StoneTiles'))
    return parts.assemble(made, 'KeepPlatform')


def keep_steps():
    """KeepSteps: a stair of seven worn steps for the keep platform, between two low cheek walls
    with raked copings. It stands against the platform at x = 0 and reaches the ground at 2.8."""
    source = parts.rng(91)
    made = []
    rise, going, top, half = 0.2, 0.4, PLATFORM[2], 2.5
    for step in range(7):
        back = step * going if step else COPING_REACH + 0.012
        front = (step + 1) * going
        height = top - step * rise
        y = -half
        while y < half - 0.01:
            length = min(source.uniform(1.3, 2.1), half - y)
            if half - (y + length) < 0.8:
                length = half - y
            lift = source.uniform(-0.003, 0.003) if step else 0.0
            sections = []
            count = max(int(round(length / 0.36)), 2)
            for index in range(count + 1):
                at_y = y + 0.003 + (length - 0.006) * index / count
                wear = 0.013 * math.exp(-(at_y / 1.25) ** 2)
                wear *= 0.75 + 0.25 * parts.wave((at_y, step * 3.1, 0.0), 1.3, 7)
                wear += 0.003 * (parts.wave((at_y * 2.0, step * 5.0, 2.0), 1.0, 9) + 1.0)
                nose = front - wear * 0.9
                sections.append([(back - 0.03, at_y, height - 0.24), (back - 0.03, at_y, height + lift),
                                 (front - 0.16, at_y, height + lift - wear * 0.25),
                                 (nose - 0.034, at_y, height + lift - wear * 0.8),
                                 (nose - 0.013, at_y, height + lift - 0.006 - wear),
                                 (nose - 0.003, at_y, height + lift - 0.018 - wear),
                                 (nose, at_y, height + lift - 0.036 - wear), (nose - 0.004, at_y, height - 0.24)])
            made.append(parts.loft(sections, 'CarvedStone', closed=False, caps=True, along_v=False, recalc=True,
                                   smooth=45.0, uv_offset=(source.uniform(0.0, 3.0), source.uniform(0.0, 3.0))))
            y += length
    made.append(parts.stone((0.1, 2.0 * half, 4.05), (2.8 - 0.05, 0.0, -1.975), mat='StoneBlocks', chamfer=0.0,
                            drop=('x-', 'y-', 'y+', 'z-', 'z+'), shift=False))
    line = lambda x: top + 0.4 - (rise / going) * (x - going)
    for side in (-1.0, 1.0):
        low, high = sorted((side * (half + 0.015), side * (half + 0.275)))
        outline = [(0.0, -4.0), (2.8, -4.0), (2.8, line(2.42)), (2.42, line(2.42)), (going, line(going)),
                   (0.0, line(going))]
        made.append(parts.outline_solid(outline, low, high, 'StoneBlocks', bevel=0.016, seed=95))
        pieces = [(0.0, going + 0.02), (going + 0.03, 1.08), (1.09, 1.76), (1.77, 2.41), (2.42, 2.83)]
        for index, (start, end) in enumerate(pieces):
            level = index in (0, len(pieces) - 1)
            base_start = line(going) if index == 0 else line(2.42) if level else line(start)
            base_end = base_start if level else line(end)
            thick = 0.075 + source.uniform(-0.004, 0.004)
            y_low, y_high = low - 0.028, high + 0.028
            front = [(start + 0.003, y_low, base_start), (end - 0.003, y_low, base_end),
                     (end - 0.003, y_low, base_end + thick), (start + 0.003, y_low, base_start + thick)]
            back = [(x, y_high, z) for x, _, z in front]
            made.append(parts.hexa(front, back, 'CarvedStone', chamfer=0.014, seed=96 + index + int(side) * 7))
    return parts.assemble(made, 'KeepSteps')


SCAR = ('StoneBlocks', 'CarvedStone')


def shaft_radius(height, base=0.5, top=0.435, low=0.54, high=2.95):
    """The radius of a pillar shaft at a height, with a slight swelling (entasis)."""
    t = min(max((height - low) / (high - low), 0.0), 1.0)
    return base - (base - top) * t ** 1.7


def pillar_base(seed):
    """The foot of a pillar: an eight-sided plinth with its skirt and a moulded base."""
    made = []
    corners = [(0.75 * math.cos(math.radians(22.5 + 45.0 * index)),
                0.75 * math.sin(math.radians(22.5 + 45.0 * index)))
               for index in range(8)]
    plinth = parts.outline_solid(corners, -1.5, 0.28, 'CarvedStone', axis='z', bevel=0.02, seed=seed)
    parts.cut(plinth, [chip((0.66, 0.3, 0.27), (0.3, 0.3, 0.2), seed + 1),
                       chip((-0.5, -0.56, 0.24), (0.22, 0.2, 0.16), seed + 2)],
              60.0, SCAR)
    made.append(plinth)
    profile = [(0.3, 0.27), (0.6, 0.275), (0.635, 0.29), (0.65, 0.318), (0.65, 0.35), (0.635, 0.378), (0.6, 0.392),
               (0.572, 0.397), (0.558, 0.412), (0.557, 0.432), (0.57, 0.447), (0.587, 0.458), (0.592, 0.473),
               (0.584, 0.488), (0.564, 0.497), (0.534, 0.502), (0.512, 0.516), (0.505, 0.545), (0.3, 0.545)]
    made.append(kit.lathe(profile, 24, 'CarvedStone', cap=False, smooth=55.0))
    return made


def chip(at, size, seed):
    """A cutter that knocks a chip off a carved stone."""
    source = parts.rng(seed)
    return parts.rock(size, at, (source.uniform(0.0, 90.0), source.uniform(0.0, 90.0), source.uniform(0.0, 90.0)),
                      SCAR[0], seed, extra=4, pull=0.4)


def drum(low, high, seed, chips=0, band=False):
    """One drum of a pillar shaft, a little out of line with its neighbours, with chipped edges."""
    source = parts.rng(seed)
    profile = [(0.0, low), (shaft_radius(low) - 0.014, low), (shaft_radius(low), low + 0.016)]
    steps = 3
    for step in range(1, steps):
        height = low + (high - low) * step / steps
        profile.append((shaft_radius(height), height))
    profile += [(shaft_radius(high), high - 0.016), (shaft_radius(high) - 0.014, high), (0.0, high)]
    piece = kit.lathe(profile, 24, 'CarvedStone', smooth=55.0)
    if chips:
        cutters = []
        for index in range(chips):
            angle = source.uniform(0.0, 360.0)
            height = source.choice((low, high)) + source.uniform(-0.03, 0.03)
            reach = shaft_radius(height) + source.uniform(0.0, 0.05)
            cutters.append(chip(polar(reach, angle, height), (source.uniform(0.18, 0.34), source.uniform(0.16, 0.3),
                                                              source.uniform(0.14, 0.26)), seed + 10 + index))
        parts.cut(piece, cutters, 55.0, SCAR)
    made = [piece]
    if band:
        made += carved_band(low + (high - low) * 0.56, low + (high - low) * 0.94)
    turn = source.uniform(0.0, 360.0)
    shift = (source.uniform(-0.007, 0.007), source.uniform(-0.007, 0.007), 0.0)
    for part in made:
        kit.transform(part, at=shift, rot=(0.0, 0.0, turn))
    return made


def carved_band(low, high, count=14):
    """A carved band around a pillar: two raised fillets with a row of faceted lozenges between."""
    made = []
    for height in (low, high):
        radius = shaft_radius(height)
        made.append(kit.lathe([(radius - 0.01, height - 0.034), (radius + 0.014, height - 0.022),
                               (radius + 0.02, height), (radius + 0.014, height + 0.022),
                               (radius - 0.01, height + 0.034)], 24, 'CarvedStone', cap=False, smooth=55.0))
    bm = bmesh.new()
    middle = (low + high) / 2.0
    radius = shaft_radius(middle)
    tall = (high - low) / 2.0 - 0.045
    wide = 360.0 / count / 2.0 * 0.86
    for index in range(count):
        angle = (index + 0.5) * 360.0 / count
        peak = bm.verts.new(polar(radius + 0.032, angle, middle))
        tips = [bm.verts.new(polar(radius - 0.004, angle + wide, middle)),
                bm.verts.new(polar(radius - 0.004, angle, middle + tall)),
                bm.verts.new(polar(radius - 0.004, angle - wide, middle)),
                bm.verts.new(polar(radius - 0.004, angle, middle - tall))]
        for corner in range(4):
            bm.faces.new((peak, tips[corner], tips[(corner + 1) % 4]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    kit.box_uv(bm)
    made.append(kit.to_object(bm, 'Lozenges', 'CarvedStone', 20.0))
    return made


def break_cutter(height, tilt, turn, seed, rough=0.13, size=1.8, count=8):
    """A cutter with a rough, faceted underside that breaks a pillar off above a height, at an
    angle, the way stone snaps."""
    bm = bmesh.new()
    grid = []
    for row in range(count + 1):
        line = []
        for column in range(count + 1):
            x, y = (column / count - 0.5) * size, (row / count - 0.5) * size
            lift = (parts.wave((x * 1.4, y * 1.4, 0.0), 1.0, seed) * rough
                    + parts.wave((x * 4.0, y * 4.0, 1.0), 1.0, seed + 1) * rough * 0.45)
            line.append(bm.verts.new((x, y, lift)))
        grid.append(line)
    for row in range(count):
        for column in range(count):
            bm.faces.new((grid[row][column], grid[row][column + 1], grid[row + 1][column + 1]))
            bm.faces.new((grid[row][column], grid[row + 1][column + 1], grid[row + 1][column]))
    rim = ([grid[0][column] for column in range(count)] + [grid[row][count] for row in range(count)]
           + [grid[count][column] for column in range(count, 0, -1)] + [grid[row][0] for row in range(count, 0, -1)])
    lid = [bm.verts.new((vert.co.x, vert.co.y, 3.0)) for vert in rim]
    for index in range(len(rim)):
        following = (index + 1) % len(rim)
        bm.faces.new((rim[index], rim[following], lid[following], lid[index]))
    bm.faces.new(lid)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    kit.box_uv(bm)
    cutter = kit.to_object(bm, 'Break', SCAR[0])
    kit.transform(cutter, rot=(tilt, 0.0, 0.0))
    return kit.transform(cutter, at=(0.0, 0.0, height), rot=(0.0, 0.0, turn))


DRUMS = ((0.54, 1.16), (1.16, 1.75), (1.75, 2.36), (2.36, 2.95))


def cushion_ring(reach, power, height, count=32):
    """A ring between a circle (power 2) and a square (high power), for a cushion capital."""
    ring = []
    for index in range(count):
        turn = 2.0 * math.pi * (index + 0.5) / count
        cos, sin = math.cos(turn), math.sin(turn)
        scale = reach / (abs(cos) ** power + abs(sin) ** power) ** (1.0 / power)
        ring.append((scale * cos, scale * sin, height))
    return ring


def capital(seed):
    """The damaged capital of the tall pillar: a necking ring, a cushion that swells from the
    round shaft to the square, and a thick abacus with a corner broken away."""
    top = shaft_radius(2.95)
    made = [kit.lathe([(top - 0.02, 2.9), (top + 0.022, 2.915), (top + 0.034, 2.94), (top + 0.022, 2.965),
                       (top - 0.02, 2.98)], 24, 'CarvedStone', cap=False, smooth=55.0)]
    rings = []
    for step in range(7):
        t = step / 6.0
        rings.append(cushion_ring(top + 0.005 + (0.585 - top) * math.sin(t * math.pi / 2.0) ** 0.9,
                                  2.0 + 7.0 * t ** 2.2,
                                  2.95 + 0.3 * t))
    rings.append(cushion_ring(0.585, 9.0, 3.32))
    cushion = parts.loft(rings, 'CarvedStone', closed=True, caps=True, along_v=True, smooth=50.0)
    parts.cut(cushion, [chip((0.52, -0.5, 3.14), (0.46, 0.42, 0.36), seed),
                        chip((-0.58, 0.25, 3.08), (0.26, 0.3, 0.22), seed + 1),
                        chip((0.1, 0.62, 3.28), (0.3, 0.2, 0.16), seed + 3)], 50.0, SCAR)
    made.append(cushion)
    outline = [(-0.63, -0.63), (0.26, -0.63), (0.36, -0.52), (0.52, -0.45), (0.63, -0.27), (0.63, 0.63),
               (-0.63, 0.63)]
    abacus = parts.outline_solid(outline, 3.3, 3.5, 'CarvedStone', axis='z', bevel=0.024, seed=seed + 2)
    parts.cut(abacus, [chip((-0.62, 0.64, 3.36), (0.3, 0.26, 0.2), seed + 5),
                       chip((-0.66, -0.2, 3.5), (0.2, 0.36, 0.16), seed + 6)],
              60.0, SCAR)
    made.append(abacus)
    return made


def pillar(height, seed):
    """A pillar of the old colonnade: whole with its capital (3.5), broken off at an angle or a
    stump."""
    made = pillar_base(seed)
    whole = height > 3.0
    cutter = None if whole else break_cutter(height - (0.15 if height > 1.5 else 0.04), 26.0 if height > 1.5 else 10.0,
                                             40.0 + seed * 31.0, seed + 5)
    for index, (low, high) in enumerate(DRUMS):
        if low >= height:
            break
        pieces = drum(low, high, seed + index * 100, chips=2 if index != 1 else 1, band=index == 0)
        if cutter is not None and high > height - 0.85:
            parts.cut(pieces[0], [kit.copy(cutter)], 55.0, SCAR)
        made += pieces
    if cutter is not None:
        bpy.data.objects.remove(cutter)
    if whole:
        made += capital(seed + 900)
    return made


def pillar_tall():
    """PillarTall: a standing pillar with its damaged capital."""
    return parts.assemble(pillar(3.5, 1), 'PillarTall')


def pillar_mid():
    """PillarMid: a pillar broken off at an angle two meters up."""
    return parts.assemble(pillar(2.0, 2), 'PillarMid')


def pillar_stump():
    """PillarStump: a broken stump with a fallen piece of drum leaning against it."""
    made = pillar(1.3, 3)
    low, high = DRUMS[2]
    piece = kit.lathe([(0.0, low), (shaft_radius(low) - 0.014, low), (shaft_radius(low), low + 0.016),
                       (shaft_radius(high), high - 0.016), (shaft_radius(high) - 0.014, high), (0.0, high)], 24,
                      'CarvedStone', smooth=55.0)
    breaker = break_cutter(high - 0.24, 34.0, 200.0, 77)
    parts.cut(piece, [breaker, chip(polar(0.5, 80.0, low), (0.32, 0.28, 0.26), 78)], 55.0, SCAR)
    kit.transform(piece, at=(0.0, 0.0, -(low + high) / 2.0))
    kit.transform(piece, at=(0.93, 0.16, 0.3), rot=(14.0, 62.0, 20.0))
    made.append(piece)
    return parts.assemble(made, 'PillarStump')
