# Supports Scripts/MakeAssets.cs and is not run directly. Builds the roofed garden walls of the
# shrine in three lengths and the paper lantern that hangs under its eaves.
import math

import bmesh
from mathutils import Vector, noise

import east_common as common
import east_pavilion as pavilion
import kit

BASE_TOP = 0.5
WALL_TOP = 2.3
WALL_HALF = 0.28
EAVE_HALF = 0.55
EAVE_Z = 2.4
RIDGE_Z = 2.7


def cap_height(across, along):
    """Returns the height of the tiles of the wall cap, which sags and wanders a little."""
    fraction = 1.0 - abs(across) / EAVE_HALF
    wander = 0.012 * noise.noise(Vector((along * 0.35, 1.7, 0.0)))
    return EAVE_Z + (RIDGE_Z - EAVE_Z) * (0.55 * fraction + 0.45 * fraction * fraction) + wander


def wall_base(length):
    """Returns the stone base course of the wall with its plain skirt."""
    half = length / 2.0
    count = max(int(length / 0.6), 4)
    outline = [(-half + length * index / count, -1.0) for index in range(count)]
    outline += [(half, -1.0), (half, 1.0)]
    outline += [(half - length * index / count, 1.0) for index in range(1, count)]
    outline += [(-half, 1.0)]
    rings = []
    for height, width, rough in ((-3.0, 0.4, 0.0), (-0.3, 0.395, 0.0), (0.0, 0.39, 1.0), (0.25, 0.375, 1.0),
                                 (BASE_TOP - 0.02, 0.36, 0.4), (BASE_TOP, 0.34, 0.0)):
        ring = []
        for x, side in outline:
            bump = rough * 0.022 * noise.noise(Vector((x * 0.9, height * 2.3, side * 5.0)))
            ring.append(Vector((x, side * (width + bump), height)))
        rings.append(ring)
    return common.loft(rings, 'ShrineStone', 'Base', caps='last', smooth=45.0, weighted=False)


def wall_plaster(length, side, random):
    """Returns one plastered face of the wall. Where the plaster has fallen off, the face steps
    back to the darker coat under it. It ends just inside the ends of the wall, in the end posts."""
    columns = max(int(length / 0.34), 4)
    rows = 5
    low, high = BASE_TOP + 0.02, WALL_TOP - 0.02
    back = Vector((0.0, -side * 0.028, 0.0))
    grid = {}
    for row in range(rows + 1):
        for column in range(columns + 1):
            x = (length - 0.02) * (column / columns - 0.5)
            z = low + (high - low) * row / rows
            if 0 < row < rows and 0 < column < columns:
                x += random.uniform(-0.11, 0.11)
                z += random.uniform(-0.1, 0.1)
            grid[row, column] = Vector((x, side * WALL_HALF, z))
    triangles = []
    for row in range(rows):
        for column in range(columns):
            a, b, c, d = (row, column), (row, column + 1), (row + 1, column + 1), (row + 1, column)
            halves = ((a, b, c), (a, c, d)) if (row + column) % 2 == 0 else ((a, b, d), (b, c, d))
            for corners in halves:
                corners = corners if side < 0 else corners[::-1]
                center = sum((grid[key] for key in corners), Vector()) / 3.0
                chance = noise.noise(Vector((center.x * 0.5 + side * 31.0, center.z * 0.8, length)))
                chance += 0.16 * (1.0 - (center.z - low) / (high - low))
                triangles.append((corners, chance > 0.36))
    rims = {}
    for corners, fallen in triangles:
        if fallen:
            for index in range(3):
                edge = frozenset((corners[index], corners[(index + 1) % 3]))
                rims[edge] = rims.get(edge, 0) + 1
    bm = bmesh.new()
    front, deep = {}, {}

    def vert(store, key, shift):
        if key not in store:
            store[key] = bm.verts.new(grid[key] + shift)
        return store[key]

    for corners, fallen in triangles:
        if not fallen:
            bm.faces.new([vert(front, key, Vector()) for key in corners])
            continue
        bm.faces.new([vert(deep, key, back) for key in corners]).material_index = 1
        for index in range(3):
            a, b = corners[index], corners[(index + 1) % 3]
            if rims[frozenset((a, b))] == 1:
                bm.faces.new((vert(front, a, Vector()), vert(front, b, Vector()), vert(deep, b, back),
                              vert(deep, a, back)))
    plaster = common.sheet(bm, 'PlasterWhite', 'Plaster')
    plaster.data.materials.append(kit.material('Plaster'))
    return plaster


def wall_frame(length):
    """Returns the timber of the wall: posts about every three meters, a sill, a rail and a plate."""
    half = length / 2.0
    bays = max(round(length / 3.0), 1)
    parts = []
    for index in range(bays + 1):
        x = -half + 0.1 + (length - 0.2) * index / bays
        parts.append(common.block((0.2, 0.65, WALL_TOP - BASE_TOP + 0.02), (x, 0.0, BASE_TOP - 0.01), mat='WoodDark',
                                  chamfer=0.012, grain=(0.0, 0.0, 1.0), foot=True, name='Post'))
    for height, deep, thick in ((BASE_TOP + 0.065, 0.13, 0.625), (1.42, 0.1, 0.6), (WALL_TOP - 0.07, 0.14, 0.635)):
        parts.append(common.block((length - 0.02, thick, deep), (0.0, 0.0, height), mat='WoodDark', chamfer=0.012,
                                  grain=(1.0, 0.0, 0.0), name='Rail'))
    return parts


def wall_cap(length):
    """Returns the small tiled roof of the wall: two slopes with cover tiles and round end tiles,
    a ridge with end ornaments, short rafters and the boards under them, and a board that closes
    each end."""
    half = length / 2.0
    count = max(int(length / 1.5), 2)
    stations = [-half - 0.08 + (length + 0.16) * index / count for index in range(count + 1)]
    rows = [EAVE_HALF, 0.36, 0.18, 0.0]
    parts = []
    travel = [0.0]
    for index in range(1, len(rows)):
        travel.append(travel[-1] + math.hypot(rows[index - 1] - rows[index],
                                              cap_height(rows[index], 0.0) - cap_height(rows[index - 1], 0.0)))
    for side in (-1, 1):
        tiles = bmesh.new()
        layer = kit.uv_layer(tiles)
        grid = [[tiles.verts.new((x, side * across, cap_height(across, x))) for x in stations] for across in rows]
        for row in range(len(rows) - 1):
            for column in range(count):
                corners = [(row, column), (row, column + 1), (row + 1, column + 1), (row + 1, column)]
                if side > 0:
                    corners.reverse()
                face = tiles.faces.new([grid[r][c] for r, c in corners])
                for loop, (r, c) in zip(face.loops, corners):
                    loop[layer].uv = (stations[c] * side, travel[r])
        parts.append(kit.to_object(tiles, 'CapTiles', 'RoofTiles', 60.0))
        ribs = bmesh.new()
        ends = bmesh.new()
        rib_layer = kit.uv_layer(ribs)
        pitch = 0.25
        for index in range(int(length / pitch) + 1):
            x = -half + (length - int(length / pitch) * pitch) / 2.0 + index * pitch
            previous = None
            for row, across in enumerate(rows[:-1] + [0.1]):
                ring = [ribs.verts.new((x + offset, side * across, cap_height(across, x) + rise))
                        for offset, rise in ((-0.055, -0.005), (0.0, 0.05), (0.055, -0.005))]
                if previous is not None:
                    for a, b in ((0, 1), (1, 2)):
                        corners = [(previous, a), (previous, b), (ring, b), (ring, a)]
                        if side > 0:
                            corners.reverse()
                        face = ribs.faces.new([item[column] for item, column in corners])
                        for loop, (item, column) in zip(face.loops, corners):
                            loop[rib_layer].uv = ((x + (column - 1) * 0.055) * side,
                                                  travel[row] if item is ring else travel[row - 1])
                previous = ring
            center = Vector((x, side * EAVE_HALF, cap_height(EAVE_HALF, x) + 0.014))
            front, back = [], []
            for step in range(6):
                angle = math.pi / 3.0 * step * side
                offset = Vector((0.064 * math.cos(angle), 0.0, 0.064 * math.sin(angle)))
                front.append(ends.verts.new(center + offset + Vector((0.0, side * 0.025, 0.0))))
                back.append(ends.verts.new(center + offset * 1.05 - Vector((0.0, side * 0.06, 0.0))))
            ends.faces.new(front[::-1])
            ends.faces.new(back[:4] if side > 0 else back[3:] + back[:1])
            for step in range(6):
                following = (step + 1) % 6
                ends.faces.new((front[following], back[following], back[step], front[step]))
        parts.append(kit.to_object(ribs, 'CapRibs', 'RoofTiles', 100.0))
        parts.append(common.sheet(ends, 'RoofTiles', 'CapEnds', smooth=35.0))
        edge = [[Vector((x, side * (EAVE_HALF - 0.012), cap_height(EAVE_HALF, x) - 0.075)),
                 Vector((x, side * EAVE_HALF, cap_height(EAVE_HALF, x)))] for x in stations]
        parts.append(common.loft(edge, 'RoofTiles', 'CapEdge', closed=False, smooth=60.0, weighted=False,
                                 flip=side < 0))
        under = [[Vector((x, side * 0.24, WALL_TOP - 0.01)),
                  Vector((x, side * (EAVE_HALF - 0.012), cap_height(EAVE_HALF, x) - 0.075))] for x in stations]
        parts.append(common.loft(under, 'WoodDark', 'CapSoffit', closed=False, smooth=60.0, weighted=False,
                                 flip=side < 0))
        timber = bmesh.new()
        spacing = 0.45
        bays = int((length - 0.3) / spacing)
        for index in range(bays + 1):
            x = (index - bays / 2.0) * spacing
            near = [Vector((x + a, side * 0.24, WALL_TOP - 0.085)) for a in (-0.035, 0.035)]
            tip = cap_height(EAVE_HALF, x) - 0.075
            far = [Vector((x + a, side * (EAVE_HALF - 0.03), tip - 0.07)) for a in (-0.035, 0.035)]
            high = [Vector((x + a, side * (EAVE_HALF - 0.03), tip + 0.006)) for a in (-0.035, 0.035)]
            top = [Vector((x + a, side * 0.24, WALL_TOP)) for a in (-0.035, 0.035)]
            quads = [(near[0], near[1], far[1], far[0]), (far[0], far[1], high[1], high[0]),
                     (near[1], top[1], high[1], far[1]), (top[0], near[0], far[0], high[0])]
            for quad in quads:
                timber.faces.new([timber.verts.new(point) for point in (quad[::-1] if side > 0 else quad)])
        parts.append(common.sheet(timber, 'WoodDark', 'CapRafters', grain=(0.0, 1.0, 0.0)))
    path = [(x, 0.0, cap_height(0.0, x) - 0.05) for x in stations]
    section = [(a * 0.72, b * 0.72) for a, b in pavilion.ridge_section(0.7)]
    parts.append(common.loft(common.sweep(path, section, side=(0.0, 1.0, 0.0)), 'RoofTiles', 'CapRidge', smooth=30.0,
                             weighted=False, swap_uv=True))
    for sign in (-1, 1):
        parts += pavilion.ridge_end((sign * (half + 0.1), 0.0, RIDGE_Z - 0.12), -90.0 * sign, 0.4, spout=False)
        end = stations[-1] if sign > 0 else stations[0]
        low = WALL_TOP - 0.01
        slope = [(across, cap_height(across, end)) for across in rows]
        outline = [(-EAVE_HALF + 0.012, slope[0][1] - 0.075), (-0.24, low), (0.24, low),
                   (EAVE_HALF - 0.012, slope[0][1] - 0.075)]
        outline += slope + [(-across, height) for across, height in slope[-2::-1]]
        gable = bmesh.new()
        face = gable.faces.new([gable.verts.new((end, y, z)) for y, z in outline])
        face.normal_update()
        if face.normal.x * sign < 0.0:
            face.normal_flip()
        gable.faces.new([gable.verts.new((x, y, low)) for x, y in (
            (sign * (half - 0.01), 0.24 * sign), (end, 0.24 * sign), (end, -0.24 * sign),
            (sign * (half - 0.01), -0.24 * sign))])
        parts.append(common.sheet(gable, 'WoodDark', 'CapGable', grain=(0.0, 1.0, 0.0)))
    return parts


def garden_wall(length, name):
    """Builds a roofed garden wall of a length: stone base course, plastered wall between timber
    posts and rails, and a tiled cap."""
    kit.reset()
    random = common.rng(int(length * 10.0))
    parts = [wall_base(length)]
    parts += [wall_plaster(length, side, random) for side in (-1, 1)]
    parts += wall_frame(length)
    parts += wall_cap(length)
    result = common.finish(name, parts, views=((25.0, 10.0), (200.0, 18.0)), size=(1200, 500))
    if common.OPTIONS['preview']:
        half = length / 2.0
        common.shoot_from(name + '_eye', (half - 6.5, -4.6, 1.7), (half - 3.0, 0.0, 1.5), 24.0)
        common.shoot_from(name + '_end', (half + 2.6, -2.4, 2.1), (half - 0.6, 0.0, 2.2), 35.0)
        common.shoot_from(name + '_top', (half - 3.0, 2.6, 4.2), (half - 1.0, 0.0, 2.6), 35.0)
    return result


def build_garden_wall_18():
    """The longest garden wall."""
    return garden_wall(18.0, 'GardenWall18')


def build_garden_wall_12():
    """The middle garden wall."""
    return garden_wall(12.0, 'GardenWall12')


def build_garden_wall_9():
    """The short garden wall."""
    return garden_wall(9.2, 'GardenWall9')


def build_paper_lantern():
    """The hanging paper lantern: a ribbed glowing body between black rings, on a short cord."""
    kit.reset()
    top, tall, wide = -0.11, 0.42, 0.17
    profile = []
    ribs = 11
    for index in range(2 * ribs + 1):
        fraction = index / (2.0 * ribs)
        radius = 0.1 + (wide - 0.1) * math.sin(fraction * math.pi) ** 0.75
        profile.append((radius - (0.005 if index % 2 == 1 else 0.0), top - 0.035 - tall * fraction))
    body = kit.lathe(profile[::-1], 12, 'LanternGlow', cap=False, smooth=20.0, name='Body')
    upper = kit.lathe([(0.0, top + 0.004), (0.06, top + 0.004), (0.104, top - 0.004), (0.106, top - 0.03),
                       (0.098, top - 0.04)][::-1], 12, 'PaintBlack', cap=False, name='TopRing')
    low = top - 0.035 - tall
    lower = kit.lathe([(0.098, low + 0.005), (0.106, low - 0.005), (0.104, low - 0.03), (0.07, low - 0.04),
                       (0.0, low - 0.04)][::-1], 12, 'PaintBlack', cap=False, name='BottomRing')
    cord = common.cord([(0.0, 0.0, 0.0), (0.002, 0.001, top * 0.5), (0.0, 0.0, top + 0.004)], 0.006, 'PaintBlack',
                       sides=4)
    bail = common.cord([(-0.09, 0.0, top - 0.01), (-0.06, 0.0, top + 0.045), (0.0, 0.0, top + 0.07),
                        (0.06, 0.0, top + 0.045), (0.09, 0.0, top - 0.01)], 0.005, 'PaintBlack', sides=4)
    tail = common.cord([(0.0, 0.0, low - 0.04), (0.003, 0.002, low - 0.1)], 0.008, 'PaintBlack', sides=4)
    return common.finish('PaperLantern', [body, upper, lower, cord, bail, tail], views=((20.0, 5.0), (200.0, -20.0)),
                         floor=None, size=(560, 600),
                         notes=['light centre at (0.00, 0.00, %.2f)' % (top - 0.035 - tall / 2.0)])
