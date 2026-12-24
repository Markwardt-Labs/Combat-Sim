# Supports Scripts/MakeAssets.cs and is not run directly. Builds the small dressing of the shrine
# and garden: offering chest, water basin, wayside shrine, statue, stepping stones, bamboo fence,
# banner pole with its cloth, and incense burner.
import math

import bmesh
import bpy
from mathutils import Vector, noise

import east_common as common
import east_stone as stone
import kit

ALONG, ACROSS = (1.0, 0.0, 0.0), (0.0, 1.0, 0.0)


def bowed(a, b, bow, fraction):
    """Returns the point at a fraction of the way from a to b on a line that bows sideways."""
    return Vector(a).lerp(Vector(b), fraction) + Vector(bow) * math.sin(math.pi * fraction)


def cane(a, b, radius, mat='BambooDry', sides=6, joint=0.3, first=None, tip=None, bow=(0.0, 0.0, 0.0), caps=True,
         hollow=0.0, name='Cane'):
    """A bamboo cane from a to b: it thins to the radius tip, bows sideways in its middle and has a
    raised ring at every joint, the first one `first` from a. With hollow, its far end is open
    that deep."""
    length = (Vector(b) - Vector(a)).length
    tip = radius if tip is None else tip
    lip = max(0.003, 0.085 * radius)
    stations = [(0.0, 0.0, False)]
    at = joint * 0.6 if first is None else first
    while at < length - lip - 0.004:
        stations += [(at - lip, 0.0, True), (at, 1.0, False), (at + lip, 0.0, True)]
        at += joint
    stations.append((length, 0.0, False))
    points = [bowed(a, b, bow, distance / length) for distance, _, _ in stations]
    carried = common.frames(points)
    angles = [2.0 * math.pi * side / sides for side in range(sides)]
    rings = []
    for (distance, ridge, _), point, (_, normal, binormal) in zip(stations, points, carried):
        size = radius + (tip - radius) * distance / length
        size += ridge * (0.075 * size + 0.0012)
        rings.append([point + (normal * math.cos(angle) + binormal * math.sin(angle)) * size for angle in angles])
    if hollow > 0.0:
        tangent, normal, binormal = carried[-1]
        for back in (0.0, hollow):
            rings.append([points[-1] - tangent * back + (normal * math.cos(angle) + binormal * math.sin(angle))
                          * tip * 0.74 for angle in angles])
    obj = common.loft(rings, mat, name, caps=caps, smooth=75.0, weighted=False)
    common.crease_rings(obj, [index for index, (_, _, sharp) in enumerate(stations) if sharp], sides)
    return obj


def last_joint(length, joint, gap=0.018, skip=0.0):
    """Returns where the first joint of a cane must be so that one of them lies `gap` under its
    end and none in its first `skip` meters (the part in the ground)."""
    return (length - gap - skip - 0.012) % joint + skip + 0.012


def tie(center, slant, out, near, far, half, random, radius=0.004, sides=3):
    """Returns the rope tie of two crossing canes: a loop that runs around both in the plane of the
    directions slant and out (reaching from far to near along out and half along slant), and the
    two ends of its knot on the near side."""
    center, slant, out = Vector(center), Vector(slant).normalized(), Vector(out).normalized()
    middle = (near + far) / 2.0
    loop = [center + slant * a + out * b for a, b in ((0.0, near), (half, middle), (0.0, far), (-half, middle))]
    knot = center + out * (near + radius * 0.6)
    ends = [knot + Vector((-4.0 * radius + random.uniform(-0.004, 0.004), 0.0, 7.5 * radius
                           + random.uniform(-0.005, 0.005))) + out * radius,
            knot,
            knot + Vector((3.6 * radius + random.uniform(-0.004, 0.004), 0.0, 6.5 * radius
                           + random.uniform(-0.005, 0.005))) + out * radius]
    return [common.cord(loop, radius, 'Rope', sides=sides, closed=True, name='Tie'),
            common.cord(ends, radius * 0.9, 'Rope', sides=sides, name='Knot')]


def wrap(center, axis, reach, turns, radius=0.005, pitch=0.011, points=10):
    """Returns turns of rope around something: closed loops around center, stacked along axis. The
    reach is the distance of the rope from the center in a direction (a function of the angle)."""
    center, axis = Vector(center), Vector(axis).normalized()
    seed = common.UP if abs(axis.dot(common.UP)) < 0.9 else Vector(ALONG)
    side = (seed - axis * seed.dot(axis)).normalized()
    other = axis.cross(side)
    parts = []
    for turn in range(turns):
        base = center + axis * (pitch * (turn - (turns - 1) / 2.0))
        loop = []
        for step in range(points):
            angle = 2.0 * math.pi * step / points
            loop.append(base + (side * math.cos(angle) + other * math.sin(angle)) * reach(angle)
                        + axis * (0.0025 * math.sin(angle + turn)))
        parts.append(common.cord(loop, radius, 'Rope', sides=3, closed=True, name='Wrap'))
    return parts


def stud(at, out, radius=0.011, mat='Brass', sides=6):
    """Returns a domed nail head or boss at a point, standing out along a direction."""
    at = Vector(at)
    return kit.lathe([(radius, -0.001), (radius * 0.78, radius * 0.4), (radius * 0.4, radius * 0.6),
                      (0.0, radius * 0.64)], sides, mat, matrix=kit.frame(at, at + Vector(out)), cap=False,
                     smooth=75.0, name='Stud')


def corner_plate(sign_x, sign_y, half_x, half_y, arm_x, arm_y, low, high):
    """Returns a brass angle plate that wraps a standing corner of a chest."""
    x, y = half_x + 0.0035, half_y + 0.0035
    outline = [(x - arm_x, y), (x, y), (x, y - arm_y), (x - 0.009, y - arm_y), (x - 0.009, y - 0.009),
               (x - arm_x, y - 0.009)]
    return common.plan_stone([(sign_x * a, sign_y * b) for a, b in outline], low, high, 'Brass', 0.0015,
                             name='CornerPlate')


def build_offering_box():
    """The offering chest: a framed box on runners whose top is a grate of ridged bars over a
    funnel, with brass corners and a brass crest on its front."""
    kit.reset()
    wood = 'WoodDark'
    timber = []
    for x in (-0.45, 0.45):
        timber.append(common.block((0.11, 0.62, 0.05), (x, 0.0, 0.0), mat=wood, chamfer=0.01, grain=ACROSS, foot=True,
                                   name='Runner'))
    timber.append(common.block((1.2, 0.6, 0.065), (0.0, 0.0, 0.045), mat=wood, chamfer=0.012, grain=ALONG, foot=True,
                               name='Plinth'))
    for sign_x in (-1, 1):
        for sign_y in (-1, 1):
            timber.append(common.block((0.075, 0.075, 0.44), (sign_x * 0.5375, sign_y * 0.2375, 0.108), mat=wood,
                                       chamfer=0.008, grain=common.UP, foot=True, name='Post'))
        timber.append(common.block((0.022, 0.45, 0.44), (sign_x * 0.552, 0.0, 0.108), mat=wood, chamfer=0.0,
                                   grain=ACROSS, foot=True, name='Wall'))
        for height in (0.137, 0.518):
            timber.append(common.block((0.026, 0.4, 0.055), (sign_x * 0.558, 0.0, height), mat=wood, chamfer=0.006,
                                       grain=ACROSS, name='Rail'))
        timber.append(common.block((0.08, 0.44, 0.056), (sign_x * 0.56, 0.0, 0.572), mat=wood, chamfer=0.01,
                                   grain=ACROSS, name='Frame'))
    for sign_y in (-1, 1):
        timber.append(common.block((1.05, 0.022, 0.44), (0.0, sign_y * 0.252, 0.108), mat=wood, chamfer=0.0,
                                   grain=ALONG, foot=True, name='Wall'))
        for height in (0.137, 0.518):
            timber.append(common.block((1.0, 0.026, 0.055), (0.0, sign_y * 0.258, height), mat=wood, chamfer=0.006,
                                       grain=ALONG, name='Rail'))
        for x in (-0.17, 0.17):
            timber.append(common.block((0.05, 0.02, 0.33), (x, sign_y * 0.256, 0.3275), mat=wood, chamfer=0.005,
                                       grain=common.UP, name='Batten'))
        timber.append(common.block((1.2, 0.08, 0.056), (0.0, sign_y * 0.26, 0.572), mat=wood, chamfer=0.01,
                                   grain=ALONG, name='Frame'))
    bars = []
    for index in range(8):
        bars.append(common.slab([(-0.021, 0.0), (0.021, 0.0), (0.0, 0.036)], 1.06,
                                (0.0, -0.1925 + 0.055 * index, 0.556), (0.0, 0.0, 90.0), wood, 0.004, grain=ALONG,
                                name='Bar'))
    bars.append(common.block((0.06, 0.44, 0.03), (0.0, 0.0, 0.541), mat=wood, chamfer=0.0, grain=ACROSS, name='Tie'))
    funnel = bmesh.new()
    for near, far in (((-0.225, 0.542), (-0.03, 0.33)), ((-0.03, 0.33), (0.03, 0.33)), ((0.03, 0.33), (0.225, 0.542))):
        funnel.faces.new([funnel.verts.new(point) for point in (
            (-0.53, near[0], near[1]), (0.53, near[0], near[1]), (0.53, far[0], far[1]), (-0.53, far[0], far[1]))])
    bars.append(common.sheet(funnel, wood, 'Funnel', grain=ALONG))
    brass = []
    for sign_x in (-1, 1):
        for sign_y in (-1, 1):
            brass.append(corner_plate(sign_x, sign_y, 0.6, 0.3, 0.13, 0.11, 0.54, 0.6035))
            brass.append(corner_plate(sign_x, sign_y, 0.6, 0.3, 0.11, 0.095, 0.043, 0.113))
            brass.append(common.plan_stone([(sign_x * a, sign_y * b) for a, b in (
                (0.4835, 0.3045), (0.6045, 0.3045), (0.6045, 0.2035))], 0.597, 0.6045, 'Brass', 0.0015, name='Cap'))
            for height, reach_x, reach_y in ((0.572, (0.035, 0.095), (0.03, 0.08)),
                                             (0.078, (0.03, 0.08), (0.026, 0.066))):
                for reach in reach_x:
                    brass.append(stud((sign_x * (0.6 - reach), sign_y * 0.3035, height), (0.0, sign_y, 0.0)))
                for reach in reach_y:
                    brass.append(stud((sign_x * 0.6035, sign_y * (0.3 - reach), height), (sign_x, 0.0, 0.0)))
    crest = kit.lathe([(0.09, 0.0), (0.09, 0.004), (0.08, 0.008), (0.071, 0.004), (0.036, 0.004), (0.03, 0.012),
                       (0.012, 0.017), (0.0, 0.017)], 16, 'Brass', matrix=kit.frame((0.0, -0.262, 0.3275),
                                                                                  (0.0, -1.0, 0.3275)),
                      cap=False, name='Crest')
    brass.append(crest)
    for angle in range(0, 360, 60):
        spot = Vector((0.054 * math.cos(math.radians(angle)), -0.266, 0.3275 + 0.054 * math.sin(math.radians(angle))))
        brass.append(stud(spot, (0.0, -1.0, 0.0), 0.008))
    parts = timber + bars + brass
    for part in parts:
        common.lumpy(part, 0.0035, 1.3, seed=5)
    return common.finish('OfferingBox', parts, views=((28.0, 24.0), (205.0, 30.0)),
                         closeups=(('top', bars + brass[:12], ((20.0, 50.0),)), ('crest', [crest] + timber[9:14],
                                                                               ((15.0, 8.0),))),
                         margin=0.85)


def build_water_basin():
    """The water basin: a rough boulder with a round bowl cut into its top, a bamboo spout on a
    post behind it and a bamboo ladle on a rest across the bowl."""
    kit.reset()
    random = common.rng(52)

    def rough(angle, ring):
        if ring > 6:
            return 1.0, 0.0
        where = Vector((math.cos(angle) * 1.2, math.sin(angle) * 1.2, ring * 0.33))
        swell = 0.075 * noise.noise(where) + 0.03 * noise.noise(where * 2.7)
        lift = 0.016 * noise.noise(where + Vector((5.0, 0.0, 0.0))) if ring in (4, 5, 6) else 0.0
        return 1.0 + swell * (1.0 if ring < 6 else 0.3), lift

    boulder = common.turned([(0.43, -0.5), (0.45, 0.0), (0.475, 0.17), (0.47, 0.36), (0.44, 0.51), (0.39, 0.6),
                             (0.345, 0.602), (0.315, 0.58), (0.275, 0.47), (0.16, 0.425), (0.0, 0.415)], 20,
                            'CarvedStone', bulge=rough, cap=False, smooth=60.0, name='Boulder')
    common.lumpy(boulder, 0.011, 3.5, seed=3, floor=-0.2)
    common.chip(boulder, (0.31, -0.26, 0.55), (0.55, -0.45, 0.7))
    common.chip(boulder, (-0.44, 0.12, 0.42), (-0.85, 0.2, 0.5))
    stone_parts = [boulder]
    post_foot, post_top = Vector((0.1, 0.585, -0.5)), Vector((0.09, 0.57, 1.02))
    length = (post_top - post_foot).length
    bamboo = [cane(post_foot, post_top, 0.038, 'Bamboo', sides=8, joint=0.29, first=last_joint(length, 0.29, 0.03, 0.4),
                   tip=0.035, hollow=0.02, name='Post')]
    spout_back, spout_mouth = Vector((0.1, 0.66, 0.955)), Vector((0.04, 0.13, 0.83))
    bamboo.append(cane(spout_back, spout_mouth, 0.02, 'Bamboo', sides=8, joint=0.23, first=0.05, tip=0.018,
                       hollow=0.03, name='Spout'))
    cross = bowed(spout_back, spout_mouth, (0.0, 0.0, 0.0), 0.145)
    ties = []
    for slant in ((0.0, 0.5, 1.0), (0.0, 0.5, -1.0)):
        ties.append(common.cord([cross + Vector(point) for point in [
            (math.cos(angle) * 0.047, math.sin(angle) * 0.047 * slant[1] * 2.0, math.sin(angle) * 0.047 * slant[2])
            for angle in [2.0 * math.pi * step / 10 for step in range(10)]]], 0.0045, 'Rope', sides=3, closed=True,
                                name='SpoutTie'))
    rest = []
    for y in (-0.105, -0.15):
        rest.append(cane((-0.4, y + random.uniform(-0.004, 0.004), 0.615), (0.4, y, 0.613), 0.011, 'Bamboo', sides=6,
                         joint=0.24, first=random.uniform(0.05, 0.2), name='Rest'))
    for x in (-0.27, 0.25):
        ties += wrap((x, -0.1275, 0.614), ALONG, lambda angle: 0.017 + 0.021 * abs(math.cos(angle)), 2, 0.0035, 0.008)
    cup_low = Vector((-0.11, -0.128, 0.626))
    ladle = [cane(cup_low + Vector((0.0, 0.0, 0.075)), cup_low, 0.043, 'Bamboo', sides=10, joint=0.5, first=0.008,
                  hollow=0.062, name='Cup')]
    ladle.append(cane(cup_low + Vector((-0.062, 0.004, 0.022)), (0.36, -0.1, 0.612), 0.0075, 'Bamboo', sides=6,
                      joint=0.2, first=0.11, tip=0.0065, name='Handle'))
    parts = stone_parts + bamboo + ties + rest + ladle
    return common.finish('WaterBasin', parts, views=((25.0, 22.0), (200.0, 28.0)),
                         closeups=(('bowl', rest + ladle + ties, ((20.0, 35.0),)),),
                         notes=['water surface, if any: z = 0.56, radius 0.30 around (0.00, 0.00)'])


HOKORA_RIDGE = (0.13, 1.58)


def hokora_roof(y):
    """Returns the height of the top of the roof of the wayside shrine at y: a short back slope
    and a longer, hollow front slope."""
    ridge_y, ridge_z = HOKORA_RIDGE
    if y >= ridge_y:
        fraction = min((y - ridge_y) / 0.31, 1.0)
        return ridge_z - 0.24 * (1.0 - (1.0 - fraction) ** 1.25)
    fraction = min((ridge_y - y) / 0.55, 1.0)
    return ridge_z - 0.34 * (1.0 - (1.0 - fraction) ** 1.4)


def door_leaf(bm, left, right, low, high, front, frame=0.026, recess=0.007):
    """Adds a door leaf to a bmesh, facing -Y: a flat frame around a panel that is set back."""
    outer = [(left, low), (right, low), (right, high), (left, high)]
    inner = [(left + frame, low + frame), (right - frame, low + frame), (right - frame, high - frame),
             (left + frame, high - frame)]
    rim = [bm.verts.new((x, front, z)) for x, z in outer]
    edge = [bm.verts.new((x, front, z)) for x, z in inner]
    deep = [bm.verts.new((x, front + recess, z)) for x, z in inner]
    for index in range(4):
        following = (index + 1) % 4
        bm.faces.new((rim[index], rim[following], edge[following], edge[index]))
        bm.faces.new((edge[index], edge[following], deep[following], deep[index]))
    bm.faces.new(deep)


def hokora_roof_parts():
    """Returns the roof of the wayside shrine: a copper sheet with standing seams, a ridge cover
    and the bargeboards under its ends."""
    stations = [-0.42, -0.35, -0.27, -0.17, -0.06, 0.05, 0.13, 0.21, 0.3, 0.38, 0.44]
    half = 0.44
    rings = []
    for x in (-half, -0.15, 0.15, half):
        sag = 0.008 * noise.noise(Vector((x * 3.0, 0.4, 0.0)))
        top = [Vector((x, y, hokora_roof(y) + sag)) for y in stations]
        rings.append(top + [point - common.UP * 0.032 for point in reversed(top)])
    parts = [common.loft(rings, 'CopperPatina', 'Roof', smooth=35.0, weighted=False)]
    seams = bmesh.new()
    for index in range(10):
        x = -0.405 + 0.09 * index
        row = []
        for y in stations:
            height = hokora_roof(y) + 0.008 * noise.noise(Vector((x * 3.0, 0.4, 0.0)))
            row.append([seams.verts.new((x + offset, y, height + rise))
                        for offset, rise in ((-0.011, -0.003), (0.0, 0.013), (0.011, -0.003))])
        for near, far in zip(row, row[1:]):
            seams.faces.new((near[0], near[1], far[1], far[0]))
            seams.faces.new((near[1], near[2], far[2], far[1]))
        seams.faces.new(row[0][::-1])
        seams.faces.new(row[-1])
    parts.append(common.sheet(seams, 'CopperPatina', 'Seams', smooth=30.0))
    ridge_y, ridge_z = HOKORA_RIDGE
    path = [(x, ridge_y, ridge_z + 0.004 + 0.022 * (abs(x) / 0.47) ** 2.2) for x in (-0.47, -0.3, 0.0, 0.3, 0.47)]
    parts.append(common.loft(common.sweep(path, common.rect(0.085, 0.062, 0.01, low=-0.016), side=ACROSS),
                             'CopperPatina', 'Ridge', ends=0.008, smooth=40.0))
    for sign in (-1, 1):
        parts.append(common.block((0.03, 0.105, 0.085), (sign * 0.462, ridge_y, ridge_z + 0.034), mat='CopperPatina',
                                  chamfer=0.008, taper=(1.0, 0.6), name='RidgeEnd'))
        line = [(sign * 0.412, y, hokora_roof(y) - 0.03) for y in stations]
        parts.append(common.loft(common.sweep(line, common.rect(0.024, 0.058, 0.005, low=0.0), side=ALONG), 'WoodDark',
                                 'Barge', ends=0.005, smooth=40.0))
    return parts


def build_hokora():
    """The wayside shrine: a tall, slim timber shrine with tiny doors and a porch under a copper
    roof, on two base stones, with a thin straw rope and paper streamers across its front."""
    kit.reset()
    random = common.rng(53)
    wood = 'WoodDark'

    def squared(angle, ring):
        power = 5.0
        flat = (abs(math.cos(angle)) ** power + abs(math.sin(angle)) ** power) ** (-1.0 / power)
        where = Vector((math.cos(angle) * 1.5, math.sin(angle) * 1.5, ring * 0.5))
        return flat * (1.0 + (0.035 * noise.noise(where) if ring > 0 else 0.0)), 0.0

    lower = common.turned([(0.47, -1.0), (0.465, 0.0), (0.455, 0.2), (0.445, 0.36), (0.41, 0.42), (0.3, 0.425)], 16,
                          'CarvedStone', bulge=squared, smooth=50.0, name='BaseStone')
    common.lumpy(lower, 0.012, 3.0, seed=4, floor=-0.2)
    common.chip(lower, (0.36, -0.4, 0.34), (0.5, -0.6, 0.6))
    upper = common.block((0.8, 0.8, 0.29), (0.0, 0.0, 0.41), mat='CarvedStone', chamfer=0.018, foot=True,
                         name='BaseSlab')
    common.lumpy(upper, 0.007, 3.5, seed=6, cuts=1)
    common.chip(upper, (-0.36, -0.37, 0.66), (-0.6, -0.5, 0.6))
    kit.transform(upper, rot=(0.0, 0.0, 2.5))
    floor_top, plate = 0.75, 1.365
    frame = [common.block((0.62, 0.72, 0.058), (0.0, -0.02, 0.692), mat=wood, chamfer=0.01, grain=ALONG, foot=True,
                          name='Floor')]
    for sign in (-1, 1):
        for y in (-0.04, 0.3):
            frame.append(common.block((0.046, 0.046, plate - floor_top + 0.01), (sign * 0.22, y, floor_top - 0.005),
                                      mat=wood, chamfer=0.006, grain=common.UP, foot=True, name='Post'))
        frame.append(common.block((0.036, 0.036, 0.45), (sign * 0.22, -0.33, floor_top - 0.005), mat=wood,
                                  chamfer=0.005, grain=common.UP, foot=True, name='PorchPost'))
        outline = [(-0.04, floor_top), (0.3, floor_top)]
        outline += [(y, hokora_roof(y) - 0.036) for y in (0.3, 0.21, 0.13, 0.05, -0.04)]
        frame.append(common.slab(outline, 0.016, (sign * 0.22, 0.0, 0.0), (0.0, 0.0, 90.0), wood, 0.0,
                                 grain=common.UP, name='SideWall'))
        frame.append(common.block((0.03, 0.4, 0.036), (sign * 0.22, 0.13, 1.03), mat=wood, chamfer=0.005, grain=ACROSS,
                                  name='SideRail'))
    frame.append(common.block((0.4, 0.016, hokora_roof(0.3) - 0.04 - floor_top), (0.0, 0.3, floor_top), mat=wood,
                              chamfer=0.0, grain=common.UP, foot=True, name='BackWall'))
    frame.append(common.block((0.4, 0.016, hokora_roof(-0.04) - 0.04 - floor_top), (0.0, -0.022, floor_top), mat=wood,
                              chamfer=0.0, grain=common.UP, foot=True, name='FrontWall'))
    for y, long in ((-0.04, 0.6), (0.3, 0.6)):
        frame.append(common.block((long, 0.05, 0.05), (0.0, y, plate + 0.025), mat=wood, chamfer=0.007, grain=ALONG,
                                  name='Plate'))
    frame.append(common.block((0.58, 0.045, 0.045), (0.0, -0.33, 1.213), mat=wood, chamfer=0.007, grain=ALONG,
                              name='PorchBeam'))
    for sign in (-1, 1):
        frame.append(common.block((0.03, 0.3, 0.04), (sign * 0.22, -0.185, 1.21), mat=wood, chamfer=0.005,
                                  grain=ACROSS, name='PorchTie'))
    sill, lintel = floor_top + 0.04, 1.25
    doors = [common.block((0.4, 0.042, 0.045), (0.0, -0.04, floor_top + 0.0175), mat=wood, chamfer=0.006, grain=ALONG,
                          name='Sill'),
             common.block((0.4, 0.042, 0.045), (0.0, -0.04, lintel + 0.0225), mat=wood, chamfer=0.006, grain=ALONG,
                          name='Lintel')]
    leaves = bmesh.new()
    door_leaf(leaves, -0.197, -0.002, sill, lintel, -0.047)
    door_leaf(leaves, 0.002, 0.197, sill, lintel, -0.047)
    doors.append(common.sheet(leaves, wood, 'Doors', grain=common.UP, smooth=30.0))
    doors.append(common.block((0.07, 0.012, 0.022), (0.0, -0.052, 1.02), mat=wood, chamfer=0.003, grain=ALONG,
                              name='Bolt'))
    roof = hokora_roof_parts()
    line = common.catenary((-0.238, -0.356, 1.135), (0.238, -0.356, 1.135), 0.035, 14)
    rope = [common.rope(line, lambda fraction: 0.01 + 0.006 * math.sin(math.pi * fraction), pitch=0.11, per_strand=2,
                        name='Rope')]
    paper = []
    for fraction in (0.25, 0.5, 0.75):
        hang = line[round(fraction * 14)] + Vector((0.0, -0.004, -0.014))
        for step in range(3):
            shift = 0.011 if step % 2 == 0 else -0.011
            paper.append(common.block((0.026, 0.0014, 0.034),
                                      hang + Vector((shift, -0.002 * step, -0.03 * step - 0.017)),
                                      (6.0 * step, 0.0, random.uniform(-5.0, 5.0)), 'Paper', 0.0, name='Streamer'))
        for side in (-1, 1):
            wisp = line[round(fraction * 14) + side * 2] - common.UP * 0.012
            rope.append(common.cord([wisp, wisp + Vector((random.uniform(-0.01, 0.01), -0.006, -0.06))], 0.0045,
                                    'Rope', sides=3, name='Wisp'))
    timber = frame + doors + roof + rope + paper
    common.tilt(timber, (0.0, 0.0, 0.7), (1.2, -1.6, 2.5))
    parts = [lower, upper] + timber
    return common.finish('Hokora', parts, views=((22.0, 10.0), (200.0, 20.0), (80.0, 6.0)),
                         closeups=(('front', doors + rope + paper + frame[:7], ((12.0, 2.0),)),
                                   ('roof', roof, ((35.0, 30.0),))), size=(720, 800))


def girth(height):
    """Returns the radius of the round shape that the robe of the statue is cut from at a height."""
    profile = [(0.14, 0.136), (0.2, 0.15), (0.3, 0.15), (0.4, 0.145), (0.48, 0.14), (0.54, 0.131), (0.575, 0.112),
               (0.6, 0.08), (0.62, 0.062), (0.645, 0.054)]
    for (low, a), (high, b) in zip(profile, profile[1:]):
        if height <= high:
            return a + (b - a) * max(height - low, 0.0) / (high - low)
    return profile[-1][1]


def robe(angle, height):
    """Returns how far the robe of the statue stands from its axis in a direction at a height:
    flatter in front and behind, fuller where the sleeves hang, and in folds near its hem."""
    flat = 1.0 - 0.17 * math.sin(angle) ** 2
    sleeves = 0.012 * math.cos(angle) ** 2 * math.exp(-((height - 0.42) / 0.11) ** 2)
    folds = 0.011 * math.cos(6.0 * angle) * max(0.0, (0.3 - height) / 0.16)
    return girth(height) * flat + sleeves + folds


def build_jizo():
    """The roadside guardian statue: a small monk of worn stone with joined hands on a lotus and
    a rough base stone, with a red cloth bib tied around its neck."""
    kit.reset()
    rock = 'CarvedStone'
    base = common.block((0.5, 0.44, 0.61), (0.0, 0.0, -0.5), mat=rock, chamfer=0.022, foot=True, taper=(0.93, 0.93),
                        name='Base')
    common.lumpy(base, 0.01, 3.0, seed=7, cuts=1)
    common.chip(base, (0.2, -0.19, 0.08), (0.6, -0.5, 0.65))
    lotus = common.turned([(0.13, 0.1), (0.172, 0.112), (0.188, 0.138), (0.176, 0.16), (0.15, 0.17), (0.0, 0.172)], 40,
                          rock, bulge=stone.petals(10, 0.17, {1: 0.6, 2: 1.0, 3: 0.7}), cap=False, name='Lotus')
    heights = [0.14, 0.17, 0.22, 0.3, 0.38, 0.45, 0.51, 0.55, 0.578, 0.6, 0.62, 0.645]

    def shape(angle, ring):
        return robe(angle, heights[ring]) / girth(heights[ring]), 0.0

    body = common.turned([(girth(height), height) for height in heights], 24, rock, bulge=shape, cap=False,
                         smooth=70.0, name='Body')
    head = common.ball(0.1, mat=rock, segments=16, rings=10, scale=(0.95, 1.0, 1.08), name='Head')
    for vert in head.data.vertices:
        swell = 1.0 + 0.1 * vert.co.z / 0.108
        vert.co.x *= swell
        vert.co.y *= swell
    kit.transform(head, (0.0, -0.006, 0.728), (5.0, 0.0, 0.0))
    figure = [body, head]
    for sign in (-1, 1):
        ear = common.ball(0.03, mat=rock, segments=8, rings=6, scale=(0.36, 0.45, 1.25), name='Ear')
        figure.append(kit.transform(ear, (sign * 0.097, 0.006, 0.714), (0.0, sign * 7.0, 0.0)))
    nose = common.ball(0.012, mat=rock, segments=6, rings=4, scale=(0.7, 0.7, 1.5), name='Nose')
    figure.append(kit.transform(nose, (0.0, -0.106, 0.722)))
    line, sizes = [], []
    for step in range(13):
        fraction = step / 12.0
        angle = math.radians(-186.0 + 192.0 * fraction)
        height = 0.355 + 0.065 * math.sin(math.pi * fraction) ** 1.5
        reach = robe(angle, height) - 0.02 + 0.022 * math.sin(math.pi * fraction) ** 0.7
        line.append(Vector((reach * math.cos(angle), reach * math.sin(angle), height)))
        sizes.append(0.012 + 0.019 * math.sin(math.pi * fraction) ** 0.6)
    rings = []
    for point, size, (_, normal, binormal) in zip(line, sizes, common.frames(line)):
        rings.append([point + (normal * math.cos(turn) * 1.35 + binormal * math.sin(turn)) * size
                      for turn in [2.0 * math.pi * side / 8 for side in range(8)]])
    figure.append(common.loft(rings, rock, 'Arms', smooth=70.0, weighted=False))
    hands = common.ball(0.046, mat=rock, segments=10, rings=6, scale=(0.54, 0.58, 1.15), name='Hands')
    figure.append(kit.transform(hands, (0.0, -(robe(-math.pi / 2.0, 0.42) + 0.022), 0.43), (-12.0, 0.0, 0.0)))
    for part in figure:
        common.lumpy(part, 0.0035, 9.0, seed=2)
    common.chip(head, (0.04, -0.02, 0.812), (0.45, -0.2, 0.85))

    def bib_point(u, v):
        spread = math.radians(74.0 - 16.0 * v)
        angle = -math.pi / 2.0 + (2.0 * u - 1.0) * spread
        bottom = 0.487 + 0.06 * (2.0 * u - 1.0) ** 2
        height = 0.618 + (bottom - 0.618) * v
        reach = robe(angle, height) + 0.007 + 0.01 * v * v
        return (reach * math.cos(angle), reach * math.sin(angle), height)

    bib = kit.surface(bib_point, 8, 5, 'ClothRed', thickness=0.004, name='Bib')
    neck = [(angle, robe(angle, 0.618) + 0.008) for angle in [2.0 * math.pi * step / 14 for step in range(14)]]
    band = common.cord([(math.cos(angle) * reach, math.sin(angle) * reach, 0.618 + 0.004 * math.sin(angle))
                        for angle, reach in neck], 0.0075, 'ClothRed', sides=4, closed=True, name='Band')
    back = robe(math.pi / 2.0, 0.618) + 0.012
    tails = [common.cord([(0.0, back, 0.618), (side * 0.02, back + 0.014, 0.58), (side * 0.03, back + 0.03, 0.53)],
                         0.006, 'ClothRed', sides=4, name='Tail') for side in (-1, 1)]
    cloth = [bib, band] + tails
    common.tilt(figure + cloth, (0.0, 0.0, 0.14), (-1.5, 1.2, 0.0))
    parts = [base, lotus] + figure + cloth
    return common.finish('Jizo', parts, views=((20.0, 8.0), (200.0, 15.0), (80.0, 5.0)),
                         closeups=(('bust', [head, bib, band] + figure[2:], ((15.0, 5.0),)),), size=(640, 800))


def build_stepping_stones():
    """The garden path piece: five flat stones in a loose line along Y."""
    kit.reset()
    random = common.rng(59)
    parts = []
    for index in range(5):
        x = (0.1 if index % 2 == 0 else -0.1) + random.uniform(-0.04, 0.04)
        y = -1.2 + 0.6 * index + random.uniform(-0.02, 0.02)
        long, short = random.uniform(0.31, 0.36), random.uniform(0.2, 0.235)
        turn = random.uniform(-0.3, 0.3)
        height = 0.06 + random.uniform(-0.008, 0.006)
        outline = []
        for step in range(14):
            angle = 2.0 * math.pi * step / 14 + random.uniform(-0.09, 0.09)
            reach = 1.0 + 0.13 * noise.noise(Vector((math.cos(angle) * 1.4 + index * 7.3, math.sin(angle) * 1.4, 0.5)))
            a, b = long * reach * math.cos(angle), short * reach * math.sin(angle)
            outline.append(Vector((a * math.cos(turn) - b * math.sin(turn), a * math.sin(turn) + b * math.cos(turn),
                                   0.0)))
        rings = [[Vector((x, y, level)) + point * grow for point in outline]
                 for grow, level in ((1.1, -0.3), (1.05, 0.0), (1.0, height - 0.022), (0.955, height - 0.005),
                                     (0.9, height))]
        slab = common.loft(rings, 'CarvedStone', 'Stone', caps='last', smooth=50.0, weighted=False)
        parts.append(common.lumpy(slab, 0.008, 5.0, seed=index, floor=-0.1, top=height - 0.001))
    return common.finish('SteppingStones', parts, views=((30.0, 28.0), (110.0, 40.0)),
                         closeups=(('stone', parts[:1], ((25.0, 18.0),)),))


def build_bamboo_fence():
    """The garden fence: three thick bamboo posts, three rails through them, and upright canes
    that stand in turn before and behind the rails, tied at every crossing."""
    kit.reset()
    random = common.rng(61)
    parts = []
    rails = (0.2, 0.55, 0.88)
    for index, x in enumerate((-1.44, 0.0, 1.44)):
        top = Vector((x + random.uniform(-0.012, 0.012), random.uniform(-0.01, 0.01), 0.99 if index == 1 else 1.05))
        foot = Vector((x, 0.0, -1.0))
        length = (top - foot).length
        parts.append(cane(foot, top, 0.047, sides=8, joint=0.33, first=last_joint(length, 0.33, 0.03, 0.95), tip=0.044,
                          hollow=0.016, name='Post'))
        for height in rails:
            slant = (1.0, 0.0, 1.0 if (index + round(height * 10.0)) % 2 == 0 else -1.0)
            parts.append(common.cord([Vector((x, 0.0, height)) + Vector(slant).normalized() * (0.058 * math.cos(angle))
                                      + Vector(ACROSS) * (0.058 * math.sin(angle))
                                      for angle in [2.0 * math.pi * step / 6 for step in range(6)]],
                                     0.005, 'Rope', sides=3, closed=True, name='PostTie'))
    for height in rails:
        parts.append(cane((-1.44, 0.0, height + random.uniform(-0.006, 0.006)),
                          (1.44, 0.0, height + random.uniform(-0.006, 0.006)), 0.017, sides=5, joint=0.42,
                          first=random.uniform(0.08, 0.36), caps=False,
                          bow=(0.0, random.uniform(-0.004, 0.004), -0.007), name='Rail'))
    count = 0
    for bay in (-1, 1):
        for step in range(1, 6):
            x = bay * 0.24 * step
            side = -1 if count % 2 == 0 else 1
            count += 1
            top = Vector((x + random.uniform(-0.01, 0.01), side * 0.032, random.uniform(0.94, 1.0)))
            foot = Vector((x, side * 0.032, -0.12))
            length = (top - foot).length
            joint = random.uniform(0.32, 0.38)
            parts.append(cane(foot, top, 0.0145, sides=5, joint=joint, first=last_joint(length, joint, 0.014, 0.1),
                              tip=0.0125, caps='last', name='Upright'))
            for height in rails:
                slant = (1.0, 0.0, 1.0 if (count + round(height * 10.0)) % 2 == 0 else -1.0)
                parts += tie((x, 0.0, height), slant, (0.0, side, 0.0), 0.054, -0.024, 0.03, random, 0.0052)
    result = common.finish('BambooFence', parts, views=((20.0, 10.0), (200.0, 16.0)), size=(1200, 560))
    if common.OPTIONS['preview']:
        common.shoot_from('BambooFence_ties', (0.55, -1.0, 0.85), (0.2, 0.0, 0.62), 35.0)
    return result


NOBORI_BAR = 4.06


def build_nobori():
    """The banner pole: a tall bamboo pole lashed to a stake, with a short cross bar at its top
    from which the banner hangs."""
    kit.reset()
    foot, top, bow = Vector((0.0, 0.0, -1.0)), Vector((0.025, 0.01, 4.2)), (0.035, -0.012, 0.0)
    length = (top - foot).length
    pole = cane(foot, top, 0.03, 'Bamboo', sides=8, joint=0.345, first=last_joint(length, 0.345, 0.03, 0.9), tip=0.019,
                bow=bow, name='Pole')

    def pole_at(height):
        return bowed(foot, top, bow, (height + 1.0) / 5.2)

    here = pole_at(NOBORI_BAR)
    front = here.y - 0.033
    bar = cane((here.x - 0.075, front, NOBORI_BAR + 0.004), (here.x + 0.69, front, NOBORI_BAR - 0.012), 0.0125,
               'Bamboo', sides=6, joint=0.27, first=0.05, tip=0.0105, name='Bar')
    ties = []
    for slant in (1.0, -1.0):
        ties.append(common.cord([Vector((here.x, here.y - 0.012, NOBORI_BAR))
                                 + Vector((1.0, 0.0, slant)).normalized() * (0.03 * math.cos(angle))
                                 + Vector(ACROSS) * (0.038 * math.sin(angle))
                                 for angle in [2.0 * math.pi * step / 8 for step in range(8)]], 0.0045, 'Rope', sides=3,
                                closed=True, name='BarTie'))
    for index in range(4):
        x = here.x + 0.09 + 0.175 * index
        height = NOBORI_BAR + 0.004 - 0.016 * (x - here.x + 0.075) / 0.765
        ties.append(common.cord([(x + 0.002 * math.sin(angle), front + 0.018 * math.sin(angle),
                                  height - 0.008 + 0.022 * math.cos(angle))
                                 for angle in [2.0 * math.pi * step / 6 for step in range(6)]], 0.003, 'Rope', sides=3,
                                closed=True, name='BannerTie'))
    stake_foot, stake_top = Vector((-0.078, 0.012, -1.0)), Vector((-0.07, 0.008, 0.86))
    stake = cane(stake_foot, stake_top, 0.04, 'Bamboo', sides=8, joint=0.31,
                 first=last_joint((stake_top - stake_foot).length, 0.31, 0.03, 0.9), tip=0.037, hollow=0.018,
                 name='Stake')
    for height in (0.22, 0.7):
        middle = (pole_at(height) + bowed(stake_foot, stake_top, (0.0, 0.0, 0.0), (height + 1.0) / 1.86)) / 2.0
        ties += wrap(middle, common.UP, lambda angle: 0.046 + 0.034 * abs(math.cos(angle)) ** 1.5, 3)
    hang = (here.x + 0.02 + 0.33, front, NOBORI_BAR - 0.03)
    notes = ['banner hangs at (%.2f, %.2f, %.2f): middle of its top edge, cloth in the XZ plane, its pole side edge '
             'at x = %.2f' % (hang[0], hang[1], hang[2], hang[0] - 0.3)]
    parts = [pole, bar, stake] + ties
    result = common.finish('Nobori', parts, views=((15.0, 4.0), (200.0, 8.0)), size=(480, 900), notes=notes)
    if common.OPTIONS['preview']:
        common.shoot_from('Nobori_top', (0.75, -1.3, 4.25), (0.3, 0.0, 4.02), 50.0, floor=None, size=(800, 500))
        common.shoot_from('Nobori_foot', (0.8, -1.5, 0.9), (0.0, 0.0, 0.45), 40.0, size=(600, 700))
    return result


BRUSH_STROKES = [
    [(0.166 * math.cos(math.radians(235.0 - 318.0 * step / 9.0)) * (1.0 + 0.08 * step / 9.0),
      -0.8 + 0.166 * math.sin(math.radians(235.0 - 318.0 * step / 9.0)) * (1.0 + 0.08 * step / 9.0),
      0.038 - 0.026 * (step / 9.0) ** 0.8) for step in range(10)],
    [(-0.05, -2.02, 0.02), (-0.085, -1.82, 0.026), (-0.15, -1.62, 0.02), (-0.235, -1.47, 0.003)],
    [(0.005, -2.06, 0.02), (0.0, -1.8, 0.028), (0.012, -1.52, 0.021), (0.045, -1.3, 0.003)],
    [(0.06, -2.02, 0.019), (0.1, -1.86, 0.024), (0.165, -1.72, 0.018), (0.245, -1.63, 0.003)],
    [(-0.235, -2.37, 0.012), (-0.12, -2.325, 0.03), (0.01, -2.385, 0.022), (0.13, -2.46, 0.03),
     (0.24, -2.425, 0.006)],
    [(-0.14, -2.66, 0.012), (-0.125, -2.7, 0.027), (-0.105, -2.75, 0.01)],
    [(0.01, -2.7, 0.012), (0.03, -2.745, 0.029), (0.055, -2.8, 0.01)],
]


def smoothed(points, steps=3):
    """Returns a stroke with more points, on a smooth curve through the given ones."""
    result = []
    for index in range(len(points) - 1):
        before = points[max(index - 1, 0)]
        after = points[min(index + 2, len(points) - 1)]
        start, end = points[index], points[index + 1]
        for step in range(steps):
            t = step / steps
            result.append(tuple(0.5 * (2.0 * p1 + (p2 - p0) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t * t
                                       + (3.0 * p1 - p0 - 3.0 * p2 + p3) * t ** 3)
                                for p0, p1, p2, p3 in zip(before, start, end, after)))
    return result + [points[-1]]


def brush(points):
    """Returns the cutter of one brush stroke: a flat tube through (x, z, half width) points that
    stands through the plane of the banner."""
    points = smoothed(points)
    path = [Vector((x, 0.0, z)) for x, z, _ in points]
    rings = []
    for index, (_, _, half) in enumerate(points):
        half = max(half, 0.002)
        tangent = (path[min(index + 1, len(path) - 1)] - path[max(index - 1, 0)]).normalized()
        across = Vector((-tangent.z, 0.0, tangent.x))
        rings.append([path[index] + across * a + Vector(ACROSS) * b
                      for a, b in ((-half, -0.05), (half, -0.05), (half, 0.05), (-half, 0.05))])
    return common.loft(rings, None, 'Brush', weighted=False)


def build_nobori_cloth():
    """The banner of the pole: one sheet of white cloth with a red band at its top and brush
    strokes of ink, which are cut into the same sheet so that they sway with it."""
    kit.reset()
    wide, long, columns, rows = 0.6, 3.0, 4, 24
    bm = bmesh.new()
    grid = [[bm.verts.new((-wide / 2.0 + wide * column / columns, 0.0, -long * row / rows))
             for column in range(columns + 1)] for row in range(rows + 1)]
    for row in range(rows):
        for column in range(columns):
            face = bm.faces.new((grid[row][column], grid[row + 1][column], grid[row + 1][column + 1],
                                 grid[row][column + 1]))
            face.material_index = 1 if row < 2 else 0
    cloth = common.sheet(bm, 'NoboriWhite', 'Cloth', smooth=30.0)
    cloth.data.materials.append(kit.material('NoboriRed'))
    cloth.data.materials.append(kit.material('NoboriInk'))
    cutter = kit.join([brush(points) for points in BRUSH_STROKES], 'Brush')
    inked = kit.copy(cloth)
    for obj, operation in ((cloth, 'DIFFERENCE'), (inked, 'INTERSECT')):
        modifier = obj.modifiers.new('Brush', 'BOOLEAN')
        modifier.operation = operation
        modifier.solver = 'EXACT'
        modifier.object = cutter
        kit.apply_modifiers(obj)
    for polygon in inked.data.polygons:
        polygon.material_index = 2
    bpy.data.objects.remove(cutter)
    sheet = kit.join([cloth, inked], 'Sheet')
    merged = bmesh.new()
    merged.from_mesh(sheet.data)
    bmesh.ops.remove_doubles(merged, verts=merged.verts, dist=2e-5)
    merged.to_mesh(sheet.data)
    merged.free()
    modifier = sheet.modifiers.new('Solid', 'SOLIDIFY')
    modifier.thickness = 0.002
    modifier.offset = 0.0
    return common.finish('NoboriCloth', [sheet], views=((0.0, 0.0), (180.0, 0.0), (40.0, 10.0)), floor=None,
                         size=(420, 900))


def build_incense_burner():
    """The incense burner: a bronze cauldron on three bowed legs with ring handles, and a roof on
    small posts over the glowing charcoal in it."""
    kit.reset()
    random = common.rng(71)
    metal = 'Bronze'
    bowl = kit.lathe([(0.0, 0.3), (0.16, 0.305), (0.29, 0.342), (0.375, 0.41), (0.418, 0.49), (0.425, 0.525),
                      (0.442, 0.53), (0.442, 0.562), (0.425, 0.567), (0.41, 0.6), (0.385, 0.64), (0.388, 0.66),
                      (0.44, 0.682), (0.468, 0.69), (0.468, 0.706), (0.372, 0.706), (0.35, 0.69), (0.34, 0.62)], 24,
                     metal, cap=False, name='Bowl')
    bed = kit.lathe([(0.345, 0.636), (0.3, 0.642), (0.24, 0.656), (0.18, 0.672), (0.12, 0.686), (0.06, 0.696),
                     (0.0, 0.7)], 28, 'IronDark', cap=False, name='Charcoal')
    common.lumpy(bed, 0.012, 23.0, seed=5)
    broken = bmesh.new()
    broken.from_mesh(bed.data)
    bmesh.ops.triangulate(broken, faces=broken.faces[:], quad_method='SHORT_EDGE')
    broken.to_mesh(bed.data)
    broken.free()
    common.recolor(bed, 'FireGlow', lambda center, normal: noise.noise(Vector((
        center.x * 17.0, center.y * 17.0, 0.3))) > 0.17)
    embers = [bed]
    for index in range(12):
        angle = 2.0 * math.pi * index / 12 + random.uniform(-0.2, 0.2)
        reach = random.uniform(0.05, 0.27)
        lump = common.block((random.uniform(0.045, 0.08), random.uniform(0.03, 0.045), random.uniform(0.028, 0.04)),
                            (reach * math.cos(angle), reach * math.sin(angle), 0.71 - reach * 0.21),
                            (random.uniform(-30.0, 30.0), random.uniform(-30.0, 30.0), random.uniform(0.0, 180.0)),
                            'FireGlow' if index % 5 < 3 else 'IronDark', 0.0, name='Coal')
        embers.append(common.lumpy(lump, 0.007, 31.0, seed=index))
    legs = []
    for index in range(3):
        angle = math.radians(270.0 + 120.0 * index)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        side = Vector((-math.sin(angle), math.cos(angle), 0.0))
        line = [(0.3, 0.47), (0.375, 0.405), (0.4, 0.33), (0.378, 0.24), (0.345, 0.15), (0.34, 0.08), (0.37, 0.03),
                (0.375, 0.0), (0.375, -0.06)]
        sizes = [0.055, 0.07, 0.064, 0.05, 0.042, 0.043, 0.052, 0.058, 0.058]
        path = [out * reach + common.UP * height for reach, height in line]
        legs.append(common.loft(common.sweep(path, lambda station: common.rect(2.0 * sizes[station],
                                                                               2.0 * sizes[station],
                                                                               0.32 * sizes[station]), side=side),
                                metal, 'Leg', smooth=50.0))
    trim = []
    for step in range(10):
        angle = math.radians(18.0 + 36.0 * step)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        trim.append(stud(out * 0.441 + common.UP * 0.546, out, 0.019, metal))
    for sign in (-1, 1):
        trim.append(stud((sign * 0.44, 0.0, 0.546), (sign, 0.0, 0.0), 0.042, metal, 8))
        hang = Vector((sign * 0.452, 0.0, 0.54))
        down = Vector((-sign * math.sin(math.radians(22.0)), 0.0, -math.cos(math.radians(22.0))))
        trim.append(common.cord([hang + down * (0.056 * (1.0 - math.cos(turn)))
                                 + Vector(ACROSS) * (0.056 * math.sin(turn))
                                 for turn in [2.0 * math.pi * step / 12 for step in range(12)]], 0.011, metal, sides=5,
                                closed=True, name='Ring'))
    posts = []
    for step in range(6):
        angle = math.radians(60.0 * step)
        posts.append(kit.lathe([(0.027, 0.7), (0.027, 0.716), (0.016, 0.73), (0.022, 0.775), (0.016, 0.815),
                                (0.027, 0.83), (0.027, 0.905)], 6, metal,
                               at=(0.405 * math.cos(angle), 0.405 * math.sin(angle), 0.0), cap=False, smooth=40.0,
                               name='Baluster'))
    roof = stone.lantern_roof(0.83, eave=0.445, neck=0.075, rise=0.125, mat=metal)
    jewel = kit.lathe([(0.078, 1.022), (0.088, 1.032), (0.062, 1.042), (0.044, 1.05), (0.058, 1.062), (0.062, 1.074),
                       (0.046, 1.09), (0.0, 1.1)], 12, metal, cap=False, name='Jewel')
    parts = [bowl] + embers + legs + trim + posts + roof + [jewel]
    for part in [bowl] + legs + roof + [jewel]:
        common.lumpy(part, 0.003, 6.0, seed=3)
    return common.finish('IncenseBurner', parts, views=((20.0, 12.0), (200.0, 24.0)),
                         closeups=(('fire', [bowl] + embers + posts, ((20.0, 28.0),)),),
                         notes=['embers centre at (0.00, 0.00, 0.72)'])
