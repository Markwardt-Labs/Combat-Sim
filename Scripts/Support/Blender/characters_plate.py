"""Supports characters.py and is not run directly. Armor: plates shaped over the outlines of the body, rows of
lames, straps with buckles, rivets, and the helmets.
"""
import math

from mathutils import Matrix, Vector

import kit
from characters_body import FRONT, UP, bump, clamp, ease, mix
from characters_shapes import band, block, buckle, cord, facing, laces as lacing, sheet, studs


def edged(count, margin=0.04):
    """The places from 0 to 1 for count parts, with one more close to each end for a lip."""
    inner = [margin + (1.0 - 2.0 * margin) * index / (count - 2) for index in range(count - 1)]
    return [0.0] + inner + [1.0]


def lip(value, width=0.05):
    """How close a place between 0 and 1 is to either end: 1 at the end and 0 further in than width."""
    return max(ease(width, 0.0, value), ease(1.0 - width, 1.0, value))


def keel(angle, width):
    """A sharp ridge at angle 0 that is gone at a distance of width."""
    return max(0.0, 1.0 - abs(angle) / width) ** 1.6


def shell(field, name, material, span, lift, columns=12, rows=6, rim=0.0025, smooth=35.0, **more):
    """A plate over an outline: span(u, v) gives the place along it and the angle, lift(u, v) how far the plate
    stands off there."""
    middle = field.middle(span(0.5, 0.5)[0])
    return sheet(lambda u, v: field.at(*span(u, v), lift(u, v)), columns, rows, material, name, rim=rim, inside=middle,
                 smooth=smooth, **more)


def dots(field, places, pad):
    """Points on an outline with the directions that leave it, for studs. A place is (along, angle)."""
    return [(field.at(along, angle, pad), field.normal(along, angle)) for along, angle in places]


def strap(field, along, start, end, pad, width, material, name='Strap', thick=0.003, count=12, clasp=None, metal='Brass'):
    """A strap around an outline from one angle to another. The place along may be a function of the angle. With
    a clasp (a part of the way from 0 to 1), it gets a buckle there."""
    place = along if callable(along) else (lambda angle: along)
    angles = [mix(start, end, index / count) for index in range(count + 1)]
    points = [field.at(place(angle), angle, pad) for angle in angles]
    normals = [field.normal(place(angle), angle) for angle in angles]
    made = [band(points, normals, width, thick, material, name, closed=abs(end - start) >= 359.9, bevel=thick * 0.35)]
    if clasp is not None:
        angle = mix(start, end, clasp)
        tangent = field.at(place(angle + 3.0), angle + 3.0, pad) - field.at(place(angle - 3.0), angle - 3.0, pad)
        made.append(buckle(field.at(place(angle), angle, pad + thick * 0.4), field.normal(place(angle), angle), tangent, metal,
                           name + 'Buckle', wide=width * 0.9, high=width * 1.25))
    return kit.join(made, name) if len(made) > 1 else made[0]


def lames(field, name, material, count, first, last, start, end, pad, step=0.004, flare=0.0, overlap=0.012, columns=12,
          rim=0.0025, both=False, shape=None, rise=0.0, up=False, closed=False, rivets=None, laces=None):
    """A row of plates that overlap along an outline, from the place first to the place last and between two
    angles (numbers, or functions of how far along the row a plate is). Each lies over the next one, or under
    it when they overlap upward, and every one stands off a little more by the flare. shape(u, v, part) moves
    the points of a plate along the outline. Rivets are a material, a size and the places across a plate (u
    from 0 to 1) where each plate gets one. Laces are a material with holes, a width and the places across a
    plate where a pair of cords runs down it. Returns the plates with how far along the row each one is."""
    made = []
    size = (last - first) / count
    for index in range(count):
        part = index / max(1, count - 1)
        low = first + size * index - (math.copysign(overlap, size) if index > 0 else 0.0)
        high = first + size * (index + 1)
        a = start(part) if callable(start) else start
        b = end(part) if callable(end) else end

        def span(u, v, low=low, high=high, a=a, b=b, part=part):
            """The place of a point of the plate."""
            return mix(low, high, v) + (shape(u, v, part) if shape is not None else 0.0), mix(a, b, u)

        def lift(u, v, base=pad + flare * index):
            """A plate tilts from under its neighbor on one side to over the one on the other."""
            return base + step * ((1.0 - v) if up else v) + rise * math.sin(math.pi * u)

        plate = shell(field, '%s%d' % (name, index), material, span, lift, columns, [0.0, 0.15, 0.5, 0.85, 1.0], rim,
                      both=both, closed=closed)
        extras = []
        if rivets is not None:
            metal, radius, places = rivets
            row = 0.3 if up else 0.7
            heads = [(field.at(*span(u, row), lift(u, row) + 0.0003), field.normal(*span(u, row))) for u in places]
            extras.append(studs(heads, radius, metal, name + 'Rivets'))
        if laces is not None:
            cords, wide, places = laces
            extras.append(lacing(lambda u, v, span=span, lift=lift: field.at(*span(u, v), lift(u, v)), places, wide, cords, name + 'Laces',
                                 inside=field.middle(span(0.5, 0.5)[0])))
        if extras:
            plate = kit.join([plate] + extras, '%s%d' % (name, index))
        made.append((plate, part))
    return made


class Dome:
    """The measures of a helmet around a head: an oval wall up to the height where the head is widest, and a
    dome above it."""

    def __init__(self, body, wide=0.021, deep=0.023, top=0.02):
        """Measures the head and adds the room the helmet leaves at its sides, in front and behind, and on top."""
        low, high = body.head_box()
        self.eye = body.eye_height()
        self.middle = (low.y + high.y) / 2.0
        self.wide = (high.x - low.x) / 2.0 + wide
        self.deep = (high.y - low.y) / 2.0 + deep
        self.top = high.z + top
        self.chin = low.z
        self.crown = self.eye + 0.028
        self.brow = self.eye + 0.02

    def wall(self, turn, height, extra=0.0, up=0.0):
        """A point of the wall of the helmet at an angle from the front and at a height, pushed outward and upward."""
        if height >= self.crown:
            scale = math.sqrt(max(0.0, 1.0 - clamp((height - self.crown) / (self.top - self.crown)) ** 2))
        else:
            scale = 1.0 - 0.11 * ((self.crown - height) / (self.crown - self.chin)) ** 2
        angle = math.radians(turn)
        flat = Vector((math.sin(angle) * self.wide, -math.cos(angle) * self.deep, 0.0))
        return Vector((0.0, self.middle, height + up)) + flat * scale + flat.normalized() * extra

    def out(self, turn):
        """The direction that leaves the wall at an angle from the front."""
        angle = math.radians(turn)
        return Vector((math.sin(angle) * self.deep, -math.cos(angle) * self.wide, 0.0)).normalized()


def close_helm(body, steel, worn, trim='Brass'):
    """A closed helm, which follows the head as a whole: a skull with a comb and a tail over the nape, a pointed
    visor with a sight and breaths, and a bevor under the chin."""
    dome = Dome(body)
    eye, middle, wide, deep, top, chin, crown, brow = dome.eye, dome.middle, dome.wide, dome.deep, dome.top, dome.chin, dome.crown, dome.brow
    wall = dome.wall

    def foot(side):
        """How far down the skull reaches: to the brow in front and to the nape behind."""
        return mix(brow, chin + 0.006 - 0.014 * ease(100.0, 150.0, side), ease(58.0, 96.0, side))

    def skull(u, v):
        """The skull: a wall up to its widest height and a dome above it."""
        turn = u * 360.0
        side = abs((turn + 180.0) % 360.0 - 180.0)
        lean = 0.0 if v < 0.4 else (v - 0.4) / 0.6 * math.pi / 2.0
        height = mix(foot(side), crown, v / 0.4) if v < 0.4 else crown + (top - crown) * math.sin(lean)
        tail = 0.022 * ease(105.0, 150.0, side) * ease(crown - 0.05, chin - 0.01, height) ** 1.5
        comb = 0.007 * max(keel(side, 7.0), keel(180.0 - side, 7.0)) * ease(brow - 0.01, brow + 0.03, height)
        return wall(turn, height, tail + comb * math.cos(lean) + 0.002 * ease(0.08, 0.0, v), comb * math.sin(lean))

    def visor(u, v):
        """The visor: it comes to a point in front of the nose."""
        turn = mix(-86.0, 86.0, u)
        height = mix(chin + 0.026, eye - 0.006, v)
        prow = 0.036 * max(0.0, 1.0 - abs(turn) / 86.0) ** 1.3 * bump(height, eye - 0.052, 0.085)
        return wall(turn, height, 0.007 + prow + 0.0045 * keel(turn, 8.0) + 0.002 * lip(v, 0.1))

    def band_over(u, v):
        """The band over the sight."""
        return wall(mix(-88.0, 88.0, u), mix(eye + 0.006, brow + 0.014, v), 0.0065 + 0.002 * lip(v, 0.25))

    def bevor(u, v):
        """The bevor: around the chin and the throat."""
        turn = mix(-104.0, 104.0, u)
        height = mix(chin - 0.045, chin + 0.04 + 0.03 * ease(50.0, 100.0, abs(turn)), v)
        swell = 0.011 * max(0.0, math.cos(math.radians(turn))) ** 2 * bump(height, chin, 0.07)
        return wall(turn, height, 0.004 + swell + 0.004 * ease(0.15, 0.0, v) + 0.003 * keel(turn, 8.0))

    inside = (0.0, middle, crown)
    parts = [sheet(skull, 48, [0.0, 0.04, 0.14, 0.27, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1.0], steel, 'HelmSkull', closed=True, rim=0.003, inside=inside, smooth=35.0),
             sheet(visor, 22, edged(9, 0.06), steel, 'HelmVisor', rim=0.003, inside=inside, smooth=35.0),
             sheet(band_over, 22, [0.0, 0.2, 0.8, 1.0], worn, 'HelmBrow', rim=0.003, inside=inside, smooth=35.0),
             sheet(bevor, 26, edged(7, 0.08), worn, 'HelmBevor', rim=0.003, inside=inside, smooth=35.0),
             kit.sphere(1.0, at=(0.0, middle, (crown + chin) / 2.0 + 0.02), mat='Ink', segments=14, rings=8,
                        scale=(wide - 0.011, deep - 0.011, (top - chin) / 2.0 - 0.01), name='HelmDark')]
    pivots, slots = [], []
    for sign in (-1.0, 1.0):
        at = wall(sign * 87.0, eye + 0.002, 0.0085)
        pivots.append((at, Vector((sign, 0.0, 0.0))))
        for row in range(2):
            for column in range(5):
                turn = sign * (20.0 + column * 10.0)
                u, v = (turn + 86.0) / 172.0, 0.44 - row * 0.2
                at = visor(u, v)
                out = (visor(u + 0.02, v) - visor(u - 0.02, v)).cross(visor(u, v + 0.05) - visor(u, v - 0.05)).normalized()
                slots.append(block((0.0032, 0.0012, 0.015), facing(at + out * 0.0002, out), 'Ink', 'HelmBreath'))
    parts.append(studs(pivots, 0.014, trim, 'HelmPivots', sides=10, tall=0.5))
    parts.extend(slots)
    heart = Vector(inside) - UP * 0.02
    ridge = [skull(0.0, v) for v in (0.44, 0.52, 0.62, 0.74, 0.87)] + [skull(0.5, v) for v in (1.0, 0.87, 0.74, 0.62, 0.5, 0.38, 0.26, 0.14)]
    parts.append(band(ridge, [(point - heart).normalized() for point in ridge], 0.013, 0.003, worn, 'HelmComb', bevel=0.001))
    seam = [(skull(turn / 360.0, 0.075) + dome.out(turn) * 0.0004, dome.out(turn)) for turn in range(102, 259, 13)]
    seam += [(band_over(part, 0.5) + dome.out(mix(-88.0, 88.0, part)) * 0.0004, dome.out(mix(-88.0, 88.0, part))) for part in (0.06, 0.24, 0.76, 0.94)]
    parts.append(studs(seam, 0.0036, trim, 'HelmRivets'))
    socket = skull(0.5, 0.2)
    parts.append(kit.lathe([(0.0, 0.0), (0.0075, 0.0), (0.0085, 0.03), (0.0105, 0.034), (0.0105, 0.04), (0.006, 0.04), (0.006, 0.01), (0.0, 0.01)], 8, trim,
                           name='HelmSocket', matrix=Matrix.Translation(socket + Vector((0.0, 0.007, -0.012)))))
    return body.rigid(kit.join(parts, 'Helm'), {'head': 1.0})


def kabuto(body, plates, iron, cords, trim, tie):
    """A helmet of the eastern kind with its mask. The helmet follows the head as a whole: a ribbed bowl with a
    peak, a neck guard of laced lames with turned-back wings and a crest of two horns. The half mask is cut
    from the face, and a throat guard of lames hangs from it."""
    dome = Dome(body, wide=0.017, deep=0.019, top=0.03)
    rim = dome.brow + 0.012
    inside = Vector((0.0, dome.middle, dome.crown))
    ribs = 16
    peaks = {round(index / ribs, 9) for index in range(ribs)}
    marks = sorted(mark for index in range(ribs) for mark in (index / ribs, index / ribs + 0.006, (index + 0.5) / ribs, (index + 1.0) / ribs - 0.006)) + [1.0]

    def bowl(u, v):
        """The bowl: a dome with ribs that run up to its top."""
        height = rim + (dome.top - rim) * math.sin(v * math.pi / 2.0)
        ridge = 0.0034 * ease(1.0, 0.75, v) if round(u % 1.0, 9) in peaks else 0.0
        return dome.wall(u * 360.0, height, 0.001 + ridge)

    def peak(u, v):
        """The peak over the brow."""
        turn = mix(-64.0, 64.0, u)
        reach = 0.05 * math.cos(math.radians(turn * 90.0 / 64.0)) ** 0.7 * v
        return dome.wall(turn, rim + 0.004 - 0.016 * v, 0.002 + reach)

    parts = [sheet(bowl, marks, [0.0, 0.1, 0.24, 0.4, 0.56, 0.72, 0.86, 1.0], iron, 'Bowl', closed=True, inside=inside, smooth=50.0),
             sheet(peak, 16, [0.0, 0.3, 0.7, 1.0], plates, 'Peak', rim=0.003, both=True, inside=inside - UP * 0.2, smooth=40.0),
             kit.lathe([(0.0, 0.0), (0.021, 0.0), (0.017, 0.006), (0.009, 0.011), (0.006, 0.016), (0.0, 0.016)], 12, trim, name='Crown',
                       matrix=Matrix.Translation((0.0, dome.middle, dome.top - 0.003)))]
    around = [dome.wall(turn, rim + 0.007, 0.0015) for turn in range(0, 360, 6)]
    parts.append(band(around, [dome.out(turn) for turn in range(0, 360, 6)], 0.017, 0.003, plates, 'BowlRim', closed=True, bevel=0.001))
    parts.append(studs([(dome.wall(turn, rim + 0.007, 0.0046), dome.out(turn)) for turn in range(15, 360, 30)], 0.0036, trim, 'BowlRivets'))
    for index in range(4):
        def lame(u, v, index=index):
            """A lame of the neck guard, which spreads as it comes down."""
            return dome.wall(mix(66.0, 294.0, u), rim - 0.003 - 0.027 * index - 0.037 * v, 0.004 + 0.015 * (index + v) + 0.003 * (1.0 - v))

        parts.append(sheet(lame, 30, [0.0, 0.15, 0.5, 0.85, 1.0], plates, 'NeckLame%d' % index, rim=0.0025, both=True, inside=inside, smooth=35.0))
        parts.append(lacing(lame, [0.04 + 0.92 * column / 8.0 for column in range(9)], 0.017, cords, 'NeckLaces%d' % index, inside=inside))
    for sign in (-1.0, 1.0):
        forward = (dome.wall(sign * 62.0, rim) - dome.wall(sign * 66.0, rim)).normalized()
        out = dome.out(sign * 66.0)

        def wing(u, v, sign=sign, forward=forward, out=out):
            """A turned-back wing at the front end of the neck guard."""
            curl = u * math.radians(165.0)
            tall = 0.046 * (1.0 - 0.35 * u * u)
            foot = dome.wall(sign * 66.0, rim - 0.003 - 0.023 - tall * (v - 0.5), 0.0075)
            return foot + out * 0.016 * (1.0 - math.cos(curl)) + forward * 0.016 * math.sin(curl)

        parts.append(sheet(wing, 8, [0.0, 0.2, 0.5, 0.8, 1.0], plates, 'Wing', rim=0.0025, both=True, inside=inside, smooth=40.0))
        parts.append(studs([(wing(0.72, 0.5) + forward * 0.002, forward)], 0.007, trim, 'WingBoss', sides=8, tall=0.4))
        front = dome.wall(0.0, rim).y - 0.008

        def horn(u, v, sign=sign, front=front):
            """A horn of the crest: a flat blade that rises to the side and widens before its point."""
            middle = Vector((sign * (0.016 + 0.09 * v ** 1.5), front - 0.014 * v, rim + 0.014 + 0.15 * v ** 0.95))
            wide = (0.03 * (1.0 - 0.45 * v) + 0.03 * bump(v, 0.76, 0.24)) * ease(1.0, 0.88, v) ** 0.7
            return middle + Vector((sign * (u - 0.5) * wide, 0.0, -(u - 0.5) * wide * 0.5 * v))

        parts.append(sheet(horn, 2, 11, trim, 'Horn', rim=0.0022, both=True, inside=(0.0, front + 0.3, rim), smooth=40.0))

    def stand(u, v):
        """The plate that the crest stands on."""
        return dome.wall(mix(-24.0, 24.0, u), rim + 0.002 + 0.034 * v * (1.0 - 0.5 * abs(2.0 * u - 1.0) ** 2), 0.0065)

    parts.append(sheet(stand, 8, [0.0, 0.5, 1.0], trim, 'CrestStand', rim=0.002, inside=inside, smooth=40.0))
    parts.append(studs([(dome.wall(0.0, rim + 0.018, 0.0085), Vector((0.0, -1.0, 0.0)))], 0.012, trim, 'CrestBoss', sides=10, tall=0.35))
    for sign in (-1.0, 1.0):
        line = [dome.wall(sign * 72.0, rim - 0.004, 0.007), dome.wall(sign * 62.0, dome.eye - 0.02, 0.012), dome.wall(sign * 46.0, dome.eye - 0.06, 0.013),
                dome.wall(sign * 26.0, dome.chin + 0.022, 0.014), dome.wall(sign * 6.0, dome.chin + 0.004, 0.016)]
        parts.append(cord(line, 0.0034, tie, 'HelmetCord', sides=5))
    knot = dome.wall(0.0, dome.chin + 0.002, 0.017)
    parts.append(kit.sphere(1.0, at=knot, mat=tie, segments=8, rings=5, scale=(0.011, 0.008, 0.009), name='CordKnot'))
    for sign in (-1.0, 1.0):
        parts.append(cord([knot, knot + Vector((sign * 0.012, -0.004, -0.03)), knot + Vector((sign * 0.017, -0.002, -0.066))], [0.003, 0.003, 0.0045], tie,
                          'CordEnd', sides=5))
    body.rigid(kit.join(parts, 'Kabuto'), {'head': 1.0})

    low, ear = dome.eye - 0.021, dome.middle + 0.012
    body.cut('Mask', 'body', lambda co, w: w.get('head', 0.0) > 0.3 and co.z < low + 0.03 and co.y < ear + 0.02, plates, grow=0.0042, rim=0.003,
             holes=[[((0.0, 0.0, low), UP)], [((0.0, ear, 0.0), (0.0, 1.0, 0.0))], [((0.0, 0.0, dome.chin + 0.003), -UP)]])
    body.clear([((0.0, 0.0, low - 0.004), -UP), ((0.0, ear - 0.004, 0.0), FRONT), ((0.0, 0.0, dome.chin + 0.007), UP)])

    def band_in(u, v):
        """The band inside the rim of the bowl, which closes the gap around the head."""
        return dome.wall(u * 360.0, rim + 0.004, -0.034 * v)

    body.rigid(sheet(band_in, 24, [0.0, 1.0], iron, 'BowlBand', closed=True, inside=inside + UP * 0.2, smooth=80.0), {'head': 1.0})
    for index in range(3):
        def bib(u, v, index=index):
            """A lame of the throat guard under the chin."""
            return dome.wall(mix(-44.0, 44.0, u), dome.chin + 0.008 - 0.022 * index - 0.03 * v, 0.003 + 0.0025 * (index + v) + 0.003 * (1.0 - v))

        plate = sheet(bib, 12, [0.0, 0.15, 0.5, 0.85, 1.0], plates, 'Throat%d' % index, rim=0.0025, both=True, inside=inside - UP * 0.12, smooth=35.0)
        tied = lacing(bib, (0.1, 0.5, 0.9), 0.015, cords, 'ThroatLaces%d' % index, inside=inside - UP * 0.12)
        body.rigid(kit.join([plate, tied], 'Throat%d' % index), {'head': 0.65 - 0.1 * index, 'neck_01': 0.35 + 0.1 * index})
    return dome, rim
