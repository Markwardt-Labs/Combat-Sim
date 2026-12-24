# Supports Scripts/MakeAssets.cs and is not run directly. Builds the bladed weapons of weapons.py:
# the European longsword and arming sword, and the katana with its scabbard, the naginata and the
# kunai.
import math
import os
import sys

from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
import weapons_parts as parts
from weapons_parts import Pole, lerp, loft, ramp


def knightly_blade(base, tip, width, thickness, fuller, point=(0.93, 1.7), nicks=(), name='Blade'):
    """A double-edged blade along +Y with its flats toward X: a lens section with a fuller on each
    flat over the first part and a mid rib beyond it, tapering to an acute point. `width` and
    `thickness` are (at the guard, where the point begins) pairs, `point` is (where it begins as a
    part of the length, how full it is), `fuller` is (end as a part of the length, half width at
    the guard, at its end, depth at the guard, at its end) and a nick is (part, edge side, depth)."""
    length = tip - base
    point_at, fullness = point
    fuller_end = fuller[0]

    def outline(part):
        """Returns half the width and half the thickness at a part of the length."""
        if part <= point_at:
            return (lerp(width[0], width[1], part / point_at) / 2.0,
                    lerp(thickness[0], thickness[1], part / point_at) / 2.0)
        run = (part - point_at) / (1.0 - point_at)
        return width[1] / 2.0 * (1.0 - run ** fullness), thickness[1] / 2.0 * (1.0 - 0.5 * run)

    def groove(part):
        """Returns half the width and the depth of the fuller, which runs out in a round end."""
        if part >= fuller_end:
            return 0.0, 0.0
        fade = min((fuller_end - part) * length / 0.03, 1.0)
        return (lerp(fuller[1], fuller[2], part / fuller_end) * math.sqrt(fade),
                lerp(fuller[3], fuller[4], part / fuller_end) * fade)

    stations = {index / 10.0 for index in range(7)}
    stations |= {fuller_end - offset / length for offset in (0.05, 0.03, 0.018, 0.008, 0.002, 0.0)}
    stations |= {0.75, 0.84, point_at}
    stations |= {point_at + (1.0 - point_at) * run for run in (0.22, 0.42, 0.6, 0.76, 0.88, 0.96)}
    dents = {}
    for part, side, depth in nicks:
        stations |= {part - 0.003 / length, part + 0.003 / length}
        dents[part] = (side, depth)
    rings = []
    for part in sorted(stations | set(dents)):
        half_width, half_thick = outline(part)
        fuller_half, fuller_deep = groove(part)
        low = high = half_width
        if part in dents:
            low -= dents[part][1] if dents[part][0] < 0 else 0.0
            high -= dents[part][1] if dents[part][0] > 0 else 0.0
        y = base + length * part
        flat = [(-low, 0.0), (-(low + fuller_half) / 2.0, half_thick * 0.6), (-fuller_half, half_thick),
                (-fuller_half / 2.0, half_thick - fuller_deep * 0.8), (0.0, half_thick - fuller_deep),
                (fuller_half / 2.0, half_thick - fuller_deep * 0.8), (fuller_half, half_thick),
                ((high + fuller_half) / 2.0, half_thick * 0.6), (high, 0.0)]
        rings.append([(x, y, z) for z, x in flat] + [(-x, y, z) for z, x in reversed(flat[1:-1])])
    rings.append([(0.0, tip, 0.0)] * 16)
    return loft(rings, 'BladeSteel', name, sharp=(2, 3, 4, 5, 6, 10, 11, 12, 13, 14), smooth=24.0)


def cross_guard(at, span, stations, mat, bow=0.0, lean=0.0, name='Guard'):
    """A cross guard along Z around the height `at`: an eight-sided forged bar through (part of half
    the span, half thickness, half height) stations, mirrored, bowed toward the blade and leaning a
    little out of true."""
    rings = []
    for part, half_x, half_y in [(-item[0], item[1], item[2]) for item in reversed(stations[1:])] + list(stations):
        y = at + bow * part * part + lean * part
        z = part * span / 2.0
        cut = min(half_x, half_y) * 0.32
        rings.append([(half_x - cut, y + half_y, z), (half_x, y + half_y - cut, z), (half_x, y - half_y + cut, z),
                      (half_x - cut, y - half_y, z), (cut - half_x, y - half_y, z), (-half_x, y - half_y + cut, z),
                      (-half_x, y + half_y - cut, z), (cut - half_x, y + half_y, z)])
    return loft(rings, mat, name, sharp=range(8), smooth=28.0)


def tongue(at, length, half_width, half_thick, mat):
    """The small pointed tongue of a guard that lies over the base of the blade on both flats."""
    rings = []
    for part, wide, thick in ((0.0, 1.0, 1.0), (0.45, 0.72, 0.9), (0.85, 0.3, 0.78), (1.0, 0.0, 0.7)):
        y = at + length * part
        rings.append([(half_thick * thick, y, -half_width * wide), (half_thick * thick, y, half_width * wide),
                      (-half_thick * thick, y, half_width * wide), (-half_thick * thick, y, -half_width * wide)])
    return loft(rings, mat, 'Tongue', sharp=range(4), smooth=20.0)


def peen(at, half, length, mat):
    """The small block at the end of a pommel over which the tang is hammered flat."""
    rings = []
    for part, scale in ((0.0, 1.0), (0.55, 0.92), (0.85, 0.7), (1.0, 0.35)):
        size = half * scale
        y = at - length * part
        rings.append([(size, y, size * 1.15), (-size, y, size * 1.15), (-size, y, -size * 1.15),
                      (size, y, -size * 1.15)])
    return loft(rings, mat, 'Peen', smooth=50.0)


def riser(at, width, lift, base=0.0004):
    """Returns the profile steps of a cord riser under leather, from its upper to its lower side."""
    return [(at + width / 2.0, base), (at + width * 0.3, lift * 0.7), (at + width * 0.1, lift),
            (at - width * 0.1, lift), (at - width * 0.3, lift * 0.7), (at - width / 2.0, base)]


def faceted_pommel(stations, mat, squash=0.92, name='Pommel'):
    """An eight-sided pommel along Y through (height, radius) stations, a little slimmer across X."""
    rings = [[(radius * squash * math.cos(math.radians(22.5 + 45.0 * index)), y,
               radius * math.sin(math.radians(22.5 + 45.0 * index))) for index in range(8)] for y, radius in stations]
    return loft(rings, mat, name, sharp=range(8), smooth=32.0)


def longsword():
    """The two-handed longsword."""
    made = [knightly_blade(0.066, 1.30, (0.050, 0.021), (0.0056, 0.0026), (0.67, 0.0075, 0.0042, 0.0013, 0.0007),
                           nicks=((0.47, -1, 0.0012), (0.58, 1, 0.0009), (0.71, -1, 0.0007)))]
    guard = cross_guard(0.070, 0.24, [(0.0, 0.0105, 0.012), (0.11, 0.0105, 0.012), (0.18, 0.0072, 0.0078),
                                      (0.55, 0.0061, 0.0064), (0.86, 0.0063, 0.0069), (0.95, 0.0076, 0.0096),
                                      (0.988, 0.0074, 0.0094), (1.0, 0.0044, 0.006)], 'SteelOld', bow=0.006,
                        lean=0.0012)
    made.append(kit.roughen(guard, 0.00025, 60.0, 3))
    made.append(tongue(0.079, 0.018, 0.009, 0.0064, 'SteelOld'))
    grip = Pole(ramp([(-0.160, 0.0098), (-0.11, 0.0102), (-0.045, 0.012), (0.02, 0.012), (0.062, 0.011)]),
                ramp([(-0.160, 0.0115), (-0.11, 0.0125), (-0.045, 0.0155), (0.02, 0.0155), (0.062, 0.0145)]),
                power=2.3)
    made.append(grip.skin([(0.0605, 0.0)] + riser(0.0555, 0.009, 0.0017) + [(0.0485, -0.0015)], 'LeatherBlack', 14,
                          'RiserTop', caps=(True, False)))
    made.append(grip.wrap(-0.0395, 0.0505, 0.0046, [(0.0, 0.0003), (0.5, 0.0011)], 'LeatherBlack', 14, 'Cord', 50.0))
    made.append(grip.skin([(-0.0375, -0.0015)] + riser(-0.045, 0.011, 0.0021) + [(-0.10, 0.0004)]
                          + riser(-0.1535, 0.009, 0.0017) + [(-0.1595, 0.0)], 'LeatherBlack', 14, 'GripLow',
                          caps=(False, True)))
    pommel = faceted_pommel([(-0.1580, 0.0100), (-0.1605, 0.0118), (-0.163, 0.0106), (-0.172, 0.0135),
                             (-0.184, 0.0185), (-0.196, 0.0222), (-0.206, 0.0225), (-0.2125, 0.0195),
                             (-0.2165, 0.014), (-0.2185, 0.008)], 'SteelOld')
    made.append(kit.roughen(pommel, 0.00012, 50.0, 5))
    made.append(peen(-0.2180, 0.0042, 0.005, 'SteelOld'))
    sword = parts.finish(made, 'Longsword')
    parts.deliver(sword, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                          ('_hilt', ((90.0, 12.0), (50.0, 26.0)), ((0.0, -0.23, -0.07), (0.0, 0.16, 0.07)), 1.0),
                          ('_tip', ((90.0, 14.0), (20.0, 40.0)), ((0.0, 1.12, -0.04), (0.0, 1.31, 0.04)), 1.0)])


def arming_sword():
    """The one-handed knightly sword."""
    made = [knightly_blade(0.056, 0.90, (0.052, 0.031), (0.0050, 0.0025), (0.66, 0.0095, 0.0055, 0.0012, 0.0006),
                           point=(0.88, 2.0), nicks=((0.52, -1, 0.001), (0.63, -1, 0.0007)))]
    guard = cross_guard(0.060, 0.18, [(0.0, 0.0098, 0.0095), (0.13, 0.0098, 0.0095), (0.2, 0.0068, 0.0066),
                                      (0.9, 0.0054, 0.0054), (0.985, 0.0056, 0.0058), (1.0, 0.0036, 0.0036)],
                        'Steel', lean=-0.0008)
    made.append(kit.roughen(guard, 0.0002, 60.0, 7))
    grip = Pole(ramp([(-0.057, 0.0095), (0.0, 0.0115), (0.052, 0.0105)]),
                ramp([(-0.057, 0.0125), (0.0, 0.0152), (0.052, 0.0142)]), power=2.3)
    made.append(grip.skin([(0.0512, 0.0)] + riser(0.0465, 0.007, 0.0015) + riser(0.016, 0.006, 0.0014)
                          + riser(-0.016, 0.006, 0.0014) + riser(-0.0515, 0.007, 0.0015) + [(-0.0562, 0.0)],
                          'LeatherWorn', 14, 'Grip', caps=(True, True)))
    made.append(kit.lathe([(0.0, -0.0165), (0.0085, -0.0165), (0.0105, -0.0145), (0.0118, -0.012), (0.019, -0.0108),
                           (0.0225, -0.009), (0.0245, -0.006), (0.0245, 0.006), (0.0225, 0.009), (0.019, 0.0108),
                           (0.0118, 0.012), (0.0105, 0.0145), (0.0085, 0.0165), (0.0, 0.0165)], 24, 'Steel',
                          at=(0.0, -0.0805, 0.0), rot=(0.0, 90.0, 0.0), name='Pommel'))
    made.append(peen(-0.1045, 0.004, 0.0055, 'Steel'))
    sword = parts.finish(made, 'ArmingSword')
    parts.deliver(sword, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                          ('_hilt', ((90.0, 12.0), (50.0, 26.0)), ((0.0, -0.12, -0.06), (0.0, 0.14, 0.06)), 1.0),
                          ('_tip', ((90.0, 14.0), (20.0, 40.0)), ((0.0, 0.74, -0.04), (0.0, 0.91, 0.04)), 1.0)])


class Spine:
    """The back line of a curved blade in the YZ plane: it leaves `start` along +Y and its direction
    has turned toward +Z by turn(distance) radians at a distance along it."""

    def __init__(self, start, turn, length, steps=800):
        """Walks the line in short steps from its start and keeps the points."""
        self.turn = turn
        self.gap = length / steps
        point = Vector(start)
        self.points = [point.copy()]
        for index in range(steps):
            angle = turn((index + 0.5) * self.gap)
            point = point + Vector((0.0, math.cos(angle), math.sin(angle))) * self.gap
            self.points.append(point.copy())

    def at(self, distance):
        """Returns the point at a distance, the direction of the line there and the one to its back."""
        place = min(max(distance / self.gap, 0.0), len(self.points) - 1.001)
        point = self.points[int(place)].lerp(self.points[int(place) + 1], place - int(place))
        angle = self.turn(distance)
        return (point, Vector((0.0, math.cos(angle), math.sin(angle))),
                Vector((0.0, -math.sin(angle), math.cos(angle))))

    def reach(self, y):
        """Returns the distance at which the line gets to a height along Y."""
        for index in range(1, len(self.points)):
            before, point = self.points[index - 1], self.points[index]
            if point.y >= y:
                return (index - 1 + (y - before.y) / (point.y - before.y)) * self.gap
        return self.gap * (len(self.points) - 1)


def backed_blade(spine, length, width, ridge, thick, tip, back=None, groove=None, crease=True, name='Blade'):
    """A curved single-edged blade along a spine, its flats toward X and its edge toward -Z, with a
    ridge line on both flats, a roofed back and a tip whose edge sweeps up to the back. width,
    ridge (how far the ridge line lies below the back), thick and back (the thickness of the back
    as a part of the ridge thickness) are functions of the distance. `tip` is (length, fullness of
    the edge curve, part of the tip at which the ridge line meets the back). `groove` is (start,
    end, part of the way from the back to the ridge, half width, depth) of a short groove. The
    base is left open, it belongs inside a guard."""
    tip_length, fullness, ridge_end = tip
    body = length - tip_length
    back = back or (lambda distance: 0.86)

    def outline(distance, fade=1.0, run=0.0):
        """Returns the (offset from the back line, half thickness) points of one side, edge first."""
        at = min(distance, body)
        half = thick(at) / 2.0 * fade
        peak = thick(at) * 0.17 * fade
        corner = Vector((-peak, half * back(at)))
        ridge_point = Vector((-ridge(at), half))
        if run > 0.0:
            ridge_point = ridge_point.lerp(corner, min(run / ridge_end, 1.0) ** 1.3)
        side = [Vector((-width(at) * (1.0 - run ** fullness), 0.0)), ridge_point]
        if groove is not None:
            start, end, where, groove_half, deep = groove
            middle = corner.lerp(ridge_point, where)
            if start < distance < end and run == 0.0:
                fade_in = min((distance - start) / 0.02, (end - distance) / 0.02, 1.0)
                spread = groove_half * math.sqrt(fade_in) / max((ridge_point - corner).length, 1e-6)
                side += [corner.lerp(ridge_point, where + spread), middle - Vector((0.0, deep * fade_in)),
                         corner.lerp(ridge_point, where - spread)]
            else:
                side += [middle, middle, middle]
        return side + [corner]

    distances = [body * index / max(int(body / 0.036), 6) for index in range(max(int(body / 0.036), 6) + 1)]
    if groove is not None:
        distances = sorted(set(distances) | {groove[0] + 0.004, groove[0] + 0.012, groove[0] + 0.02,
                                             groove[1] - 0.02, groove[1] - 0.012, groove[1] - 0.004})
    runs = (0.14, 0.28, 0.42, 0.56, 0.7, 0.8, 0.88, 0.95, 1.0)
    rings = []
    for distance, run in [(distance, 0.0) for distance in distances] + [(body + tip_length * run, run) for run in runs]:
        point, _, up = spine.at(distance)
        side = outline(distance, 1.0 - 0.55 * run - 0.45 * run ** 3, run)
        ring = [(half, offset) for offset, half in side] + [(0.0, 0.0)] \
            + [(-half, offset) for offset, half in reversed(side[1:])]
        rings.append([point + Vector((across, 0.0, 0.0)) + up * offset for across, offset in ring])
    count = len(rings[0])
    soft = (3, count - 3) if groove is not None else ()
    return loft(rings, 'BladeSteel', name, caps=(False, False),
                sharp=[index for index in range(count) if index not in soft],
                creases=[len(distances) - 1] if crease else (), smooth=30.0)


def blade_collar(spine, start, end, width, ridge, thick, mat='Brass'):
    """The wedge-shaped collar at the base of a Japanese blade (habaki)."""
    rings = []
    for distance, gap in ((start, 0.0016), (end - 0.003, 0.0016), (end, -0.0002)):
        point, _, up = spine.at(distance)
        half = thick(distance) / 2.0
        side = [(-width(distance) - 0.0006 - gap * 0.6, 0.001 + gap * 0.6), (-ridge(distance), half + gap),
                (-0.0006, half * 0.86 + gap)]
        ring = [(across, offset) for offset, across in side] + [(0.0, gap)] \
            + [(-across, offset) for offset, across in reversed(side)]
        rings.append([point + Vector((across, 0.0, 0.0)) + up * offset for across, offset in ring])
    return loft(rings, mat, 'Habaki', sharp=range(7), smooth=30.0)


def sword_guard(at, half_x, half_z, thick, mat, notch=0.07, segments=40, name='Tsuba'):
    """A Japanese sword guard (tsuba) in the XZ plane around a height: a four-lobed iron plate with a
    raised, rounded rim."""
    rings = []
    half = thick / 2.0
    for scale, offset in ((0.34, half), (0.82, half - 0.0004), (0.87, half + 0.0007), (0.95, half + 0.0007),
                          (1.0, 0.0), (0.95, -half - 0.0007), (0.87, -half - 0.0007), (0.82, 0.0004 - half),
                          (0.34, -half)):
        ring = []
        for index in range(segments):
            angle = 2.0 * math.pi * index / segments
            lobe = 1.0 - notch * max(0.0, math.cos(4.0 * (angle - math.pi / 4.0))) ** 3
            ring.append((half_x * scale * lobe * math.cos(angle), at + offset, half_z * scale * lobe * math.sin(angle)))
        rings.append(ring)
    return loft(rings, mat, name, smooth=50.0)


def braid_band(core, top, width, half_turns, mirrored, mat, thick=0.0015):
    """One of the two bands of the braid around a Japanese hilt. It runs around the core and steps
    one band width down it on every flat, where it is pinched and crosses the other band, over it
    and under it by turns, which leaves the diamond openings between the crossings. Its edges stay
    on the core where it rises over the other band, so that nothing shows under it."""
    face = math.radians(52.0)

    def centre(turn, sweep):
        """Returns the point of the core under the middle of the band and the direction out of it."""
        angle = -math.pi / 2.0 + turn * math.pi + sweep
        step = min(max((sweep - (math.pi / 2.0 - face)) / (2.0 * face), 0.0), 1.0)
        y = top - width / 2.0 - width * (turn + step)
        angle = -angle if mirrored else angle
        return core.point(y, angle), core.normal(y, angle)

    samples = [(-1, math.radians(140.0))]
    samples += [(turn, math.radians(sweep)) for turn in range(half_turns)
                for sweep in (0.0, 35.0, 62.0, 78.0, 90.0, 102.0, 118.0, 145.0)]
    samples += [(half_turns, 0.0), (half_turns, math.radians(40.0))]
    rings = []
    for index, (turn, sweep) in enumerate(samples):
        point, out = centre(turn, sweep)
        forward = (centre(turn, sweep + 0.02)[0] - centre(turn, sweep - 0.02)[0]).normalized()
        side = forward.cross(out).normalized()
        near = abs(sweep - math.pi / 2.0)
        pinch = max(1.0 - (near / math.radians(30.0)) ** 2, 0.0) ** 2
        over = (turn % 2 == 0) != mirrored
        lifted = thick * max(1.0 - (near / math.radians(42.0)) ** 2, 0.0) ** 2 if over else 0.0
        hidden = index in (0, len(samples) - 1)
        base = -thick * 1.5 if hidden else -0.0004
        half = width * 1.03 * (1.0 - 0.42 * pinch) / 2.0
        top_lift = (base + 0.0004 if hidden else lifted) + thick * (1.0 + 0.25 * pinch)
        rings.append([point + side * -half + out * base, point + side * (0.0013 - half) + out * top_lift,
                      point + side * (half - 0.0013) + out * top_lift, point + side * half + out * base])
    return loft(rings, mat, 'Braid', closed=False, smooth=45.0, recalc=False)


KATANA_TURN = 4.65


def katana_measures():
    """Returns the width, ridge offset and thickness of the katana blade as functions of the distance."""
    return (ramp([(0.0, 0.0315), (0.83, 0.0225)]), ramp([(0.0, 0.0108), (0.83, 0.0078)]),
            ramp([(0.0, 0.0070), (0.83, 0.0052)]))


def katana():
    """The katana: curved blade with ridge line and angular tip, collar, guard and braided hilt."""
    spine = Spine((0.0, 0.060, 0.0158), lambda distance: distance / KATANA_TURN, 0.95)
    length = spine.reach(0.92)
    width, ridge, thick = katana_measures()
    made = [backed_blade(spine, length, width, ridge, thick, (0.038, 1.6, 0.8)),
            blade_collar(spine, 0.0035, 0.0285, width, ridge, thick),
            sword_guard(0.060, 0.0355, 0.0375, 0.005, 'IronDark')]
    core = Pole(ramp([(-0.186, 0.0093), (-0.07, 0.0088), (0.045, 0.0097)]),
                ramp([(-0.186, 0.0162), (-0.07, 0.0152), (0.045, 0.0167)]), power=2.6)
    made.append(core.skin([(0.045, 0.0), (-0.012, 0.0), (-0.07, 0.0), (-0.128, 0.0), (-0.186, 0.0)], 'Bone', 16,
                          'Core', smooth=60.0))
    for start in (0.0564, 0.0624):
        made.append(core.skin([(start, -0.003), (start, 0.0048), (start + 0.0012, 0.0048), (start + 0.0012, -0.003),
                               (start, -0.003)], 'Brass', 20, 'Seppa'))
    made.append(core.skin([(0.0445, -0.0005), (0.0445, 0.0023), (0.0452, 0.0028), (0.0558, 0.0028), (0.0565, 0.0023),
                           (0.0565, -0.0005)], 'Brass', 20, 'Fuchi', smooth=50.0))
    made.append(core.skin([(-0.1855, -0.0005), (-0.1855, 0.0024), (-0.1862, 0.0028), (-0.195, 0.0028),
                           (-0.1985, 0.0022, 0.93), (-0.2005, 0.0012, 0.78), (-0.2012, 0.0, 0.5)], 'Brass', 20,
                          'Kashira', caps=(False, True), smooth=50.0))
    band = (0.0445 + 0.1855) / 28.0
    for mirrored in (False, True):
        made.append(braid_band(core, 0.0445, band, 27, mirrored, 'ClothBlack'))
    top = 0.0445 - band / 2.0
    for face, turns in ((math.pi, (4, 6, 8)), (0.0, (17, 19, 21))):
        for index, turn in enumerate(turns):
            y = top - band * (turn + 0.5)
            size = (0.0034, 0.0036, 0.0085 if index == 1 else 0.0062)
            made.append(parts.ball(size, core.point(y, face, -0.0012) + Vector((0.0, 0.0, 0.002 * (index - 1))),
                                   'Brass', 8, 4, 'Menuki'))
    made.append(parts.rivet(core.point(top - band * 2.5, math.pi), core.normal(0.0, math.pi), 0.0028, 'Bone', 0.0009))
    for side in (0.0, math.pi):
        made.append(parts.ball((0.0026, 0.0045, 0.006), core.point(-0.190, side, 0.0028), 'ClothBlack', 8, 4,
                               'Knot'))
    sword = parts.finish(made, 'Katana')
    parts.deliver(sword, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                          ('_hilt', ((90.0, 12.0), (50.0, 26.0)), ((0.0, -0.21, -0.05), (0.0, 0.12, 0.05)), 1.0),
                          ('_guard', ((120.0, 20.0), (300.0, 15.0)), ((0.0, 0.0, -0.04), (0.0, 0.12, 0.04)), 1.0),
                          ('_tip', ((90.0, 8.0), (60.0, 35.0)), ((0.0, 0.84, 0.05), (0.0, 0.93, 0.11)), 1.0)])


class Sheath:
    """The body of the katana scabbard: an oval that follows the curve of the blade from its mouth at
    the origin toward -Y, bending toward +Z, and the narrowing of the blade toward its back.
    Distances run along it, angles from +X toward +Z."""

    def __init__(self, length):
        """Sets the back line and the half sizes of a scabbard of a length."""
        self.length = length
        self.spine = Spine((0.0, 0.0, 0.0), lambda distance: distance / KATANA_TURN, length + 0.05)
        self.half_x = ramp([(0.0, 0.0120), (length, 0.0090)])
        self.half_z = ramp([(0.0, 0.0205), (length, 0.0155)])

    def point(self, distance, angle, lift=0.0, scale=1.0):
        """Returns the point of the surface at a distance and an angle, pushed out by lift."""
        centre, _, up = self.spine.at(distance)
        centre = centre + up * 0.005 * distance / self.length
        centre.y, up.y = -centre.y, -up.y
        return centre + Vector((1.0, 0.0, 0.0)) * (self.half_x(distance) * scale + lift) * math.cos(angle) \
            + up * (self.half_z(distance) * scale + lift) * math.sin(angle)

    def skin(self, profile, mat, segments=14, name='Sheath', caps=(False, False), smooth=45.0, lean=0.0):
        """Lofts the oval through (distance, lift) or (distance, lift, scale) steps. With lean, a ring
        is tilted so that it runs askew around the body, as a wound cord does."""
        rings = []
        for step in profile:
            ring = []
            for index in range(segments):
                angle = parts.SEAM + 2.0 * math.pi * index / segments
                ring.append(self.point(step[0] + lean * math.sin(angle + 0.6), angle, step[1],
                                       step[2] if len(step) > 2 else 1.0))
            rings.append(ring)
        return loft(rings, mat, name, caps=caps, smooth=smooth)


def saya():
    """The scabbard of the katana, with its cord wound and knotted below the cord knob."""
    sheath = Sheath(0.885)
    made = [sheath.skin([(0.0135 + 0.8445 * index / 17.0, 0.0) for index in range(18)], 'LacquerBlack', name='Body'),
            sheath.skin([(0.004, 0.0, 0.7), (0.012, 0.0, 0.7)], 'LacquerBlack', name='Mouth', caps=(True, True)),
            sheath.skin([(0.0045, 0.0, 0.7), (0.0, 0.0, 0.7), (0.0, 0.0012), (0.0008, 0.0018), (0.0128, 0.0018),
                         (0.0140, 0.0008), (0.0140, -0.0005)], 'Brass', name='Throat'),
            sheath.skin([(0.857, -0.0005), (0.857, 0.0011), (0.858, 0.0016), (0.872, 0.0016), (0.880, 0.0008, 0.9),
                         (0.8845, 0.0, 0.66), (0.886, 0.0, 0.3)], 'Brass', name='Chape', caps=(False, True)),
            sheath.skin([(0.31, -0.0004), (0.3105, 0.0009), (0.3155, 0.0009), (0.316, -0.0004)], 'Brass',
                        name='Ring')]
    arch = [sheath.point(distance, 0.0, lift) for distance, lift in
            ((0.050, -0.002), (0.053, 0.0045), (0.059, 0.0085), (0.067, 0.0085), (0.073, 0.0045), (0.076, -0.002))]
    made.append(parts.tube(parts.spline(arch, 3), 0.0034, 'LacquerBlack', 8, 'Knob', up=(0.0, 0.0, 1.0), squash=1.9,
                           ends=('open', 'open')))
    cord = [sheath.point(0.0635, angle, lift) for angle, lift in
            ((-1.15, -0.0035), (-0.9, 0.0012), (-0.45, 0.0016), (0.0, 0.0022), (0.45, 0.0016), (0.9, 0.0012),
             (1.15, -0.0035))]
    made.append(parts.tube(parts.spline(cord, 3), 0.0026, 'ClothRed', 6, 'Loop', up=(0.0, 1.0, 0.0), squash=1.6,
                           ends=('open', 'open')))
    for index, (distance, lean) in enumerate(((0.084, 0.002), (0.0895, -0.0012), (0.0952, 0.0016), (0.1006, 0.0006),
                                              (0.1062, -0.0018))):
        lift = 0.0019 + 0.0006 * (index % 2)
        made.append(sheath.skin([(distance - 0.0029, -0.0004), (distance - 0.0018, lift), (distance + 0.0018, lift),
                                 (distance + 0.0029, -0.0004)], 'ClothRed', 12, 'Winding',
                                lean=lean + 0.0008 * index))
    knot = sheath.point(0.094, 0.0, 0.0028)
    made.append(kit.roughen(parts.ball((0.0042, 0.0105, 0.0085), knot, 'ClothRed', 8, 5, 'Knot'), 0.0006, 180.0, 4))
    for sign, reach in ((1.0, 0.052), (-1.0, 0.044)):
        tail = [sheath.point(0.094 + offset, sign * swing, 0.0022) for offset, swing in
                ((0.004, 0.1), (0.018, 0.34), (reach * 0.7, 0.5), (reach, 0.42))]
        made.append(parts.tube(parts.spline(tail, 3), 0.0024, 'ClothRed', 6, 'Tail', up=(1.0, 0.0, 0.0), squash=0.7,
                               ends=('open', 'flat')))
        made.append(parts.ball((0.0032, 0.0048, 0.0036), tail[-1], 'ClothRed', 6, 4, 'TailKnot'))
    scabbard = parts.finish(made, 'Saya')
    parts.deliver(scabbard, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                             ('_mouth', ((70.0, 20.0), (155.0, 20.0)), ((-0.02, -0.14, -0.03), (0.02, 0.01, 0.03)),
                              1.0),
                             ('_end', ((90.0, 10.0), (130.0, 25.0)), ((-0.02, -0.89, 0.03), (0.02, -0.76, 0.11)), 1.0)])


def naginata():
    """The naginata: a broad curved blade with a short groove on a lacquered oval shaft."""
    spine = Spine((0.0, 1.232, 0.0150), lambda distance: 0.42 * (distance / 0.52) ** 2.2, 0.60)
    length = spine.reach(1.75)
    body = length - 0.13
    width = ramp([(0.0, 0.029), (0.2, 0.032), (body, 0.038)])
    ridge = ramp([(0.0, 0.0125), (body, 0.0165)])
    thick = ramp([(0.0, 0.0078), (body, 0.0058)])
    made = [backed_blade(spine, length, width, ridge, thick, (0.13, 1.9, 0.9),
                         back=ramp([(0.0, 0.88), (0.17, 0.88), (0.215, 0.45), (body, 0.40)]),
                         groove=(0.018, 0.165, 0.5, 0.0028, 0.0011), crease=False),
            blade_collar(spine, 0.0035, 0.026, width, ridge, thick),
            sword_guard(1.2315, 0.026, 0.0295, 0.004, 'IronDark', notch=0.0, segments=28)]
    shaft = Pole(0.0125, 0.0158, bend=lambda y: (0.0015 * math.sin((y + 0.65) / 1.88 * math.pi), 0.0), power=2.2)
    made.append(shaft.skin([(-0.548, 0.0), (-0.2, 0.0), (0.15, 0.0), (0.5, 0.0), (0.805, 0.0)], 'LacquerBlack', 14,
                           'Shaft', smooth=60.0))
    made.append(shaft.skin([(0.80, 0.0002), (0.94, 0.0002), (1.08, 0.0002), (1.205, 0.0002)], 'LacquerRed', 14,
                           'Upper', smooth=60.0))
    for start, end, lift in ((0.792, 0.816, 0.0016), (0.896, 0.905, 0.0013), (0.996, 1.005, 0.0013),
                             (1.096, 1.105, 0.0013), (1.196, 1.2285, 0.0018)):
        made.append(shaft.band(start, end, lift, 'Brass', 14, 0.0008))
    for start in (1.2284, 1.2334):
        made.append(shaft.skin([(start, -0.003), (start, 0.0052), (start + 0.0012, 0.0052), (start + 0.0012, -0.003),
                                (start, -0.003)], 'Brass', 16, 'Seppa'))
    for angle in (0.0, math.pi):
        made.append(shaft.stud(1.152, angle, 0.0032, 'Brass', 0.0012))
    made.append(shaft.skin([(-0.546, -0.0005), (-0.546, 0.0018), (-0.549, 0.003), (-0.555, 0.003), (-0.558, 0.0018),
                            (-0.592, 0.0015), (-0.596, 0.0026), (-0.601, 0.0026), (-0.605, 0.0015),
                            (-0.622, 0.0012, 0.94), (-0.637, 0.0008, 0.74), (-0.646, 0.0, 0.48),
                            (-0.65, 0.0, 0.2)], 'IronDark', 14, 'Butt', caps=(False, True), smooth=35.0))
    polearm = parts.finish(made, 'Naginata')
    parts.deliver(polearm, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.7),
                            ('_blade', ((90.0, 8.0), (50.0, 28.0)), ((0.0, 1.14, -0.04), (0.0, 1.76, 0.10)), 0.8),
                            ('_collar', ((90.0, 12.0), (310.0, 25.0)), ((0.0, 1.16, -0.04), (0.0, 1.32, 0.04)), 1.0),
                            ('_butt', ((90.0, 12.0), (60.0, 25.0)), ((0.0, -0.66, -0.04), (0.0, -0.48, 0.04)), 1.0)])


def kunai():
    """The kunai: a forged leaf blade on a cord-wrapped bar with a ring pommel."""
    rings = [[(0.0, y, -half_width), (half_thick, y, 0.0), (0.0, y, half_width), (-half_thick, y, 0.0)]
             for y, half_width, half_thick in ((0.004, 0.0046, 0.0044), (0.016, 0.0052, 0.0038),
                                               (0.029, 0.0142, 0.0034), (0.046, 0.0190, 0.0031),
                                               (0.074, 0.0158, 0.0026), (0.104, 0.0094, 0.0020),
                                               (0.127, 0.0038, 0.0012), (0.14, 0.0, 0.0))]
    made = [loft(rings, 'IronDark', 'Blade', sharp=range(4), smooth=25.0)]
    bar = Pole(0.0045)
    made.append(bar.skin([(-0.108, 0.0), (0.006, 0.0)], 'IronDark', 8, 'Bar', caps=(True, True)))
    made.append(bar.wrap(-0.092, 0.006, 0.0048, [(0.0, 0.0004), (0.5, 0.0013)], 'ClothBlack', 6, 'Cord', 60.0))
    circle = [(0.0147 + 0.0033 * math.cos(2.0 * math.pi * index / 6.0), 0.0033 * math.sin(2.0 * math.pi * index / 6.0))
              for index in range(7)]
    made.append(kit.lathe(circle, 16, 'IronDark', at=(0.0, -0.122, 0.0), rot=(0.0, 90.0, 0.0), name='Ring',
                          smooth=70.0, cap=False))
    knife = parts.finish(made, 'Kunai')
    parts.deliver(knife, [('', ((90.0, 10.0), (42.0, 24.0)), None, 0.75),
                          ('_ring', ((90.0, 12.0), (50.0, 25.0)), ((0.0, -0.142, -0.022), (0.0, -0.02, 0.022)), 1.0),
                          ('_blade', ((90.0, 12.0), (20.0, 50.0)), ((0.0, 0.0, -0.022), (0.0, 0.142, 0.022)), 1.0)])
