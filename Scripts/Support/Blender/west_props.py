# Supports Scripts/MakeAssets.cs and is not run directly. Builds the small pieces of the west
# group: crate, barrel, brazier, wall torch, banner pole and cloth, sacks, rubble, weapon rack.
import math

import bmesh
from mathutils import Vector

import kit
import west_parts as parts

UP = Vector((0.0, 0.0, 1.0))
TORCH_FOOT = Vector((0.0, -0.2, -0.15))
TORCH_AXIS = Vector((0.0, -math.sin(math.radians(20.0)), math.cos(math.radians(20.0))))
POLE_AXIS = Vector((0.0, -math.cos(math.radians(18.0)), math.sin(math.radians(18.0))))
FIRE = Vector((0.0, 0.0, 0.9))


def crate():
    """Crate: a storage crate of planks in a nailed frame, 1.2 m each way: corner posts, rails
    and a diagonal brace at the front and back, a cleat with a rope handle on the two X sides, a
    lid with two battens and a split plank at the front."""
    source = parts.rng(3)
    half, panel, post, rail = 0.6, 0.57, 0.09, 0.025
    core = kit.box((2.0 * panel, 2.0 * panel, 1.14), (0.0, 0.0, 0.6), mat='WeatheredPlanks', bevel=0.0)
    crack = parts.crack_outline(parts.crack_path(0.17, 1.07, 0.3, 5, step=0.15, wander=0.02), 6, wide=0.006,
                                tip=0.002)
    split = parts.crack_outline(parts.crack_path(-0.2, 1.07, 0.68, 7, step=0.12, wander=0.012), 8, wide=0.004,
                                tip=0.002)
    parts.cut(core, [parts.outline_solid(crack, -panel - 0.1, -panel + 0.04, 'WeatheredPlanks'),
                     parts.outline_solid(split, panel - 0.03, panel + 0.1, 'WeatheredPlanks')])
    made = [core, parts.stone((1.19, 1.19, 0.03), (0.0, 0.0, 1.165), mat='WeatheredPlanks', chamfer=0.006, seed=2)]
    corner = half - post / 2.0
    for index, (x, y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        made.append(parts.timber((x * corner, y * corner, 0.03), (x * corner, y * corner, 1.15), post, post,
                                 'WoodWeathered', 1, 0.0, 10 + index, 0.008, wane=0.002))
    span = half - post
    for index in range(4):
        turn = math.radians(index * 90.0)
        along = Vector((math.cos(turn), math.sin(turn), 0.0))
        normal = Vector((along.y, -along.x, 0.0))
        face = normal * (panel + rail / 2.0)
        skin = face + normal * (rail / 2.0)
        for height in (0.08, 1.1) + ((0.8,) if index % 2 else ()):
            tilt = UP * source.uniform(-0.004, 0.004)
            lift = UP * height
            made.append(parts.timber(face - along * span + lift + tilt, face + along * span + lift - tilt, rail, 0.1,
                                     'WoodWeathered', 1, 0.0, source.randrange(1000), 0.006, wane=0.002))
            for end in (-1.0, 1.0):
                for step in (-0.024, 0.024):
                    made.append(parts.stud(skin + along * end * (span - 0.045) + lift + UP * step, normal, 0.009,
                                           0.005))
        if index % 2:
            grip = ((-0.14, -0.012, 0.8), (-0.139, 0.02, 0.792), (-0.12, 0.022, 0.735), (-0.065, 0.006, 0.677),
                    (0.0, 0.0, 0.657), (0.065, 0.006, 0.677), (0.12, 0.022, 0.735), (0.139, 0.02, 0.792),
                    (0.14, -0.012, 0.8))
            made.append(parts.rod([skin + along * u + normal * v + UP * z for u, v, z in grip], 0.015, 'Rope',
                                  sides=6,
                                  smooth=60.0))
        else:
            flip = 1.0 if index else -1.0
            start = face - normal * 0.002 - along * flip * 0.44 + UP * 0.08
            end = face - normal * 0.002 + along * flip * 0.44 + UP * 1.1
            made.append(parts.timber(start, end, rail - 0.004, 0.09, 'WoodWeathered', 1, 0.0, 40 + index, 0.006,
                                     wane=0.002))
            for share in (0.17, 0.83):
                made.append(parts.stud(start + (end - start) * share + normal * (rail / 2.0 - 0.002), normal, 0.009,
                                       0.005))
    for side in (-1.0, 1.0):
        y = side * 0.33
        made.append(parts.timber((-half, y, 1.19), (half, y, 1.19), 0.11, 0.02, 'WoodWeathered', 1, 0.0,
                                 50 + int(side),
                                 0.005, wane=0.0015))
        made.append(parts.timber((0.01 - half, y, 0.015), (half - 0.01, y, 0.015), 0.11, 0.03, 'WoodWeathered', 1,
                                 0.0,
                                 60 + int(side), 0.006, wane=0.0015))
        for x in (-0.45, 0.0, 0.45):
            made.append(parts.stud((x + source.uniform(-0.02, 0.02), y + source.uniform(-0.025, 0.025), 1.2), UP,
                                   0.009,
                                   0.005))
    return parts.assemble(made, 'Crate')


def barrel():
    """Barrel: an oak barrel of sixteen staves with a groove at every joint, four iron hoops, a
    sunk head of three boards and a bung, 1.1 m tall and 0.42 m in radius at the bulge."""
    source = parts.rng(4)
    staves, height, groove, margin, around = 16, 1.1, 0.005, 0.012, 24
    levels = [0.0, 0.3, 0.55, 0.8, height]
    radii = [0.34 + 0.08 * max(math.sin(math.pi * z / height), 0.0) ** 0.85 for z in levels]
    edges = [(index + source.uniform(-0.12, 0.12)) * 2.0 * math.pi / staves for index in range(staves)]
    edges.append(edges[0] + 2.0 * math.pi)

    def body(z):
        """The radius of the staves at a height."""
        for index in range(len(levels) - 1):
            if z <= levels[index + 1]:
                share = (z - levels[index]) / (levels[index + 1] - levels[index])
                return radii[index] + (radii[index + 1] - radii[index]) * share
        return radii[-1]

    def ring(spots, z):
        """Points around the axis from (angle, radius) pairs."""
        return [bm.verts.new((reach * math.cos(turn), reach * math.sin(turn), z)) for turn, reach in spots]

    def flat(points, shift=0.0):
        """A level face with the grain of its boards along Y."""
        face = bm.faces.new(points)
        for loop in face.loops:
            loop[layer].uv = (loop.vert.co.x + shift, loop.vert.co.y + shift)

    columns = []
    for stave in range(staves):
        start, end = edges[stave], edges[stave + 1]
        sunk = source.choice((0.0, 0.0, 0.0, 0.002, 0.003))
        columns += [(start, groove), (start + margin, sunk), ((start + end) / 2.0, sunk), (end - margin, sunk)]
    count = len(columns)
    bm = bmesh.new()
    layer = kit.uv_layer(bm)
    rings = [ring([(turn, reach - inset) for turn, inset in columns], z) for z, reach in zip(levels, radii)]
    offsets = [(source.uniform(0.0, 4.0), source.uniform(0.0, 4.0)) for _ in range(staves)]
    for level in range(len(levels) - 1):
        for column in range(count):
            following = (column + 1) % count
            stave = column // 4
            turns = (columns[column][0], columns[following][0] if following else edges[staves])
            face = bm.faces.new((rings[level][column], rings[level][following], rings[level + 1][following],
                                 rings[level + 1][column]))
            pairs = ((turns[0], levels[level]), (turns[1], levels[level]), (turns[1], levels[level + 1]),
                     (turns[0], levels[level + 1]))
            for loop, (turn, z) in zip(face.loops, pairs):
                loop[layer].uv = ((turn - edges[stave]) * 0.42 + offsets[stave][0], z + offsets[stave][1])
    inside = radii[-1] - 0.028
    mouth = [(edges[index // 2] if index % 2 == 0 else (edges[index // 2] + edges[index // 2 + 1]) / 2.0, inside)
             for index in range(2 * staves)]
    inner, well = ring(mouth, height), ring(mouth, height - 0.035)
    raised = ring(mouth, height - 0.031)
    top = rings[-1]
    for stave in range(staves):
        first, near, far = 4 * stave, 2 * stave, (2 * stave + 2) % (2 * staves)
        flat((top[first], top[first + 1], inner[near]))
        flat((top[first + 1], top[first + 2], inner[near + 1], inner[near]))
        flat((top[first + 2], top[first + 3], inner[far], inner[near + 1]))
        flat((top[first + 3], top[(first + 4) % count], inner[far]))
    for index in range(2 * staves):
        following = (index + 1) % (2 * staves)
        face = bm.faces.new((inner[index], inner[following], well[following], well[index]))
        for loop in face.loops:
            loop[layer].uv = (math.atan2(loop.vert.co.y, loop.vert.co.x) % (2.0 * math.pi) * inside, loop.vert.co.z)
    flat([raised[index % 32] for index in range(26, 39)], 0.3)
    flat([well[index] for index in (6, 7, 8, 9, 10, 22, 23, 24, 25, 26)], 0.9)
    flat([raised[index] for index in range(10, 23)], 1.7)
    flat((well[6], well[26], raised[26], raised[6]))
    flat((well[22], well[10], raised[10], raised[22]))
    flat(list(reversed(rings[0])))
    made = [kit.to_object(bm, 'Staves', 'WoodWeathered', 30.0)]
    for z, wide in ((0.048, 0.05), (0.3, 0.045), (0.8, 0.045), (1.05, 0.05)):
        tilt, phase = source.uniform(0.003, 0.007), source.uniform(0.0, 6.28)
        bm = bmesh.new()
        layer = kit.uv_layer(bm)
        bands = []
        for edge, push in ((-0.5, -0.006), (-0.5, 0.006), (0.5, 0.006), (0.5, -0.006)):
            spots = []
            for step in range(around):
                turn = 2.0 * math.pi * step / around
                level = z + edge * wide + tilt * math.cos(turn - phase)
                reach = body(level) + push
                spots.append(bm.verts.new((reach * math.cos(turn), reach * math.sin(turn), level)))
            bands.append(spots)
        across = (0.0, 0.012, 0.012 + wide, 0.024 + wide)
        for band in range(3):
            for step in range(around):
                following = (step + 1) % around
                face = bm.faces.new((bands[band][step], bands[band][following], bands[band + 1][following],
                                     bands[band + 1][step]))
                pairs = ((step, band), (step + 1, band), (step + 1, band + 1), (step, band + 1))
                for loop, (u, v) in zip(face.loops, pairs):
                    loop[layer].uv = (u * 0.105, across[v])
        made.append(kit.to_object(bm, 'Hoop', 'IronRusty', 35.0))
        turn = 2.0 * math.pi * source.randrange(around) / around
        level = z + tilt * math.cos(turn - phase)
        out = Vector((math.cos(turn), math.sin(turn), 0.0))
        made.append(parts.stud(out * (body(level) + 0.006) + UP * level, out, 0.009, 0.005))
    out = Vector((math.cos((edges[3] + edges[4]) / 2.0), math.sin((edges[3] + edges[4]) / 2.0), 0.0))
    made.append(kit.lathe([(0.03, 0.0), (0.027, 0.045), (0.02, 0.052), (0.0, 0.052)], 8, 'WoodWeathered',
                          matrix=parts.aim(out * 0.39 + UP * 0.55, out), smooth=40.0, cap=False))
    return parts.assemble(made, 'Barrel')


def brazier():
    """Brazier: an iron fire basket on a tripod, 1.15 m tall: three legs with a brace ring, a
    dish, ten bars to a top ring and a heap of coals. The fire burns at FIRE."""
    source = parts.rng(6)
    made = []
    for index in range(3):
        turn = math.radians(90.0 + index * 120.0)
        out = Vector((math.cos(turn), math.sin(turn), 0.0))
        made.append(parts.timber(out * 0.31 + UP * 0.008, out * 0.175 + UP * 0.73, 0.03, 0.03, 'IronDark', 2, 0.004,
                                 10 + index, 0.005, wane=0.001))
        made.append(parts.stone((0.06, 0.1, 0.014), out * 0.31, (0.0, 0.0, math.degrees(turn) - 90.0), 'IronDark',
                                0.004,
                                0.0, 20 + index, foot=True, shift=False))
    made.append(parts.torus(0.25, 0.011, 'IronDark', 18, 4, (0.0, 0.0, 0.33)))
    dish = [(0.0, 0.722), (0.15, 0.712), (0.24, 0.742), (0.268, 0.79), (0.254, 0.796), (0.226, 0.758), (0.146, 0.733),
            (0.0, 0.742)]
    made.append(kit.lathe(dish, 16, 'IronRusty', cap=False, smooth=40.0))
    bars = 10
    for index in range(bars):
        turn = 2.0 * math.pi * (index + 0.5) / bars
        out = Vector((math.cos(turn), math.sin(turn), 0.0))
        made.append(parts.timber(out * 0.258 + UP * 0.775, out * (0.333 + source.uniform(-0.006, 0.006)) + UP * 1.138,
                                 0.028, 0.008, 'IronDark', 2, 0.004, 30 + index, 0.002, wane=0.0008))
    made.append(parts.torus(0.338, 0.011, 'IronDark', 24, 4, (0.0, 0.0, 1.135), squash=0.6))
    made.append(parts.torus(0.3, 0.009, 'IronRusty', 20, 4, (0.0, 0.0, 0.955), (1.2, -0.8, 0.0), squash=0.5))
    for index in range(28):
        layer = index // 12
        turn, reach = source.uniform(0.0, 6.28), source.uniform(0.0, (0.2, 0.13, 0.06)[layer])
        size = (source.uniform(0.055, 0.095), source.uniform(0.045, 0.075), source.uniform(0.035, 0.06))
        level = (0.768, 0.815, 0.86)[layer] + source.uniform(0.0, 0.02) - reach * 0.06
        made.append(parts.rock(size, (reach * math.cos(turn), reach * math.sin(turn), level),
                               (source.uniform(0.0, 90.0), source.uniform(0.0, 90.0), source.uniform(0.0, 90.0)),
                               'FireGlow' if index % 4 else 'WoodBlack', 50 + index, extra=2, pull=0.42))
    for index in range(3):
        turn = math.radians(40.0 + index * 115.0 + source.uniform(-15.0, 15.0))
        out = Vector((math.cos(turn), math.sin(turn), 0.0))
        made.append(parts.rod([out * 0.13 + UP * 0.8, out * -0.03 + UP * 0.9,
                               out * -0.2 + UP * source.uniform(0.98, 1.04)],
                              0.021, 'WoodBlack', sides=5, taper=0.7))
    return parts.assemble(made, 'Brazier')


def wall_torch():
    """WallTorch: an iron sconce that holds a wrapped torch out from a wall. The origin is where
    it is fixed, with the wall behind it (+Y); the flame belongs at torch_flame()."""
    made = [parts.stone((0.085, 0.012, 0.3), (0.0, -0.006, -0.03), mat='IronDark', chamfer=0.003, jitter=0.002,
                        seed=1,
                        shift=False)]
    for height in (0.09, -0.15):
        made.append(parts.stud((0.0, -0.012, height), (0.0, -1.0, 0.0), 0.012, 0.008, 'IronDark'))
    cup = TORCH_FOOT + TORCH_AXIS * 0.03
    made.append(parts.rod([(0.0, -0.008, -0.02), (0.0, -0.07, -0.035), (0.0, -0.13, -0.085),
                           cup + Vector((0.0, 0.035, 0.0))],
                          0.011, 'IronDark', sides=4))
    made.append(parts.rod([(0.0, -0.008, -0.14), (0.0, -0.09, -0.15), TORCH_FOOT + Vector((0.0, 0.03, -0.004))],
                          0.009,
                          'IronDark', sides=4))
    made.append(kit.tube(TORCH_FOOT - TORCH_AXIS * 0.025, TORCH_FOOT + TORCH_AXIS * 0.075, 0.03, 'IronDark',
                         segments=10,
                         top=0.04, bevel=0.004))
    made.append(parts.torus(0.041, 0.006, 'IronDark', 10, 4,
                            matrix=parts.aim(TORCH_FOOT + TORCH_AXIS * 0.075, TORCH_AXIS)))
    made.append(kit.tube(TORCH_FOOT, TORCH_FOOT + TORCH_AXIS * 0.34, 0.02, 'WoodDark', segments=8, top=0.022,
                         bevel=0.003))
    wrap = [(0.0, 0.0), (0.024, 0.0), (0.042, 0.02), (0.048, 0.048), (0.043, 0.064), (0.053, 0.082), (0.055, 0.112),
            (0.048, 0.128), (0.051, 0.15), (0.044, 0.176), (0.03, 0.194), (0.0, 0.2)]
    made.append(kit.lathe(wrap, 10, 'Burlap', matrix=parts.aim(TORCH_FOOT + TORCH_AXIS * 0.28, TORCH_AXIS),
                          smooth=60.0))
    for reach, wide, tilt in ((0.343, 0.042, 0.08), (0.407, 0.047, -0.1)):
        made.append(parts.torus(wide, 0.007, 'Rope', 10, 4,
                                matrix=parts.aim(TORCH_FOOT + TORCH_AXIS * reach,
                                                 TORCH_AXIS + Vector((tilt, 0.0, 0.0)))))
    tip = [(0.0, 0.0), (0.036, 0.0), (0.04, 0.02), (0.03, 0.05), (0.014, 0.075), (0.0, 0.085)]
    made.append(kit.lathe(tip, 8, 'FireGlow', matrix=parts.aim(TORCH_FOOT + TORCH_AXIS * 0.455, TORCH_AXIS),
                          smooth=50.0))
    return parts.assemble(made, 'WallTorch')


def torch_flame():
    """Where the flame of the wall torch sits."""
    return TORCH_FOOT + TORCH_AXIS * 0.54


def pole_point(reach):
    """A point of the banner pole at a distance from the wall: it droops a little toward its end."""
    return POLE_AXIS * reach - UP * 0.05 * (reach / 2.2) ** 2


def banner_bar():
    """The middle of the cross bar of the banner pole."""
    hang = pole_point(2.08)
    return Vector((0.0, hang.y, hang.z - 0.2))


def banner_hang():
    """Where the top edge of the banner cloth belongs on the banner pole."""
    return banner_bar() - UP * 0.022


def banner_pole():
    """BannerPole: a 2.2 m pole that an iron socket and a stay hold out from a wall, with a cross
    bar slung below its end for a banner. The origin is at the wall (+Y behind it); the cloth
    hangs from banner_hang()."""
    made = [parts.stone((0.15, 0.012, 0.28), (0.0, -0.006, 0.02), mat='IronDark', chamfer=0.003, jitter=0.002, seed=1,
                        shift=False)]
    for x, height in ((-0.05, 0.13), (0.05, 0.13), (-0.05, -0.09), (0.05, -0.09)):
        made.append(parts.stud((x, -0.012, height), (0.0, -1.0, 0.0), 0.011, 0.008, 'IronDark'))
    made.append(kit.tube(POLE_AXIS * 0.005, pole_point(0.2), 0.052, 'IronDark', segments=10, top=0.046, bevel=0.005))
    made.append(parts.rod([pole_point(reach) for reach in (0.02, 0.5, 1.0, 1.5, 1.9, 2.2)], 0.039, 'WoodDark',
                          sides=8,
                          taper=0.7, smooth=60.0))
    made.append(parts.ball(0.036, pole_point(2.2), 'IronDark', 8, 6))
    made.append(parts.stone((0.07, 0.012, 0.12), (0.0, -0.006, -0.46), mat='IronDark', chamfer=0.003, seed=2,
                            shift=False))
    stay = pole_point(0.78)
    made.append(parts.rod([(0.0, -0.01, -0.46), (0.0, -0.3, -0.26), stay - UP * 0.03], 0.011, 'IronDark', sides=5))
    made.append(parts.torus(0.04, 0.007, 'IronDark', 10, 4, squash=1.6, matrix=parts.aim(stay, POLE_AXIS)))
    bar, hang = banner_bar(), pole_point(2.08)
    made.append(parts.rod([(-0.53, bar.y, bar.z + 0.004), (-0.2, bar.y, bar.z - 0.004), (0.2, bar.y, bar.z - 0.004),
                           (0.53, bar.y, bar.z + 0.004)], 0.02, 'WoodDark', sides=8, smooth=60.0))
    for side in (-1.0, 1.0):
        made.append(parts.ball(0.028, (side * 0.535, bar.y, bar.z + 0.004), 'WoodDark'))
        made.append(parts.rod([hang + Vector((side * 0.012, 0.0, 0.026)),
                               (side * 0.25, bar.y, (hang.z + bar.z) / 2.0 + 0.005),
                               (side * 0.47, bar.y, bar.z + 0.022)],
                              0.007, 'Rope', sides=5, smooth=60.0))
        made.append(parts.torus(0.022, 0.007, 'Rope', 8, 4, (side * 0.47, bar.y, bar.z + 0.004), (0.0, 90.0, 0.0)))
    made.append(parts.torus(0.03, 0.008, 'Rope', 8, 4, matrix=parts.aim(hang, POLE_AXIS)))
    return parts.assemble(made, 'BannerPole')


def banner_cloth():
    """BannerCloth: a red war banner 0.9 m wide and 2.4 m long with a swallow tail and a white
    pale, one sheet of 8 x 20 quads that faces -Y. Its origin is the middle of its top edge and
    it hangs down along -Z in the XZ plane."""
    columns, rows, wide, long, notch = 8, 20, 0.9, 2.4, 0.5
    bm = bmesh.new()
    layer = kit.uv_layer(bm)

    def point(column, row):
        x = (column / columns - 0.5) * wide
        down = row / rows
        fold = (math.sin(x * 9.0 + 0.6) * 0.03 + math.sin(x * 4.0 - 1.0) * 0.022 * down) * down ** 0.7
        return Vector((x, fold, -(long - notch * (1.0 - abs(x) / (wide / 2.0))) * down))

    verts = [[bm.verts.new(point(column, row)) for column in range(columns + 1)] for row in range(rows + 1)]
    for row in range(rows):
        for column in range(columns):
            corners = ((column, row + 1), (column + 1, row + 1), (column + 1, row), (column, row))
            face = bm.faces.new([verts[b][a] for a, b in corners])
            face.material_index = 1 if column in (3, 4) else 0
            for loop, (a, b) in zip(face.loops, corners):
                loop[layer].uv = (point(a, b).x, point(a, b).z)
    cloth = kit.to_object(bm, 'BannerCloth', 'BannerRed', 60.0)
    cloth.data.materials.append(kit.material('BannerWhite'))
    return parts.assemble([cloth], 'BannerCloth')


LYING = ((0.0, 1.05, 0.06), (0.07, 1.0, 0.62), (0.22, 1.0, 1.0), (0.45, 1.03, 1.05), (0.68, 0.97, 0.98),
         (0.82, 0.62, 0.7), (0.89, 0.24, 0.36), (0.92, 0.2, 0.3), (0.97, 0.4, 0.58), (1.0, 0.3, 0.44))
STANDING = ((0.0, 0.8, 0.8), (0.05, 1.02, 1.02), (0.3, 1.07, 1.07), (0.58, 0.95, 0.95), (0.76, 0.64, 0.64),
            (0.86, 0.25, 0.27), (0.9, 0.21, 0.23), (0.96, 0.44, 0.46), (1.0, 0.33, 0.35))


def sack(start, toward, length, width, thick, seed, standing=False, sag=0.0, roll=0.0):
    """A filled grain sack from its sewn end to its tied neck: lying it has a flat underside and
    a sewn seam with two ears, standing it has a flat base and slouches. The cloth gathers into
    pleats toward the tie."""
    start = Vector(start)
    axis = (Vector(toward) - start).normalized()
    matrix = parts.aim(start, axis, roll)
    profile = STANDING if standing else LYING
    around = 12

    def droop(share):
        """How far a lying sack hangs down at a place along its length."""
        return 0.0 if standing else sag * (2.0 * share - 1.0) ** 2 + max(share - 0.8, 0.0) * thick * 0.9

    sections = []
    for share, wide, deep in profile:
        section = []
        for index in range(around):
            turn = 2.0 * math.pi * (index + 0.5) / around
            cos, sin = math.cos(turn), math.sin(turn)
            pleat = 1.0 + (0.12 * math.sin(turn * 5.0 + seed) if share > 0.8 else 0.0)
            point = Vector((math.copysign(abs(cos) ** 0.72, cos) * width * wide / 2.0 * pleat,
                            math.copysign(abs(sin) ** 0.72, sin) * thick * deep / 2.0 * pleat, share * length))
            if standing:
                point.x += width * 0.16 * share ** 2
            else:
                point.y = max(point.y, -thick * 0.36) - droop(share)
            if 0.0 < share < 0.85:
                point += parts.wave_vector(point * 5.0, 1.0, seed) * 0.016
            section.append(matrix @ point)
        sections.append(section)
    neck = min(profile, key=lambda item: item[1])
    tie = matrix @ Vector((width * 0.16 * neck[0] ** 2 if standing else 0.0, -droop(neck[0]), neck[0] * length))
    return [parts.loft(sections, 'Burlap', smooth=70.0, uv_offset=(seed * 0.37, seed * 0.61)),
            parts.torus(width * neck[1] / 2.0 + 0.004, 0.009, 'Rope', 8, 4, matrix=parts.aim(tie, axis))]


def sacks():
    """Sacks: a heap of four grain sacks, two lying side by side, one thrown across them and one
    standing against the heap."""
    made = sack((-0.52, -0.21, 0.094), (0.18, -0.16, 0.094), 0.7, 0.42, 0.26, 1)
    made += sack((0.2, 0.2, 0.094), (-0.5, 0.26, 0.094), 0.7, 0.42, 0.26, 2)
    made += sack((-0.22, -0.34, 0.3), (-0.1, 0.35, 0.3), 0.7, 0.42, 0.25, 3, sag=0.05)
    made += sack((0.33, 0.03, 0.0), (0.35, 0.05, 1.0), 0.6, 0.36, 0.33, 4, standing=True, roll=25.0)
    return parts.assemble(made, 'Sacks')


def rubble():
    """Rubble: a low heap of fallen wall stones 2.4 m across and at most 0.35 m high: a mound of
    debris, rough stones in three layers on it, some dressed blocks and scree around the edge."""
    source = parts.rng(8)
    mound = [(0.0, -0.1), (0.98, -0.1), (0.94, -0.01), (0.66, 0.06), (0.32, 0.11), (0.0, 0.12)]
    made = [kit.roughen(kit.lathe(mound, 12, 'CastleWall', smooth=60.0), 0.03, 2.5, 3)]
    placed = []
    for layer, count, spread, base in ((0, 24, 1.12, 0.0), (1, 10, 0.62, 0.13), (2, 4, 0.3, 0.21)):
        added = 0
        while added < count:
            turn, reach = source.uniform(0.0, 6.28), spread * source.random() ** 0.6
            size = sorted((source.uniform(0.22, 0.46), source.uniform(0.17, 0.32), source.uniform(0.1, 0.19)),
                          reverse=True)
            x, y, span = reach * math.cos(turn), reach * math.sin(turn) * 0.94, size[0] * 0.5
            if reach + span > 1.2 or any(math.hypot(x - a, y - b) < (span + other) * 0.62 and layer == level
                                         for a, b, other, level in placed):
                continue
            placed.append((x, y, span, layer))
            added += 1
            ground = 0.12 * max(1.0 - (reach / 0.95) ** 2, 0.0) if layer == 0 else base
            at = (x, y, ground + size[2] * (0.22 if layer == 0 else 0.42))
            tilt = 9.0 + layer * 6.0
            rot = (source.uniform(-tilt, tilt), source.uniform(-tilt, tilt), source.uniform(0.0, 180.0))
            if len(placed) % 5 == 0:
                stone = parts.stone((size[0], size[1], size[2] * 1.15), at, rot, 'StoneBlocks', 0.018, 0.012,
                                    len(placed))
            else:
                stone = parts.rock(size, at, rot, 'CastleWall', 200 + len(placed), extra=3)
            over = parts.bounds(stone)[1].z - 0.345
            made.append(kit.transform(stone, (0.0, 0.0, -over)) if over > 0.0 else stone)
    for index in range(16):
        turn, reach = source.uniform(0.0, 6.28), source.uniform(0.6, 1.17)
        size = (source.uniform(0.07, 0.13), source.uniform(0.06, 0.1), source.uniform(0.04, 0.07))
        made.append(parts.rock(size, (reach * math.cos(turn), reach * math.sin(turn) * 0.94, size[2] * 0.3),
                               (source.uniform(-20.0, 20.0), source.uniform(-20.0, 20.0), source.uniform(0.0, 180.0)),
                               'CastleWall', 300 + index, extra=1))
    model = parts.assemble(made, 'Rubble')
    low, high = parts.bounds(model)
    return kit.transform(model, (-(low.x + high.x) / 2.0, -(low.y + high.y) / 2.0, 0.0))


def blade(start, axis, length, width, thick):
    """A leaf blade with a rib along its middle (a spear head, a spike)."""
    matrix = parts.aim(start, axis)
    outline = ((width / 2.0, 0.0), (0.0, thick / 2.0), (-width / 2.0, 0.0), (0.0, -thick / 2.0))
    sections = [[matrix @ Vector((x * scale, y * scale, share * length)) for x, y in outline]
                for share, scale in ((0.0, 0.42), (0.28, 1.0), (0.62, 0.72), (1.0, 0.03))]
    return parts.loft(sections, 'SteelOld', smooth=25.0)


def spear(foot, rest, length, seed, poleaxe=False):
    """A spear, or a poleaxe with an axe blade, a hammer and a spike, that stands on its butt and
    leans on a rest."""
    foot = Vector(foot)
    axis = (Vector(rest) - foot).normalized()
    tip = foot + axis * length
    made = [parts.rod([foot, foot + axis * length * 0.5, tip], 0.017, 'WoodDark', sides=7, taper=0.86, smooth=60.0),
            kit.tube(tip - axis * 0.11, tip + axis * 0.01, 0.019, 'SteelOld', segments=7, top=0.013, bevel=0.002)]
    if not poleaxe:
        return made + [blade(tip, axis, 0.27, 0.052, 0.012)]
    side = Vector((1.0, 0.0, 0.0))
    across = axis.cross(side).normalized()
    head = tip - axis * 0.05
    edge = [head + side * 0.016 - axis * 0.07, head + side * 0.19 - axis * 0.15, head + side * 0.2 + axis * 0.11,
            head + side * 0.016 + axis * 0.05]
    made.append(parts.hexa([point + across * 0.005 for point in edge], [point - across * 0.005 for point in edge],
                           'SteelOld', chamfer=0.003, seed=seed, shift=False))
    made.append(parts.stone((0.075, 0.04, 0.055), mat='SteelOld', chamfer=0.005, seed=seed + 1,
                            matrix=parts.aim(head - side * 0.05 - axis * 0.012, axis), shift=False))
    made.append(blade(tip, axis, 0.24, 0.03, 0.022))
    for offset in (across * 0.0155, across * -0.0155):
        made.append(parts.board(tip - axis * 0.42 + offset, tip - axis * 0.1 + offset, 0.018, 0.004, 'SteelOld',
                                seed=seed,
                                chamfer=0.001))
    return made


def weapon_rack():
    """WeaponRack: a wooden rack 1.6 m wide and 1.5 m tall that holds three spears and a poleaxe,
    their butts on a board with a lip and their shafts between pegs on the top rail."""
    source = parts.rng(12)
    made = []
    for side in (-1, 1):
        x = side * 0.76
        made.append(parts.timber((x, 0.14, 0.0), (x + side * 0.006, 0.15, 1.5), 0.075, 0.075, 'WoodWeathered', 2,
                                 0.006,
                                 side + 5, 0.008))
        made.append(parts.timber((x, -0.2, 0.035), (x, 0.2, 0.035), 0.08, 0.07, 'WoodWeathered', 1, 0.0, side + 9,
                                 0.008))
        made.append(parts.timber((x, -0.17, 0.07), (x, 0.13, 0.78), 0.05, 0.06, 'WoodWeathered', 1, 0.0, side + 13,
                                 0.006))
        for height in (1.36, 0.1):
            made.append(parts.spike((x, 0.081 if height > 1.0 else 0.103, height), (0.0, -1.0, 0.0), 0.012, 0.01,
                                    'WoodWeathered', sides=5, flat=0.8))
    made.append(parts.timber((-0.8, 0.105, 1.36), (0.8, 0.105, 1.36), 0.05, 0.09, 'WoodWeathered', 3, 0.004, 20,
                             0.007,
                             sag=0.008))
    made.append(parts.timber((-0.8, 0.118, 0.8), (0.8, 0.118, 0.8), 0.04, 0.07, 'WoodWeathered', 3, 0.004, 23, 0.007,
                             sag=0.006))
    made.append(parts.timber((-0.8, -0.07, 0.09), (0.8, -0.07, 0.09), 0.17, 0.04, 'WoodWeathered', 3, 0.004, 21,
                             0.007,
                             sag=0.004))
    made.append(parts.timber((-0.8, -0.145, 0.125), (0.8, -0.145, 0.125), 0.025, 0.045, 'WoodWeathered', 2, 0.003, 22,
                             0.005))
    for index, x in enumerate((-0.54, -0.17, 0.2, 0.56)):
        for offset in (-0.05, 0.05):
            made.append(parts.rod([(x + offset, 0.1, 1.36), (x + offset, -0.02, 1.378)], 0.012, 'WoodWeathered',
                                  sides=5))
        foot = (x + source.uniform(-0.02, 0.02), -0.075 + source.uniform(-0.015, 0.02), 0.112)
        rest = (x + source.uniform(-0.028, 0.028), 0.062, 1.37)
        made += spear(foot, rest, 1.72 if index == 2 else source.uniform(1.86, 1.98), 30 + index, poleaxe=index == 2)
    return parts.assemble(made, 'WeaponRack')
