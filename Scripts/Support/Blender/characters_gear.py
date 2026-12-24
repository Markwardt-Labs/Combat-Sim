"""Supports characters.py and is not run directly. The small things that characters carry and wear: knots of
hair, pouches, books, vials, beads, charms and the like. All of them come without weights, which the body gives
them afterward.
"""
import math

from mathutils import Matrix, Vector

import kit
from characters_body import UP, clamp
from characters_plate import Dome
from characters_shapes import band, block, cards, cord, facing, ring, sheet, studs


def bun(at, away, radius, material, name='Bun', window=((0.24, 0.7), (-0.866, 0.5), 0.12, 0.08)):
    """A knot of hair tied up on the head, which bulges away from it. Its UVs lie in a part of the picture of
    the hair that has no holes: a window with a middle, the direction of the strands, a length and a width."""
    at, away = Vector(at), Vector(away).normalized()
    first = away.cross(UP).normalized()
    second = away.cross(first)
    middle, along, long, wide = window

    def point(u, v):
        """A point of the knot, whose strands wind around it."""
        turn, lean = 2.0 * math.pi * u, math.pi * v
        swirl = 1.0 + 0.07 * math.sin(3.0 * turn + 5.0 * v)
        return at + (first * math.cos(turn) + second * math.sin(turn)) * math.sin(lean) * radius * swirl + away * math.cos(lean) * radius * 0.74

    def uv(u, v):
        """The place in the picture: back and forth along the strands, so that the ends meet."""
        s, t = abs(2.0 * u - 1.0) - 0.5, v - 0.5
        return (middle[0] + along[0] * s * long - along[1] * t * wide, middle[1] + along[1] * s * long + along[0] * t * wide)

    return sheet(point, 14, 8, material, name, closed=True, uv=uv, inside=at, smooth=80.0)


def strung(line, size, closed=True):
    """The places along a line at which things of a size sit one after the other."""
    points = [Vector(point) for point in line] + ([Vector(line[0])] if closed else [])
    lengths = [(points[index + 1] - points[index]).length for index in range(len(points) - 1)]
    total = sum(lengths)
    count = max(1, int(total / size)) if closed else max(1, int(total / size) + 1)
    step = total / count if closed else size
    places = []
    index, passed = 0, 0.0
    for number in range(count):
        target = number * step
        while index < len(lengths) - 1 and passed + lengths[index] < target:
            passed += lengths[index]
            index += 1
        places.append(points[index].lerp(points[index + 1], clamp((target - passed) / max(lengths[index], 1e-9))))
    return places


def beads(places, radius, material, name='Beads', segments=8, rings=5):
    """Round beads at places."""
    return kit.join([kit.sphere(radius, at=place, mat=material, segments=segments, rings=rings, name=name) for place in places], name)


def necklace(body, field, onto, top, bottom, radius, power=3.0, gap=1.03, off=0.03):
    """Where the beads of a string sit that lies around the neck and hangs onto the chest: on a surface made
    with cover, from a height at the nape down to one on the chest. Off is how far outside the outline the
    surface is looked for, a number or what a function of the height tells, which has to be more than what
    is worn there is thick. Returns the places, the lowest one last."""
    guesses = []
    for index in range(72):
        turn = index * 5.0
        height = top - (top - bottom) * (0.5 + 0.5 * math.cos(math.radians(turn))) ** power
        guesses.append(field.at(height, turn, off(height) if callable(off) else off))
    line = [place for place, _ in body.lay(guesses, radius * 0.9, onto)]
    for _ in range(2):
        line = [(line[index - 1] + line[index] * 2.0 + line[(index + 1) % len(line)]) / 4.0 for index in range(len(line))]
    line = [place for place, _ in body.lay(line, radius * 0.9, onto)]
    places = strung(line, radius * 2.0 * gap)
    return places[1:] + places[:1]


def slips(field, places, wide, long, material, name='Slips', pad=0.004, lean=0.012, rows=1):
    """Slips of paper that hang down an outline, as cards with a picture of two slips side by side. A place is
    a height, an angle and which of the two it shows. With several rows a slip is that many cards, one below
    the other, so that it can bend with what it hangs on."""
    quads = []
    for height, angle, pick in places:
        half = math.degrees(wide / 2.0 / max(0.05, field.radius(height, angle)))
        lines = [(field.at(height - long * part, angle - half, pad + lean * part), field.at(height - long * part, angle + half, pad + lean * part))
                 for part in (index / rows for index in range(rows + 1))]
        for index in range(rows):
            corners = [lines[index + 1][0], lines[index + 1][1], lines[index][1], lines[index][0]]
            quads.append((corners, ((0.5 * pick, 1.0 - (index + 1.0) / rows), (0.5 * pick + 0.5, 1.0 - index / rows))))
    return cards(quads, material, name)


def kasa(body, straw, edge, tie, charms=None, wide=0.3, rise=0.075, drop=0.05):
    """A wide hat of woven straw, which follows the head as a whole: a shallow cone with rings and ribs, a bound
    rim and a knob at its top, a padded ring that sits on the head, cords tied under the chin, and slips of
    paper that hang from the rim at the back."""
    dome = Dome(body, wide=0.017, deep=0.019, top=0.0)
    apex, brim = dome.top + rise, dome.top - drop
    middle = Vector((0.0, dome.middle, 0.0))
    around = 2.0 * math.pi * wide * 0.6
    tiles = max(1, round(around / 0.16)) * 0.16

    def height(part):
        """How high the hat is at a part of the way from its top to its rim."""
        return apex - (apex - brim) * part ** 0.88

    def cone(u, v):
        """A point of the hat."""
        turn = 2.0 * math.pi * u
        return middle + Vector((math.sin(turn) * wide * v, -math.cos(turn) * wide * v, height(v)))

    slant = math.hypot(wide, apex - brim)
    parts = [sheet(cone, 48, [0.03, 0.12, 0.25, 0.4, 0.55, 0.7, 0.85, 1.0], straw, 'Kasa', closed=True, rim=0.004, both=True,
                   inside=middle + UP * (brim - 0.3), uv=lambda u, v: (u * tiles, v * slant), smooth=50.0)]
    for part in (0.3, 0.55, 0.8):
        parts.append(ring(middle + UP * (height(part) + 0.001), UP, wide * part, 0.0035, straw, 'KasaRing', count=40, sides=4))
    parts.append(ring(middle + UP * (brim - 0.001), UP, wide, 0.0065, edge, 'KasaRim', count=48, sides=6))
    for index in range(12):
        u = (index + 0.5) / 12.0
        parts.append(cord([cone(u, v) + UP * 0.0015 for v in (0.06, 0.35, 0.68, 1.0)], 0.0026, straw, 'KasaRib', sides=4))
    parts.append(kit.lathe([(0.0, 0.0), (0.026, 0.0), (0.014, 0.012), (0.008, 0.022), (0.0, 0.026)], 10, edge, name='KasaKnob',
                           matrix=Matrix.Translation(middle + UP * (height(0.07) - 0.002))))
    sits = dome.crown + 0.018
    turns = range(0, 360, 10)
    parts.append(band([dome.wall(turn, sits, 0.001 - 0.019) for turn in turns], [dome.out(turn) for turn in turns], 0.036, 0.007, edge, 'KasaPad',
                      closed=True, bevel=0.002))
    for index in range(6):
        turn = 30.0 + index * 60.0
        foot = dome.wall(turn, sits + 0.012, -0.014)
        flat = Vector((foot.x, foot.y - dome.middle, 0.0))
        reach = flat.length + 0.05
        top = middle + flat.normalized() * reach + UP * (height(reach / wide) - 0.006)
        parts.append(cord([foot, top], 0.004, edge, 'KasaStay', sides=4))
    for sign in (-1.0, 1.0):
        line = [dome.wall(sign * 84.0, sits - 0.012, -0.012), dome.wall(sign * 66.0, dome.eye - 0.025, 0.0), dome.wall(sign * 46.0, dome.eye - 0.062, -0.002),
                dome.wall(sign * 26.0, dome.chin + 0.02, -0.002), dome.wall(sign * 6.0, dome.chin + 0.002, 0.0)]
        parts.append(cord(line, 0.003, tie, 'KasaCord', sides=5))
    knot = dome.wall(0.0, dome.chin, 0.001)
    parts.append(kit.sphere(1.0, at=knot, mat=tie, segments=8, rings=5, scale=(0.01, 0.007, 0.008), name='KasaKnot'))
    for sign in (-1.0, 1.0):
        parts.append(cord([knot, knot + Vector((sign * 0.01, -0.004, -0.028)), knot + Vector((sign * 0.014, -0.002, -0.06))], [0.0028, 0.0028, 0.004], tie,
                          'KasaCordEnd', sides=5))
    if charms is not None:
        quads = []
        for index, (turn, long) in enumerate(((128.0, 0.13), (150.0, 0.15), (171.0, 0.125), (192.0, 0.15), (213.0, 0.135), (235.0, 0.12))):
            angle = math.radians(turn)
            at = middle + Vector((math.sin(angle), -math.cos(angle), 0.0)) * (wide - 0.012) + UP * (height(1.0 - 0.012 / wide) - 0.005)
            side = Vector((math.cos(angle), math.sin(angle), 0.0)) * long / 8.0
            lean = Vector((math.sin(angle), -math.cos(angle), 0.0)) * 0.008 * (1.0 if index % 2 else -1.0)
            pick = index % 2
            quads.append(([at - side - UP * long + lean, at + side - UP * long + lean, at + side, at - side], ((0.5 * pick, 0.0), (0.5 * pick + 0.5, 1.0))))
        parts.append(cards(quads, charms, 'KasaCharms'))
    return body.rigid(kit.join(parts, 'Kasa'), {'head': 1.0})


def pouch(at, normal, material, metal, name='Pouch', wide=0.075, tall=0.085, deep=0.034, hang=0.035):
    """A belt pouch that hangs from two loops: a bag with a flap that comes down over its front, held by a
    strap with a stud. It lies against a surface at a point (the middle of the belt above it)."""
    matrix = facing(Vector(at), normal)
    middle = -(hang + tall / 2.0)
    parts = [block((wide, deep, tall), matrix @ Matrix.Translation((0.0, deep / 2.0 + 0.002, middle)), material, name, bevel=0.011),
             block((wide + 0.006, deep * 0.5, tall * 0.56), matrix @ Matrix.Translation((0.0, deep * 0.8 + 0.004, middle + tall * 0.24)), material, name + 'Flap',
                   bevel=0.008),
             block((0.014, 0.004, tall * 0.5), matrix @ Matrix.Translation((0.0, deep + 0.0075, middle + tall * 0.02)), material, name + 'Strap', bevel=0.001)]
    for x in (-wide * 0.28, wide * 0.28):
        parts.append(block((0.016, 0.006, hang + 0.05), matrix @ Matrix.Translation((x, 0.006, -hang / 2.0 + 0.012)), material, name + 'Loop', bevel=0.0015))
    parts.append(studs([(matrix @ Vector((0.0, deep + 0.0095, middle - tall * 0.14)), matrix.to_3x3() @ Vector((0.0, 1.0, 0.0)))], 0.006, metal, name + 'Stud', sides=8))
    return kit.join(parts, name)


def book(at, normal, cover, pages, metal, name='Book', wide=0.105, tall=0.145, deep=0.04, hang=0.03, lean=0.0):
    """A book that hangs from a belt by two straps: boards and a spine around a block of pages, with two straps
    around it and metal corners. It lies against a surface at a point (the middle of the belt above it)."""
    matrix = facing(Vector(at), normal) @ Matrix.Rotation(math.radians(-lean), 4, 'Y') @ Matrix.Translation((0.0, deep / 2.0 + 0.004, -(hang + tall / 2.0)))
    board = 0.005
    parts = [block((wide - 0.012, deep - 2.0 * board, tall - 0.012), matrix @ Matrix.Translation((-0.004, 0.0, 0.0)), pages, name + 'Pages', bevel=0.001)]
    for y in (-(deep - board) / 2.0, (deep - board) / 2.0):
        parts.append(block((wide, board, tall), matrix @ Matrix.Translation((0.0, y, 0.0)), cover, name + 'Board', bevel=0.0015))
    parts.append(block((board, deep, tall), matrix @ Matrix.Translation(((wide - board) / 2.0, 0.0, 0.0)), cover, name + 'Spine', bevel=0.002))
    for z in (-tall * 0.27, tall * 0.27):
        corners = [(-wide / 2.0, -deep / 2.0), (wide / 2.0, -deep / 2.0), (wide / 2.0, deep / 2.0), (-wide / 2.0, deep / 2.0)]
        line = [matrix @ Vector((x * 1.01, y * 1.02, z)) for x, y in corners]
        out = [matrix.to_3x3() @ Vector((x, y, 0.0)).normalized() for x, y in corners]
        parts.append(band(line, out, 0.014, 0.002, cover, name + 'Strap', closed=True))
        parts.append(studs([(matrix @ Vector((-wide * 0.2, deep / 2.0 + 0.003, z)), matrix.to_3x3() @ Vector((0.0, 1.0, 0.0)))], 0.0055, metal, name + 'Stud', sides=8))
    for x in (-wide / 2.0, wide / 2.0):
        for z in (-tall / 2.0, tall / 2.0):
            parts.append(block((0.02, deep + 0.003, 0.02), matrix @ Matrix.Translation((x * 0.9, 0.0, z * 0.93)), metal, name + 'Corner', bevel=0.002))
    for x in (-wide * 0.3, wide * 0.3):
        parts.append(block((0.014, 0.005, hang + 0.05), matrix @ Matrix.Translation((x, -deep / 2.0 + 0.001, tall / 2.0 + hang / 2.0 - 0.012)), cover, name + 'Hanger',
                           bevel=0.001))
    return kit.join(parts, name)


def scroll_case(at, normal, material, metal, name='ScrollCase', long=0.32, radius=0.027, tilt=78.0):
    """A leather tube with metal ends for scrolls, which lies against a surface at a point, turned from
    upright by an angle, such as on a strap across the back."""
    matrix = facing(Vector(at), normal) @ Matrix.Translation((0.0, radius + 0.005, 0.0)) @ Matrix.Rotation(math.radians(-tilt), 4, 'Y')
    half = long / 2.0
    parts = [kit.lathe([(0.0, -half), (radius, -half), (radius, half), (0.0, half)], 12, material, name=name, matrix=matrix, smooth=50.0)]
    along = (matrix.to_3x3() @ Vector((0.0, 0.0, 1.0))).normalized()
    for sign in (-1.0, 1.0):
        cap = [(0.0, 0.0), (radius * 0.6, 0.0), (radius + 0.003, 0.006), (radius + 0.003, 0.03), (radius + 0.0005, 0.032), (0.0, 0.032)]
        turn = Matrix.Rotation(math.pi, 4, 'X') if sign < 0.0 else Matrix.Identity(4)
        parts.append(kit.lathe(cap, 12, metal, name=name + 'Cap', matrix=matrix @ Matrix.Translation((0.0, 0.0, sign * (half + 0.004))) @ turn @ Matrix.Translation((0.0, 0.0, -0.032)),
                               smooth=40.0))
        parts.append(ring(matrix @ Vector((0.0, 0.0, sign * half * 0.5)), along, radius + 0.002, 0.0035, material, name + 'Band', count=12, sides=4))
    return kit.join(parts, name)


def vials(at, normal, glass, stopper, leather, name='Vials', count=3, gap=0.03, tall=0.062, radius=0.0105, hang=0.03):
    """Small stoppered bottles in a row, in the loops of a strip of leather that hangs from a belt. They lie
    against a surface at a point (the middle of the belt above them)."""
    matrix = facing(Vector(at), normal)
    parts = []
    for index in range(count):
        x = (index - (count - 1) / 2.0) * gap
        place = matrix @ Matrix.Translation((x, radius + 0.004, -(hang + tall)))
        profile = [(0.0, 0.0), (radius * 0.8, 0.0), (radius, 0.006), (radius, tall * 0.62), (radius * 0.45, tall * 0.78), (radius * 0.45, tall * 0.92),
                   (radius * 0.6, tall * 0.94), (radius * 0.6, tall), (0.0, tall)]
        parts.append(kit.lathe(profile, 8, glass, name=name, matrix=place, smooth=50.0))
        parts.append(kit.lathe([(0.0, 0.0), (radius * 0.5, 0.0), (radius * 0.55, 0.012), (0.0, 0.013)], 6, stopper, name=name + 'Stopper',
                               matrix=place @ Matrix.Translation((0.0, 0.0, tall - 0.002))))
    wide = count * gap + 0.012
    parts.append(block((wide, 0.004, 0.022), matrix @ Matrix.Translation((0.0, 2.0 * radius + 0.006, -(hang + tall * 0.66))), leather, name + 'Loops', bevel=0.001))
    parts.append(block((wide, 0.004, hang + tall * 0.75), matrix @ Matrix.Translation((0.0, 0.003, -(hang + tall * 0.75) / 2.0 + 0.012)), leather, name + 'Back', bevel=0.001))
    return kit.join(parts, name)


def amulet(places, away, chain, metal, name='Amulet', radius=0.021):
    """A disc that hangs on a chain around the neck: the chain runs through places, of which the last is the
    lowest, where the disc hangs and looks away from the chest."""
    lowest = Vector(places[-1])
    parts = [cord(list(places), 0.0017, chain, name + 'Chain', sides=4, closed=True)]
    matrix = facing(lowest - UP * (radius + 0.004), away) @ Matrix.Rotation(math.radians(-90.0), 4, 'X')
    parts.append(kit.lathe([(0.0, 0.0), (radius, 0.0), (radius, 0.003), (radius * 0.8, 0.0055), (radius * 0.45, 0.004), (radius * 0.3, 0.0085), (0.0, 0.0095)],
                           14, metal, name=name, matrix=matrix, smooth=40.0))
    parts.append(ring(lowest - UP * 0.002, Vector((1.0, 0.0, 0.0)), 0.0045, 0.0014, metal, name + 'Loop', count=8, sides=4))
    return kit.join(parts, name)
