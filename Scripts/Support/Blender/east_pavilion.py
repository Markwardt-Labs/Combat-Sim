# Supports Scripts/MakeAssets.cs and is not run directly. Builds the open worship hall of the
# shrine: four columns, tie and head beams, bracket sets, coffered ceiling, double eaves with
# exposed rafters and a tiled hip-and-gable roof. The front of the hall is its -X side.
import math

import bmesh
import bpy
from mathutils import Vector

import east_common as common
import kit

COLUMN = 5.0
COLUMN_TOP = 4.2
EAVE = 7.25
EAVE_Z = 5.32
RIDGE_Z = 9.0
GABLE = 3.5
GABLE_WALL = 3.05
TIE_Z = 3.0
TIE_DEPTH = 0.42
HEAD_Z = 3.82
HEAD_DEPTH = 0.43
BLOCK_Z = 4.25
ARM_Z = 4.47
PURLIN_Z = 4.85
KETA_TOP = 5.09
OUTER = 5.6
SLOPE = math.tan(math.radians(8.0))
KIOI = 6.36
FLY_SLOPE = math.tan(math.radians(3.0))
CEILING = 4.66
ROWS_FRONT = [7.25, 6.95, 6.55, 6.05, 5.45, 4.75, 4.1, 3.5, 2.9, 2.3, 1.7, 1.1, 0.5, 0.0]
ROWS_SIDE = [7.25, 6.95, 6.55, 6.05, 5.45, 4.75, 4.1, 3.5, 3.05]
FRAME = 'PaintVermilion'
DARK = 'WoodDark'


def lift(out, along):
    """Returns how far the eaves rise toward the corners at a point that lies `out` from the
    middle of the hall across a side and `along` that side."""
    reach = min(max((out - COLUMN) / (EAVE - COLUMN), 0.0), 1.0)
    return 0.42 * reach ** 1.3 * min(abs(along) / max(out, 1e-6), 1.0) ** 3


def roof_height(out, along):
    """Returns the height of the tiles: a slope that hangs in a curve from the ridge to the eave
    and turns up toward the corners."""
    fraction = (EAVE - out) / EAVE
    fade = min(max((out - 3.6) / (EAVE - 3.6), 0.0), 1.0) ** 1.5
    return (EAVE_Z + (RIDGE_Z - EAVE_Z) * (0.45 * fraction + 0.55 * fraction * fraction)
            + 0.42 * fade * (min(abs(along), EAVE) / EAVE) ** 3)


def slope_length(out):
    """Returns the distance along the roof from the eave up to `out`, for the tile texture."""
    total, steps = 0.0, max(int((EAVE - out) / 0.05), 1)
    for step in range(steps):
        a = EAVE - (EAVE - out) * step / steps
        b = EAVE - (EAVE - out) * (step + 1) / steps
        total += math.hypot(a - b, roof_height(a, 0.0) - roof_height(b, 0.0))
    return total


def rafter_low(out, along):
    """Returns the height of the underside of the lower rafters."""
    return KETA_TOP - (out - COLUMN) * SLOPE + lift(out, along)


def flying_low(out, along):
    """Returns the height of the underside of the flying rafters, which lie on the eave beam."""
    return KETA_TOP - (KIOI - COLUMN) * SLOPE + 0.19 - (out - 6.3) * FLY_SLOPE + lift(out, along)


def camber(along, rise):
    """Returns the upward bow of a beam between two columns."""
    return rise * max(0.0, 1.0 - (along / COLUMN) ** 2)


def turned_copies(parts, turns=(0, 1, 2, 3)):
    """Returns the parts turned around the middle of the hall by quarter turns: the parts
    themselves for turn 0 and copies for the other turns."""
    result = []
    for turn in turns:
        if turn != 0:
            result += [kit.copy(part, rot=(0.0, 0.0, 90.0 * turn)) for part in parts]
    if 0 in turns:
        return parts + result
    for part in parts:
        bpy.data.objects.remove(part)
    return result


def bearing_block(size, height, at, turn=0.0, chamfer=0.0, curved=False):
    """A bearing block of a bracket set: square, with its lower part drawn in."""
    radius = size / math.sqrt(2.0)
    if curved:
        profile = [(0.64 * radius, 0.0), (0.7 * radius, 0.16 * height), (0.86 * radius, 0.34 * height),
                   (radius, 0.44 * height), (radius, height)]
    else:
        profile = [(0.7 * radius, 0.0), (radius, 0.42 * height), (radius, height)]
    return common.turned(profile, 4, DARK, at, (0.0, 0.0, turn), phase=math.pi / 4.0, chamfer=chamfer, smooth=30.0,
                         name='Block')


def bracket_arm(length, width, height, at, turn, nose=0.45):
    """A bracket arm: flat on top, its underside curving up to both ends. It runs along X before
    it is turned around Z by `turn` degrees."""
    half = length / 2.0
    outline = [(-half, height), (-half, nose * height), (-0.84 * half, 0.2 * height), (-0.66 * half, 0.06 * height),
               (-0.44 * half, 0.0), (0.44 * half, 0.0), (0.66 * half, 0.06 * height), (0.84 * half, 0.2 * height),
               (half, nose * height), (half, height)]
    angle = math.radians(turn)
    return common.slab(outline, width, at, (0.0, 0.0, turn), DARK, 0.0, grain=(math.cos(angle), math.sin(angle), 0.0),
                       name='Arm')


def column_parts():
    """Returns one column on its plinth at (+5, +5): stone plinth, tapering post, brass shoe."""
    at = (COLUMN, COLUMN, 0.0)
    plinth = common.turned([(0.5, -0.02), (0.5, 0.055), (0.475, 0.09), (0.44, 0.1), (0.44, 0.15), (0.415, 0.175),
                            (0.3, 0.18)], 24, 'CarvedStone', at, cap=False, name='Plinth')
    common.lumpy(plinth, 0.007, 3.5, seed=3)
    common.chip(plinth, (COLUMN + 0.46, COLUMN + 0.1, 0.04), (0.8, 0.3, 0.5))
    heights = [0.16, 0.9, 1.7, 2.5, 3.3, 4.0, 4.3]

    def radius(height):
        return 0.33 - 0.03 * (height / COLUMN_TOP) ** 1.5

    post = kit.lathe([(radius(height), height) for height in heights], 24, FRAME, at=at, cap=False, name='Column')
    shoe = kit.lathe([(0.342, 0.172), (0.348, 0.2), (0.346, 0.3), (0.337, 0.318), (0.325, 0.322)], 24, 'Brass', at=at,
                     cap=False, name='Shoe')
    band = kit.lathe([(0.308, 2.86), (0.316, 2.875), (0.316, 2.95), (0.308, 2.965)], 24, 'Brass', at=at, cap=False,
                     name='Band')
    return [plinth, post, shoe, band]


def tie_beam():
    """Returns the lower tie beam of the +X side, which pierces both columns, with its wedges."""
    reach = COLUMN + 0.78
    path = [(COLUMN, reach * (index / 14.0 * 2.0 - 1.0), 0.0) for index in range(15)]
    path = [(x, y, TIE_Z + TIE_DEPTH / 2.0 + camber(y, 0.05)) for x, y, _ in path]
    parts = [common.loft(common.sweep(path, common.rect(0.22, TIE_DEPTH, 0.016), side=(-1.0, 0.0, 0.0)), FRAME, 'Tie',
                         ends=0.016)]
    for sign in (-1, 1):
        for across in (-0.055, 0.055):
            outline = [(0.0, 0.0), (sign * 0.2, 0.0), (sign * 0.2, 0.07), (0.0, 0.03)]
            parts.append(common.slab(outline, 0.08,
                                     (COLUMN + across, sign * (COLUMN + 0.26), TIE_Z + TIE_DEPTH - 0.004),
                                     (0.0, 0.0, 90.0), FRAME, 0.0, grain=(0.0, 1.0, 0.0), name='Wedge'))
    return parts


def head_beam():
    """Returns the head beam of the +X side at the column tops: a deep beam with a slight bow whose
    ends pass the corner columns and are cut to a nose with a brass cap and a brass boss on both faces."""
    reach = COLUMN + 0.98
    stations = [-reach, -reach + 0.09, -reach + 0.24, -reach + 0.42, -5.5] + [
        -4.6 + 9.2 * index / 8.0 for index in range(9)] + [5.5, reach - 0.42, reach - 0.24, reach - 0.09, reach]

    def section(index):
        beyond = max(0.0, (abs(stations[index]) - 5.5) / (reach - 5.5))
        cut = 0.2 * beyond ** 1.6 + 0.05 * math.sin(beyond * math.pi)
        return common.rect(0.26, HEAD_DEPTH - cut, 0.016, low=cut)

    path = [(COLUMN, y, HEAD_Z + camber(y, 0.04)) for y in stations]
    parts = [common.loft(common.sweep(path, section, side=(-1.0, 0.0, 0.0)), FRAME, 'Head', ends=0.016)]
    for sign in (-1, 1):
        cap = [(COLUMN, sign * (reach - 0.16), HEAD_Z), (COLUMN, sign * (reach + 0.012), HEAD_Z)]
        low = [0.12, 0.2]
        rings = common.sweep(cap, lambda index: common.rect(0.285, HEAD_DEPTH - low[index] + 0.025, 0.02,
                                                           low=low[index] - 0.012), side=(-sign, 0.0, 0.0))
        parts.append(common.loft(rings, 'Brass', 'NoseCap', ends=0.01))
        for face in (-1, 1):
            parts.append(common.turned([(0.085, 0.0), (0.085, 0.014), (0.03, 0.032), (0.0, 0.05)], 6,
                                       'Brass', (COLUMN + face * 0.13, sign * (COLUMN + 0.47), HEAD_Z + 0.22),
                                       (0.0, face * 90.0, 0.0), cap=False, smooth=30.0, name='Rosette'))
    return parts


def beam_struts():
    """Returns what stands between the tie beam and the head beam of the +X side: short struts and
    a frog-leg strut in the middle."""
    parts = []
    for along in (-3.4, -1.7, 1.7, 3.4):
        low = TIE_Z + TIE_DEPTH + camber(along, 0.05) - 0.01
        high = HEAD_Z + camber(along, 0.04) + 0.01
        parts.append(common.block((0.14, 0.17, high - low), (COLUMN, along, low), mat=FRAME, chamfer=0.012,
                                  grain=(0.0, 0.0, 1.0), foot=True, name='Strut'))
        parts.append(kit.box((0.2, 0.26, 0.05), (COLUMN, along, low + 0.005), mat=FRAME, bevel=0.0, foot=True))
    low = TIE_Z + TIE_DEPTH + 0.04
    height = HEAD_Z + 0.03 - low
    outer = [(-0.56, 0.0), (-0.5, 0.2), (-0.34, 0.44), (-0.18, 0.76), (-0.1, 1.0), (0.1, 1.0), (0.18, 0.76),
             (0.34, 0.44), (0.5, 0.2), (0.56, 0.0)]
    inner = [(0.4, 0.0), (0.33, 0.14), (0.2, 0.32), (0.09, 0.6), (0.0, 0.7), (-0.09, 0.6), (-0.2, 0.32),
             (-0.33, 0.14), (-0.4, 0.0)]
    outline = [(x, z * height) for x, z in outer + inner]
    parts.append(common.slab(outline, 0.1, (COLUMN, 0.0, low), (0.0, 0.0, 90.0), DARK, 0.0, name='FrogLeg'))
    return parts


def bracket_set(along):
    """Returns a bracket set that stands on the head beam of the +X side: big block, an arm in the
    wall and one across it, and the small blocks that carry the purlins."""
    base = BLOCK_Z + camber(along, 0.04)
    parts = [bearing_block(0.46, 0.29, (COLUMN, along, base), chamfer=0.008, curved=True),
             bracket_arm(1.3, 0.15, 0.2, (COLUMN, along, ARM_Z), 90.0),
             bracket_arm(1.36, 0.15, 0.2, (COLUMN + 0.14, along, ARM_Z), 0.0)]
    for x, y in ((COLUMN, along - 0.5), (COLUMN, along), (COLUMN, along + 0.5), (OUTER, along)):
        parts.append(bearing_block(0.23, 0.19, (x, y, ARM_Z + 0.2)))
    return parts


def corner_brackets():
    """Returns the bracket set on the column at (+5, +5): arms in both walls and one on the
    diagonal that carries the crossing outer purlins."""
    parts = [bearing_block(0.5, 0.29, (COLUMN, COLUMN, BLOCK_Z), chamfer=0.008, curved=True),
             bracket_arm(1.56, 0.15, 0.2, (COLUMN, COLUMN, ARM_Z), 90.0),
             bracket_arm(1.56, 0.15, 0.2, (COLUMN, COLUMN, ARM_Z + 0.008), 0.0),
             bracket_arm(2.3, 0.15, 0.2, (COLUMN + 0.2, COLUMN + 0.2, ARM_Z - 0.016), 45.0)]
    for x, y, turn in ((COLUMN, COLUMN - 0.6, 0.0), (COLUMN - 0.6, COLUMN, 0.0), (COLUMN, COLUMN, 0.0),
                       (COLUMN, OUTER, 0.0), (OUTER, COLUMN, 0.0), (OUTER, OUTER, 45.0)):
        parts.append(bearing_block(0.23 if turn == 0.0 else 0.27, 0.19, (x, y, ARM_Z + 0.2), turn))
    return parts


def purlins():
    """Returns the purlins of the +X side: the one over the wall and the outer one on the bracket
    arms, both passing the corners, and the plaster between the bracket sets under them."""
    wall = [(COLUMN, 6.2 * (index / 8.0 * 2.0 - 1.0), PURLIN_Z + 0.12) for index in range(9)]
    outer = [(OUTER, y, rafter_low(OUTER, y) - 0.1) for y in [6.42 * (index / 10.0 * 2.0 - 1.0) for index in range(11)]]
    parts = [common.loft(common.sweep(wall, common.rect(0.2, 0.24, 0.014), side=(-1.0, 0.0, 0.0)), FRAME, 'Keta',
                         ends=0.014),
             common.loft(common.sweep(outer, common.rect(0.19, 0.2, 0.014), side=(-1.0, 0.0, 0.0)), FRAME, 'Degeta',
                         ends=0.014)]
    parts.append(kit.box((0.08, 2.0 * COLUMN, PURLIN_Z - BLOCK_Z + 0.2), (COLUMN, 0.0, (PURLIN_Z + BLOCK_Z) / 2.0),
                         mat='PlasterWhite', bevel=0.0, name='Infill'))
    parts.append(kit.box((0.05, 2.0 * COLUMN + 0.05, 0.16), (COLUMN, 0.0, KETA_TOP + 0.06), mat='PlasterWhite',
                         bevel=0.0, name='Blocking'))
    return parts


def rafters(low, start, end, width, depth, pitch, name):
    """Returns one layer of the rafters of the +X side with their pale end caps. A rafter runs
    square to the eave from `start` (or from the hip, at the corners) out to `end`."""
    timber = bmesh.new()
    caps = bmesh.new()
    count = int(EAVE / pitch)
    for index in range(-count, count):
        along = (index + 0.5) * pitch
        inner = max(start, abs(along) + 0.03)
        if end - inner < 0.2:
            continue
        ring = []
        for out in (inner, end):
            base = low(out, along)
            ring.append([Vector((out, along - width / 2.0, base)), Vector((out, along + width / 2.0, base)),
                         Vector((out, along + width / 2.0, base + depth)),
                         Vector((out, along - width / 2.0, base + depth))])
        near = [timber.verts.new(point) for point in ring[0]]
        far = [timber.verts.new(point) for point in ring[1]]
        timber.faces.new((near[0], near[1], far[1], far[0]))
        timber.faces.new((near[1], near[2], far[2], far[1]))
        timber.faces.new((near[3], near[0], far[0], far[3]))
        caps.faces.new([caps.verts.new(point) for point in ring[1]])
    return [common.sheet(timber, DARK, name, grain=(1.0, 0.0, 0.0)), common.sheet(caps, 'PlasterWhite', name + 'Caps')]


def soffit(low, depth, start, end, name):
    """Returns the boards that lie on a layer of rafters of the +X side, seen from below."""
    stations = sorted(set([-end, end, -start, start] + [index * 0.5 for index in range(-14, 15)
                                                        if abs(index * 0.5) < end]))
    rings = []
    for along in stations:
        inner = max(start, abs(along))
        rings.append([Vector((inner, along, low(inner, along) + depth)), Vector((end, along, low(end, along) + depth))])
    return common.loft(rings, DARK, name, closed=False, smooth=60.0, weighted=False, flip=True)


def eave_boards():
    """Returns the long boards of the eave of the +X side: the eave beam on the tips of the lower
    rafters, tall enough to fill the gaps between the flying rafters that lie in it, and the edge
    board on the tips of the flying rafters."""
    parts = []
    stations = [-7.2, -6.7, -6.0, -5.2, -4.2, -3.0, -1.5, 0.0, 1.5, 3.0, 4.2, 5.2, 6.0, 6.7, 7.2]
    beam = [(KIOI, y, rafter_low(KIOI, y) + 0.12) for y in [-KIOI - 0.08] + stations[2:-2] + [KIOI + 0.08]]
    parts.append(common.loft(common.sweep(beam, common.rect(0.17, 0.2, 0.01, low=-0.015), side=(-1.0, 0.0, 0.0)),
                             DARK, 'EaveBeam'))
    edge = [(7.11, y, flying_low(7.11, y) + 0.1) for y in stations]
    board = [(0.1, -0.015), (-0.085, -0.015), (-0.105, 0.095), (0.1, 0.095)]
    parts.append(common.loft(common.sweep(edge, board, side=(-1.0, 0.0, 0.0)), DARK, 'EdgeBoard', smooth=35.0))
    return parts


def hip_rafter():
    """Returns the hip rafter of the corner at (+5, +5) in two tiers, with a brass cap on its tip."""
    parts = []
    for start, end, low, size in ((4.75, 6.56, rafter_low, (0.16, 0.2)), (6.2, 7.3, flying_low, (0.15, 0.17))):
        path = [(out, out, low(out, out) - 0.05) for out in [start + (end - start) * index / 5.0 for index in range(6)]]
        rings = common.sweep(path, common.rect(size[0], size[1], 0.012, low=0.0), side=(-1.0, 1.0, 0.0))
        parts.append(common.loft(rings, DARK, 'HipRafter', ends=0.01))
        tip = [Vector(path[-1]).lerp(Vector(path[-2]), 0.38),
               Vector(path[-1]) + (Vector(path[-1]) - Vector(path[-2])) * 0.03]
        rings = common.sweep(tip, common.rect(size[0] + 0.02, size[1] + 0.02, 0.014, low=-0.01), side=(-1.0, 1.0, 0.0))
        parts.append(common.loft(rings, 'Brass', 'HipCap', ends=0.008))
    return parts


def ceiling():
    """Returns the coffered ceiling that closes the hall under the roof: boards, a grid of ribs with
    brass studs where they cross, and a rail along the walls."""
    reach = COLUMN - 0.04
    bm = bmesh.new()
    bm.faces.new([bm.verts.new(point) for point in ((-reach, -reach, CEILING), (-reach, reach, CEILING),
                                                    (reach, reach, CEILING), (reach, -reach, CEILING))])
    parts = [common.sheet(bm, DARK, 'CeilingBoards', grain=(0.0, 1.0, 0.0))]
    lines = [-4.7 + 0.94 * index for index in range(11)]
    for index, line in enumerate(lines):
        edge = index in (0, len(lines) - 1)
        width, depth = (0.16, 0.15) if edge else (0.075, 0.09)
        parts.append(kit.box((width, 2.0 * reach, depth), (line, 0.0, CEILING - depth / 2.0 + 0.01), mat=DARK,
                             bevel=0.0, grain=(0.0, 1.0, 0.0)))
        parts.append(kit.box((2.0 * reach, width, depth), (0.0, line, CEILING - depth / 2.0 + 0.017), mat=DARK,
                             bevel=0.0, grain=(1.0, 0.0, 0.0)))
    studs = bmesh.new()
    for x in lines[1:-1]:
        for y in lines[1:-1]:
            tip = studs.verts.new((x, y, CEILING - 0.115))
            ring = [studs.verts.new((x + 0.05 * a, y + 0.05 * b, CEILING - 0.079))
                    for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))]
            for corner in range(4):
                studs.faces.new((tip, ring[(corner + 1) % 4], ring[corner]))
    parts.append(common.sheet(studs, 'Brass', 'Studs', smooth=20.0))
    return parts


def tile_sheet(rows, limit, name, columns=24):
    """Returns the tiled surface of the slope on the +X side: a grid over the given distances from
    the middle, as wide at each of them as limit says (out to the hips or to the verge)."""
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    lengths = [slope_length(out) for out in rows]
    grid = []
    for out in rows:
        reach = limit(out)
        grid.append([(bm.verts.new((out, along, roof_height(out, along))), along)
                     for along in [reach * (2.0 * column / columns - 1.0) for column in range(columns + 1)]])
    for row in range(len(rows) - 1):
        for column in range(columns):
            corners = [(row, column), (row, column + 1), (row + 1, column + 1), (row + 1, column)]
            face = bm.faces.new([grid[r][c][0] for r, c in corners])
            for loop, (r, c) in zip(face.loops, corners):
                loop[layer].uv = (grid[r][c][1], lengths[r])
    return kit.to_object(bm, name, 'RoofTiles', 60.0)


def tile_ribs(rows, top, name, pitch=0.29, half=0.062, height=0.055):
    """Returns the rows of round cover tiles that run up the slope on the +X side, each from the
    eave to top(along), and the round end tiles that close them at the eave."""
    ribs = bmesh.new()
    ends = bmesh.new()
    layer = kit.uv_layer(ribs)
    count = int(EAVE / pitch)
    for index in range(-count, count):
        along = (index + 0.5) * pitch
        stop = top(along)
        if abs(along) > EAVE - 0.14 or EAVE - stop < 0.35:
            continue
        previous = None
        for out in [value for value in rows if value > stop + 0.08] + [stop]:
            ring = [ribs.verts.new((out, along - half, roof_height(out, along - half) - 0.006)),
                    ribs.verts.new((out, along, roof_height(out, along) + height)),
                    ribs.verts.new((out, along + half, roof_height(out, along + half) - 0.006))]
            travel = slope_length(out)
            if previous is not None:
                for a, b in ((0, 1), (1, 2)):
                    face = ribs.faces.new((previous[0][a], previous[0][b], ring[b], ring[a]))
                    places = ((a, previous[1]), (b, previous[1]), (b, travel), (a, travel))
                    for loop, (column, v) in zip(face.loops, places):
                        loop[layer].uv = (along + (column - 1) * half, v)
            previous = (ring, travel)
        center = Vector((EAVE, along, roof_height(EAVE, along) + 0.016))
        front, back = [], []
        for step in range(6):
            angle = math.pi / 3.0 * step
            offset = Vector((0.0, 0.072 * math.cos(angle), 0.072 * math.sin(angle)))
            front.append(ends.verts.new(center + offset + Vector((0.03, 0.0, 0.0))))
            back.append(ends.verts.new(center + offset * 1.05 - Vector((0.07, 0.0, 0.0))))
        ends.faces.new(front)
        ends.faces.new(back[::-1])
        for step in range(6):
            following = (step + 1) % 6
            ends.faces.new((front[step], back[step], back[following], front[following]))
    return [kit.to_object(ribs, name, 'RoofTiles', 100.0), common.sheet(ends, 'RoofTiles', name + 'Ends', smooth=35.0)]


def tile_edge():
    """Returns the thick edge of the tiles above the edge board of the +X side, mitred at the corners."""
    rings = []
    for along in [EAVE * (index / 24.0 * 2.0 - 1.0) for index in range(25)]:
        rings.append([Vector((7.2, min(max(along, -7.2), 7.2), flying_low(7.11, along) + 0.19)),
                      Vector((EAVE, along, roof_height(EAVE, along)))])
    return common.loft(rings, 'RoofTiles', 'TileEdge', closed=False, smooth=60.0, weighted=False, flip=True)


def ridge_section(scale=1.0):
    """Returns the outline of a ridge of stacked tiles: flat courses that step in and out under a
    round top tile."""
    half = [(0.17, 0.0), (0.17, 0.08), (0.2, 0.085), (0.2, 0.12), (0.15, 0.125), (0.15, 0.2), (0.18, 0.205),
            (0.18, 0.24), (0.13, 0.245), (0.13, 0.33), (0.155, 0.335), (0.155, 0.37), (0.1, 0.375), (0.1, 0.41),
            (0.075, 0.455), (0.03, 0.485)]
    if scale < 1.0:
        half = [(0.15, 0.0), (0.15, 0.09), (0.175, 0.095), (0.175, 0.13), (0.12, 0.135), (0.12, 0.2), (0.14, 0.205),
                (0.14, 0.235), (0.085, 0.24), (0.085, 0.27), (0.06, 0.31), (0.025, 0.33)]
    return half + [(-a, b) for a, b in reversed(half)]


def ridge_end(at, turn, scale=1.0, spout=True):
    """Returns the ornament that closes the end of a ridge: an upright tile plate with horns and a
    boss (the big ones also with eyes and a jaw), and above it a round tile that points out. It
    faces +Y before it is turned."""
    half = [(0.14, 0.0), (0.42, 0.02), (0.5, 0.14), (0.4, 0.3), (0.46, 0.46), (0.36, 0.6), (0.42, 0.8), (0.3, 0.74),
            (0.2, 0.86), (0.1, 0.8), (0.0, 0.94)]
    big = scale >= 1.0
    if not big:
        half = [(0.14, 0.0), (0.44, 0.03), (0.48, 0.2), (0.4, 0.42), (0.42, 0.8), (0.24, 0.72), (0.0, 0.94)]
    outline = [(0.0, 0.12)] + half + [(-x, z) for x, z in reversed(half[:-1])]
    outline = [(x * scale, z * scale) for x, z in outline]
    parts = [common.slab(outline, 0.11 * scale, (0.0, 0.0, 0.0), mat='RoofTiles', chamfer=0.012 if big else 0.0,
                         name='Ogre')]
    parts.append(common.ball(0.16 * scale, (0.0, 0.05 * scale, 0.4 * scale), 'RoofTiles', 8 if big else 6,
                            5 if big else 4, (1.0, 0.6, 1.0)))
    if big:
        for side in (-1, 1):
            parts.append(common.ball(0.07, (side * 0.2, 0.05, 0.6), 'RoofTiles', 6, 4, (1.0, 0.7, 1.0)))
        parts.append(common.block((0.42, 0.07, 0.07), (0.0, 0.06, 0.19), mat='RoofTiles', chamfer=0.01))
    if spout:
        parts.append(kit.tube((0.0, -0.25 * scale, 0.7 * scale), (0.0, 0.42 * scale, 0.92 * scale), 0.08 * scale,
                              'RoofTiles', 8, bevel=0.012 * scale))
    for part in parts:
        kit.transform(part, at, (0.0, 0.0, turn))
    return parts


def main_ridge():
    """Returns the ridge of the roof: stacked tiles along Y that sag a little, with an ornament at
    both ends."""
    reach = GABLE + 0.1
    path = [(0.0, y, RIDGE_Z - 0.09 - 0.045 * (1.0 - (y / reach) ** 2)) for y in
            [reach * (index / 6.0 * 2.0 - 1.0) for index in range(7)]]
    rings = common.sweep(path, ridge_section(), side=(-1.0, 0.0, 0.0))
    parts = [common.loft(rings, 'RoofTiles', 'Ridge', smooth=30.0, weighted=False, swap_uv=True)]
    for sign in (-1, 1):
        parts += ridge_end((0.0, sign * (reach + 0.04), RIDGE_Z - 0.3), 0.0 if sign > 0 else 180.0)
    return parts


def hip_ridge():
    """Returns the ridge that runs down the hip to the corner at (+7.25, +7.25), with its ornament."""
    path = [(out, out, roof_height(out, out) - 0.035) for out in (7.08, 6.6, 6.05, 5.45, 4.75, 4.1, 3.5, 3.2)]
    rings = common.sweep(path, ridge_section(0.7), side=(1.0, -1.0, 0.0))
    parts = [common.loft(rings, 'RoofTiles', 'HipRidge', smooth=30.0, weighted=False, swap_uv=True)]
    parts += ridge_end((7.14, 7.14, roof_height(7.14, 7.14) - 0.12), -45.0, 0.62)
    return parts


def verge(sign):
    """Returns what finishes one side edge of the slope on the +X side above the hips: the ridge
    that runs down beside the gable, the thick edge of the tiles and the barge board under it."""
    along = sign * (GABLE - 0.42)
    path = [(out, along, roof_height(out, along) - 0.035) for out in (4.15, 3.3, 2.4, 1.5, 0.7, 0.1)]
    rings = common.sweep(path, ridge_section(0.7), side=(0.0, -1.0, 0.0))
    parts = [common.loft(rings, 'RoofTiles', 'VergeRidge', smooth=30.0, weighted=False, swap_uv=True)]
    parts += ridge_end((4.2, along, roof_height(4.2, along) - 0.1), -90.0, 0.55, spout=False)
    stations = [3.75, 3.5, 2.9, 2.3, 1.7, 1.1, 0.5, 0.0]
    edge = [[Vector((out, sign * GABLE, roof_height(out, GABLE))),
             Vector((out, sign * (GABLE - 0.01), roof_height(out, GABLE) - 0.12))] for out in stations]
    parts.append(common.loft(edge, 'RoofTiles', 'VergeEdge', closed=False, smooth=60.0, weighted=False,
                             flip=sign < 0))
    board = []
    for out in stations:
        high = roof_height(out, GABLE) - 0.1
        low = high - 0.32 - 0.1 * out / GABLE
        board.append([Vector((out, sign * (GABLE - 0.105), high)), Vector((out, sign * (GABLE - 0.015), high)),
                      Vector((out, sign * (GABLE - 0.015), low)), Vector((out, sign * (GABLE - 0.105), low))])
    parts.append(common.loft(board, FRAME, 'BargeBoard', smooth=30.0, weighted=False))
    for out, size in ((2.75, 0.3), (1.45, 0.2), (0.16, 0.3)):
        high = roof_height(out, GABLE) - 0.1
        deep = 0.34 + 0.1 * out / GABLE
        slope = math.degrees(math.atan2(roof_height(out - 0.1, GABLE) - roof_height(out + 0.1, GABLE), 0.2))
        parts.append(kit.box((size, 0.012, deep), (out, sign * (GABLE - 0.011), high - deep / 2.0 + 0.01),
                             (0.0, slope, 0.0), 'Brass', bevel=0.0, name='BoardPlate'))
    return parts


def gable():
    """Returns the gable at the +Y end of the roof: plastered wall with a beam and struts, the
    boards under the verge, the pendant under the peak and the flashing on the roof below."""
    foot = roof_height(GABLE_WALL, 0.0)
    stations = [GABLE_WALL - 0.01, 2.6, 2.0, 1.4, 0.8, 0.3]
    line = [(x, roof_height(x, GABLE_WALL) - 0.03) for x in stations] + [(0.0, RIDGE_Z - 0.03)]
    line += [(-x, z) for x, z in reversed(line[:-1])]
    bm = bmesh.new()
    face = bm.faces.new([bm.verts.new((x, GABLE_WALL, z))
                         for x, z in [(-GABLE_WALL - 0.05, foot - 0.06), (GABLE_WALL + 0.05, foot - 0.06)] + line])
    face.normal_update()
    if face.normal.y < 0.0:
        face.normal_flip()
    parts = [common.sheet(bm, 'PlasterWhite', 'GableWall')]
    parts.append(common.block((5.1, 0.12, 0.2), (0.0, GABLE_WALL + 0.03, foot + 0.07), mat=FRAME, chamfer=0.012,
                              grain=(1.0, 0.0, 0.0), foot=True))
    parts.append(common.block((0.2, 0.1, RIDGE_Z - foot - 0.3), (0.0, GABLE_WALL + 0.03, foot + 0.26), mat=FRAME,
                              chamfer=0.012, grain=(0.0, 0.0, 1.0), foot=True))
    for sign in (-1, 1):
        parts.append(common.block((0.14, 0.09, roof_height(1.3, GABLE_WALL) - foot - 0.3),
                                  (sign * 1.3, GABLE_WALL + 0.025, foot + 0.26), mat=FRAME, chamfer=0.01,
                                  grain=(0.0, 0.0, 1.0), foot=True))
    under = [[Vector((x, GABLE_WALL - 0.03, roof_height(abs(x), GABLE) - 0.1)),
              Vector((x, GABLE - 0.1, roof_height(abs(x), GABLE) - 0.1))]
             for x in (-3.5, -2.9, -2.3, -1.7, -1.1, -0.5, 0.0, 0.5, 1.1, 1.7, 2.3, 2.9, 3.5)]
    parts.append(common.loft(under, DARK, 'VergeSoffit', closed=False, smooth=60.0, weighted=False))
    flashing = [(x, GABLE_WALL + 0.1, foot - 0.03) for x in (-GABLE_WALL - 0.2, 0.0, GABLE_WALL + 0.2)]
    section = [(-0.12, 0.0), (0.12, 0.0), (0.1, 0.08), (0.04, 0.13), (-0.04, 0.13), (-0.1, 0.08)]
    parts.append(common.loft(common.sweep(flashing, section, side=(0.0, 1.0, 0.0)), 'RoofTiles', 'Flashing',
                             smooth=50.0, weighted=False, swap_uv=True))
    pendant = [(-0.13, 0.0), (-0.32, -0.1), (-0.42, -0.28), (-0.26, -0.31), (-0.21, -0.44), (-0.1, -0.54),
               (0.0, -0.7), (0.1, -0.54), (0.21, -0.44), (0.26, -0.31), (0.42, -0.28), (0.32, -0.1), (0.13, 0.0)]
    at = (0.0, GABLE + 0.025, RIDGE_Z - 0.14)
    parts.append(common.slab(pendant, 0.07, at, mat=DARK, chamfer=0.01, name='Pendant'))
    parts.append(common.turned([(0.1, 0.0), (0.1, 0.014), (0.04, 0.034), (0.0, 0.05)], 6, 'Brass',
                               (0.0, GABLE + 0.06, RIDGE_Z - 0.36), (-90.0, 0.0, 0.0), cap=False, smooth=30.0))
    return parts


def front_rope():
    """Returns the big straw rope that hangs under the tie beam of the front (-X) side, the cords
    that carry it, and the points under it where streamers and tassels hang."""
    reach = 3.7

    def thick(y):
        return 0.065 + 0.115 * math.cos(0.5 * math.pi * y / reach) ** 1.5

    def line(y):
        beam = TIE_Z + camber(y, 0.05)
        return Vector((-COLUMN, y, beam - 0.045 - thick(y) - 0.11 * (1.0 - (y / reach) ** 2) ** 2))

    count = 84
    ys = [reach * (index / count * 2.0 - 1.0) for index in range(count + 1)]
    points = [line(y) for y in ys]
    total = sum((b - a).length for a, b in zip(points, points[1:]))
    marks = [0.0]
    for a, b in zip(points, points[1:]):
        marks.append(marks[-1] + (b - a).length / total)

    def radius(fraction):
        index = min(range(len(marks)), key=lambda item: abs(marks[item] - fraction))
        return thick(ys[index])

    parts = [common.rope(points, radius, pitch=1.05, name='Shimenawa')]
    for y in (-3.35, -1.75, 0.0, 1.75, 3.35):
        middle = line(y)
        top = TIE_Z + camber(y, 0.05) + TIE_DEPTH + 0.02
        low = middle.z - thick(y) - 0.012
        wide = thick(y) + 0.014
        loop = []
        for step in range(12):
            angle = 2.0 * math.pi * step / 12
            height = (top + low) / 2.0 + (top - low) / 2.0 * math.sin(angle)
            blend = min(max((height - (TIE_Z - 0.05)) / 0.1, 0.0), 1.0)
            half = wide + (0.128 - wide) * blend
            loop.append((-COLUMN + half * math.copysign(abs(math.cos(angle)) ** 0.6, math.cos(angle)),
                         y + 0.02 * math.sin(angle * 2.0), height))
        parts.append(common.cord(loop, 0.017, 'Rope', sides=4, closed=True))
    hangers = {'streamers': [], 'tassels': []}
    for key, places in (('streamers', (-2.6, -0.9, 0.9, 2.6)), ('tassels', (-1.75, 0.0, 1.75))):
        for y in places:
            point = line(y)
            hangers[key].append((point.x, y, point.z - thick(y) * 0.93))
    return parts, hangers


def front_tablet():
    """Returns the framed name tablet that hangs under the eave in the middle of the front."""
    parts = [common.block((1.3, 0.035, 0.62), (0.0, 0.0, 0.0), mat=DARK, chamfer=0.0, grain=(1.0, 0.0, 0.0)),
             common.block((1.02, 0.02, 0.4), (0.0, -0.022, 0.0), mat=DARK, chamfer=0.008, grain=(1.0, 0.0, 0.0)),
             common.block((1.46, 0.075, 0.08), (0.0, -0.005, 0.35), mat='Brass', chamfer=0.012),
             common.block((1.42, 0.075, 0.075), (0.0, -0.005, -0.345), mat='Brass', chamfer=0.012),
             common.block((0.075, 0.07, 0.62), (-0.672, -0.005, 0.0), mat='Brass', chamfer=0.012),
             common.block((0.075, 0.07, 0.62), (0.672, -0.005, 0.0), mat='Brass', chamfer=0.012)]
    for part in parts:
        kit.transform(part, (-OUTER - 0.16, 0.0, 4.36), (0.0, 14.0, -90.0))
    for along in (-0.5, 0.5):
        parts.append(common.cord([(-OUTER - 0.02, along, 4.84), (-OUTER - 0.1, along, 4.72)], 0.012, 'Brass', sides=4))
    return parts


def roof():
    """Returns the whole tiled roof: four slopes with their cover tiles, eave edges, ridges, hips,
    gables and ornaments."""
    wide = [tile_sheet(ROWS_FRONT, lambda out: max(out, GABLE), 'Slope'), tile_edge()]
    wide += tile_ribs(ROWS_FRONT, lambda along: 0.0 if abs(along) < GABLE - 0.02 else abs(along), 'Ribs')
    for sign in (-1, 1):
        wide += verge(sign)
    narrow = [tile_sheet(ROWS_SIDE, lambda out: out, 'SideSlope'), tile_edge()]
    narrow += tile_ribs(ROWS_SIDE, lambda along: max(abs(along), GABLE_WALL), 'SideRibs')
    parts = turned_copies(wide, (0, 2)) + turned_copies(narrow, (1, 3))
    parts += turned_copies(hip_ridge()) + turned_copies(gable(), (0, 2)) + main_ridge()
    return parts


def build_shrine_pavilion():
    """The open worship hall on the podium of the shrine."""
    kit.reset()
    columns = turned_copies(column_parts())
    corner = corner_brackets() + hip_rafter()
    side = tie_beam() + head_beam() + beam_struts() + purlins() + eave_boards()
    for along in (-2.5, 0.0, 2.5):
        side += bracket_set(along)
    side += rafters(rafter_low, 4.93, 6.42, 0.09, 0.12, 0.26, 'Rafters')
    side += rafters(flying_low, 6.3, 7.14, 0.08, 0.1, 0.26, 'FlyingRafters')
    side.append(soffit(rafter_low, 0.12, 4.93, 6.42, 'Soffit'))
    side.append(soffit(flying_low, 0.1, 6.3, 7.13, 'FlyingSoffit'))
    frame = turned_copies(corner) + turned_copies(side) + ceiling()
    tiles = roof()
    rope, hangers = front_rope()
    rope += front_tablet()
    for part in frame + tiles + rope:
        common.lumpy(part, 0.03, 0.11, seed=4)
    notes = ['%s hang at %s' % (key, ', '.join('(%.2f, %.2f, %.2f)' % point for point in points))
             for key, points in hangers.items()]
    low = rafter_low(OUTER, 2.5) - 0.2
    notes.append('lanterns hang under the outer purlins at (+-%.2f, +-1.25 and +-3.75, %.2f) and '
                 '(+-1.25 and +-3.75, +-%.2f, %.2f), and under the hip rafter tips at (+-7.05, +-7.05, %.2f)' % (
                     OUTER, low, OUTER, low, flying_low(7.05, 7.05) - 0.06))
    parts = columns + frame + tiles + rope
    result = common.finish('ShrinePavilion', parts, views=((-55.0, 8.0), (-90.0, 3.0), (-140.0, 25.0), (0.0, 6.0)),
                           size=(1200, 750), notes=notes)
    if common.OPTIONS['preview']:
        common.shoot_from('ShrinePavilion_inside', (-2.5, -1.5, 1.7), (5.0, 5.0, 4.4), 18.0)
        common.shoot_from('ShrinePavilion_eave', (-6.6, -4.0, 1.6), (-5.6, 5.5, 5.0), 20.0)
        common.shoot_from('ShrinePavilion_approach', (-13.0, -3.0, 0.4), (0.0, 0.5, 5.0), 24.0)
        common.shoot_from('ShrinePavilion_gable', (4.0, 15.0, 2.0), (0.0, 3.0, 7.2), 30.0)
        common.shoot_from('ShrinePavilion_corner', (-8.6, -9.4, 1.7), (-5.2, -5.2, 4.7), 40.0)
        common.shoot_from('ShrinePavilion_ridge', (-9.0, 9.0, 12.5), (0.0, 3.0, 8.6), 60.0)
        common.shoot_from('ShrinePavilion_hip', (11.0, 12.5, 11.0), (4.2, 4.0, 6.4), 45.0)
    return result
