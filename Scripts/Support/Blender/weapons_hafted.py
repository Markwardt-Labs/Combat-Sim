# Supports Scripts/MakeAssets.cs and is not run directly. Builds the hafted and ranged weapons of
# weapons.py: the bearded greataxe, the bo staff, the arcane staff, the longbow and its arrow.
import math
import os
import sys

import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
import weapons_parts as parts
from weapons_parts import Pole, ease, loft, ramp


def strip_wrap(pole, start, end, pitch, mat, segments=12, thick=0.0013):
    """A leather strip wound around a pole, every turn lying over the edge of the one before."""
    return pole.wrap(start, end, pitch, [(0.0, thick + 0.0011), (0.3, thick + 0.0002), (0.94, thick)], mat,
                     segments, 'Strip', 38.0)


def axe_head(top, bottom, back, edge, half, bevel_at, mat, edge_mat):
    """The blade of an axe in the YZ plane, as the body and the ground edge bevel. The four sides
    are functions of a part (0 to 1): top and bottom run from the eye to the edge, back and edge
    from the top to the bottom. `half` gives half the thickness at a part of the way to the edge."""
    def spot(across, down):
        """Returns the point of the blade at a part of the way to the edge and a part of the way down."""
        corners = (top(0.0) * (1.0 - across) * (1.0 - down) + top(1.0) * across * (1.0 - down)
                   + bottom(0.0) * (1.0 - across) * down + bottom(1.0) * across * down)
        return (top(across) * (1.0 - down) + bottom(across) * down + back(down) * (1.0 - across)
                + edge(down) * across - corners)

    def rim(across, down):
        """Returns the point just outside the top or bottom side, where both faces meet."""
        inward = 0.05 if down == 0.0 else 0.95
        return spot(across, down) + (spot(across, down) - spot(across, inward)).normalized() * 0.0012

    def thick(across, down):
        """Returns half the thickness, which thins toward the top and the bottom side."""
        return half(across) * (0.58 + 0.42 * math.sin(math.pi * down) ** 0.7)

    columns = [0.0, 0.07, 0.13, 0.2, 0.3, 0.42, 0.56, 0.7, 0.82, bevel_at]
    rows = [index / 14.0 for index in range(15)]
    side = Vector((1.0, 0.0, 0.0))
    body = [[rim(across, 0.0) for across in columns + columns[::-1]]]
    bevel = [[rim(bevel_at, 0.0), rim(1.0, 0.0), rim(bevel_at, 0.0)]]
    for down in rows:
        body.append([spot(across, down) + side * thick(across, down) for across in columns]
                    + [spot(across, down) - side * thick(across, down) for across in columns[::-1]])
        bevel.append([spot(bevel_at, down) - side * thick(bevel_at, down), spot(1.0, down),
                      spot(bevel_at, down) + side * thick(bevel_at, down)])
    body.append([rim(across, 1.0) for across in columns + columns[::-1]])
    bevel.append([rim(bevel_at, 1.0), rim(1.0, 1.0), rim(bevel_at, 1.0)])
    made = [loft(body, mat, 'Head', caps=(False, False), smooth=32.0),
            loft(bevel, edge_mat, 'Bevel', closed=False, sharp=(1,), smooth=32.0, recalc=False)]
    return [kit.roughen(part, 0.0005, 28.0, 2) for part in made]


def greataxe():
    """The two-handed bearded war axe."""
    haft = Pole(ramp([(-0.45, 0.0150), (-0.40, 0.0158), (-0.30, 0.0148), (0.3, 0.0152), (1.05, 0.0150)]),
                ramp([(-0.45, 0.0180), (-0.40, 0.0196), (-0.30, 0.0180), (0.3, 0.0186), (1.05, 0.0180)]),
                bend=lambda y: (0.0016 * math.sin((y + 0.45) / 1.5 * math.pi),
                                0.0032 * math.sin((y + 0.45) / 1.5 * math.pi)), power=2.25)
    made = [haft.skin([(-0.39, 0.0), (-0.3, 0.0), (-0.1, 0.0), (0.15, 0.0), (0.4, 0.0), (0.65, 0.0), (0.9, 0.0),
                       (1.03, 0.0), (1.044, 0.0009), (1.05, -0.0012, 0.86)], 'WoodDark', 12, 'Haft',
                      caps=(False, True), smooth=50.0)]
    made.append(kit.box((0.0042, 0.0016, 0.024), (0.0, 1.0502, 0.0), mat='SteelOld', bevel=0.0004, name='Wedge'))

    def line(points):
        """Returns a side of the blade through (y, z) points."""
        return parts.path([(0.0, y, z) for y, z in points])

    top = line([(1.020, 0.0), (1.008, -0.045), (1.000, -0.09), (1.006, -0.14), (1.026, -0.18), (1.050, -0.205)])
    bottom = line([(0.950, 0.0), (0.956, -0.045), (0.946, -0.085), (0.905, -0.125), (0.835, -0.16), (0.752, -0.190)])
    edge = line([(1.050, -0.205), (1.00, -0.229), (0.94, -0.240), (0.87, -0.236), (0.80, -0.218), (0.752, -0.190)])
    back = line([(1.020, 0.0), (0.985, 0.0), (0.950, 0.0)])
    made += axe_head(top, bottom, back, edge, lambda across: 0.0025 + 0.0165 * (1.0 - across) ** 5, 0.91,
                     'IronDark', 'BladeSteel')
    made.append(haft.band(0.945, 1.025, 0.0056, 'IronDark', 12, 0.0022, 'Eye'))
    spike = []
    for z, half_x, half_y, droop in ((0.008, 0.016, 0.031, 0.0), (0.027, 0.0125, 0.024, 0.0),
                                     (0.037, 0.0088, 0.0150, -0.001), (0.046, 0.0082, 0.0125, -0.002),
                                     (0.072, 0.0060, 0.0090, -0.005),
                                     (0.102, 0.0034, 0.0050, -0.009), (0.128, 0.0, 0.0, -0.013)):
        y = 0.985 + droop
        spike.append([(half_x, y, z), (0.0, y + half_y, z), (-half_x, y, z), (0.0, y - half_y, z)])
    made.append(kit.roughen(loft(spike, 'IronDark', 'Spike', sharp=range(4), smooth=30.0), 0.0004, 28.0, 2))
    for angle in (0.0, math.pi):
        strap = []
        for y, wide in ((0.95, 1.0), (0.86, 0.95), (0.77, 0.86), (0.715, 0.8), (0.702, 0.55), (0.695, 0.0)):
            spread = 0.44 * wide
            strap.append([haft.point(y, angle - spread, -0.0004), haft.point(y, angle - spread * 0.8, 0.0024),
                          haft.point(y, angle + spread * 0.8, 0.0024), haft.point(y, angle + spread, -0.0004)])
        made.append(loft(strap, 'IronDark', 'Langet', smooth=35.0))
        for y in (0.905, 0.82, 0.735):
            made.append(haft.stud(y, angle, 0.0042, 'SteelOld', 0.0022, lift=0.0022))
        made.append(haft.stud(-0.412, angle, 0.0036, 'SteelOld', 0.0018, lift=0.0026))
    made.append(strip_wrap(haft, -0.135, 0.135, 0.023, 'LeatherWorn'))
    made.append(strip_wrap(haft, 0.405, 0.60, 0.023, 'LeatherWorn'))
    made.append(haft.skin([(-0.386, -0.0005), (-0.386, 0.0018), (-0.39, 0.0027), (-0.43, 0.0027),
                           (-0.441, 0.0022, 0.93), (-0.447, 0.001, 0.76), (-0.45, 0.0, 0.45)], 'SteelOld', 12, 'Cap',
                          caps=(False, True), smooth=40.0))
    axe = parts.finish(made, 'Greataxe')
    parts.deliver(axe, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                        ('_head', ((90.0, 6.0), (40.0, 25.0)), ((0.0, 0.66, -0.25), (0.0, 1.06, 0.14)), 1.0),
                        ('_head_back', ((270.0, 12.0), (180.0, 30.0)), ((0.0, 0.66, -0.25), (0.0, 1.06, 0.14)), 1.0),
                        ('_grip', ((90.0, 12.0), (50.0, 25.0)), ((0.0, -0.46, -0.05), (0.0, 0.16, 0.05)), 0.8)])


def bo_staff():
    """The fighting staff: tapered hardwood with a leather wound middle, whipped with cord, brass
    binding rings and iron caps."""
    staff = Pole(ramp([(-1.05, 0.0125), (-0.6, 0.0148), (0.0, 0.016), (0.6, 0.0148), (1.05, 0.0125)]),
                 bend=lambda y: (0.0022 * math.sin(2.0 * math.pi * y / 2.1),
                                 0.0012 * math.sin(4.0 * math.pi * y / 2.1)))
    made = [staff.skin([(-0.99 + 0.11 * index, 0.0) for index in range(19)], 'WoodPale', 12, 'Staff', smooth=60.0)]
    made.append(strip_wrap(staff, -0.30, 0.30, 0.024, 'LeatherWorn'))
    for sign in (-1.0, 1.0):
        for index in range(4):
            y = sign * (0.302 + 0.0052 * index)
            made.append(staff.skin([(y - 0.0027, -0.0003), (y - 0.0014, 0.0034), (y + 0.0014, 0.0034),
                                    (y + 0.0027, -0.0003)], 'Rope', 10, 'Whipping', smooth=70.0))
        for y, wide in ((0.52, 0.014), (0.80, 0.012)):
            made.append(staff.band(sign * y - wide / 2.0, sign * y + wide / 2.0, 0.0016, 'Brass', 12, 0.0007))
        steps = [(0.975, -0.0005), (0.975, 0.0012), (0.977, 0.0026), (0.983, 0.0026), (0.985, 0.0016), (1.03, 0.0016),
                 (1.041, 0.0014, 0.95), (1.047, 0.0008, 0.8), (1.05, 0.0, 0.5)]
        made.append(staff.skin([(sign * step[0],) + step[1:] for step in steps], 'IronDark', 12, 'Cap',
                               caps=(False, True), smooth=40.0))
        for angle in (0.0, math.pi):
            made.append(staff.stud(sign * 1.008, angle, 0.003, 'IronDark', 0.0014, lift=0.0016))
    staff_model = parts.finish(made, 'BoStaff')
    parts.deliver(staff_model, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                                ('_middle', ((90.0, 12.0), (50.0, 25.0)), ((0.0, -0.36, -0.04), (0.0, 0.36, 0.04)),
                                 0.8),
                                ('_end', ((90.0, 12.0), (50.0, 25.0)), ((0.0, 0.74, -0.04), (0.0, 1.06, 0.04)), 0.9)])


def crystal(at, radius, mat, stretch=1.15, seed=3):
    """A faceted crystal orb: an uneven cut stone, a little taller than wide along Y."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=radius)
    for vert in bm.verts:
        wobble = 1.0 + 0.07 * math.sin(vert.co.x * 190.0 + seed) * math.cos(vert.co.z * 170.0 + 2.0 * seed)
        vert.co = Vector((vert.co.x * wobble, vert.co.y * stretch * wobble, vert.co.z * wobble)) + Vector(at)
    return kit.from_bmesh(bm, mat, 'Crystal', smooth=1.0)


def arcane_staff():
    """The mage staff: gnarled, twisted wood whose head splits into four claws around a crystal."""
    def sway(y):
        """Returns how far the staff wanders off its axis: not at all at the grip and at the head."""
        fade = ease((1.16 - y) / 0.35)
        return ((0.012 * math.sin(2.6 * y) + 0.004 * math.sin(7.1 * y)) * fade,
                (0.009 * math.sin(3.4 * y) - 0.003 * math.sin(6.3 * y)) * fade)

    def gnarl(y, angle):
        """Returns the lobes and knots of the section, which turn around the staff as it rises."""
        knots = sum(0.32 * math.exp(-((y - at) / 0.022) ** 2 - (math.sin((angle - around) / 2.0) / 0.3) ** 2)
                    for at, around in ((0.33, 1.0), (0.585, 3.6), (0.86, 5.2), (-0.22, 2.4), (1.03, 0.4)))
        return 1.0 + 0.13 * math.sin(3.0 * angle + 2.3 * y) + 0.06 * math.sin(5.0 * angle - 4.0 * y) + knots

    staff = Pole(ramp([(-0.43, 0.012), (-0.35, 0.015), (0.0, 0.0175), (0.6, 0.019), (1.0, 0.0205), (1.12, 0.025),
                       (1.18, 0.030)]), bend=sway, warp=gnarl)
    wood = staff.skin([(-0.355 + 0.0385 * index, 0.0) for index in range(40)] + [(1.165, 0.0, 0.8), (1.18, 0.0, 0.45)],
                      'WoodDark', 12, 'Staff', caps=(False, True), smooth=60.0)
    made = [kit.roughen(wood, 0.0016, 45.0, 6)]
    for index in range(4):
        start = math.radians(90.0 * index + 20.0)
        reach = (1.0, 0.95, 1.02, 0.91)[index]
        claw = []
        for y, out in ((1.10, 0.007), (1.15, 0.024), (1.195, 0.048), (1.25, 0.0655), (1.31, 0.0685),
                             (1.36, 0.059), (1.40, 0.041), (1.43, 0.021), (1.448, 0.008)):
            y = 1.10 + (y - 1.10) * reach
            angle = start + (y - 1.10) * (3.1 if index % 2 == 0 else 2.6)
            claw.append((out * math.cos(angle), y, out * math.sin(angle)))
        line = parts.spline(claw, 3)
        radii = [(0.0165 - 0.0135 * (step / (len(line) - 1)) ** 0.75) * (1.0 + 0.12 * math.sin(1.9 * step + index))
                 for step in range(len(line))]
        made.append(kit.roughen(parts.tube(line, radii, 'WoodDark', 7, 'Claw', up=(0.0, 1.0, 0.0), squash=0.85,
                                           ends=('open', 'point')), 0.0014, 60.0, 11 + index))
    made.append(crystal((0.0, 1.32, 0.0), 0.05, 'MagicBlue'))
    for start, end, lift in ((1.085, 1.094, 0.0022), (1.094, 1.112, 0.0014), (1.112, 1.121, 0.0022),
                             (0.714, 0.730, 0.0016), (0.104, 0.117, 0.0018), (-0.117, -0.104, 0.0018),
                             (-0.345, -0.332, 0.0018)):
        made.append(staff.band(start, end, lift, 'Brass', 12, 0.001))
    for index, (y, tilt, lean) in enumerate(((1.058, 9.0, 40.0), (1.066, -7.0, 160.0), (1.075, 12.0, 265.0))):
        ring = kit.lathe([(0.0315 + 0.0021 * math.cos(2.0 * math.pi * step / 6.0),
                           0.0021 * math.sin(2.0 * math.pi * step / 6.0)) for step in range(7)], 14, 'Brass',
                         name='Ring', smooth=70.0, cap=False)
        kit.transform(ring, rot=(90.0 + tilt, 0.0, 0.0))
        across, above = sway(y)
        made.append(kit.transform(ring, at=(across + 0.004 * math.cos(math.radians(lean)), y,
                                            above + 0.004 * math.sin(math.radians(lean))), rot=(0.0, lean, 0.0)))
    made.append(strip_wrap(staff, -0.103, 0.103, 0.022, 'LeatherWorn'))
    made.append(staff.skin([(-0.352, -0.0005), (-0.352, 0.0016), (-0.356, 0.0026), (-0.366, 0.0026),
                            (-0.402, 0.0022, 0.86), (-0.421, 0.0016, 0.6), (-0.428, 0.0006, 0.36), (-0.43, 0.0, 0.16)],
                           'IronDark', 12, 'Foot', caps=(False, True), smooth=40.0))
    model = parts.finish(made, 'ArcaneStaff')
    parts.deliver(model, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                          ('_head', ((90.0, 8.0), (30.0, 20.0)), ((0.0, 1.02, -0.09), (0.0, 1.46, 0.09)), 1.0),
                          ('_grip', ((90.0, 12.0), (50.0, 25.0)), ((0.0, -0.44, -0.05), (0.0, 0.2, 0.05)), 0.8)])


def longbow():
    """The war bow, braced: a D-section stave with horn nocks, a leather grip and its string."""
    width = ramp([(0.0, 0.030), (0.06, 0.030), (0.25, 0.027), (0.55, 0.020), (0.71, 0.0125), (0.75, 0.011)])
    depth = ramp([(0.0, 0.031), (0.06, 0.031), (0.25, 0.026), (0.55, 0.019), (0.71, 0.0125), (0.75, 0.011)])
    side = Vector((1.0, 0.0, 0.0))

    def back(z):
        """Returns the middle of the back of the stave at a height: the limbs bend toward the string."""
        reach = abs(z) / 0.75
        return Vector((0.0022 * math.sin(5.0 * z + 1.0) * reach, 0.150 * reach ** 1.9 - 0.014, z))

    def belly(z):
        """Returns the direction from the back to the belly of the stave at a height."""
        along = (back(z + 0.002) - back(z - 0.002)).normalized()
        return Vector((0.0, along.z, -along.y))

    def ring(z, lift=0.0):
        """Returns the D-shaped section at a height, pushed out by lift."""
        wide, deep = width(abs(z)), depth(abs(z))
        outline = [(-0.42 * wide, 0.0), (0.0, -0.06 * deep), (0.42 * wide, 0.0), (0.5 * wide, 0.12 * deep)]
        outline += [(0.5 * wide * math.cos(math.radians(angle)), deep * (0.12 + 0.88 * math.sin(math.radians(angle))))
                    for angle in (30.0, 60.0, 90.0, 120.0, 150.0)]
        outline.append((-0.5 * wide, 0.12 * deep))
        points = []
        for across, above in outline:
            offset = Vector((across, above - 0.45 * deep))
            offset *= 1.0 + lift / offset.length
            points.append(back(z) + side * offset.x + belly(z) * (0.45 * deep + offset.y))
        return points

    def middle(z):
        """Returns the middle of the section at a height."""
        return back(z) + belly(z) * 0.45 * depth(abs(z))

    made = [loft([ring(-0.722 + 1.444 * index / 36.0) for index in range(37)], 'WoodPale', 'Stave', smooth=38.0)]
    sleeve = [(-0.0565, -0.0004), (-0.0555, 0.0024), (-0.051, 0.0030), (-0.0465, 0.0019), (-0.02, 0.0017),
              (0.02, 0.0017), (0.0465, 0.0019), (0.051, 0.0030), (0.0555, 0.0024), (0.0565, -0.0004)]
    made.append(loft([ring(z, lift) for z, lift in sleeve], 'LeatherWorn', 'Grip', caps=(False, False), smooth=50.0))
    for index in range(9):
        z = -0.04 + 0.01 * index
        made.append(parts.rivet(ring(z, 0.0017)[1], -belly(z), 0.0016, 'LeatherWorn', 0.0009, 5, 'Stitch'))
    plate = [[(0.5 * width(0.075) + rise, middle(z).y + across, z)
              for z, across in ((0.061, 0.0), (0.068, 0.006), (0.082, 0.006), (0.089, 0.0), (0.082, -0.006),
                                (0.068, -0.006))] for rise in (-0.0006, 0.0009)]
    made.append(loft(plate, 'Bone', 'Pass', smooth=30.0))
    for sign in (1.0, -1.0):
        heights = (0.6992, 0.700, 0.712, 0.724, 0.7305, 0.737, 0.7445)
        made.append(parts.tube([middle(sign * z) for z in heights],
                               [0.0035, 0.0090, 0.0092, 0.0080, 0.0052, 0.0068, 0.0050], 'Bone', 8, 'Nock',
                               up=(1.0, 0.0, 0.0), ends=('open', 'round')))
        lean = math.degrees(math.atan2(belly(sign * 0.7305).z, belly(sign * 0.7305).y))
        loop = kit.lathe([(0.0062 + 0.0015 * math.cos(2.0 * math.pi * step / 5.0),
                           0.0015 * math.sin(2.0 * math.pi * step / 5.0)) for step in range(6)], 10, 'Linen',
                         name='Loop', smooth=70.0, cap=False)
        made.append(kit.transform(loop, at=middle(sign * 0.7305), rot=(lean, 0.0, 0.0)))
    ends = [middle(sign * 0.7305) + belly(sign * 0.7305) * 0.0062 for sign in (-1.0, 1.0)]
    serving = [ends[0].lerp(ends[1], part) for part in (0.48, 0.585)]
    made.append(kit.tube(ends[0], serving[0], 0.0015, 'Linen', 6, bevel=0.0, name='String'))
    made.append(kit.tube(serving[0], serving[1], 0.0021, 'Linen', 6, bevel=0.0005, name='Serving'))
    made.append(kit.tube(serving[1], ends[1], 0.0015, 'Linen', 6, bevel=0.0, name='String'))
    bow = parts.finish(made, 'Longbow')
    parts.deliver(bow, [('', ((90.0, 4.0), (35.0, 12.0)), None, 1.0),
                        ('_grip', ((90.0, 8.0), (140.0, 15.0)), ((0.0, -0.03, -0.11), (0.0, 0.16, 0.13)), 1.0),
                        ('_nock', ((90.0, 8.0), (40.0, 15.0)), ((0.0, 0.07, 0.62), (0.0, 0.16, 0.76)), 1.0)])


def arrow():
    """The war arrow: a socketed bodkin on a tapered shaft with three bound feathers and a slotted nock."""
    shaft = Pole(ramp([(-0.40, 0.0040), (-0.30, 0.0046), (0.1, 0.0050), (0.33, 0.0048)]))
    made = [shaft.skin([(-0.392, 0.0), (-0.3, 0.0), (0.1, 0.0), (0.325, 0.0)], 'WoodPale', 8, 'Shaft',
                       caps=(True, False), smooth=60.0),
            shaft.skin([(0.316, -0.0003), (0.316, 0.0014), (0.346, 0.0001), (0.346, 0.0, 0.5)], 'Steel', 8, 'Socket',
                       smooth=50.0)]
    point = [[(half, y, 0.0), (0.0, y, half), (-half, y, 0.0), (0.0, y, -half)]
             for y, half in ((0.338, 0.0042), (0.352, 0.0060), (0.376, 0.0036), (0.40, 0.0))]
    made.append(loft(point, 'Steel', 'Point', sharp=range(4), smooth=25.0))
    for index in range(3):
        angle = math.radians(120.0 * index)
        out = Vector((math.cos(angle), 0.0, math.sin(angle)))
        across = Vector((-math.sin(angle), 0.0, math.cos(angle)))
        vane = []
        for y, height in ((-0.183, 0.0), (-0.20, 0.0058), (-0.24, 0.0105), (-0.29, 0.0138), (-0.335, 0.0155),
                          (-0.356, 0.0152), (-0.364, 0.0105), (-0.367, 0.0)):
            foot = out * (shaft.half_x(y) - 0.0004) + Vector((0.0, y, 0.0))
            vane.append([foot + across * 0.00045, foot + out * (height + 0.0004) + across * height * 0.13,
                         foot - across * 0.00045])
        made.append(loft(vane, 'Paper', 'Feather', smooth=20.0))
    made.append(shaft.band(-0.186, -0.172, 0.0005, 'Paper', 8, 0.0002, 'Binding'))
    made.append(shaft.band(-0.380, -0.366, 0.0005, 'Paper', 8, 0.0002, 'Binding'))
    for sign in (1.0, -1.0):
        prong = []
        for y, radius in ((-0.3915, 0.0041), (-0.3975, 0.0042), (-0.40, 0.0033)):
            reach = math.acos(0.0015 / radius)
            prong.append([(sign * radius * math.cos(reach * part), y, radius * math.sin(reach * part))
                          for part in (-1.0, -0.5, 0.0, 0.5, 1.0)])
        made.append(loft(prong, 'WoodPale', 'Nock', smooth=50.0))
    model = parts.finish(made, 'Arrow')
    parts.deliver(model, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                          ('_head', ((90.0, 12.0), (40.0, 25.0)), ((0.0, 0.29, -0.02), (0.0, 0.41, 0.02)), 1.0),
                          ('_fletching', ((90.0, 12.0), (140.0, 25.0)), ((0.0, -0.41, -0.03), (0.0, -0.16, 0.03)),
                           1.0)])
