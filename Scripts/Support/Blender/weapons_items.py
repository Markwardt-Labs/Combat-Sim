# Supports Scripts/MakeAssets.cs and is not run directly. Builds the other models of weapons.py: the
# kite shield, the iron war fan, the paper talisman and the three pickups.
import math
import os
import random
import sys

import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
import weapons_parts as parts
from weapons_parts import lerp, loft


class ShieldBody:
    """The shape of the kite shield: a flat outline bent around a vertical axis. Places on it are
    given as the distance across measured along the curve from its centre line, the height and the
    depth behind the painted face. The hand grip, 0.15 off the centre line, is the origin."""

    centre = 0.15
    top, straight, tip = 0.33, 0.08, -0.62
    half = 0.334
    corner = 0.035
    radius = 0.50
    thick = 0.012

    def __init__(self):
        """Works out the circle of the lower sides and where the grip lies on the curve."""
        self.reach = ((self.straight - self.tip) ** 2 - self.half ** 2) / (2.0 * self.half)
        self.sweep = self.reach + self.half
        self.grip = self.radius * math.asin(-self.centre / (self.radius - self.thick))
        self.axis = -0.035 + (self.radius - self.thick) * math.cos(self.grip / self.radius)

    def lower(self, across):
        """Returns the height of the lower side of the outline at a distance across."""
        return self.straight - math.sqrt(max(self.sweep ** 2 - (abs(across) + self.reach) ** 2, 0.0))

    def upper(self, across):
        """Returns the height of the upper side of the outline, with its rounded corners."""
        over = abs(across) - (self.half - self.corner)
        if over <= 0.0:
            return self.top
        return self.top - self.corner + math.sqrt(max(self.corner ** 2 - over ** 2, 0.0))

    def point(self, across, height, depth=0.0):
        """Returns the point at a place of the bent shield."""
        angle = across / self.radius
        return Vector((self.centre + (self.radius - depth) * math.sin(angle),
                       self.axis - (self.radius - depth) * math.cos(angle), height))

    def out(self, across):
        """Returns the direction out of the painted face at a distance across."""
        angle = across / self.radius
        return Vector((math.sin(angle), -math.cos(angle), 0.0))

    def along(self, across):
        """Returns the direction across the shield, along its curve."""
        angle = across / self.radius
        return Vector((math.cos(angle), math.sin(angle), 0.0))

    def flat(self, point):
        """Returns the distance across and the height of a point of the bent shield, as its UV."""
        return (self.radius * math.atan2(point.x - self.centre, self.axis - point.y), point.z)

    def outline(self):
        """Returns the (across, height) points of the outline, from the tip up the +X side and back.
        The steps are short wherever the outline runs across the curve."""
        start = math.acos(self.reach / self.sweep)
        side = [(self.sweep * math.cos(start * (1.0 - step / 18.0)) - self.reach,
                 self.straight - self.sweep * math.sin(start * (1.0 - step / 18.0))) for step in range(1, 19)]
        side.append((self.half, (self.straight + self.top - self.corner) / 2.0))
        side += [(self.half - self.corner + self.corner * math.cos(math.radians(angle)),
                  self.top - self.corner + self.corner * math.sin(math.radians(angle)))
                 for angle in (0.0, 22.5, 45.0, 67.5, 90.0)]
        side += [((self.half - self.corner) * (1.0 - step / 10.0), self.top) for step in range(1, 10)]
        return [(0.0, self.tip)] + side + [(0.0, self.top)] + [(-across, height) for across, height in reversed(side)] \
            + [(0.0, self.tip)]


def shield_strap(body, across, steps, half_width, mat='LeatherWorn'):
    """A leather strap that stands off the back of the shield in a loop: `steps` are (height, how
    far it stands off, half thickness) along it."""
    line = parts.spline([body.point(across, height, body.thick + off) for height, off, _ in steps], 3)
    sizes = parts.spline([(half, 0.0, 0.0) for _, _, half in steps], 3)

    def shape(index, count):
        """Returns the flat, rounded section of the strap."""
        half = sizes[index].x
        return [(-half, -half_width + half), (-half * 0.5, -half_width), (half * 0.5, -half_width),
                (half, -half_width + half), (half, half_width - half), (half * 0.5, half_width),
                (-half * 0.5, half_width), (-half, half_width - half)]
    return parts.sweep(line, shape, mat, 'Strap', up=body.along(across), smooth=50.0)


def kite_shield():
    """The kite shield: planks faced with painted leather, an iron rim, arm straps and a hand grip."""
    body = ShieldBody()
    inner = body.half - 0.004
    columns = [inner * math.sin(math.pi / 2.0 * (index / 12.0 - 1.0)) for index in range(25)]
    rows = 12
    made = [loft([[body.point(across, lerp(body.lower(across), body.upper(across), row / rows))
                   for across in columns] for row in range(rows + 1)], 'PaintBlue', 'Face', closed=False,
                 smooth=60.0, recalc=False, project=body.flat)]
    seams = [-inner, -0.2004, -0.0668, 0.0668, 0.2004, inner]
    planks = []
    for index, sunk in enumerate((0.0006, -0.0004, 0.0008, 0.0, -0.0006)):
        start, end = seams[index], seams[index + 1]
        level = body.thick + sunk
        planks += [(start + (0.0016 if index > 0 else 0.0), level)]
        planks += [(across, level) for across in columns if start + 0.004 < across < end - 0.004]
        planks += [(end - (0.0016 if index < 4 else 0.0), level)]
        if index < 4:
            planks.append((end, body.thick - 0.0022))
    made.append(loft([[body.point(across, lerp(body.lower(across), body.upper(across), row / rows), depth)
                       for across, depth in reversed(planks)] for row in range(rows + 1)], 'WeatheredPlanks',
                     'Planks', closed=False, smooth=30.0, recalc=False, project=body.flat))

    def band_edges(across):
        """Returns the lower and upper height of the chevron at a distance across, cut by the outline."""
        middle = 0.125 - 0.78 * abs(across)
        floor = body.lower(across) + 0.004
        return max(middle - 0.052, floor), max(middle + 0.052, floor)

    chevron = []
    for index in range(49):
        across = inner * math.sin(math.pi / 2.0 * (1.0 - index / 24.0))
        low, high = band_edges(across)
        chevron.append([body.point(across, low, 0.0004), body.point(across, low + 0.0012, -0.0011),
                        body.point(across, high - 0.0012, -0.0011), body.point(across, high, 0.0004)])
    made.append(loft(chevron, 'PaintYellow', 'Chevron', closed=False, smooth=30.0, recalc=False, project=body.flat))

    outline = body.outline()
    profile = [(-0.0175, 0.0004), (-0.0165, -0.0014), (-0.001, -0.0017), (0.0018, -0.0005), (0.0023, 0.006),
               (0.0018, 0.0125), (-0.001, 0.0137), (-0.0165, 0.0134), (-0.0175, 0.0116)]
    rim, studs = [], []
    travel = 0.0
    for index, (across, height) in enumerate(outline):
        before = Vector(outline[index - 1] if index > 0 else outline[-2])
        after = Vector(outline[index + 1] if index < len(outline) - 1 else outline[1])
        here = Vector((across, height))
        turns = [(here - before).normalized(), (after - here).normalized()]
        normal = Vector((turns[0].y + turns[1].y, -turns[0].x - turns[1].x)).normalized()
        miter = 1.0 / max(normal.dot(Vector((turns[0].y, -turns[0].x))), 0.6)
        rim.append([body.point(across + normal.x * off * miter, height + normal.y * off * miter, depth)
                    for off, depth in profile])
        if index > 0:
            travel += (here - before).length
        if index > 0 and travel >= 0.062 and index < len(outline) - 1:
            travel = 0.0
            studs.append((across + normal.x * -0.009 * miter, height + normal.y * -0.009 * miter))
    made.append(loft(rim, 'Steel', 'Rim', closed=False, smooth=40.0, recalc=False))
    for across, height in studs:
        made.append(parts.rivet(body.point(across, height, -0.0016), body.out(across), 0.0034, 'Steel', 0.0018, 6))

    forearm = [body.radius * math.asin(offset / (body.radius - body.thick)) for offset in (0.03, 0.155)]
    made.append(shield_strap(body, body.grip, [(0.088, 0.0005, 0.002), (0.072, 0.001, 0.002), (0.052, 0.014, 0.003),
                                               (0.026, 0.030, 0.0045), (0.0, 0.035, 0.005), (-0.026, 0.030, 0.0045),
                                               (-0.052, 0.014, 0.003), (-0.072, 0.001, 0.002),
                                               (-0.088, 0.0005, 0.002)], 0.0145))
    for across, loop in zip(forearm, (0.074, 0.088)):
        made.append(shield_strap(body, across, [(0.094, 0.0005, 0.0017), (0.078, 0.001, 0.0017),
                                                (0.064, loop * 0.42, 0.0019), (0.036, loop * 0.88, 0.0019),
                                                (0.0, loop, 0.0019), (-0.036, loop * 0.88, 0.0019),
                                                (-0.064, loop * 0.42, 0.0019), (-0.078, 0.001, 0.0017),
                                                (-0.094, 0.0005, 0.0017)], 0.021))
    for across, height in [(body.grip, 0.08), (body.grip, -0.08)] + [(item, sign * 0.086) for item in forearm
                                                                    for sign in (1.0, -1.0)]:
        turn = math.degrees(across / body.radius)
        made.append(kit.box((0.024, 0.0022, 0.022), body.point(across, height, body.thick + 0.0042),
                            (0.0, 0.0, turn), 'Steel', 0.0006, 'Washer'))
        made.append(parts.rivet(body.point(across, height, body.thick + 0.0052), -body.out(across), 0.0042, 'Steel',
                                0.0022, 6))
        made.append(parts.rivet(body.point(across, height, -0.0002), body.out(across), 0.0052, 'Steel', 0.0026, 6))
    pad = []
    for across, rise in ((-0.036, 0.0), (-0.029, 0.0042), (0.03, 0.0052), (0.10, 0.0052), (0.19, 0.0042),
                         (0.197, 0.0)):
        level = body.thick + rise
        pad.append([body.point(across, -0.07, body.thick - 0.0005), body.point(across, -0.063, level),
                    body.point(across, -0.02, level + 0.001 * (rise > 0.0)),
                    body.point(across, 0.02, level + 0.001 * (rise > 0.0)),
                    body.point(across, 0.063, level), body.point(across, 0.07, body.thick - 0.0005)])
    made.append(loft(pad, 'LeatherWorn', 'Pad', closed=False, smooth=50.0, recalc=False))
    shield = parts.finish(made, 'KiteShield')
    parts.deliver(shield, [('', ((0.0, 5.0), (35.0, 14.0)), None, 1.0),
                           ('_back', ((180.0, 6.0), (215.0, 18.0)), None, 1.0),
                           ('_straps', ((160.0, 15.0), (240.0, 25.0)), ((-0.08, -0.04, -0.14), (0.34, 0.08, 0.14)),
                            1.0),
                           ('_rim', ((20.0, 10.0), (90.0, 10.0)), ((-0.18, -0.08, 0.10), (0.20, 0.05, 0.34)), 1.0)])


def ring_of(major, minor, mat, at, rot=(0.0, 0.0, 0.0), segments=14, sides=6, name='Ring'):
    """A plain ring (a torus) lying in the XY plane before it is turned by rot."""
    circle = [(major + minor * math.cos(2.0 * math.pi * step / sides), minor * math.sin(2.0 * math.pi * step / sides))
              for step in range(sides + 1)]
    return kit.lathe(circle, segments, mat, at=at, rot=rot, name=name, smooth=70.0, cap=False)


def tassel(top, length, mat, band=None, girth=0.0085):
    """A tassel hanging toward -Z from a point: a bound head and a skirt of threads that begins
    inside the head."""
    top = Vector(top)
    made = [parts.ball((0.0048, 0.0048, 0.0055), top - Vector((0.0, 0.0, 0.004)), mat, 8, 5, 'TasselHead')]
    skirt = []
    for drop, radius in ((0.004, 0.003), (length * 0.14, 0.0038), (length * 0.3, 0.0062), (length, girth)):
        skirt.append([top + Vector((radius * (1.0 + 0.1 * (index % 2)) * math.cos(math.pi * index / 5.0),
                                    radius * (1.0 + 0.1 * (index % 2)) * math.sin(math.pi * index / 5.0), -drop))
                      for index in range(10)])
    made.append(loft(skirt, mat, 'Tassel', caps=(False, True), smooth=20.0))
    if band is not None:
        made.append(ring_of(0.0042, 0.0012, band, top - Vector((0.0, 0.0, length * 0.16)), segments=8, sides=4,
                            name='TasselBand'))
    return made


def war_fan():
    """The open iron war fan: stacked ribs on a pivot, a pleated silk leaf with gilt edges and a tassel."""
    spread = math.radians(120.0)

    def reach(angle, radius):
        """Returns the point at a radius from the pivot along a direction in the YZ plane."""
        return Vector((0.0, math.cos(angle), math.sin(angle))) * radius

    def stack(fold):
        """Returns how far along X a fold line lies: the ribs lie on top of each other at the pivot."""
        return (fold / 2.0 - 5.0) * 0.0014

    def leaf_ring(radius, half):
        """Returns the zigzag of the leaf at a radius, around both of its faces."""
        ring = []
        for face in (1.0, -1.0):
            for fold in (range(21) if face > 0.0 else range(20, -1, -1)):
                valley = 0.0 if fold % 2 == 0 else -0.013 * radius
                ring.append(reach(-spread / 2.0 + spread * fold / 20.0, radius)
                            + Vector((stack(fold) + valley + face * half, 0.0, 0.0)))
        return ring

    made = []
    for radii, mat in (((0.4656, 0.465, 0.452), 'Gold'), ((0.452, 0.36, 0.27, 0.198), 'SilkRed'),
                       ((0.198, 0.19, 0.1894), 'Gold')):
        made.append(loft([leaf_ring(radius, 0.0 if radius in (0.4656, 0.1894) else 0.0004) for radius in radii], mat,
                         'Leaf', caps=(False, False), sharp=range(42), smooth=30.0, recalc=False))
    for index in range(11):
        angle = -spread / 2.0 + spread * index / 10.0
        across = Vector((0.0, -math.sin(angle), math.cos(angle)))
        if index in (0, 10):
            half = 0.0015
            level = stack(2 * index) + (0.0021 if index == 10 else -0.0025)
            stations = ((-0.026, 0.006), (-0.022, 0.012), (-0.012, 0.0155), (0.0, 0.016), (0.08, 0.018), (0.2, 0.0175),
                        (0.44, 0.015), (0.468, 0.0135), (0.48, 0.0085), (0.496, 0.0))
        else:
            half = 0.00065
            level = stack(2 * index) - 0.0016
            stations = ((-0.024, 0.004), (-0.021, 0.008), (-0.014, 0.0105), (0.0, 0.011), (0.06, 0.0125),
                        (0.185, 0.0115), (0.2, 0.006), (0.46, 0.005), (0.472, 0.0058), (0.492, 0.0))
        rib = []
        for radius, wide in stations:
            middle = reach(angle, radius) + Vector((level, 0.0, 0.0))
            rib.append([middle + Vector((half, 0.0, 0.0)) - across * wide / 2.0,
                        middle + Vector((half, 0.0, 0.0)) + across * wide / 2.0,
                        middle - Vector((half, 0.0, 0.0)) + across * wide / 2.0,
                        middle - Vector((half, 0.0, 0.0)) - across * wide / 2.0])
        made.append(loft(rib, 'IronDark', 'Rib', sharp=range(4), smooth=30.0))
    made.append(kit.tube((-0.0118, 0.0, 0.0), (0.0114, 0.0, 0.0), 0.003, 'Gold', 8, bevel=0.0, name='Pin'))
    for sign, at in ((1.0, 0.0106), (-1.0, -0.011)):
        made.append(parts.rivet((at, 0.0, 0.0), (sign, 0.0, 0.0), 0.0064, 'Gold', 0.0032, 8))
    made.append(ring_of(0.0075, 0.0012, 'Gold', (0.0121, -0.0128, 0.0), (0.0, 90.0, 0.0), 12, 5))
    cord = parts.spline([(0.0121, -0.0195, 0.0), (0.0128, -0.04, 0.003), (0.0112, -0.068, 0.001),
                         (0.0104, -0.09, 0.0)], 4)
    made.append(parts.tube(cord, 0.0015, 'SilkRed', 6, 'Cord', up=(1.0, 0.0, 0.0), ends=('flat', 'flat')))
    hanging = tassel((0.0, 0.0, 0.0), 0.056, 'SilkRed', 'Gold')
    made += [kit.transform(part, at=(0.0104, -0.09, 0.0), rot=(-90.0, 0.0, 0.0)) for part in hanging]
    fan = parts.finish(made, 'WarFan')
    parts.deliver(fan, [('', ((90.0, 8.0), (50.0, 24.0)), None, 1.0),
                        ('_back', ((270.0, 8.0), (300.0, 24.0)), None, 1.0),
                        ('_pivot', ((90.0, 12.0), (40.0, 30.0)), ((-0.02, -0.16, -0.09), (0.02, 0.12, 0.09)), 1.0),
                        ('_edge', ((20.0, 35.0), (150.0, 30.0)), ((-0.02, 0.2, -0.12), (0.02, 0.5, 0.12)), 0.9)])


def talisman():
    """The paper spell talisman: a curled strip with raised brush strokes and a vermilion seal."""
    across = [-0.04, -0.02, 0.0, 0.02, 0.04]
    rows = [-0.12 + 0.02 * row for row in range(13)]

    def curl(x, y):
        """Returns the height of the curled paper above a place of the flat strip."""
        along = y / 0.12
        return 0.0042 * (math.sin(4.1 * along + 0.4) - math.sin(0.4)) + 0.0085 * along ** 4 + 1.1 * x * x \
            + 0.05 * x * along

    def lie(x, y, lift=0.0):
        """Returns the point of the paper above a place of the flat strip, pushed up by lift. It lies
        on the faces of the paper, not on the curve they stand for, so that a stroke keeps its
        distance from them."""
        column = min(max(int((x - across[0]) / 0.02), 0), len(across) - 2)
        row = min(max(int((y - rows[0]) / 0.02), 0), len(rows) - 2)
        right, up = (x - across[column]) / 0.02, (y - rows[row]) / 0.02
        low = lerp(curl(across[column], rows[row]), curl(across[column + 1], rows[row]), right)
        high = lerp(curl(across[column], rows[row + 1]), curl(across[column + 1], rows[row + 1]), right)
        return Vector((x, y, lerp(low, high, up) + lift))

    made = [loft([[lie(x, y, 0.0002) for x in across] + [lie(x, y, -0.0002) for x in reversed(across)]
                  for y in rows], 'Paper', 'Strip', smooth=50.0)]

    def brush(points, widths, mat='Ink'):
        """A raised brush stroke through (x, y) points, as wide as `widths` along the way. Its edges
        and its two ends lie inside the paper."""
        line = parts.spline([(x, y, 0.0) for x, y in points], 4)
        sizes = parts.spline([(wide, 0.0, 0.0) for wide in widths], 4)
        ends = [line[index] + (line[index] - line[other]).normalized() * max(sizes[index].x, 0.001) * 0.5
                for index, other in ((0, 1), (-1, -2))]
        stroke = [[lie(ends[0].x, ends[0].y, -0.0001)] * 3]
        for index, point in enumerate(line):
            ahead = line[min(index + 1, len(line) - 1)] - line[max(index - 1, 0)]
            right = Vector((ahead.y, -ahead.x, 0.0)).normalized() * max(sizes[index].x, 0.0) * 0.667
            stroke.append([lie(point.x - right.x, point.y - right.y, -0.0001), lie(point.x, point.y, 0.0011),
                           lie(point.x + right.x, point.y + right.y, -0.0001)])
        stroke.append([lie(ends[1].x, ends[1].y, -0.0001)] * 3)
        made.append(loft(stroke, mat, 'Stroke', closed=False, smooth=60.0, recalc=False))

    brush([(-0.024, 0.098), (0.0, 0.1005), (0.025, 0.099)], [0.002, 0.0065, 0.003])
    brush([(0.0, 0.093), (-0.012, 0.081), (-0.028, 0.070)], [0.0055, 0.004, 0.0012])
    brush([(0.002, 0.093), (0.014, 0.080), (0.029, 0.072)], [0.005, 0.004, 0.0016])
    brush([(0.0, 0.078), (0.001, 0.04), (-0.001, 0.0), (0.0, -0.022)], [0.004, 0.006, 0.0055, 0.0016])
    for y, reach, wide in ((0.055, 0.0175, 0.005), (0.033, 0.0225, 0.0055), (0.011, 0.0135, 0.0045)):
        brush([(-reach, y), (0.0, y + 0.0015), (reach + 0.001, y + 0.0005)], [0.002, wide, 0.003])
    for sign in (-1.0, 1.0):
        brush([(sign * 0.030, 0.047), (sign * 0.027, 0.040)], [0.0042, 0.0012])
    for start, end in (((-0.017, -0.032), (0.017, -0.031)), ((0.0165, -0.031), (0.0175, -0.064)),
                       ((0.0175, -0.0645), (-0.0165, -0.0655)), ((-0.0165, -0.0655), (-0.017, -0.032))):
        brush([start, end], [0.004, 0.003])
    brush([(0.0, -0.048), (0.004, -0.045), (0.0, -0.040), (-0.007, -0.047), (0.0, -0.056), (0.009, -0.049)],
          [0.0015, 0.0025, 0.003, 0.003, 0.0025, 0.001])
    brush([(0.0, -0.068), (0.002, -0.082), (0.012, -0.095), (0.024, -0.103), (0.030, -0.098)],
          [0.003, 0.005, 0.0045, 0.003, 0.001])
    low, high, left, right = -0.1035, -0.0815, -0.0305, -0.0085
    for start, end in (((left, high), (right, high)), ((right, high), (right, low)), ((right, low), (left, low)),
                       ((left, low), (left, high))):
        brush([start, end], [0.0032, 0.0032], 'InkRed')
    brush([(-0.0255, -0.088), (-0.0135, -0.088)], [0.0028, 0.0028], 'InkRed')
    brush([(-0.0195, -0.0885), (-0.0195, -0.0985)], [0.0028, 0.0028], 'InkRed')
    brush([(-0.0255, -0.0975), (-0.0225, -0.0975)], [0.0026, 0.0026], 'InkRed')
    brush([(-0.0165, -0.0975), (-0.0135, -0.0975)], [0.0026, 0.0026], 'InkRed')
    charm = parts.finish(made, 'Talisman')
    parts.deliver(charm, [('', ((0.0, 55.0), (35.0, 30.0), (90.0, 8.0)), None, 1.0),
                          ('_seal', ((0.0, 60.0), (40.0, 30.0)), ((-0.04, -0.12, 0.0), (0.04, -0.03, 0.01)), 1.0)])


def turned(points, steps=2):
    """Returns the (radius, height) profile of a smooth line through such points, for kit.lathe."""
    return [(point.x, point.z) for point in parts.spline([(radius, 0.0, height) for radius, height in points], steps)]


def lump(rng, at, size, mat, floor=None):
    """An angular lump of coal or rock: an icosahedron pulled out of shape, cut off at a floor height
    if one is given."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    stretch = Vector((rng.uniform(0.8, 1.2), rng.uniform(0.8, 1.2), rng.uniform(0.6, 0.9)))
    for vert in bm.verts:
        vert.co = Vector((vert.co.x * stretch.x, vert.co.y * stretch.y, vert.co.z * stretch.z)) \
            * size * rng.uniform(0.8, 1.12)
    bmesh.ops.transform(bm, matrix=kit.place(at, [rng.uniform(0.0, 360.0) for _ in range(3)]), verts=bm.verts)
    if floor is not None:
        for vert in bm.verts:
            vert.co.z = max(vert.co.z, floor)
    return kit.from_bmesh(bm, mat, 'Lump', smooth=1.0)


def pickup_health():
    """The health pickup: a ceramic medicine gourd with a glowing band, a cloth stopper and a red cord."""
    foot = [(0.0, 0.007), (0.047, 0.007), (0.052, 0.0), (0.060, 0.0), (0.064, 0.004)]
    belly = turned([(0.063, 0.011), (0.082, 0.026), (0.101, 0.052), (0.1135, 0.084), (0.1175, 0.104)])
    bead = [(0.1205, 0.1065), (0.1225, 0.1105), (0.1225, 0.1145), (0.1205, 0.1175), (0.111, 0.1175)]
    made = [kit.lathe(foot + belly + bead, 24, 'Ceramic', name='Lower', cap=False)]
    made.append(kit.lathe([(0.1115, 0.115), (0.116, 0.1185), (0.1175, 0.128), (0.116, 0.1375), (0.1115, 0.141)], 24,
                          'MagicRed', name='Glow', smooth=60.0, cap=False))
    bead = [(0.111, 0.1385), (0.1205, 0.1385), (0.1225, 0.1415), (0.1225, 0.1455), (0.1205, 0.1495)]
    body = turned([(0.1175, 0.152), (0.113, 0.168), (0.101, 0.190), (0.081, 0.213), (0.060, 0.231), (0.049, 0.246),
                   (0.053, 0.261), (0.067, 0.278), (0.0775, 0.298), (0.079, 0.318), (0.073, 0.340), (0.058, 0.360),
                   (0.041, 0.374), (0.030, 0.385), (0.0265, 0.395), (0.0275, 0.402)])
    lip = [(0.0335, 0.405), (0.0355, 0.409), (0.0335, 0.413), (0.026, 0.4135), (0.0225, 0.410), (0.0215, 0.398)]
    made.append(kit.lathe(bead + body + lip, 24, 'Ceramic', name='Upper', cap=False))
    for part in made:
        kit.roughen(part, 0.002, 9.0, 2, keep_foot=True)
    girth = parts.ramp([(height, radius) for radius, height in body])

    stopper = []
    for radius, height in ((0.0255, 0.4075), (0.0255, 0.4165), (0.030, 0.4195), (0.0345, 0.425), (0.0355, 0.432),
                           (0.033, 0.440), (0.0265, 0.4465), (0.016, 0.451), (0.0, 0.453)):
        stopper.append([Vector((math.cos(math.pi * index / 6.0), math.sin(math.pi * index / 6.0), 0.0))
                        * radius * (1.04 if index % 2 else 0.96) + Vector((0.0, 0.0, height)) for index in range(12)])
    made.append(loft(stopper, 'ClothRed', 'Stopper', caps=(True, False), smooth=60.0))
    made.append(ring_of(0.0278, 0.0026, 'ClothRed', (0.0, 0.0, 0.4168), segments=12, sides=5, name='Tie'))
    for height in (0.2385, 0.246, 0.2535):
        made.append(ring_of(girth(height) + 0.003, 0.0042, 'ClothRed', (0.0, 0.0, height), segments=18, sides=6,
                            name='Cord'))
    made.append(parts.ball((0.011, 0.008, 0.0125), (0.0, -girth(0.246) - 0.0085, 0.246), 'ClothRed', 8, 6, 'Knot'))

    def cord(points, name):
        """A length of the red cord through points."""
        made.append(parts.tube(parts.spline(points, 3), 0.003, 'ClothRed', 6, name, up=(0.0, -1.0, 0.0)))

    for sign in (1.0, -1.0):
        cord([(sign * 0.004, -0.0585, 0.2465), (sign * 0.022, -0.0585, 0.2475), (sign * 0.040, -0.0555, 0.236),
              (sign * 0.031, -0.0665, 0.2235 - 0.002 * sign), (sign * 0.013, -0.0635, 0.2335),
              (sign * 0.003, -0.059, 0.2445)], 'Loop')
        end = Vector((sign * 0.017, -0.1075, 0.192 + 0.005 * sign))
        cord([(sign * 0.004, -0.059, 0.241), (sign * 0.008, -0.066, 0.231), (sign * 0.013, -0.086, 0.213), end],
             'Tail')
        made += [kit.transform(part, at=end, rot=(-24.0, -7.0 * sign, 0.0))
                 for part in tassel((0.0, 0.0, 0.0), 0.05, 'ClothRed', None, 0.0075)]
    around = math.radians(232.0)
    cord([(reach * math.cos(around), reach * math.sin(around), height) for reach, height in (
        (0.0285, 0.4175), (0.039, 0.409), (0.0575, 0.375), (0.076, 0.341), (0.082, 0.318), (0.0805, 0.298),
        (0.070, 0.278), (0.056, 0.261), (0.0535, 0.2525))], 'Tether')
    flask = parts.finish(made, 'PickupHealth')
    parts.deliver(flask, [('', ((0.0, 8.0), (35.0, 22.0)), None, 1.0),
                          ('_back', ((160.0, 14.0), (270.0, 40.0)), None, 1.0),
                          ('_cord', ((10.0, 12.0), (310.0, 28.0)), ((-0.08, -0.09, 0.17), (0.08, 0.06, 0.46)), 1.0)])


def shard(rng, at, axis, length, radius, mat='MagicBlue'):
    """A six-sided crystal growing from a point along an axis, with an uneven pointed end."""
    at, axis = Vector(at), Vector(axis).normalized()
    side = axis.orthogonal().normalized()
    other = axis.cross(side)
    turn = rng.uniform(0.0, math.pi)
    squash = rng.uniform(0.78, 1.0)
    reaches = [radius * rng.uniform(0.9, 1.1) for _ in range(6)]
    taper = rng.uniform(0.05, 0.2)
    tip = radius * rng.uniform(1.5, 2.3)
    lean = (side * rng.uniform(-0.3, 0.3) + other * rng.uniform(-0.3, 0.3)) * radius

    def corner(index, height):
        """Returns the point of an edge of the crystal at a height along its axis."""
        angle = turn + math.pi * index / 3.0
        reach = reaches[index] * (1.0 - taper * height / length)
        return at + axis * height + side * reach * math.cos(angle) + other * reach * squash * math.sin(angle)

    shoulders = [length - tip * (1.0 + (0.3 if index % 2 else -0.3) * rng.uniform(0.4, 1.0)) for index in range(6)]
    return loft([[corner(index, 0.0) for index in range(6)],
                 [corner(index, shoulders[index]) for index in range(6)], [at + axis * length + lean] * 6], mat,
                'Shard', caps=(False, False), smooth=1.0)


def pickup_mana():
    """The mana pickup: a cluster of faceted crystals growing out of a rough stone base."""
    rng = random.Random(7)
    mound = []
    for radius, height in ((0.150, 0.0), (0.158, 0.012), (0.151, 0.034), (0.129, 0.054), (0.096, 0.070),
                           (0.055, 0.080), (0.0, 0.084)):
        ring = []
        for index in range(18):
            angle = 2.0 * math.pi * index / 18.0
            lobes = 1.0 + 0.11 * math.sin(3.0 * angle + 1.3) + 0.07 * math.sin(5.0 * angle + 0.4 + 30.0 * height) \
                + 0.05 * math.sin(8.0 * angle + 2.1)
            ring.append((radius * lobes * math.cos(angle), radius * lobes * math.sin(angle), height))
        mound.append(ring)
    made = [kit.roughen(loft(mound, 'CarvedStone', 'Mound', caps=(True, False), smooth=32.0), 0.007, 17.0, 4,
                        keep_foot=True)]
    for index in range(6):
        angle = 2.0 * math.pi * (index + rng.uniform(-0.3, 0.3)) / 6.0
        reach, size = rng.uniform(0.148, 0.166), rng.uniform(0.018, 0.032)
        made.append(lump(rng, (reach * math.cos(angle), reach * math.sin(angle), size * 0.35), size, 'CarvedStone',
                         floor=0.001))

    def grow(reach, around, tilt, length, radius, sink):
        """Adds a crystal that leans away from the middle of the cluster."""
        out = Vector((math.cos(around), math.sin(around), 0.0))
        axis = out * math.sin(tilt) + Vector((0.0, 0.0, math.cos(tilt)))
        made.append(shard(rng, out * reach + Vector((0.0, 0.0, sink)), axis, length, radius))

    lean = math.radians(4.0)
    grow(0.004, 0.6, lean, (0.5 - 0.03) / math.cos(lean), 0.046, 0.03)
    for index in range(5):
        grow(rng.uniform(0.044, 0.058), 2.0 * math.pi * (index + rng.uniform(-0.25, 0.25)) / 5.0,
             math.radians(rng.uniform(12.0, 23.0)), rng.uniform(0.25, 0.37), rng.uniform(0.025, 0.034), 0.03)
    for index in range(8):
        grow(rng.uniform(0.074, 0.094), 2.0 * math.pi * (index + 0.5 + rng.uniform(-0.3, 0.3)) / 8.0,
             math.radians(rng.uniform(26.0, 40.0)), rng.uniform(0.12, 0.19), rng.uniform(0.015, 0.022), 0.035)
    for index in range(12):
        grow(rng.uniform(0.104, 0.126), 2.0 * math.pi * (index + rng.uniform(-0.35, 0.35)) / 12.0,
             math.radians(rng.uniform(34.0, 58.0)), rng.uniform(0.05, 0.09), rng.uniform(0.008, 0.013), 0.032)
    cluster = parts.finish(made, 'PickupMana')
    parts.deliver(cluster, [('', ((0.0, 8.0), (40.0, 25.0)), None, 1.0),
                            ('_back', ((200.0, 12.0), (120.0, 45.0)), None, 1.0),
                            ('_base', ((20.0, 20.0), (250.0, 30.0)), ((-0.17, -0.17, 0.0), (0.17, 0.17, 0.2)), 1.0)])


def pickup_fury():
    """The fury pickup: a small iron war brazier on three legs with glowing coals and a red band."""
    rng = random.Random(11)
    bowl = kit.lathe([(0.0, 0.262), (0.040, 0.2645), (0.078, 0.274), (0.108, 0.292), (0.128, 0.318), (0.137, 0.348),
                      (0.136, 0.372), (0.129, 0.392), (0.126, 0.404), (0.128, 0.414), (0.138, 0.424), (0.150, 0.4295),
                      (0.1535, 0.434), (0.1535, 0.444), (0.150, 0.4475), (0.141, 0.4475), (0.137, 0.4435),
                      (0.128, 0.428), (0.121, 0.410)], 24, 'IronDark', name='Bowl', smooth=35.0, cap=False)
    made = [kit.roughen(bowl, 0.0012, 14.0, 5)]
    for index in range(3):
        angle = math.radians(90.0 + 120.0 * index)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        steps = ((0.104, 0.332, 0.014, 0.008), (0.134, 0.302, 0.014, 0.0085), (0.156, 0.262, 0.0135, 0.0085),
                 (0.152, 0.215, 0.012, 0.008), (0.136, 0.160, 0.0105, 0.0072), (0.124, 0.105, 0.0095, 0.0066),
                 (0.122, 0.060, 0.009, 0.0062), (0.132, 0.028, 0.0105, 0.006), (0.150, 0.012, 0.012, 0.0055),
                 (0.170, 0.007, 0.012, 0.005))
        line = parts.spline([out * reach + Vector((0.0, 0.0, height)) for reach, height, _, _ in steps], 3)
        sizes = parts.spline([(wide, thick, 0.0) for _, _, wide, thick in steps], 3)

        def shape(step, count):
            """Returns the section of a forged leg: a flat bar with its corners knocked off."""
            wide, thick = sizes[step].x, sizes[step].y
            return [(-wide, -thick * 0.45), (-wide, thick * 0.45), (-wide * 0.62, thick), (wide * 0.62, thick),
                    (wide, thick * 0.45), (wide, -thick * 0.45), (wide * 0.62, -thick), (-wide * 0.62, -thick)]
        made.append(parts.sweep(line, shape, 'IronDark', 'Leg', smooth=35.0))
        made.append(kit.lathe([(0.0, 0.0), (0.019, 0.0), (0.0225, 0.004), (0.0215, 0.009), (0.014, 0.013),
                               (0.0, 0.0145)], 10, 'IronDark', at=out * 0.166, name='Foot', cap=False))
        made.append(parts.rivet(out * 0.1312 + Vector((0.0, 0.0, 0.105)), out, 0.0055, 'IronDark', 0.003, 6))
    made.append(kit.lathe([(0.1135, 0.097), (0.120, 0.097), (0.1215, 0.0985), (0.1215, 0.1115), (0.120, 0.113),
                           (0.1135, 0.113), (0.1135, 0.097)], 24, 'IronDark', name='Stretcher', smooth=35.0,
                          cap=False))
    for side in (1.0, -1.0):
        made.append(ring_of(0.010, 0.0035, 'IronDark', (side * 0.1435, 0.0, 0.372), (90.0, 0.0, 0.0), 10, 5, 'Lug'))
        made.append(ring_of(0.028, 0.004, 'IronDark', (side * 0.1455, 0.0, 0.3435), (0.0, 90.0, 0.0), 16, 6,
                            'Handle'))
    for index in range(12):
        angle = math.radians(30.0 * index + 15.0)
        out = Vector((math.cos(angle), math.sin(angle), 0.0))
        made.append(parts.rivet(out * 0.1525 + Vector((0.0, 0.0, 0.439)), out, 0.0036, 'IronDark', 0.0034, 6))

    embers = []
    for radius, height in ((0.131, 0.4225), (0.115, 0.434), (0.085, 0.444), (0.045, 0.452), (0.0, 0.455)):
        embers.append([(radius * math.cos(math.pi * index / 7.0), radius * math.sin(math.pi * index / 7.0),
                        height + 0.004 * math.sin(5.0 * index + 40.0 * radius) * (radius < 0.12))
                       for index in range(14)])
    made.append(loft(embers, 'FireGlow', 'Embers', caps=(False, False), smooth=50.0, recalc=False))
    for count, reach, height, low, high, glowing in ((8, 0.09, 0.450, 0.025, 0.033, (2, 5, 7)),
                                                     (5, 0.045, 0.468, 0.027, 0.035, (0, 1, 3)),
                                                     (1, 0.006, 0.487, 0.027, 0.029, (0,))):
        for index in range(count):
            angle = 2.0 * math.pi * (index + rng.uniform(-0.2, 0.2)) / count
            at = (reach * rng.uniform(0.9, 1.08) * math.cos(angle), reach * rng.uniform(0.9, 1.08) * math.sin(angle),
                  height + rng.uniform(-0.004, 0.004))
            made.append(lump(rng, at, rng.uniform(low, high), 'FireGlow' if index in glowing else 'WoodBlack'))

    band = kit.lathe([(0.1235, 0.3925), (0.1318, 0.3925), (0.1315, 0.3975), (0.1295, 0.404), (0.1305, 0.410),
                      (0.1325, 0.4155), (0.1235, 0.4155), (0.1235, 0.3925)], 28, 'ClothRed', name='Band', cap=False)
    made.append(kit.roughen(band, 0.0012, 70.0, 3))
    made.append(parts.ball((0.0125, 0.0085, 0.0135), (0.0, -0.1385, 0.404), 'ClothRed', 8, 6, 'Knot'))
    for points in ([(0.004, -0.1385, 0.402), (0.009, -0.1375, 0.385), (0.015, -0.1395, 0.362),
                    (0.020, -0.1385, 0.335), (0.025, -0.140, 0.300), (0.029, -0.1375, 0.265),
                    (0.033, -0.139, 0.235)],
                   [(-0.004, -0.1385, 0.402), (-0.010, -0.1375, 0.386), (-0.018, -0.1395, 0.364),
                    (-0.026, -0.1385, 0.338), (-0.033, -0.1375, 0.310), (-0.039, -0.1395, 0.282),
                    (-0.043, -0.138, 0.262)]):
        line = parts.spline(points, 3)

        def strip(step, count):
            """Returns the flat section of a tail of the band, which widens toward its end."""
            wide, thick = lerp(0.011, 0.0155, step / (count - 1.0)), 0.0016
            return [(-wide, 0.0), (-wide * 0.6, thick), (wide * 0.6, thick), (wide, 0.0), (wide * 0.6, -thick),
                    (-wide * 0.6, -thick)]
        made.append(parts.sweep(line, strip, 'ClothRed', 'Tail', up=(0.0, -1.0, 0.0), smooth=60.0))
    brazier = parts.finish(made, 'PickupFury')
    parts.deliver(brazier, [('', ((0.0, 8.0), (35.0, 24.0)), None, 1.0),
                            ('_back', ((150.0, 14.0), (270.0, 50.0)), None, 1.0),
                            ('_bowl', ((15.0, 32.0), (300.0, 20.0)), ((-0.16, -0.16, 0.25), (0.16, 0.16, 0.5)), 1.0)])
