"""Supports characters.py and is not run directly. The barbarian: a northern raider with a shaggy fur mantle over
a bare chest crossed by a leather harness, a wide belt over a kilt of leather strips and a wool wrap, laced
bracers, fur-trimmed boots, a necklace of fangs, arm rings, long hair with braids and a beard.
"""
import math
import os
import random

from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

import kit
from characters_body import Body, FEET, FRONT, HEAD, TEXTURES, TORSO, UP, bump, clamp, ease, look, mix, picture, share
from characters_braids import comb, crop, plait, tuft
from characters_cloth import belt, drape, sash, shoes, skirt, wrap
from characters_fur import pelt
from characters_plate import dots, edged, lip, shell, strap
from characters_shapes import band, block, cord, ring, sheet, spread, studs

HIDE, TUFTS, LEATHER, STRIPS, WOOL, CLOTH, BRONZE, BONE = 'Fur', 'FurTufts', 'LeatherRaider', 'LeatherRaiderDark', 'KiltWool', 'Wool', 'Bronze', 'BoneAged'
HAIR, BEARD, SKIN = 'HairRaider', 'BeardRaider', 'Skin_raider'
# Where the picture of the hair has its ends, as crop takes them. Scripts/Support/Textures/barbarian.py draws
# the picture and has the same numbers.
ENDS = (((0.0, 0.618), (0.1, 0.012)), ((0.62, 1.0), (0.352, 0.288)))
BACK = Vector((0.0, 1.0, 0.0))
MOUSTACHE = (304.0 / 1024.0, 4.0 / 1024.0, 264.0 / 1024.0)


def surface(body, bones):
    """The skin that follows some bones, as a surface that things are laid onto."""
    faces = [tuple(polygon.vertices) for polygon in body.base.data.polygons
             if all('body' in body.info[index] and share(body.info[index], bones) > 0.5 for index in polygon.vertices)]
    return BVHTree.FromPolygons([tuple(point) for point in body.points], faces)


def touch(tree, start, toward):
    """Where a ray from a point meets a surface, and the direction that leaves the surface there."""
    place, normal, _, _ = tree.ray_cast(Vector(start), Vector(toward))
    if place is None:
        raise ValueError('Nothing of the body is in that direction.')
    return place, -normal if normal.dot(Vector(toward)) > 0.0 else normal


def taut(points, normals, passes=40):
    """Pulls a line that lies on a surface tight, so that it spans the hollows on its way instead of following them."""
    points = [point.copy() for point in points]
    for _ in range(passes):
        for index in range(1, len(points) - 1):
            rise = ((points[index - 1] + points[index + 1]) / 2.0 - points[index]).dot(normals[index])
            if rise > 0.0:
                points[index] += normals[index] * rise
    return points


def rounded(points, passes=2):
    """Rounds the corners of a line off, keeping its ends."""
    for _ in range(passes):
        points = [points[0]] + [(points[index - 1] + points[index] * 2.0 + points[index + 1]) / 4.0 for index in range(1, len(points) - 1)] + [points[-1]]
    return points


def seat(at, normal, up=UP):
    """A frame at a point whose +Y leaves a surface, whose +Z is as close to a direction as it can be and whose
    +X follows from the two, so that nothing built in it is mirrored and its faces look outward."""
    normal = Vector(normal).normalized()
    upright = Vector(up) - normal * Vector(up).dot(normal)
    if upright.length < 1e-4:
        upright = Vector((1.0, 0.0, 0.0)) - normal * normal.x
    upright.normalize()
    matrix = Matrix((normal.cross(upright), normal, upright)).transposed().to_4x4()
    matrix.translation = Vector(at)
    return matrix


def turned(profile, segments, material, name, matrix, smooth=50.0, cap=True):
    """A shape turned around +Z of a frame from a profile of (radius, height) points. Whichever way the
    profile runs, its faces look outward."""
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(profile, profile[1:] + profile[:1]))
    if area < 0.0:
        profile = list(reversed(profile))
    return kit.lathe(profile, segments, material, name=name, matrix=matrix, smooth=smooth, cap=cap)


def clasp(at, normal, along, name='Buckle', wide=0.026, high=0.02, thick=0.0035):
    """The bronze frame and prong of a buckle on a strap that runs along a direction over a surface."""
    matrix = seat(at, normal, Vector(along).cross(Vector(normal)))
    parts = []
    for x, z, size in ((0.0, high / 2.0, (wide, thick, thick)), (0.0, -high / 2.0, (wide, thick, thick)),
                       (wide / 2.0, 0.0, (thick, thick, high + thick)), (-wide / 2.0, 0.0, (thick, thick, high + thick)),
                       (0.0, 0.0, (wide * 0.95, thick * 0.7, thick * 0.7))):
        parts.append(block(size, matrix @ Matrix.Translation((x, thick * 0.9, z)), BRONZE, name))
    return kit.join(parts, name)


def hair(body, low, fur):
    """Cuts the long hair off at a height, the collar of the mantle, so that it ends in the locks of its
    picture. The cut is uneven, and the ends lie on the hide of the mantle instead of in it. The hair is made
    finer too, so that the head keeps a round outline from close by, and combed, so that it does not shine
    like a helmet."""
    ends = 0.034

    def settled(co):
        """Where a point of the hair ends up."""
        drop = 0.016 * noise.noise(Vector((co.x * 16.0, co.y * 16.0, 0.0))) * ease(low + ends * 3.4, low + ends, co.z)
        place = Vector((co.x, co.y, co.z + drop))
        near, normal, _, _ = fur.find_nearest(place, 0.06)
        if near is None:
            return place
        off = (place - near).dot(normal)
        return place + normal * (0.006 - off) if off < 0.006 else place

    locks = crop(body.extras[3], low, ends, settled, ENDS)
    fine = locks.modifiers.new('Fine', 'SUBSURF')
    fine.levels = 1
    fine.uv_smooth = 'PRESERVE_BOUNDARIES'
    comb(locks, coarse=ENDS[1][0][0])


def mantle(body, nape):
    """The mantle: the hide of a pelt that lies over the shoulders and the upper back and comes down over the
    collar bones in two flaps, planted with tufts of fur that lie away from the neck. Returns the test of
    whether it lies over a point of the body, the hide, and its outer side as a surface."""
    trunk = body.trunk()
    neck, shoulder = body.joint('neck_01').z, body.joint('upperarm_l').z
    arms = {}
    for side in ('l', 'r'):
        joint = body.joint('upperarm_' + side)
        axis = (body.joint('lowerarm_' + side) - joint).normalized()
        arms[side] = (joint, axis, (UP - axis * UP.dot(axis)).normalized())

    def covers(co, w, margin=0.0):
        """Whether the pelt lies over a point of the body, or lies over it further in from its edge than a margin."""
        _, angle = trunk.place(co)
        turn = abs(angle)
        if co.z > neck - 0.012 + 0.05 * ease(80.0, 150.0, turn) - margin:
            return False
        if turn < 62.0 and abs(co.x) < 0.05 + 0.26 * max(0.0, neck - 0.02 - co.z) + margin:
            return False
        joint, axis, above = arms['l' if co.x > 0.0 else 'r']
        along = (co - joint).dot(axis)
        around = co - joint - axis * along
        if along > -0.02 and around.length < 0.1 and around.dot(above) < -0.025 + margin:
            return False
        low = mix(shoulder - 0.07, shoulder - 0.105, ease(55.0, 95.0, turn)) - 0.165 * ease(105.0, 172.0, turn)
        return co.z > low + 0.014 * noise.noise(Vector(co) * 8.0) + margin

    def thick(co, w):
        """How far the hide stands off the body: most over the shoulders and behind the neck, and thin toward
        its edges at the neck and down the chest, where it lies flat."""
        turn = abs(trunk.place(co)[1])
        near = neck - 0.012 + 0.05 * ease(80.0, 150.0, turn) - co.z
        if turn < 62.0:
            near = min(near, abs(co.x) - 0.05 - 0.26 * max(0.0, neck - 0.02 - co.z))
        full = 0.011 + 0.017 * ease(shoulder - 0.16, shoulder + 0.03, co.z) + 0.005 * noise.noise(Vector(co) * 13.0)
        return mix(0.0055, full, ease(0.0, 0.04, near))

    def lay(point, normal):
        """The way the fur lies: away from the neck and down."""
        away = Vector((point.x, point.y - 0.02, 0.0))
        return (away.normalized() if away.length > 1e-4 else away) * 0.75 - UP

    def grows(point, normal):
        """Whether fur stands at a place of the hide: not under the hair at the nape, nor under the braid that lies down the back."""
        return point.z < nape + 0.004 and not (point.y > 0.03 and abs(point.x) < 0.021)

    hide = body.cut('Mantle', 'helper-tights', covers, HIDE, grow=thick, smooth=1, angle=80.0,
                    fold=lambda co, w: 0.004 * noise.noise(Vector(co) * 26.0))
    pelt(body, hide, 0.015, lay, TUFTS, 'MantleFur', seed=3, keep=grows, long=(0.068, 0.1), wide=(0.04, 0.056), fringe=(0.035, 1.4), spill=0.85)
    outer = body.cover([hide])
    edge = hide.modifiers.new('Solid', 'SOLIDIFY')
    edge.thickness = 0.006
    edge.offset = -1.0
    return covers, hide, outer


def braid_end(at, down, out, wide, long, tie=False):
    """What closes a braid at its end, a point on what the braid lies on: a bronze ring around the strands where
    they are drawn together, under a binding of leather if asked, and the loose tuft of hair below."""
    down = Vector(down).normalized()
    out = (Vector(out) - down * Vector(out).dot(down)).normalized()
    across = out.cross(down)
    depth = 0.6 * wide
    half, thick = 0.36 * wide + 0.0006, 0.38 * depth + 0.0006
    middle = Vector(at) + out * depth * 0.5
    parts = []
    if tie:
        turns = [2.0 * math.pi * index / 14.0 for index in range(14)]
        around = [middle - down * 0.021 + across * (half * math.cos(turn)) + out * (thick * math.sin(turn)) for turn in turns]
        leaves = [(across * (math.cos(turn) / half) + out * (math.sin(turn) / thick)).normalized() for turn in turns]
        parts.append(band(around, leaves, 0.015, 0.0022, LEATHER, 'BraidTie', closed=True, bevel=0.0007))
    frame = Matrix((across, out * (thick / half), down)).transposed().to_4x4()
    frame.translation = middle - down * 0.007
    bead = wide * 0.09
    parts.append(turned([(half + 0.0006, -bead * 1.5), (half + bead, -bead * 0.8), (half + bead, bead * 0.8), (half + 0.0006, bead * 1.5)], 12, BRONZE,
                        'BraidRing', frame, cap=False))
    parts.append(tuft(middle - down * 0.004, down * 0.75 - UP * 0.25, long, wide * 0.92, HAIR, 'BraidTuft'))
    return parts


def braids(body, hide, nape):
    """The braids: a thick one from the back of the head down over the mantle, bound with leather above a
    bronze ring and a loose tuft, and a thin one in front of each ear that ends in a bronze ring."""
    locks, fur = body.cover([body.extras[3]]), body.cover([hide])
    line = []
    for height in spread(30, 1.085, 0.585):
        reach = [place.y + pad for place, pad in ((onto.ray_cast(Vector((0.004, 0.6, height)), FRONT)[0], pad) for onto, pad in ((locks, 0.002), (fur, 0.016)))
                 if place is not None]
        line.append(Vector((0.0, max(reach) if reach else (line[-1].y if line else 0.08), height)))
    line = rounded(taut(line, [BACK] * len(line)))
    line[0].y -= 0.016
    line[1].y -= 0.006
    widths = [mix(0.047, 0.038, index / (len(line) - 1.0)) for index in range(len(line))]
    parts = [plait(line, BACK, widths, 0.068, HAIR, 'Braid', close=0.035)]
    parts.extend(braid_end(line[-1], line[-1] - line[-2], BACK, widths[-1], 0.075, tie=True))

    def weights(co):
        """What a point of the braid follows: the head at its root, the neck below it and the chest from the collar on."""
        head = ease(nape + 0.03, nape + 0.1, co.z)
        neck = ease(nape - 0.03, nape + 0.03, co.z) * (1.0 - head)
        return {'head': head, 'neck_01': neck, 'spine_03': 1.0 - head - neck}

    body.bind(kit.join(parts, 'Braid'), weights)
    for sign in (1.0, -1.0):
        side = Vector((sign, 0.0, 0.0))
        thin = []
        for height in spread(10, 1.1, 0.972):
            place = locks.ray_cast(Vector((sign * 0.6, -0.098, height)), -side)[0]
            reach = place.x * sign if place is not None and place.x * sign > 0.03 else (thin[-1].x * sign - 0.001 if thin else 0.094)
            thin.append(Vector((sign * (reach + 0.001), -0.098, height)))
        thin = taut(thin, [side] * len(thin))
        thin[0].x -= sign * 0.011
        thin[1].x -= sign * 0.004
        parts = [plait(thin, side, 0.0165, 0.025, HAIR, 'SideBraid', sides=5, fine=8, grow=0.02, close=0.016)]
        parts.extend(braid_end(thin[-1], thin[-1] - thin[-2], side, 0.0165, 0.036))
        body.rigid(kit.join(parts, 'SideBraid'), {'head': 1.0})


def whiskers(body):
    """Gives the beard its moustache. Both are of one material, whose picture has the moustache in a corner
    that the beard leaves free."""
    beard = body.extras[4]
    beard.data.materials.clear()
    beard.data.materials.append(look(BEARD))
    folder = 'rehmanpolanski_moustache_viking'
    lip_hair = body.wear(os.path.join('packs', 'bodyparts05', 'clothes', folder, folder + '.mhclo'), BEARD)
    left, top, size = MOUSTACHE
    for loop in lip_hair.data.uv_layers[0].data:
        loop.uv = (left + loop.uv[0] * size, 1.0 - top - (1.0 - loop.uv[1]) * size)


def harness(body):
    """The harness: four straps that meet in a bronze ring on the breastbone. Two come down from the shoulders
    under the mantle, and two run under the chest and around the flanks to the back."""
    trunk = body.trunk()
    skin = surface(body, TORSO)
    shoulder, waist = body.joint('upperarm_l').z, body.joint('spine_01').z
    height, radius, thick, width = shoulder - 0.125, 0.027, 0.0046, 0.036
    depth = min(touch(skin, (radius * math.cos(turn), -0.6, height + radius * math.sin(turn)), -FRONT)[0].y
                for turn in (index * math.pi / 6.0 for index in range(12))) - thick - 0.0012
    middle = Vector((0.0, depth, height))
    fixed = [ring(middle, FRONT, radius, thick, BRONZE, 'HarnessRing', count=20, sides=6)]
    straps = []
    flank, back = waist + 0.115, shoulder - 0.19
    for sign in (1.0, -1.0):
        rise = Vector((sign * 0.15, 0.0, 0.173)).normalized()
        reach = (shoulder + 0.03 - height) / rise.z
        upper = [touch(skin, (rise.x * far, -0.6, height + rise.z * far), -FRONT)
                 for far in (radius + 0.014 + (reach - radius - 0.014) * index / 11.0 for index in range(12))]
        first = 9.0

        def level(turn):
            """How high a lower strap is at an angle around the trunk."""
            if turn <= 90.0:
                return flank + (height - 0.0185 - flank) * ((90.0 - turn) / (90.0 - first)) ** 1.3
            return flank + (back - flank) * ((turn - 90.0) / 90.0) ** 1.3

        turns = [first + (178.0 - first) * index / 36.0 for index in range(37)]
        lower = body.lay([trunk.at(level(turn), sign * turn, 0.035) for turn in turns], 0.0, skin)
        for name, found in (('Upper', upper), ('Lower', lower)):
            toward = found[0][0] - middle
            toward = (toward - FRONT * toward.dot(FRONT)).normalized()
            hold = middle + toward * (radius - 0.003) + FRONT * (thick + 0.0004)
            points = taut([hold] + [place + normal * 0.0012 for place, normal in found], [FRONT] + [normal for _, normal in found])
            normals = [FRONT] + [normal for _, normal in found]
            straps.append(band(points, normals, width, 0.0042, LEATHER, 'Harness' + name, bevel=0.0012))
            fixed.append(block((width * 0.94, 0.0125, 0.021), seat(middle + toward * (radius + 0.001), FRONT, toward), LEATHER, 'HarnessKeeper', bevel=0.003))
            fixed.append(studs([(points[1] + normals[1] * 0.0046 + toward * 0.006, normals[1])], 0.0042, BRONZE, 'HarnessRivet', sides=6))
        at = min(range(len(turns)), key=lambda index: abs(turns[index] - 52.0))
        place, normal = lower[at]
        straps.append(clasp(place + normal * 0.0048, normal, lower[at + 1][0] - lower[at - 1][0], 'HarnessBuckle', wide=width * 0.8, high=width * 1.22,
                            thick=0.004))
    body.follow(kit.join(fixed, 'HarnessRing'), bones=TORSO, whole=True)
    body.follow(kit.join(straps, 'Harness'), bones=TORSO)


def fangs(body):
    """The necklace: fangs of bone in bronze sleeves with beads between them, strung on a thong that comes out
    from under the mantle on both sides and hangs onto the breastbone."""
    skin = surface(body, TORSO)
    neck = body.joint('neck_01').z
    top, bottom, reach = neck - 0.036, neck - 0.124, 0.105
    found = [touch(skin, (x, -0.6, bottom + (top - bottom) * (abs(x) / reach) ** 1.8), -FRONT) for x in spread(43, -reach, reach)]
    normals = [normal for _, normal in found]
    line = taut([place + normal * 0.0024 for place, normal in found], normals, 12)
    parts = [cord(line, 0.0019, LEATHER, 'Thong', sides=4)]
    travel = [0.0]
    for index in range(1, len(line)):
        travel.append(travel[-1] + (line[index] - line[index - 1]).length)

    def spot(far):
        """The place on the thong at a distance along it from its lowest point, the direction that leaves the
        skin there and the direction of the thong."""
        far += travel[-1] / 2.0
        index = next((item for item in range(len(line) - 1) if travel[item + 1] >= far), len(line) - 2)
        part = clamp((far - travel[index]) / max(travel[index + 1] - travel[index], 1e-9))
        return line[index].lerp(line[index + 1], part), normals[index].lerp(normals[index + 1], part).normalized(), (line[index + 1] - line[index]).normalized()

    gap = 0.0172
    for number in range(-3, 4):
        at, out, along = spot(number * gap)
        down = (-UP + out * UP.dot(out)).normalized()
        long, root = 0.045 - 0.0055 * abs(number), 0.0058 - 0.0006 * abs(number)
        tooth, radii = [], []
        for part in spread(7, 0.0, 1.0):
            radius = root * (1.0 - part) ** 0.75 + 0.0006
            guess = at + down * (0.0035 + long * part) + along * (0.005 * number / 3.0 * part * part) + out * 0.02
            tooth.append(body.lay([guess], radius + 0.0007, skin)[0][0])
            radii.append(radius)
        parts.append(cord(tooth, radii, BONE, 'Fang', sides=6))
        parts.append(turned([(root + 0.0002, -0.002), (root + 0.0012, -0.0005), (root + 0.0012, 0.0045), (root + 0.0002, 0.0066), (0.0, 0.007)], 6, BRONZE,
                            'FangSleeve', seat(tooth[0], out, -down), cap=False))
    for number in range(-4, 4):
        at, out, along = spot((number + 0.5) * gap)
        parts.append(turned([(0.0011, -0.0034), (0.0036, -0.002), (0.0036, 0.002), (0.0011, 0.0034)], 6, BRONZE if number in (-4, -1, 0, 3) else BONE,
                            'FangBead', seat(at, out, along), smooth=60.0))
    body.follow(kit.join(parts, 'Necklace'), bones=TORSO)


def arm_rings(body):
    """The arm rings: two bronze rods twisted into a torc around the left upper arm, and a broad band with
    raised edges and a row of bosses around the right one."""
    along, twists, count = 0.2, 11, 66
    left, right = body.limb('upperarm_l'), body.limb('upperarm_r')
    rods = []
    for rod in range(2):
        line = []
        for index in range(count):
            angle = 360.0 * index / count
            turn = math.radians(angle) * twists + math.pi * rod
            line.append(left.at(along + 0.0037 * math.cos(turn), angle, 0.0079 + 0.0037 * math.sin(turn)))
        rods.append(cord(line, 0.0036, BRONZE, 'Torc', sides=5, closed=True))
    body.rigid(kit.join(rods, 'Torc'), {'upperarm_l': 1.0})
    parts = [belt(right, lambda angle: along, 0.034, 0.0032, BRONZE, 'ArmBand', pad=0.0012, count=24)]
    for offset in (-0.0155, 0.0155):
        parts.append(cord([right.at(along + offset, angle, 0.0034) for angle in range(0, 360, 15)], 0.0027, BRONZE, 'ArmBandEdge', sides=5, closed=True))
    parts.append(studs(dots(right, [(along, angle) for angle in range(0, 360, 30)], 0.0042), 0.0038, BRONZE, 'ArmBandBosses', sides=6))
    body.rigid(kit.join(parts, 'ArmBand'), {'upperarm_r': 1.0})


def sway(part, seed):
    """How far a strip of leather swings out at a part of its way down."""
    return 0.004 * (0.6 + 0.4 * math.sin(part * 5.0 + seed * 1.9)) * part


def strip(hung, start, turn, long, broad, pad, material, name, blunt=False, seed=0.0):
    """A strip of leather that hangs down an outline from a height at an angle. It stands off a little more
    toward its end, which is cut to a point, or bluntly with its corners taken off."""
    def point(u, v):
        """A point of the strip."""
        narrow = 1.0 - (0.34 * ease(0.93, 1.0, v) if blunt else 0.94 * ease(0.86, 1.0, v) ** 1.4)
        height = start - long * v
        shift = math.degrees((u - 0.5) * broad * narrow / max(0.05, hung.radius(height, turn)))
        return hung.at(height, turn + shift, pad + 0.003 * v + sway(v, seed) - 0.0025 * abs(2.0 * u - 1.0) ** 2)

    return sheet(point, [0.0, 0.14, 0.5, 0.86, 1.0], [0.0, 0.12, 0.26, 0.4, 0.54, 0.68, 0.8, 0.88, 0.94, 1.0], material, name, rim=0.0038, both=True,
                 inside=hung.middle(start - long / 2.0), smooth=50.0)


def satchel(at, normal, name='Pouch', wide=0.084, tall=0.092, deep=0.036, hang=0.052):
    """A belt pouch that hangs from two loops over the belt: a bag whose flap comes down over its front and is
    held shut by a strap with a bronze stud. It lies against a surface at a point, the middle of the belt above it."""
    matrix = seat(at, normal)
    middle = -(hang + tall / 2.0)
    parts = [block((wide, deep, tall), matrix @ Matrix.Translation((0.0, deep / 2.0 + 0.002, middle)), STRIPS, name, bevel=0.011),
             block((wide + 0.006, deep * 0.5, tall * 0.56), matrix @ Matrix.Translation((0.0, deep * 0.8 + 0.004, middle + tall * 0.24)), LEATHER, name + 'Flap',
                   bevel=0.008),
             block((0.014, 0.004, tall * 0.5), matrix @ Matrix.Translation((0.0, deep + 0.0075, middle + tall * 0.02)), STRIPS, name + 'Strap', bevel=0.001)]
    for x in (-wide * 0.28, wide * 0.28):
        parts.append(block((0.016, 0.006, hang + 0.05), matrix @ Matrix.Translation((x, 0.006, -hang / 2.0 + 0.012)), LEATHER, name + 'Loop', bevel=0.0015))
    parts.append(studs([(matrix @ Vector((0.0, deep + 0.0095, middle - tall * 0.14)), matrix.to_3x3() @ Vector((0.0, 1.0, 0.0)))], 0.006, BRONZE, name + 'Stud', sides=8))
    return kit.join(parts, name)


def seax(matrix):
    """A long knife in its sheath, along +Z of a frame from the tip of the sheath to the pommel, whose +Y
    leaves what it lies against and whose +X is the side it hangs from: a leather sheath with a bronze tip,
    middle band and mouth, rivets along its seam and two rings to hang it by, and a grip of bone between a
    bronze collar and a bronze cap. Returns it and where the two rings are."""
    sheath = [(0.0, 0.0), (0.0075, 0.003), (0.012, 0.025), (0.0165, 0.09), (0.019, 0.17), (0.0195, 0.2)]
    flat, grip = matrix @ Matrix.Diagonal((1.0, 0.46, 1.0, 1.0)), matrix @ Matrix.Diagonal((1.0, 0.66, 1.0, 1.0))
    leaves = matrix.to_3x3() @ Vector((0.0, 1.0, 0.0))

    def girth(along):
        """Half the width of the sheath at a place along it."""
        for (low, start), (high, end) in zip(sheath, sheath[1:]):
            if along <= end:
                return mix(low, high, clamp((along - start) / (end - start)))
        return sheath[-1][0]

    parts = [turned(sheath, 12, STRIPS, 'Sheath', flat, cap=False),
             turned([(0.0, -0.003), (0.0088, 0.0), (0.0136, 0.026), (0.0147, 0.046), (0.014, 0.048)], 12, BRONZE, 'SheathTip', flat, cap=False),
             turned([(0.0178, 0.098), (0.0186, 0.1), (0.0186, 0.112), (0.0178, 0.114)], 12, BRONZE, 'SheathBand', flat, cap=False),
             turned([(0.0204, 0.176), (0.0212, 0.179), (0.0212, 0.2), (0.0204, 0.203)], 12, BRONZE, 'SheathMouth', flat, cap=False),
             turned([(0.0142, 0.201), (0.0149, 0.203), (0.0149, 0.212), (0.0142, 0.214)], 10, BRONZE, 'SeaxCollar', grip, cap=False),
             turned([(0.0125, 0.2), (0.0136, 0.218), (0.0136, 0.272), (0.0116, 0.3)], 10, BONE, 'SeaxGrip', grip, cap=False),
             turned([(0.0122, 0.297), (0.0135, 0.3), (0.0135, 0.308), (0.0096, 0.314), (0.0, 0.3155)], 10, BRONZE, 'SeaxCap', grip, cap=False)]
    rivets = []
    for along in (0.058, 0.076, 0.128, 0.146, 0.164):
        half = girth(along)
        rivets.append((flat @ Vector((half * 0.7, half * 0.714 + 0.0012, along)), leaves))
    parts.append(studs(rivets, 0.0026, BRONZE, 'SheathRivets', sides=5))
    rings = []
    for along in (0.106, 0.1895):
        at = matrix @ Vector((girth(along) + 0.0075, 0.0015, along))
        parts.append(ring(at, leaves, 0.0072, 0.0019, BRONZE, 'SheathRing', count=10, sides=4))
        rings.append(at)
    return kit.join(parts, 'Seax'), rings


def horn(hung, around, edge, turn):
    """A drinking horn that hangs at the hip from two straps: it curves back and down from its mouth, which a
    leather lid closes inside a bronze rim, to a bronze tip."""
    start = edge - 0.03
    span = hung.radius(start, turn)
    line, radii = [], []
    for part in spread(12, 0.0, 1.0):
        across = mix(mix(-0.07, -0.02, part), mix(-0.02, 0.085, part), part)
        height = start + mix(mix(0.0, -0.06, part), mix(-0.06, -0.13, part), part)
        radius = mix(0.026, 0.0045, part ** 0.85)
        line.append(hung.at(height, turn + math.degrees(across / span), radius + 0.013))
        radii.append(radius)
    parts = [cord(line, radii, BONE, 'Horn', sides=8)]
    mouth, out = (line[0] - line[1]).normalized(), hung.normal(start, turn)
    parts.append(ring(line[0] + mouth * 0.001, mouth, radii[0] + 0.0008, 0.0032, BRONZE, 'HornRim', count=12, sides=5))
    parts.append(turned([(radii[0] - 0.001, -0.002), (radii[0] - 0.002, 0.003), (radii[0] * 0.5, 0.0065), (0.0, 0.0075)], 10, STRIPS, 'HornLid',
                        seat(line[0], out, mouth), cap=False))
    parts.append(turned([(radii[-1] + 0.0022, -0.014), (radii[-1] + 0.0014, 0.0), (radii[-1] * 0.7, 0.007), (0.0, 0.0095)], 8, BRONZE, 'HornTip',
                        seat(line[-1], out, line[-1] - line[-2]), cap=False))
    for index in (2, 7):
        along = (line[index + 1] - line[index - 1]).normalized()
        parts.append(ring(line[index], along, radii[index] + 0.0012, 0.0028, LEATHER, 'HornBand', count=10, sides=4))
        top = line[index] + (UP - along * UP.dot(along)).normalized() * (radii[index] + 0.003)
        hold = around.at(edge + 0.014, around.place(top)[1], 0.0085)
        parts.append(band([top, top.lerp(hold, 0.5) + out * 0.004, hold], [out, out, out], 0.011, 0.0024, LEATHER, 'HornStrap'))
    return kit.join(parts, 'Horn')


def kilt(body):
    """What is worn around the hips: short breeches, a wool wrap that hangs to the knees in pleats, leather
    strips of uneven length over it, and the wide belt with its bronze disc that holds it all and carries a
    pouch, a drinking horn and a long knife across the back. The breeches are of the wool of the wrap, so that
    nothing shows where a thigh presses through it in a deep crouch. Returns the height above which the skin
    is bare."""
    waist, hips, knees = body.joint('spine_01').z, body.joint('thigh_l').z, body.joint('calf_l').z
    line, wide = waist - 0.012, 0.088
    top, edge = line + wide / 2.0, line - wide / 2.0
    holes = []
    for side, sign in (('l', 1.0), ('r', -1.0)):
        joint = body.joint('thigh_' + side)
        axis = (body.joint('calf_' + side) - joint).normalized()
        holes.append([(joint + axis * 0.27, axis), ((0.0, 0.0, 0.0), (sign, 0.0, 0.0))])
    body.cut('Breeches', 'helper-tights', lambda co, w: share(w, ('pelvis', 'spine_01', 'thigh_l', 'thigh_r')) > 0.5 and hips - 0.34 < co.z < top,
             WOOL, grow=0.0035, rim=0.003, holes=holes)
    wool = skirt(body, 'Wrap', top - 0.008, knees + 0.035, WOOL, pad=0.007, flare=0.03, pleats=17, depth=0.01, columns=102, rows=11, rim=0.004,
                 trim=(CLOTH, 0.03), seed=2.0, grip=0.12, hem=0.02)
    hung = body.around([wool], knees, top, 'kilt', step=0.02)
    weights = drape(body)
    source = random.Random(5)
    count, start = 16, edge + 0.02
    for index in range(count):
        turn = 360.0 * (index + 0.5 + source.uniform(-0.16, 0.16)) / count
        long, broad, pad = source.uniform(0.27, 0.43), source.uniform(0.046, 0.066), 0.0045 + 0.0045 * (index % 2)
        made = [strip(hung, start, turn, long, broad, pad, STRIPS, 'Strip', blunt=index % 3 == 1, seed=index)]
        if index % 3 != 1:
            spot = start - long * 0.84
            made.append(studs([(hung.at(spot, turn, pad + 0.003 * 0.84 + sway(0.84, index) + 0.0005), hung.normal(spot, turn))], 0.0055, BRONZE, 'StripStud',
                              sides=7))
        body.bind(kit.join(made, 'Strip%d' % index), weights)
    around = body.around([wool], line - 0.07, line + 0.07, 'belt')
    girdle = [belt(around, lambda angle: line, wide, 0.0065, LEATHER, 'Belt', count=64)]
    for offset in (-1.0, 1.0):
        girdle.append(belt(around, lambda angle, offset=offset: line + offset * (wide / 2.0 - 0.009), 0.011, 0.0028, STRIPS, 'BeltEdge', pad=0.0072, count=64))
    girdle.append(studs(dots(around, [(line, angle) for angle in range(45, 316, 15) if angle not in (285, 300)], 0.0072), 0.0058, BRONZE, 'BeltStuds', sides=7))
    at, out = around.at(line, 0.0, 0.0072), around.normal(line, 0.0)
    disc = [(0.0, 0.0), (0.0545, 0.0), (0.0545, 0.0045), (0.0515, 0.008), (0.046, 0.008), (0.043, 0.0055), (0.033, 0.0065), (0.03, 0.009), (0.026, 0.009),
            (0.023, 0.0065), (0.014, 0.0075), (0.011, 0.012), (0.006, 0.015), (0.0, 0.0155)]
    plate = seat(at, out)
    girdle.append(turned(disc, 24, BRONZE, 'BeltDisc', seat(at, UP, out), smooth=32.0))
    girdle.append(studs([(plate @ Vector((0.0385 * math.cos(turn), 0.0058, 0.0385 * math.sin(turn))), out) for turn in (index * math.pi / 4.0 for index in range(8))],
                        0.0036, BRONZE, 'DiscRivets', sides=6))
    girdle.append(block((0.058, 0.0042, 0.0075), plate @ Matrix.Translation((-0.03, 0.0112, 0.0)), BRONZE, 'DiscProng', bevel=0.0012))
    tongue = math.degrees(0.082 / around.radius(line, 0.0))
    girdle.append(block((0.046, 0.009, 0.02), seat(around.at(line - 0.006, tongue, 0.0145), around.normal(line - 0.006, tongue)), STRIPS, 'BeltKeeper', bevel=0.002))
    girdle.append(satchel(around.at(line, -68.0, 0.0076), around.normal(line, -68.0)))
    girdle.append(horn(hung, around, edge, 106.0))
    level = edge - 0.038
    depth = max(point.y for point in (hung.at(level + rise, turn, 0.012) for turn in range(132, 229, 6) for rise in (-0.02, 0.02)) if abs(point.x) < 0.17)
    tilt = math.radians(7.0)
    along = Vector((-math.cos(tilt), 0.0, math.sin(tilt)))
    frame = Matrix((BACK.cross(along), BACK, along)).transposed().to_4x4()
    frame.translation = Vector((0.012, depth + 0.46 * 0.0195 + 0.001, level)) - along * 0.158
    knife, rings = seax(frame)
    girdle.append(knife)
    for at in rings:
        hold = around.at(edge + 0.014, around.place(at)[1], 0.0085)
        girdle.append(band([at + UP * 0.006, at.lerp(hold, 0.55) + BACK * 0.003, hold], [BACK, BACK, around.normal(edge + 0.014, around.place(at)[1])], 0.011,
                           0.0024, LEATHER, 'SeaxStrap'))
    body.rigid(kit.join(girdle, 'Belt'), {'pelvis': 0.7, 'spine_01': 0.3})
    loose = [strip(hung, line + 0.012, tongue, 0.2, 0.036, 0.0128, LEATHER, 'BeltEnd', blunt=True, seed=3.0)]
    spot = line + 0.012 - 0.2 * 0.94
    loose.append(block((0.036, 0.0064, 0.03), seat(hung.at(spot, tongue, 0.0128 + 0.003 * 0.94 + sway(0.94, 3.0) - 0.0019), hung.normal(spot, tongue)), BRONZE,
                       'BeltTip', bevel=0.0016))
    body.bind(kit.join(loose, 'BeltEnd'), weights)
    roll = sash(around, lambda angle: top + 0.006, 0.036, WOOL, 'WrapRoll', pad=-0.006, thick=0.008, seed=5.0)
    body.rigid(roll, {'pelvis': 0.55, 'spine_01': 0.45})
    return top - 0.028


def bracers(body):
    """The bracers: thick leather around each forearm over a wrap of wool, open along the outer side and laced
    shut there through bronze eyelets, with a darker band at each end."""
    for side in ('l', 'r'):
        lower_bone = 'lowerarm_' + side
        elbow, wrist = body.joint(lower_bone), body.joint('hand_' + side)
        lower = body.limb(lower_bone)
        fore = (wrist - elbow).normalized()
        first, last, gap = 0.07, (wrist - elbow).length - 0.028, 34.0
        body.cut('ArmWrap' + side, 'helper-tights', lambda co, w, lower_bone=lower_bone: share(w, (lower_bone,)) > 0.35, CLOTH, grow=0.002, smooth=1,
                 holes=[[(elbow + fore * (first - 0.02), -fore)], [(elbow + fore * (last + 0.014), fore)]])

        def place(u, v, first=first, last=last):
            """The place of a point of a bracer."""
            return mix(first, last, v), mix(gap / 2.0, 360.0 - gap / 2.0, u)

        def stand(u, v):
            """How far a bracer stands off: its ends and its edges are rolled."""
            return 0.0062 + 0.0022 * lip(v, 0.09) + 0.0012 * lip(u, 0.05)

        parts = [shell(lower, 'Bracer' + side, STRIPS, place, stand, 22, edged(8, 0.07), rim=0.0032)]
        for along in (first + 0.013, last - 0.013):
            parts.append(strap(lower, along, gap / 2.0 + 3.0, 360.0 - gap / 2.0 - 3.0, 0.0086, 0.014, LEATHER, 'BracerBand', thick=0.0026, count=20))
            parts.append(studs(dots(lower, [(along, angle) for angle in (70.0, 125.0, 180.0, 235.0, 290.0)], 0.0112), 0.0032, BRONZE, 'BracerStuds'))
        rows = [0.07 + 0.86 * index / 6.0 for index in range(7)]
        holes = [[lower.at(*place(u, v), stand(u, v) + 0.0006) for v in rows] for u in (0.035, 0.965)]
        parts.append(studs([(at, lower.normal(*place(u, v))) for u, line in zip((0.035, 0.965), holes) for at, v in zip(line, rows)], 0.0034, BRONZE,
                           'BracerEyelets'))
        for index in range(len(rows) - 1):
            for a, b in ((holes[0][index], holes[1][index + 1]), (holes[1][index], holes[0][index + 1])):
                out = lower.normal(*place(0.0, (rows[index] + rows[index + 1]) / 2.0))
                parts.append(cord([a + out * 0.0016, (a + b) / 2.0 + out * (0.0024 if a is holes[0][index] else 0.004), b + out * 0.0016], 0.0017, BONE,
                                  'BracerLace', sides=4))
        body.rigid(kit.join(parts, 'Bracer' + side), {lower_bone: 1.0})


def boots(body):
    """The boots: leather to below the calves, sewn along the middle of the foot and across it, with a cuff of
    fur around the top, bound with two thongs that cross on their way up and a strap around the ankle."""
    made = shoes(body, 'Boot', STRIPS, top=0.06, grow=0.0095, sole=LEATHER, welt=0.013)
    onto = body.cover(made)
    for side, sign in (('l', 1.0), ('r', -1.0)):
        calf_bone, foot_bone, ball_bone = 'calf_' + side, 'foot_' + side, 'ball_' + side
        knee, ankle, ball = body.joint(calf_bone), body.joint(foot_bone), body.joint(ball_bone)
        calf = body.limb(calf_bone)
        axis = (ankle - knee).normalized()
        long_calf = (ankle - knee).length
        rim = 0.15
        body.cut('BootShaft' + side, 'helper-tights', lambda co, w, calf_bone=calf_bone, ankle=ankle: share(w, (calf_bone,)) > 0.4 and co.z > ankle.z + 0.005,
                 STRIPS, grow=0.0078, holes=[[(knee + axis * rim, -axis)]],
                 fold=lambda co, w, ankle=ankle: 0.0035 * bump(co.z, ankle.z + 0.085, 0.09) * math.sin((co.z - ankle.z) * 150.0 + co.x * 30.0))
        bound = [wrap(calf, rim + 0.055, long_calf - 0.04, 2.3, 0.017, 0.0092, LEATHER, 'BootThong' + side, start=40.0 * hand, thick=0.0026, hand=hand)
                 for hand in (sign, -sign)]
        low = long_calf - 0.022
        bound.append(belt(calf, lambda angle, low=low: low, 0.024, 0.0034, LEATHER, 'AnkleStrap' + side, pad=0.0125, count=18))
        bound.append(clasp(calf.at(low, 86.0, 0.0139), calf.normal(low, 86.0), calf.at(low, 89.0, 0.0125) - calf.at(low, 83.0, 0.0125), 'AnkleBuckle' + side,
                           wide=0.0216, high=0.03))
        body.follow(kit.join(bound, 'BootBinding' + side), bones=(calf_bone, foot_bone))
        toe = min(vertex.co.y for vertex, info in zip(body.base.data.vertices, body.info) if 'body' in info and info.get(ball_bone, 0.0) > 0.5)
        heel, tip = Vector((ankle.x, ankle.y - 0.02, body.floor + 0.03)), Vector((ball.x, toe - 0.008, body.floor + 0.02))
        foot = body.span('foot_' + side, heel, tip, UP, (sign, 0.0, 0.0), (foot_bone, ball_bone, calf_bone))
        reach = (tip - heel).length
        seams = []
        for name, guesses, broad in (('Middle', [foot.at(reach * part, 0.0, 0.03) for part in spread(10, 0.3, 0.98)], 0.0062),
                                     ('Across', [foot.at(reach * (0.5 + 0.1 * abs(math.sin(math.radians(angle)))), angle, 0.03) for angle in range(-98, 99, 14)], 0.0075)):
            laid = body.lay(guesses, 0.0002, onto)
            seams.append(band([place for place, _ in laid], [normal for _, normal in laid], broad, 0.0019, LEATHER, 'BootSeam' + name, bevel=0.0006))

        def tread(co, ball=ball, ankle=ankle, side=side):
            """What a point on a boot follows: the toes ahead of the ball of the foot, the shin above the ankle and the foot between them."""
            toes = clamp((ball.y + 0.02 - co.y) / 0.04)
            shin = clamp((co.z - ankle.z) / 0.05) * (1.0 - toes)
            return {'ball_' + side: toes, 'calf_' + side: shin, 'foot_' + side: max(0.0, 1.0 - toes - shin)}

        body.bind(kit.join(seams, 'BootSeams' + side), tread)
        cuff = shell(calf, 'BootCuff' + side, HIDE, lambda u, v, rim=rim: (mix(rim + 0.042, rim - 0.034, v), u * 360.0),
                     lambda u, v: mix(0.0092, 0.003, v) + 0.013 * math.sin(math.pi * v), 20, [0.0, 0.2, 0.4, 0.6, 0.8, 1.0], rim=0.0, closed=True, smooth=70.0)
        body.rigid(cuff, {calf_bone: 1.0})
        pelt(body, cuff, 0.016, lambda point, normal: -UP, TUFTS, 'BootFur' + side, seed=11 + int(sign), weights={calf_bone: 1.0}, long=(0.05, 0.075),
             wide=(0.036, 0.05), lift=(18.0, 40.0), fringe=(0.0, 1.0))


def barbarian():
    """The barbarian."""
    body = Body('Barbarian', {'gender': 1.0, 'age': 0.5, 'muscle': 1.0, 'weight': 0.68, 'height': 0.7, 'proportions': 0.7},
                {'asian': 0.0, 'caucasian': 1.0, 'african': 0.0}, 'young_caucasian_male2', 0.011261820793151855, eyes='blue', hair='long01',
                hair_name=HAIR,
                beard=(os.path.join('packs', 'bodyparts05', 'clothes', 'rehmanpolanski_beard_viking'), 'rehmanpolanski_beard_viking', 'BeardViking.png'))
    painted = os.path.join(TEXTURES, SKIN + '.jpg')
    if os.path.exists(painted):
        body.skin = picture(SKIN, painted)
    else:
        print('WARNING: %s is missing, so the barbarian wears a plain skin. Scripts/Support/Textures/barbarian.py draws it.' % painted)
    nape = body.joint('neck_01').z + 0.002
    furred, hide, outer = mantle(body, nape)
    hair(body, nape, outer)
    braids(body, hide, nape)
    whiskers(body)
    harness(body)
    fangs(body)
    bare = kilt(body)
    bracers(body)
    arm_rings(body)
    boots(body)
    hips, knees = body.joint('thigh_l').z, body.joint('calf_l').z
    arms = {side: (body.joint('lowerarm_' + side), (body.joint('hand_' + side) - body.joint('lowerarm_' + side))) for side in ('l', 'r')}

    def hidden(co, w):
        """Whether a point of the skin is under the mantle, the breeches, a bracer or a boot."""
        if share(w, HEAD) > 0.6:
            return False
        if furred(co, w, 0.022):
            return True
        if share(w, ('pelvis', 'spine_01', 'spine_02', 'thigh_l', 'thigh_r')) > 0.5 and hips - 0.2 < co.z < bare:
            return True
        if share(w, FEET) > 0.5 or (share(w, ('calf_l', 'calf_r') + FEET) > 0.5 and co.z < knees - 0.17):
            return True
        elbow, fore = arms['l' if co.x > 0.0 else 'r']
        along = (co - elbow).dot(fore.normalized())
        return share(w, ('lowerarm_l', 'lowerarm_r')) > 0.5 and 0.062 < along < fore.length - 0.022

    body.hide(hidden)
    return body.finish()
