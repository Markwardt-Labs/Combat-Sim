# Supports Scripts/MakeAssets.cs and is not run directly. Builds the torii gate of the shrine and
# the small swaying pieces that hang from straw ropes: the paper streamer and the straw tassel.
import math

import bmesh
from mathutils import Matrix, Vector

import east_common as common
import kit

POST_X = 2.48
POST_LEAN = math.radians(2.0)
LINTEL_Z = 4.64
LINTEL_RISE = 0.24
LINTEL_HALF = 4.5
STRAW_UV = (3.0, 0.6)


def post_radius(height):
    """Returns the radius of a torii post at a height along it."""
    return 0.275 - 0.045 * height / 4.7


def post_center(side, height):
    """Returns the x of the axis of the leaning post on a side (-1 or 1) at a height."""
    return side * (POST_X - height * math.tan(POST_LEAN))


def lintel_rise(x):
    """Returns how far the lintels of the torii curve up at x."""
    return LINTEL_RISE * (abs(x) / LINTEL_HALF) ** 2.6


def lintel(section, half, mat, slant, name, steps=26):
    """Lofts a section along the upturned line of the torii lintels, with slanted end cuts."""
    rings = []
    for index in range(steps + 1):
        x = half * math.sin((index / steps - 0.5) * math.pi)
        slope = math.copysign(LINTEL_RISE * 2.6 / LINTEL_HALF * (abs(x) / LINTEL_HALF) ** 1.6, x)
        tangent = Vector((1.0, 0.0, slope)).normalized()
        normal = Vector((-slope, 0.0, 1.0)).normalized()
        base = Vector((x, 0.0, LINTEL_Z + lintel_rise(x)))
        shear = -slant if index == 0 else slant if index == steps else 0.0
        rings.append([base + Vector((0.0, a, 0.0)) + normal * b + tangent * (b * shear) for a, b in section])
    return common.loft(rings, mat, name, ends=0.012)


def torii_post(side, random):
    """Returns the parts of one post: skirted plinth, black sleeve and the leaning post."""
    matrix = Matrix.Translation((side * POST_X, 0.0, 0.0)) @ Matrix.Rotation(-side * POST_LEAN, 4, 'Y')
    heights = [0.12, 0.7, 1.4, 2.1, 2.8, 3.5, 4.2, 4.78]
    post = kit.lathe([(post_radius(height), height) for height in heights], 24, 'PaintVermilion', matrix=matrix,
                     name='Post')
    common.lumpy(post, 0.007, 0.7, seed=3 + side)
    low, high = post_radius(0.18) + 0.022, post_radius(0.72) + 0.022
    sleeve = kit.lathe([(low + 0.004, 0.16), (low + 0.006, 0.3), (high, 0.695), (high - 0.008, 0.712),
                        (high - 0.03, 0.716)], 24, 'PaintBlack', matrix=matrix, cap=False, name='Sleeve')
    plinth = kit.lathe([(0.55, -1.5), (0.56, 0.0), (0.565, 0.045), (0.545, 0.095), (0.49, 0.15), (0.41, 0.19),
                        (0.33, 0.212), (0.25, 0.22)], 24, 'CarvedStone', at=(side * POST_X, 0.0, 0.0), cap=False,
                       name='Plinth')
    common.lumpy(plinth, 0.014, 2.6, seed=11 + side, floor=-0.2)
    common.chip(plinth, (side * POST_X + 0.44 * side, -0.27 * side, 0.09), (0.75 * side, -0.45 * side, 0.5))
    wraps = []
    for turn in range(2):
        height = 0.52 + 0.035 * turn + random.uniform(-0.004, 0.004)
        radius = post_radius(height) + 0.03
        wraps.append(common.cord([matrix @ Vector((radius * math.cos(angle), radius * math.sin(angle),
                                                   height + 0.006 * math.sin(angle * 2.0 + turn)))
                                  for angle in [2.0 * math.pi * step / 14 for step in range(14)]],
                                 0.011, 'Rope', sides=4, closed=True))
    return [post, sleeve, plinth] + wraps


def torii_tie(random):
    """Returns the tie beam that pierces both posts, with its wedges."""
    height = 3.55
    reach = abs(post_center(1, height)) + post_radius(height) + 0.5
    path = [(reach * (index / 10.0 * 2.0 - 1.0), 0.0, height - 0.012 * math.sin(index * 0.9) * (index % 3 == 1))
            for index in range(11)]
    parts = [common.loft(common.sweep(path, common.rect(0.16, 0.34, 0.012)), 'PaintVermilion', 'Tie', ends=0.012)]
    for side in (-1, 1):
        center = post_center(side, height)
        for face in (-1, 1):
            surface = center + face * post_radius(height)
            for across in (-0.037, 0.037):
                drive = random.uniform(-0.012, 0.02)
                outline = [(0.0, 0.0), (face * 0.17, 0.0), (face * 0.17, 0.062), (0.0, 0.03)]
                parts.append(common.slab(outline, 0.058, (surface - face * (0.085 + drive), across, height + 0.166),
                                         (random.uniform(-2.0, 2.0), 0.0, random.uniform(-3.0, 3.0)),
                                         'PaintVermilion', 0.006, grain=(1.0, 0.0, 0.0), name='Wedge'))
    return parts


def torii_tablet():
    """Returns the centre strut with the framed name tablet in front of it."""
    strut = common.block((0.2, 0.15, 0.98), (0.0, 0.0, 3.7), mat='PaintVermilion', chamfer=0.012,
                         grain=(0.0, 0.0, 1.0), foot=True, name='Strut')
    board = [
        common.block((0.5, 0.03, 0.74), (0.0, 0.0, 0.0), mat='WoodDark', chamfer=0.0, grain=(0.0, 0.0, 1.0)),
        common.block((0.36, 0.02, 0.6), (0.0, -0.018, 0.0), mat='WoodDark', chamfer=0.008, grain=(0.0, 0.0, 1.0)),
        common.block((0.66, 0.07, 0.075), (0.0, -0.005, 0.405), mat='Gold', chamfer=0.012),
        common.block((0.64, 0.07, 0.07), (0.0, -0.005, -0.4), mat='Gold', chamfer=0.012),
        common.block((0.07, 0.065, 0.74), (-0.283, -0.005, 0.0), mat='Gold', chamfer=0.012),
        common.block((0.07, 0.065, 0.74), (0.283, -0.005, 0.0), mat='Gold', chamfer=0.012),
        common.block((0.12, 0.05, 0.05), (0.0, 0.045, 0.3), mat='PaintVermilion', chamfer=0.006),
    ]
    for part in board:
        kit.transform(part, (0.0, -0.165, 4.17), (9.0, 0.0, 0.0))
    return [strut] + board


def torii_rope():
    """Returns the straw rope between the posts and the points on it where streamers hang."""
    height = 3.2
    span = abs(post_center(1, height))
    back = post_radius(height) + 0.012

    def thick(x):
        if abs(x) <= span:
            return 0.056 + 0.044 * math.cos(0.5 * math.pi * x / span) ** 0.8
        return max(0.056 - 0.05 * (abs(x) - span), 0.02)

    def line(x):
        if abs(x) <= span:
            drop = 0.24 * (1.0 - (x / span) ** 2)
        else:
            drop = -0.02 + 1.3 * (abs(x) - span) ** 1.6
        return Vector((x, -back - thick(x), height - drop))

    reach = span + 0.5
    xs = []
    x = -reach
    while x < reach:
        xs.append(x)
        x += 0.052
    xs.append(reach)
    points = [line(x) for x in xs]
    total = sum((b - a).length for a, b in zip(points, points[1:]))
    marks = [0.0]
    for a, b in zip(points, points[1:]):
        marks.append(marks[-1] + (b - a).length / total)

    def radius(fraction):
        index = min(range(len(marks)), key=lambda item: abs(marks[item] - fraction))
        return thick(xs[index])

    parts = [common.rope(points, radius, pitch=0.62, name='Shimenawa')]
    for side in (-1, 1):
        for turn in range(2):
            level = height + 0.02 - 0.03 * turn
            ring = []
            for step in range(16):
                angle = 2.0 * math.pi * step / 16
                front = max(0.0, -math.sin(angle)) ** 3
                reach_out = post_radius(level) + 0.016 + front * 0.125
                ring.append((post_center(side, level) + reach_out * math.cos(angle), reach_out * math.sin(angle),
                             level + 0.012 * math.cos(angle + turn * 2.0)))
            parts.append(common.cord(ring, 0.014, 'Rope', sides=4, closed=True))
    hangers = []
    for x in (-1.75, -0.6, 0.6, 1.75):
        point = line(x)
        hangers.append((round(point.x, 3), round(point.y, 3), round(point.z - thick(x) * 0.9, 3)))
    return parts, hangers


def build_torii():
    """The myojin torii: leaning posts on stone plinths, tie beam with wedges, name tablet, double
    lintel that curves up to the ends, and a straw rope on its front."""
    kit.reset()
    random = common.rng(7)
    parts = []
    for side in (-1, 1):
        parts += torii_post(side, random)
    foot = parts[-4:]
    tie = torii_tie(random)
    parts += tie
    tablet = torii_tablet()
    parts += tablet
    lower = lintel(common.rect(0.3, 0.27, 0.014, low=0.0), 4.26, 'PaintVermilion', 0.22, 'Shimagi')
    upper = lintel(common.rect(0.38, 0.31, 0.016, low=0.255), LINTEL_HALF, 'PaintVermilion', 0.3, 'Kasagi')
    cover = lintel([(-0.235, 0.555), (0.235, 0.555), (0.24, 0.585), (0.0, 0.635), (-0.24, 0.585)], LINTEL_HALF + 0.035,
                   'PaintBlack', 0.3, 'Cover')
    common.lumpy(upper, 0.006, 0.5, seed=5)
    parts += [lower, upper, cover]
    rope, hangers = torii_rope()
    parts += rope
    notes = ['streamers hang at ' + ', '.join('(%.2f, %.2f, %.2f)' % point for point in hangers)]
    return common.finish('Torii', parts, views=((20.0, 6.0), (200.0, 14.0), (75.0, 4.0)),
                         closeups=(('tablet', tablet, ((25.0, -8.0),)),
                                   ('joint', tie[1:5] + rope[1:3], ((-25.0, 5.0),)),
                                   ('foot', foot, ((30.0, 12.0),))),
                         notes=notes)


def build_shide():
    """The folded paper streamer: four panels that step from side to side, on a narrow neck. Every
    panel hangs from the foot of the one above it and leans the other way."""
    kit.reset()
    bm = bmesh.new()
    panel_width, panel_height, shift = 0.062, 0.095, 0.019
    columns, rows = 2, 3

    def sheet(left, top, width, height, lean, front):
        grid = [[bm.verts.new((left + width * column / columns,
                               front - math.sin(lean) * height * row / rows,
                               top - math.cos(lean) * height * row / rows))
                 for column in range(columns + 1)] for row in range(rows + 1)]
        for row in range(rows):
            for column in range(columns):
                bm.faces.new((grid[row][column], grid[row + 1][column], grid[row + 1][column + 1],
                              grid[row][column + 1]))

    sheet(-0.011, 0.0, 0.022, 0.03, 0.0, 0.0)
    top, front = -0.026, -0.0025
    for index in range(4):
        side = -1.0 if index % 2 == 0 else 1.0
        lean = math.radians(8.0 * -side)
        sheet(side * shift - panel_width / 2.0, top, panel_width, panel_height, lean, front)
        drop = panel_height * math.cos(lean) - 0.007
        front -= math.tan(lean) * drop + 0.004
        top -= drop
    paper = kit.from_bmesh(bm, 'PaperStreamer', 'Sheet', smooth=30.0)
    modifier = paper.modifiers.new('Solid', 'SOLIDIFY')
    modifier.thickness = 0.0016
    modifier.offset = 0.0
    return common.finish('Shide', [paper], views=((20.0, 5.0), (200.0, 10.0)), floor=None, size=(560, 600),
                         margin=1.1)


def build_rope_tassel():
    """The straw tassel that hangs from a straw rope: a bound neck and a flaring bundle of straw."""
    kit.reset()
    random = common.rng(21)

    def flare(fraction):
        if fraction < 0.2:
            return 0.02 + 0.006 * math.sin(fraction / 0.2 * math.pi)
        return 0.02 + 0.042 * ((fraction - 0.2) / 0.8) ** 0.8

    spine = [(0.004 * math.sin(index * 1.3), 0.004 * math.cos(index * 0.9), -0.02 - 0.3 * index / 9.0)
             for index in range(10)]
    parts = [common.rope(spine, flare, strands=9, pitch=2.4, per_strand=2, groove=0.72, name='Bundle',
                         uv_scale=STRAW_UV)]
    loop = [(0.016 * math.cos(angle), 0.0, -0.014 + 0.016 * math.sin(angle))
            for angle in [2.0 * math.pi * step / 8 for step in range(8)]]
    parts.append(common.cord(loop, 0.006, sides=4, closed=True))
    for height in (-0.062, -0.074, -0.086):
        ring = [(0.026 * math.cos(angle), 0.026 * math.sin(angle), height + 0.003 * math.sin(angle))
                for angle in [2.0 * math.pi * step / 8 for step in range(8)]]
        parts.append(common.cord(ring, 0.0065, sides=4, closed=True))
    for index in range(9):
        angle = 2.0 * math.pi * index / 9 + random.uniform(-0.2, 0.2)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        length = random.uniform(0.2, 0.262)
        splay = random.uniform(0.045, 0.075)
        straw = [out * 0.022 + Vector((0.0, 0.0, -0.09)),
                 out * (0.03 + splay * 0.4) + Vector((0.0, 0.0, -0.09 - length * 0.5)),
                 out * (0.03 + splay) + Vector((0.0, 0.0, -0.09 - length))]
        parts.append(common.cord(straw, 0.0045, sides=3, uv_scale=STRAW_UV))
    return common.finish('RopeTassel', parts, views=((20.0, 5.0), (140.0, 15.0)), floor=None, size=(560, 600))
