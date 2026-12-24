"""Supports characters.py and is not run directly. Cloth and leather: skirts and robes that hang in pleats, the
folds of cut garments, trousers, sashes, wrappings, bands along hems, and footwear.
"""
import math

import bmesh
from mathutils import Vector, noise

import kit
from characters_body import ARMS, FRONT, TORSO, UP, bump, clamp, ease, look, mix, share
from characters_plate import Dome
from characters_shapes import band, cord, ribbon, sheet, steps


class Wrapping:
    """Where the two sides of a garment cross over the chest, seen from the front: the edge of the left side
    runs from the side of the neck down to the right hip, and the edge of the right side mirrors it."""

    def __init__(self, body, tie=0.02):
        """Measures the body. The garment is tied at a height above the waist."""
        trunk = body.trunk()
        self.neck, self.waist = body.joint('neck_01').z, body.joint('spine_01').z
        self.tie = self.waist + tie
        self.top = Vector((trunk.at(self.neck + 0.014, 90.0).x * 0.92, self.neck + 0.014))
        self.end = Vector((-0.5 * trunk.at(self.tie, 90.0).x, self.tie + 0.02))
        along = (self.end - self.top).normalized()
        self.inward = Vector((along.y, -along.x))
        self.depth = trunk.middle(self.neck).y

    def edge(self, part, shift=0.0, side=1.0):
        """A point on the edge of a side (x and height), moved away from the opening by a shift."""
        point = self.top.lerp(self.end, part) - self.inward * shift
        return Vector((point.x * side, point.y))

    def opening(self, shift=0.0):
        """The planes that bound the opening at the neck, moved into it by a shift."""
        planes = []
        for side in (1.0, -1.0):
            normal = Vector((self.inward.x * side, 0.0, self.inward.y))
            planes.append((Vector((self.top.x * side, 0.0, self.top.y)) + normal * shift, normal))
        return planes + [((0.0, self.depth, 0.0), FRONT)]

    def inside(self, co, shift=0.0):
        """Whether a point is in the opening."""
        return all((Vector(co) - Vector(point)).dot(normal) > shift for point, normal in self.opening())


def drape(body, swing=1.0, blend=0.08, sag=0.0):
    """Tells what a point of something that hangs around the hips follows: the pelvis at the top, the thighs
    further down and the calves below the knees, each leg its own side, so that no leg comes through. With a
    sag, what is between the legs follows the pelvis by that share instead, so that a long robe hangs down
    between the knees when they are lifted rather than spanning them."""
    waist, hips, knees = body.joint('spine_01').z, body.joint('thigh_l').z, body.joint('calf_l').z
    apart = abs(body.joint('thigh_l').x)

    def weights(co):
        """What a point follows."""
        upper = ease(hips - 0.17, hips + 0.03, co.z)
        lower = ease(knees + 0.06, knees - 0.1, co.z)
        left = ease(-blend, blend, co.x)
        leg = (1.0 - upper) * swing * (1.0 - sag * ease(apart * 0.95, apart * 0.3, abs(co.x)))
        spine = (1.0 - leg) * 0.6 * ease(hips + 0.02, waist, co.z)
        return {'pelvis': 1.0 - leg - spine, 'spine_01': spine, 'thigh_l': leg * (1.0 - lower) * left,
                'thigh_r': leg * (1.0 - lower) * (1.0 - left), 'calf_l': leg * lower * left, 'calf_r': leg * lower * (1.0 - left)}

    return weights


def layered(field, flow):
    """Tells what layers of cloth that hang over one another follow, so that none comes through another when
    the legs move: what flow tells for the place on an outline that a point is over, whichever layer it is in."""
    def weights(co):
        """What a point follows."""
        along, angle = field.place(co)
        return flow(field.at(along, angle))

    return weights


def skirt(body, name, top, bottom, material, pad=0.008, flare=0.03, pleats=14, depth=0.01, span=(0.0, 360.0), columns=72,
          rows=10, rim=0.003, trim=None, weights=None, seed=0.0, grip=0.2, hem=0.004, both=False, lining=None, field=None,
          shape=None, smooth=70.0, edges=None, sharp=False, bind=True, stitch=None):
    """Something that hangs from a height around the hips and legs: it flares toward its hem and falls in
    pleats that deepen on the way down, soft ones or sharp ones that are pressed flat to one side. A span of
    less than a full turn leaves it open. A trim is a material and a height: the band of that height along the
    hem. Edges are a material and a width: the bands down the two open edges. shape(angle, part) adds to how
    far it stands off. A stitch is a material with holes and a width: embroidery along the middle of those bands."""
    field = field or body.lower().hung(top)
    closed = abs(span[1] - span[0]) >= 359.9
    tall = top - bottom
    marks = steps(rows)
    materials = [material]
    edge, side = 2.0, 0.0
    if trim is not None:
        edge = 1.0 - trim[1] / tall
        marks = [edge * index / (rows - 1) for index in range(rows - 1)] + [edge, edge + 0.004 / tall, 1.0]
        materials.append(trim[0])
    across = [index / (pleats * 4.0) for index in range(pleats * 4 + 1)] if sharp else steps(columns)
    folds = [u for index, u in enumerate(across) if index % 4 in (0, 3)] if sharp else []
    if edges is not None and not closed:
        side = edges[1] / (field.girth((top + bottom) / 2.0, pad) * abs(span[1] - span[0]) / 360.0)
        across = [0.0, side] + [u for u in across if side * 1.5 < u < 1.0 - side * 1.5] + [1.0 - side, 1.0]
        if edges[0] not in materials:
            materials.append(edges[0])

    def fall(phase):
        """How far a pleat stands out at a place across it."""
        if sharp:
            part = phase % 1.0
            return 1.0 - 2.0 * part / 0.75 if part <= 0.75 else -1.0 + 2.0 * (part - 0.75) / 0.25
        return math.cos(2.0 * math.pi * phase) + 0.3 * math.cos(4.0 * math.pi * phase + 1.3 + seed)

    def point(u, v):
        """A point of the cloth."""
        angle = mix(span[0], span[1], u)
        phase = u * pleats if sharp else angle / 360.0 * pleats + seed
        size = 0.75 + 0.5 * noise.noise(Vector((math.floor(phase + 0.5) * 3.7, seed * 5.1, 0.0)))
        fold = depth * size * fall(phase) * (grip + (1.0 - grip) * ease(0.0, 0.7, v))
        out = pad + flare * v ** 1.4 + fold + (shape(angle, v) if shape is not None else 0.0)
        if (trim is not None and v > edge + 0.002 / tall) or u < side * 0.999 or u > 1.0 - side * 0.999:
            out += 0.0018
        height = top - tall * v + hem * v * noise.noise(Vector((angle * 0.045, seed * 2.3, 1.7)))
        return field.at(height, angle, out)

    def slot(u, v):
        """The material of a face: the cloth, the band along the hem or the band down an edge."""
        if u < side or u > 1.0 - side:
            return materials.index(edges[0])
        return 1 if v > edge else 0

    made = sheet(point, across, marks, materials, name, closed=closed, rim=rim, both=both, lining=lining,
                 inside=field.middle((top + bottom) / 2.0), smooth=smooth, creases=(folds, ()),
                 slot=slot if len(materials) > 1 else None)
    if stitch is not None and bind:
        def away(u, v):
            """The direction that leaves the cloth at a place."""
            result = (point(u + 0.004, v) - point(u - 0.004, v)).cross(point(u, min(1.0, v + 0.01)) - point(u, max(0.0, v - 0.01)))
            return (-result if result.dot(point(u, v) - field.middle(top - tall * v)) < 0.0 else result).normalized()

        lines = []
        if trim is not None:
            at = (1.0 + edge) / 2.0
            lines.append([(u, at) for u in (across if closed or edges is None else [u for u in across if side <= u <= 1.0 - side])])
        if edges is not None and not closed:
            last = edge if trim is not None else 1.0
            for u in (side / 2.0, 1.0 - side / 2.0):
                lines.append([(u, last * index / 12.0) for index in range(13)])
        for index, line in enumerate(lines):
            sewn = ribbon([point(u, v) for u, v in line], [away(u, v) for u, v in line], stitch[1], stitch[0], '%sStitch%d' % (name, index),
                          lift=0.0012, closed=closed and index == 0 and trim is not None)
            body.bind(sewn, weights or drape(body))
    return body.bind(made, weights or drape(body)) if bind else made


def shoes(body, name, material, top=0.05, grow=0.008, sole=None, welt=0.012, uv=1.0, fine=1):
    """Makes shoes: the hull of each foot, which has no toes, flat on the ground, with a sole of its own
    material. Fine is how often the hull is smoothed, which also rounds its upper edge off: without it the
    shoe ends in a level edge around the ankle, for what comes out of it in plain sight."""
    ankle = body.joint('foot_l').z
    made = []
    for side in ('l', 'r'):
        bones = ('foot_' + side, 'ball_' + side, 'calf_' + side)
        points = [vertex.co.copy() for vertex, info in zip(body.base.data.vertices, body.info)
                  if 'body' in info and share(info, bones) > 0.5 and vertex.co.z < ankle + top]
        mesh = bmesh.new()
        hull = bmesh.ops.convex_hull(mesh, input=[mesh.verts.new(point) for point in points])
        used = {item for item in hull['geom'] if isinstance(item, bmesh.types.BMVert)}
        bmesh.ops.delete(mesh, geom=[vertex for vertex in mesh.verts if vertex not in used], context='VERTS')
        bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
        mesh.normal_update()
        for vertex in mesh.verts:
            vertex.co += vertex.normal * grow
        obj = kit.to_object(mesh, name + side.upper(), None, 70.0)
        if fine > 0:
            obj.modifiers.new('Fine', 'SUBSURF').levels = fine
            kit.apply_modifiers(obj)
        mesh = bmesh.new()
        mesh.from_mesh(obj.data)
        low = min(vertex.co.z for vertex in mesh.verts)
        for vertex in mesh.verts:
            vertex.co.z = body.floor if vertex.co.z < low + 0.004 else max(vertex.co.z, body.floor)
        if sole is not None:
            bmesh.ops.bisect_plane(mesh, geom=mesh.verts[:] + mesh.edges[:] + mesh.faces[:], dist=1e-5,
                                   plane_co=(0.0, 0.0, body.floor + welt), plane_no=(0.0, 0.0, 1.0))
            mesh.normal_update()
            for face in mesh.faces:
                if face.calc_center_median().z < body.floor + welt:
                    face.material_index = 1
            for vertex in mesh.verts:
                if vertex.co.z < body.floor + welt + 1e-4:
                    out = Vector((vertex.normal.x, vertex.normal.y, 0.0))
                    vertex.co += out.normalized() * 0.003 if out.length > 0.2 else Vector()
        mesh.normal_update()
        kit.box_uv(mesh, uv)
        mesh.to_mesh(obj.data)
        mesh.free()
        obj.data.materials.append(look(material))
        if sole is not None:
            obj.data.materials.append(look(sole))
        kit.shade(obj, 70.0)
        ball = body.joint('ball_' + side)
        groups = {bone: obj.vertex_groups.new(name=bone) for bone in bones}
        for vertex in obj.data.vertices:
            toe = clamp((ball.y + 0.02 - vertex.co.y) / 0.04)
            shin = clamp((vertex.co.z - ankle) / 0.05) * (1.0 - toe)
            groups['ball_' + side].add([vertex.index], toe, 'REPLACE')
            groups['calf_' + side].add([vertex.index], shin, 'REPLACE')
            groups['foot_' + side].add([vertex.index], max(0.0, 1.0 - toe - shin), 'REPLACE')
        body.parts.append(obj)
        made.append(obj)
    return made


def tilted(height, tilt=0.0, low_at=90.0):
    """Tells how high a belt is at an angle when it hangs lower by the tilt toward one side."""
    return lambda angle: height - tilt * 0.5 * (1.0 + math.cos(math.radians(angle - low_at)))


def belt(field, place, width, thick, material, name='Belt', pad=0.0008, count=56, start=0.0, end=360.0):
    """A belt around an outline at the height that place(angle) tells, all the way around or between two angles."""
    closed = abs(end - start) >= 359.9
    angles = [mix(start, end, index / count) for index in range(count if closed else count + 1)]
    points = [field.at(place(angle), angle, pad) for angle in angles]
    normals = [field.normal(place(angle), angle) for angle in angles]
    return band(points, normals, width, thick, material, name, closed=closed, bevel=thick * 0.3)


def cinch(parts, field, low, high, pad=0.0):
    """Presses parts flat between two heights: nothing of them stands further off an outline there than a pad,
    the way cloth is held in under a belt, which then lies on that outline without anything coming through it."""
    for obj in parts:
        for vertex in obj.data.vertices:
            if low <= vertex.co.z <= high:
                along, angle = field.place(vertex.co)
                middle = field.middle(along)
                flat = Vector((vertex.co.x - middle.x, vertex.co.y - middle.y, 0.0))
                limit = field.radius(along, angle) + pad
                if flat.length > limit:
                    vertex.co = Vector((middle.x, middle.y, vertex.co.z)) + flat * (limit / flat.length)
        obj.data.update()


def loose(body, field, pad, top, blend=0.08, bones=TORSO):
    """Returns the shape of a garment for cut(): what follows the trunk is pulled out to an outline, the way
    cloth spans the hollows of a body, up to a height near the armpits, above which it lies on the shoulders."""
    def shape(co, weights):
        """Where a point of the garment ends up."""
        part = ease(0.45, 0.8, share(weights, bones)) * ease(top, top - blend, co.z)
        if part <= 0.0:
            return co
        along, angle = field.place(co)
        middle = field.middle(along)
        target = field.at(along, angle, pad)
        if (target - middle).length <= (co - middle).length:
            return co
        return co.lerp(target, part)

    return shape


def creases(body, side, depth=0.005, wave=0.045, seed=0.0, elbow=0.6):
    """Returns the folds of a sleeve for cut(): creases around the arm that wander and deepen at the bend of
    the elbow and under the shoulder."""
    shoulder, elbow_at, wrist = body.joint('upperarm_' + side), body.joint('lowerarm_' + side), body.joint('hand_' + side)
    upper, lower = (elbow_at - shoulder).normalized(), (wrist - elbow_at).normalized()
    length = (elbow_at - shoulder).length

    def fold(co, weights):
        """How far a point of the sleeve is pushed out."""
        along = (co - shoulder).dot(upper)
        if along > length:
            along = length + (co - elbow_at).dot(lower)
        near = max(bump(along, length, 0.13) * elbow, 0.55 * bump(along, 0.06, 0.12))
        drift = noise.noise(Vector(co) * 7.0 + Vector((seed, seed * 1.7, 0.0)))
        slant = 0.35 * (co - shoulder).dot(FRONT) / 0.05
        ripple = 0.5 + 0.5 * math.sin(2.0 * math.pi * (along / wave + slant * 0.3 + 1.2 * drift))
        return depth * (0.3 + 0.7 * near) * ripple ** 2.2 * (0.75 + 0.25 * noise.noise(Vector(co) * 15.0))

    return fold


def gathers(body, field, waist, depth=0.005, count=15, reach=0.15, seed=0.0):
    """Returns the folds of a garment on the trunk for cut(): gathers that run up and down from a waist that is
    tied, and die away above and below it."""
    def fold(co, weights):
        """How far a point of the garment is pushed out."""
        arm = share(weights, ARMS)
        if arm > 0.9:
            return 0.0
        along, angle = field.place(co)
        drift = noise.noise(Vector((angle * 0.03, co.z * 5.0, seed)))
        ripple = 0.5 + 0.5 * math.sin(math.radians(angle) * count + 3.0 * drift)
        return (1.0 - arm) * depth * bump(co.z, waist, reach) * ripple ** 1.4

    return fold


def fall(body, side, top=0.05):
    """The outline of a leg from the hip to the ankle, and that of cloth that hangs around it from under the hip."""
    thigh, calf = 'thigh_' + side, 'calf_' + side
    leg = body.span('leg_' + side, body.joint(thigh), body.joint('foot_' + side), FRONT, (1.0 if side == 'l' else -1.0, 0.0, 0.0), (thigh, calf))
    return leg, leg.hung(top + 0.1, 1)


def trousers(body, name, material, low, top=0.05, pad=0.014, puff=0.014, folds=0.006, count=7, columns=28, rows=16,
             tight=0.006, seat=0.007, seed=0.0, sharp=0):
    """Loose trousers: a tube around each leg from under the hip to a place below the knee (low, measured down
    the leg from the knee), where it is gathered in, with folds that fall from the hip and bunch over the
    gather, and a seat cut from the body. With sharp pleats, that many of the folds on each leg are pressed."""
    waist, hip = body.joint('spine_01').z, body.joint('thigh_l').z
    made = []
    if seat > 0.0:
        made.append(body.cut(name + 'Seat', 'helper-tights',
                             lambda co, w: share(w, ('pelvis', 'spine_01', 'thigh_l', 'thigh_r')) > 0.5 and hip - 0.24 < co.z < waist + 0.03,
                             material, grow=seat))
    for side, sign in (('l', 1.0), ('r', -1.0)):
        thigh, calf = 'thigh_' + side, 'calf_' + side
        leg, hung = fall(body, side, top)
        last = (body.joint(calf) - body.joint(thigh)).dot(leg.axis) + low
        marks = [0.86 * index / (rows - 5) for index in range(rows - 4)] + [0.9, 0.94, 0.97, 1.0]

        def point(u, v, leg=leg, hung=hung, last=last, sign=sign):
            """A point of a trouser leg."""
            along = mix(top, last, v)
            angle = u * 360.0
            phase = u * count + seed + (0.25 if sign > 0.0 else 0.6)
            size = 0.7 + 0.6 * noise.noise(Vector((math.floor(phase + 0.5) * 2.9, seed * 3.3 + sign, 0.0)))
            if sharp and abs((angle + 180.0) % 360.0 - 180.0) < 75.0:
                part = (u * sharp * 4.8) % 1.0
                wave = 1.0 - 2.0 * part / 0.8 if part <= 0.8 else -1.0 + 2.0 * (part - 0.8) / 0.2
            else:
                wave = math.cos(2.0 * math.pi * phase) + 0.35 * math.cos(4.0 * math.pi * phase + 1.1)
            fold = folds * size * wave * (0.25 + 0.75 * ease(0.0, 0.8, v))
            gather = ease(0.86, 1.0, v) ** 1.5
            wide = hung.radius(along, angle) + pad + puff * ease(0.25, 0.85, v) + fold
            narrow = leg.radius(along, angle) + tight + 0.3 * fold
            sag = 0.02 * bump(v, 0.9, 0.12) * (0.6 + 0.4 * math.cos(math.radians(angle)))
            return leg.middle(along) + leg.toward(angle) * mix(wide, narrow, gather) + leg.axis * sag

        tube = sheet(point, columns, marks, material, name + side.upper(), closed=True, inside=leg.middle((top + last) / 2.0), smooth=70.0)
        made.append(body.follow(tube, bones=('pelvis', thigh, calf)))
    return made


def wrap(field, first, last, turns, width, pad, material, name='Wrap', start=0.0, thick=0.002, count=14, hand=1.0, lean=0.1):
    """A strip wound around an outline from one place along it to another. Each turn lies on the one before."""
    total = max(2, int(round(turns * count)))
    forward = field.axis * (1.0 if last >= first else -1.0)
    points, normals = [], []
    for index in range(total + 1):
        part = index / total
        along = mix(first, last, part)
        angle = start + hand * 360.0 * turns * part
        points.append(field.at(along, angle, pad))
        normals.append((field.normal(along, angle) + forward * lean).normalized())
    return band(points, normals, width, thick, material, name, smooth=60.0)


def sash(field, place, width, material, name='Sash', pad=0.0008, thick=0.006, columns=56, seed=0.0, start=0.0, end=360.0):
    """Cloth wound around an outline at the height that place(angle) tells: thicker in the middle than a belt,
    and creased along its length the way cloth is when it is pulled tight."""
    closed = abs(end - start) >= 359.9

    def point(u, v):
        """A point of the sash."""
        angle = mix(start, end, u)
        drift = noise.noise(Vector((angle * 0.02, seed * 3.1, v * 2.0)))
        swell = math.sin(math.pi * clamp(v)) ** 0.45
        crease = 0.0013 * math.sin(2.0 * math.pi * (v * 2.6 + 0.9 * drift)) * swell
        height = place(angle) + (v - 0.5) * width * (1.0 + 0.08 * drift)
        return field.at(height, angle, pad + thick * swell + crease)

    return sheet(point, columns, [0.0, 0.06, 0.2, 0.36, 0.5, 0.64, 0.8, 0.94, 1.0], material, name, closed=closed,
                 inside=field.middle(place(start)), smooth=75.0)


def tail(field, top, angle, length, width, pad, material, name='Tail', drift=0.0, flare=0.02, rim=0.003, seed=0.0, rows=9, notch=0.0):
    """An end of cloth that hangs down an outline from a place: the loose end of a sash, a ribbon or a slip of
    paper. It drifts to one side by an angle on the way down, stands off more toward its end and waves."""
    def point(u, v):
        """A point of the hanging end."""
        height = top - length * v * (1.0 - notch * abs(2.0 * u - 1.0) * (v > 0.99))
        wide = width * (1.0 + 0.25 * v)
        turn = angle + drift * v + math.degrees((u - 0.5) * wide / max(0.05, field.radius(height, angle)))
        wave = 0.004 * math.sin(v * 7.0 + seed * 2.1 + u * 1.5) * v
        return field.at(height, turn, pad + flare * v ** 1.3 + wave)

    return sheet(point, 2, rows, material, name, rim=rim, both=True, inside=field.middle(top - length / 2.0), smooth=70.0)


def collar(body, field, onto, start, end, width, material, name='Collar', thick=0.003, pad=0.001, lift=0.0, nape=None, count=16,
           stitch=None):
    """A band along the edge of a garment that is wrapped over the chest: from a point on the front (x and
    height) straight to another at the side of the neck, and from there around the neck to the middle of the
    back at the height of the nape. It is laid onto a surface made with cover, and lifted a little more in
    the middle of its way over the front, where it crosses the other side. A stitch is a material with holes
    and a width: embroidery along the middle of the band."""
    guesses = []
    for index in range(count + 1):
        place = Vector(start).lerp(Vector(end), index / count)
        guesses.append(field.at(place.y, field.across(place.y, place.x), 0.02))
    front = len(guesses)
    if nape is not None:
        turn = field.across(end[1], end[0])
        last = 180.0 if turn > 0.0 else -180.0
        for index in range(1, count // 2 + 1):
            part = index / (count // 2)
            guesses.append(field.at(mix(end[1], nape, part), mix(turn, last, part), 0.02))
    for _ in range(2):
        guesses = [guesses[0]] + [(guesses[index - 1] + guesses[index] * 2.0 + guesses[index + 1]) / 4.0
                                  for index in range(1, len(guesses) - 1)] + [guesses[-1]]
    laid = body.lay(guesses, 0.0, onto)
    points = [place + normal * (pad + lift * bump(index / front, 0.6, 0.45)) for index, (place, normal) in enumerate(laid)]
    normals = [normal for _, normal in laid]
    made = band(points, normals, width, thick, material, name, bevel=thick * 0.3)
    if stitch is None:
        return made
    sewn = ribbon([point + normal * thick for point, normal in zip(points, normals)], normals, stitch[1], stitch[0], name + 'Stitch')
    return kit.join([made, sewn], name)


def mouth(field, along, outer, inner, depth, material, name='Mouth', columns=18):
    """The dark inside of the open end of a sleeve or a trouser leg: a funnel from its edge back to the limb."""
    def point(u, v):
        """A point of the funnel."""
        return field.at(along - depth * v, u * 360.0, mix(outer, inner, v ** 0.7))

    return sheet(point, columns, [0.0, 0.5, 1.0], material, name, closed=True, inside=field.middle(along - depth * 3.0), smooth=80.0)


def sandals(body, material, name='Sandal', pad=0.0085):
    """The ties of straw sandals over socks: two cords from between the toes back over the foot to a loop
    around the heel."""
    for side, sign in (('l', 1.0), ('r', -1.0)):
        calf_bone, foot_bone = 'calf_' + side, 'foot_' + side
        ankle, ball = body.joint(foot_bone), body.joint('ball_' + side)
        toe = min(vertex.co.y for vertex, info in zip(body.base.data.vertices, body.info) if 'body' in info and info.get('ball_' + side, 0.0) > 0.5)
        start, end = Vector((ankle.x, ankle.y - 0.02, body.floor + 0.03)), Vector((ball.x, toe - 0.008, body.floor + 0.02))
        foot = body.span('foot_' + side, start, end, UP, (sign, 0.0, 0.0), (foot_bone, 'ball_' + side, calf_bone))
        reach = (end - start).length
        ties = []
        for turn in (-1.0, 1.0):
            line = [foot.at(mix(reach * 0.86, reach * 0.3, part), turn * 100.0 * ease(0.0, 1.0, part) ** 0.8, pad) for part in (0.0, 0.25, 0.5, 0.75, 1.0)]
            ties.append(cord(line, 0.0032, material, name + 'Tie', sides=5))
        ring = [foot.at(reach * 0.3 - 0.012 * math.cos(math.radians(angle)), angle, pad) for angle in range(-100, 101, 20)]
        ties.append(cord(ring, 0.0032, material, name + 'Loop', sides=5))
        body.follow(kit.join(ties, name + 'Ties' + side), bones=(foot_bone, 'ball_' + side))


def arm(body, side):
    """The outline of a whole arm from the shoulder to the wrist, for a sleeve that is loose around it."""
    upper, lower = 'upperarm_' + side, 'lowerarm_' + side
    return body.span('arm_' + side, body.joint(upper), body.joint('hand_' + side), body.arm_out(side), FRONT, (upper, lower), low=-0.04, least=0.35)


def carried(body, side, blend=0.06):
    """Tells what a point of a loose sleeve follows: the upper arm, and the forearm beyond the elbow."""
    upper, lower = 'upperarm_' + side, 'lowerarm_' + side
    shoulder, elbow, wrist = body.joint(upper), body.joint(lower), body.joint('hand_' + side)
    axis = (wrist - shoulder).normalized()
    bend = (elbow - shoulder).dot(axis)

    def weights(co):
        """What a point follows."""
        fore = ease(bend - blend, bend + blend, (co - shoulder).dot(axis))
        return {upper: 1.0 - fore, lower: fore}

    return weights


def sleeve(body, side, name, material, first=0.055, last=0.9, pad=0.004, wide=0.03, hang=0.17, turn=-105.0, flat=0.45, folds=0.006,
           count=5.0, lining=None, trim=None, rim=0.004, columns=28, rows=16, seed=0.0, stitch=None):
    """A wide sleeve from a seam on the upper arm (in meters from the shoulder) to a place before the wrist (a
    part of the arm): loose around the arm, with a pocket that hangs from it, deeper toward its open end. The
    pocket turns with the arm, so it hangs toward an angle around it: toward the elbow, which is down when
    the arm is bent and behind it when it is let down. Folds run down the pocket and wind around the arm
    above it. A trim is a material and a width: the band around the open end. A stitch is a material with
    holes and a width: embroidery around the middle of that band."""
    field = arm(body, side)
    start, end = first, (body.joint('hand_' + side) - body.joint('upperarm_' + side)).length * last
    way = field.toward(turn)
    across = field.axis.cross(way)
    materials = [material]
    edge = 2.0
    marks = steps(rows)
    if trim is not None:
        edge = 1.0 - trim[1] / (end - start)
        marks = [edge * index / (rows - 1) for index in range(rows)] + [1.0]
        materials.append(trim[0])

    def point(u, v):
        """A point of the sleeve."""
        along, angle = mix(start, end, v), u * 360.0
        low = (0.5 + 0.5 * math.cos(math.radians(angle - turn))) ** 1.6
        drift = noise.noise(Vector((v * 3.0, seed * 2.7, 0.0)))
        wave = math.sin(2.0 * math.pi * (v * count + 0.12 * math.sin(math.radians(angle)) + 0.3 * drift) + seed)
        wound = math.sin(2.0 * math.pi * (v * count * 1.6 + angle / 180.0 + 0.4 * drift) + 2.0 * seed)
        fold = folds * (wave * low ** 0.6 * ease(0.05, 0.4, v) + 0.45 * wound * (1.0 - low) * ease(0.08, 0.3, v) * ease(1.0, 0.85, v))
        out = field.toward(angle) * (field.radius(along, angle) + pad + wide * ease(0.0, 0.5, v) + fold + (0.0015 if v > edge else 0.0))
        out -= across * out.dot(across) * flat * low * ease(0.1, 0.6, v)
        return field.middle(along) + out + way * hang * ease(0.06, 0.62, v) * low

    made = sheet(point, columns, marks, materials, name, closed=True, rim=rim, both=True, lining=lining,
                 inside=field.middle((start + end) / 2.0) + way * hang * 0.3, smooth=70.0,
                 slot=(lambda u, v: 1 if v > edge else 0) if trim is not None else None)
    if stitch is not None and trim is not None:
        at = (1.0 + edge) / 2.0
        line = [point(index / 40.0, at) for index in range(40)]
        middle = sum(line, Vector()) / len(line)
        normals = [((place - middle) - field.axis * (place - middle).dot(field.axis)).normalized() for place in line]
        body.bind(ribbon(line, normals, stitch[1], stitch[0], name + 'Stitch', lift=0.0022, closed=True), carried(body, side))
    return body.bind(made, carried(body, side))


def hood(body, name, material, onto, lining=None, trim=None, loose=0.034, peak=0.07, low=0.06, rim=0.004, columns=40, seed=0.0):
    """A hood that is drawn up over the head: it stands off the head, comes forward around the face, hangs in a
    point at the back, and falls from the jaw onto what is worn over the shoulders (a surface made with cover),
    which it covers for a length down from its upper edge, in folds. It is open around the face and down to
    the collarbones. A trim is a material and a width: the band along that opening. Returns the measures of
    the head it was made around."""
    dome = Dome(body, wide=loose, deep=loose, top=loose)
    brim, jaw = dome.eye + 0.078, dome.chin + 0.02
    middle = body.trunk().middle(body.joint('neck_01').z)
    levels = [dome.top, dome.top - 0.004, dome.top - 0.013, dome.top - 0.026, brim + 0.022, brim, brim - 0.022, dome.eye + 0.018, dome.eye - 0.02, dome.eye - 0.055,
              (dome.eye - 0.055 + jaw) / 2.0, jaw]
    falls = [0.2, 0.42, 0.66, 0.86, 1.0]
    heights = levels + [jaw] * len(falls)
    fallen = [0.0] * len(levels) + falls
    gaps = [(brim, 0.0), (brim - 0.022, 30.0), (dome.eye, 41.0), (jaw, 39.0)]
    allowed = ('neck_01', 'spine_03', 'spine_02', 'clavicle_l', 'clavicle_r', 'upperarm_l', 'upperarm_r')

    def row(v):
        """The height of a row, and the part of the way it has fallen from the jaw to the shoulders."""
        at = clamp(v) * (len(heights) - 1)
        index = min(int(at), len(heights) - 2)
        return mix(heights[index], heights[index + 1], at - index), mix(fallen[index], fallen[index + 1], at - index)

    def gap(height, fall):
        """How far from the front the edge of the opening is, in degrees."""
        if fall > 0.0:
            return mix(gaps[-1][1], 20.0, fall ** 1.3)
        if height >= gaps[0][0]:
            return 0.0
        for (high, wide), (below, narrow) in zip(gaps, gaps[1:]):
            if height >= below:
                return mix(wide, narrow, (high - height) / (high - below))
        return gaps[-1][1]

    def reach(turn):
        """The place on the shoulders that is a length down from the upper edge of what is worn there, at an angle from the front."""
        angle = math.radians(turn)
        way = Vector((math.sin(angle), -math.cos(angle), 0.0))
        side = abs((turn + 180.0) % 360.0 - 180.0)
        far = low * (0.75 + 0.25 * ease(30.0, 90.0, side) + 0.3 * ease(100.0, 180.0, side))
        before, gone = None, 0.0
        for index in range(100):
            hit = onto.ray_cast(middle + way * (0.03 + 0.004 * index) + UP * 0.2, -UP, 0.8)[0]
            if hit is None:
                if before is not None:
                    break
                continue
            if before is not None:
                step = (hit - before).length
                if gone + step >= far:
                    return before.lerp(hit, (far - gone) / step)
                gone += step
            before = hit
        return before

    ring = [reach(index * 4.0) for index in range(90)]
    for _ in range(2):
        ring = [(ring[index - 1] + ring[index] * 2.0 + ring[(index + 1) % 90]) / 4.0 for index in range(90)]
    seats = []
    for index, guess in enumerate(ring):
        place, normal = onto.find_nearest(guess)[:2]
        angle = math.radians(index * 4.0)
        seats.append((place, -normal if normal.dot(Vector((math.sin(angle), -math.cos(angle), 0.8))) < 0.0 else normal))

    def seat(turn):
        """Where the hood ends on the shoulders at an angle from the front, and the direction that leaves them there."""
        at = (turn % 360.0) / 4.0
        first, second = seats[int(at) % 90], seats[(int(at) + 1) % 90]
        return first[0].lerp(second[0], at - int(at)), first[1].lerp(second[1], at - int(at)).normalized()

    def point(u, v):
        """A point of the hood."""
        height, fall = row(v)
        open_to = gap(height, fall)
        turn = mix(open_to, 360.0 - open_to, u)
        side = abs((turn + 180.0) % 360.0 - 180.0)
        tip = ease(100.0, 180.0, side) ** 1.2 * bump(height, dome.crown + 0.012, 0.09)
        crumple = 0.004 * noise.noise(Vector((turn * 0.03, height * 14.0, seed)))
        wave = math.sin(math.radians(turn) * 8.0 + seed)
        fold = 0.005 * wave * ease(jaw + 0.06, jaw, height)
        wall = dome.wall(turn, height, peak * tip + 0.022 * ease(80.0, 0.0, side) * bump(height, brim, 0.1) + fold + crumple)
        wall.y -= 0.032 * ease(100.0, 35.0, side) * ease(jaw - 0.06, jaw + 0.02, height)
        wall.z = height - 0.04 * tip
        if fall <= 0.0:
            return wall
        place, normal = seat(turn)
        end = place + normal * (0.0075 + 0.006 * (0.5 + 0.5 * wave))
        out = Vector((wall.x - middle.x, wall.y - middle.y, 0.0)).normalized()
        return wall.lerp(end, fall) + (out + normal).normalized() * 0.012 * math.sin(math.pi * fall) * (0.65 + 0.35 * wave)

    def weights(co):
        """What a point follows: the head, and where it lies on the shoulders what they follow there."""
        head = max(ease(jaw - 0.005, jaw + 0.01, co.z), ease(0.012, 0.06, (onto.find_nearest(co)[0] - co).length))
        found = {bone: value for bone, value in body.near(co).items() if bone in allowed}
        total = sum(found.values())
        result = {bone: value / total * (1.0 - head) for bone, value in found.items()} if total > 1e-5 else {'spine_03': 1.0 - head}
        result['head'] = head
        return result

    marks = [index / (len(heights) - 1.0) for index in range(len(heights))]
    inside = Vector((0.0, dome.middle, dome.eye))
    made = sheet(point, columns, marks, material, name, rim=rim, both=True, lining=lining, inside=inside, smooth=70.0)
    if trim is not None:
        start = marks[levels.index(brim)]
        rows = [start + (1.0 - start) * index / 16.0 for index in range(17)]
        line = [(0.03, v) for v in reversed(rows)] + [(0.97, v) for v in rows[1:]]

        def away(u, v):
            """The direction that leaves the hood at a place."""
            result = (point(u + 0.01, v) - point(u - 0.01, v)).cross(point(u, min(1.0, v + 0.01)) - point(u, max(0.0, v - 0.01)))
            return (-result if result.dot(point(u, v) - inside) < 0.0 else result).normalized()

        edge = band([point(u, v) for u, v in line], [away(u, v) for u, v in line], trim[1], 0.0022, trim[0], name + 'Edge', bevel=0.0007)
        body.bind(edge, weights)
    body.bind(made, weights)
    return dome
