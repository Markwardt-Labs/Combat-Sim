"""Supports characters.py and is not run directly. The samurai: an armor of lacquered lames that are laced together,
over a coat and wide trousers, with armored sleeves, thigh and shin guards, a ribbed helmet with a crest and a
half mask.
"""
import math

from mathutils import Matrix, Vector

import kit
from characters_body import ARMS, Body, FEET, FRONT, HEAD, LEGS, TORSO, UP, bump, ease, mix, share
from characters_cloth import creases, drape, fall, sandals, sash, shoes, tail, trousers
from characters_plate import dots, kabuto, lames, shell, strap
from characters_shapes import band, block, circle, cord, facing, laces, studs

PLATE, IRON, LACE, CLOTH, PAD, MAIL, GILT, SASH, STRAW, CORD = ('LacquerWorn', 'IronDark', 'LacingRed', 'ClothNight', 'Gambeson', 'Chainmail', 'Brass',
                                                                'CottonPale', 'Straw', 'SilkRed')


def under(body):
    """What is worn under the armor: a coat with sleeves, wide trousers gathered below the knees, a cloth over
    the head, and split-toed socks in straw sandals."""
    waist = body.joint('spine_01').z
    folds = {'l': creases(body, 'l', 0.006, 0.05, seed=1.0), 'r': creases(body, 'r', 0.006, 0.05, seed=2.0)}
    body.cut('Coat', 'helper-tights', lambda co, w: share(w, TORSO + ARMS) > 0.5 and co.z > waist - 0.06, CLOTH, grow=0.004,
             fold=lambda co, w: folds['l' if co.x > 0.0 else 'r'](co, w) * ease(0.6, 0.95, share(w, ARMS)))
    wide = trousers(body, 'Trousers', CLOTH, 0.095, pad=0.008, puff=0.007, folds=0.0045, count=9, seat=0.006)
    shoes(body, 'Sock', CLOTH, top=0.04, grow=0.005, sole=STRAW, welt=0.013)
    for side in ('l', 'r'):
        calf_bone, ankle = 'calf_' + side, body.joint('foot_' + side)
        body.cut('Legging' + side, 'helper-tights', lambda co, w, calf_bone=calf_bone, ankle=ankle: share(w, (calf_bone,)) > 0.4 and co.z > ankle.z + 0.005,
                 CLOTH, grow=0.003)
    sandals(body, STRAW)
    return wide


def cuirass(body):
    """The body armor: lames around the trunk that overlap upward and are laced in pairs of cords, taller plates
    over the chest and the back, the straps over the shoulders and the bow that hangs on the back."""
    trunk = body.trunk()
    waist, neck, shoulder = body.joint('spine_01').z, body.joint('neck_01').z, body.joint('upperarm_l').z
    low, arm = waist - 0.03, shoulder - 0.125
    barrel = trunk.taut(low - 0.02, shoulder - 0.05)
    made = []
    for plate, part in lames(barrel, 'Do', PLATE, 4, arm, low, 0.0, 360.0, 0.0115, step=0.0048, overlap=0.012, columns=48, up=True, closed=True,
                             laces=(LACE, 0.017, [(index + 0.5) / 14.0 for index in range(14)])):
        made.append(body.rigid(plate, {'spine_03': 0.6 * (1.0 - part) ** 2, 'spine_01': 0.7 * part ** 2,
                                       'spine_02': 1.0 - 0.6 * (1.0 - part) ** 2 - 0.7 * part ** 2}))
    upper = {'spine_03': 0.8, 'spine_02': 0.2}
    for name, turn, wide, top in (('Chest', 0.0, 30.0, neck - 0.066), ('Nape', 180.0, 38.0, neck - 0.032)):
        for plate, part in lames(barrel, 'Do' + name, PLATE, 2, shoulder - 0.04, arm + 0.01, lambda part: turn - wide - 1.0 - 9.0 * part,
                                 lambda part: turn + wide + 1.0 + 9.0 * part, 0.0185, step=0.004, overlap=0.011, columns=18, up=True, rise=-0.006,
                                 laces=(LACE, 0.017, (0.1, 0.3, 0.5, 0.7, 0.9))):
            body.rigid(plate, upper)

        def place(u, v, turn=turn, wide=wide, top=top):
            """The place of a point of the plate at the top of the chest or of the back, whose upper edge dips in the middle."""
            dip = 0.024 * bump(u, 0.5, 0.36) if turn == 0.0 else 0.008 * bump(u, 0.5, 0.5)
            return mix(shoulder - 0.05, top - dip, v), turn + mix(-wide, wide, u) * (1.0 - 0.4 * v)

        def stand(u, v):
            """How far that plate stands off: under the lame below it, and flatter than the chest."""
            return 0.0175 + 0.004 * v - 0.006 * math.sin(math.pi * u)

        plate = shell(barrel, 'Do' + name + 'Top', PLATE, place, stand, 18, [0.0, 0.1, 0.4, 0.7, 0.92, 1.0])
        edge = [index / 14.0 for index in range(15)]
        gilt = band([barrel.at(*place(u, 0.97), stand(u, 0.97) + 0.0012) for u in edge], [barrel.normal(*place(u, 0.97)) for u in edge], 0.009, 0.0026, GILT,
                    name + 'Edge', bevel=0.0008)
        heads = studs(dots(barrel, [place(u, 0.3) for u in (0.12, 0.88)], 0.0165), 0.0042, GILT, name + 'Rivets', sides=8)
        body.rigid(kit.join([plate, gilt, heads], 'Do' + name + 'Top'), upper)
    for sign in (-1.0, 1.0):
        start = barrel.at(neck - 0.072, sign * 21.0, 0.0)
        end = barrel.at(neck - 0.045, 180.0 - sign * 28.0, 0.0)
        path = [start.lerp(end, index / 11.0) + UP * 0.075 * math.sin(math.pi * index / 11.0) for index in range(12)]
        laid = body.lay(path, 0.0135)
        strap_over = band([point for point, _ in laid], [normal for _, normal in laid], 0.042, 0.0045, PLATE, 'ShoulderStrap', bevel=0.0012)
        toggle = block((0.007, 0.007, 0.024), facing(laid[1][0] + laid[1][1] * 0.007, laid[1][1], laid[2][0] - laid[0][0]), GILT, 'Toggle', bevel=0.002)
        loop = cord([laid[1][0] + laid[1][1] * 0.006 + Vector((offset, 0.0, 0.0)) + (laid[0][0] - laid[1][0]) * reach
                     for offset, reach in ((-0.008, 0.0), (-0.01, 1.4), (0.0, 2.0), (0.01, 1.4), (0.008, 0.0))], 0.0026, CORD, 'ToggleLoop', sides=5)
        body.follow(kit.join([strap_over, toggle, loop], 'ShoulderStrap'), bones=('spine_03', 'clavicle_l', 'clavicle_r'))
    ring_at, away = barrel.at(shoulder - 0.085, 180.0, 0.0185), barrel.normal(shoulder - 0.085, 180.0)
    side = Vector((1.0, 0.0, 0.0))
    bow = [cord(circle(ring_at + away * 0.004, away, 0.012, 10), 0.003, GILT, 'BowRing', sides=5, closed=True)]
    for sign in (-1.0, 1.0):
        loop = [ring_at + away * 0.006 - UP * 0.014 + side * sign * 0.062 * math.sin(math.pi * part) + UP * 0.022 * math.sin(2.0 * math.pi * part)
                for part in (0.0, 0.12, 0.3, 0.5, 0.7, 0.88, 1.0)]
        bow.append(cord(loop, 0.0042, CORD, 'BowLoop', sides=5))
        fall_line = [ring_at + away * (0.006 + 0.004 * part) - UP * (0.014 + 0.13 * part) + side * sign * (0.006 + 0.026 * part ** 0.7) for part in (0.0, 0.3, 0.6, 1.0)]
        bow.append(cord(fall_line, 0.0038, CORD, 'BowFall', sides=5))
        bow.append(kit.lathe([(0.0, -0.04), (0.011, -0.038), (0.009, -0.004), (0.0, 0.0)], 8, CORD, name='BowTassel', matrix=Matrix.Translation(fall_line[-1])))
    bow.append(kit.sphere(1.0, at=ring_at + away * 0.007 - UP * 0.014, mat=CORD, segments=8, rings=5, scale=(0.012, 0.008, 0.012), name='BowKnot'))
    body.rigid(kit.join(bow, 'Bow'), upper)
    return low, made


def tassets(body, low, made):
    """The skirt of the armor: seven panels of laced lames that hang from the body armor on long cords, and the
    sash that is tied over it."""
    waist = body.joint('spine_01').z
    hung = body.lower().hung(waist)
    weights = drape(body, swing=0.85)
    top = low - 0.045
    for index in range(7):
        middle = 180.0 + (index - 3) * 360.0 / 7.0
        first, last = middle - 21.0, middle + 21.0
        rows = lames(hung, 'Tasset%d' % index, PLATE, 5, top, top - 0.2, first, last, 0.019, step=0.004, flare=0.0028, overlap=0.01, columns=8, up=True,
                     both=True, laces=(LACE, 0.016, (0.12, 0.5, 0.88)))
        for plate, part in rows:
            place = hung.at(mix(top, top - 0.2, (part * 4.0 + 0.5) / 5.0), middle, 0.02)
            body.rigid(plate, {bone: value for bone, value in weights(place).items() if value > 0.001})
        knots = dots(hung, [(top - 0.2 + 0.016, mix(first, last, (column + 0.5) / 5.0)) for column in range(5)], 0.0315)
        body.rigid(studs(knots, 0.0046, CORD, 'TassetKnots%d' % index, sides=4, tall=0.5),
                   {bone: value for bone, value in weights(hung.at(top - 0.19, middle, 0.02)).items() if value > 0.001})
        ties = laces(lambda u, v, first=first, last=last: hung.at(mix(low + 0.012, top - 0.012, v), mix(first, last, u), mix(0.0135, 0.0225, v)),
                     (0.12, 0.31, 0.5, 0.69, 0.88), 0.016, LACE, 'TassetTies%d' % index, inside=hung.middle(top))
        body.bind(ties, weights)
    around = body.around(made[-2:], low - 0.005, low + 0.09, 'sash')
    height = low + 0.032
    wound = [sash(around, lambda angle: height + 0.004 * math.cos(math.radians(angle)), 0.05, SASH, 'Sash', thick=0.005, seed=4.0)]
    at, out = around.at(height, -18.0, 0.008), around.normal(height, -18.0)
    wound.append(kit.sphere(1.0, at=at + out * 0.004, mat=SASH, segments=8, rings=5, scale=(0.022, 0.015, 0.024), name='SashKnot'))
    body.rigid(kit.join(wound, 'Sash'), {'spine_01': 0.6, 'pelvis': 0.4})
    for index, (angle, length, drift) in enumerate(((-23.0, 0.15, -4.0), (-12.0, 0.12, 5.0))):
        body.bind(tail(hung, height - 0.012, angle, length, 0.034, 0.034, SASH, 'SashEnd%d' % index, drift=drift, flare=0.012, seed=index + 3.0), weights)


def shoulders(body):
    """The shoulder guards: six laced lames that hang over each upper arm."""
    for side in ('l', 'r'):
        clavicle, upper_bone = 'clavicle_' + side, 'upperarm_' + side
        upper = body.limb(upper_bone)
        rows = lames(upper, 'Sode' + side, PLATE, 6, 0.0, 0.205, -74.0, 74.0, 0.029, step=0.0035, flare=0.0006, overlap=0.009, columns=10, up=True,
                     both=True, rise=-0.01, laces=(LACE, 0.016, (0.08, 0.29, 0.5, 0.71, 0.92)))
        for plate, part in rows:
            body.rigid(plate, {clavicle: 0.4 * (1.0 - part) ** 2, upper_bone: 1.0 - 0.4 * (1.0 - part) ** 2})
        knots = dots(upper, [(0.205 - 0.014, mix(-74.0, 74.0, (column + 0.5) / 6.0)) for column in range(6)], 0.0295)
        body.rigid(studs(knots, 0.0045, CORD, 'SodeKnots' + side, sides=4, tall=0.5), {upper_bone: 1.0})


def sleeves(body):
    """The armored sleeves: mail and splints over the forearms, a plate at each elbow and one over the back of each hand."""
    for side, sign in (('l', 1.0), ('r', -1.0)):
        upper_bone, lower_bone, hand_bone = 'upperarm_' + side, 'lowerarm_' + side, 'hand_' + side
        shoulder, elbow, wrist = body.joint(upper_bone), body.joint(lower_bone), body.joint(hand_bone)
        lower = body.limb(lower_bone)
        long_lower = (wrist - elbow).length
        parts = [shell(lower, 'SleeveMail' + side, MAIL, lambda u, v: (mix(0.04, long_lower - 0.015, v), mix(-104.0, 104.0, u)), lambda u, v: 0.0068, 14, 8,
                       rim=0.002)]
        for angle in (-78.0, -39.0, 0.0, 39.0, 78.0):
            parts.append(shell(lower, 'Splint' + side, IRON, lambda u, v, angle=angle: (mix(0.05, long_lower - 0.028, v), angle + mix(-12.0, 12.0, u)),
                               lambda u, v: 0.0092 + 0.0022 * math.sin(math.pi * u), 2, [0.0, 0.05, 0.5, 0.95, 1.0], rim=0.002))
            parts.append(studs(dots(lower, [(0.062, angle), (long_lower - 0.04, angle)], 0.0112), 0.003, GILT, 'SplintRivets'))
        for along in (0.045, long_lower - 0.02):
            parts.append(strap(lower, along, 0.0, 360.0, 0.0085, 0.011, CORD, 'SleeveTie' + side, thick=0.003, count=14))
        body.rigid(kit.join(parts, 'Sleeve' + side), {lower_bone: 1.0})
        axis, fore = (elbow - shoulder).normalized(), (wrist - elbow).normalized()
        along = (axis + fore).normalized()
        out = body.arm_out(side)
        bend = body.span('elbow_' + side, elbow - along * 0.09, elbow + along * 0.09, out, FRONT, (upper_bone, lower_bone))
        at, away = bend.at(0.09, -90.0, 0.0085), bend.normal(0.09, -90.0)
        guard = kit.lathe([(0.0, 0.0), (0.03, 0.0), (0.026, 0.003), (0.012, 0.01), (0.0, 0.012)], 12, IRON, name='ElbowPlate' + side, smooth=40.0,
                          matrix=facing(at, away) @ Matrix.Rotation(math.radians(-90.0), 4, 'X'))
        body.rigid(guard, {upper_bone: 0.5, lower_bone: 0.5})
        body.cut('HandGuard' + side, 'body', lambda co, w, side=side: sum(value for bone, value in w.items() if bone.endswith('_' + side)) > 0.5
                 and w.get('hand_' + side, 0.0) > 0.45, PLATE, grow=0.0042, smooth=0, rim=0.002, facing=lambda co, w, normal, out=out: normal.dot(out) > 0.3)


def legs(body, wide):
    """The thigh guards of laced lames, the quilted knee pads, and the shin guards of splints on mail."""
    for side, sign in (('l', 1.0), ('r', -1.0)):
        thigh_bone, calf_bone = 'thigh_' + side, 'calf_' + side
        hip, knee, ankle = body.joint(thigh_bone), body.joint(calf_bone), body.joint('foot_' + side)
        leg, loose = fall(body, side)
        bend = (knee - hip).dot(leg.axis)
        rows = lames(loose, 'ThighGuard' + side, PLATE, 5, 0.13, bend - 0.065, -66.0, 82.0, 0.0225, step=0.003, overlap=0.008, columns=10, up=True,
                     laces=(LACE, 0.016, (0.1, 0.37, 0.63, 0.9)))
        for plate, part in rows:
            body.rigid(plate, {thigh_bone: 1.0})
        calf = body.limb(calf_bone)
        long_calf = (ankle - knee).length
        baggy = body.outline(knee, ankle, FRONT, (sign, 0.0, 0.0), objects=[wide[1 if side == 'l' else 2]], low=-0.1, high=0.1, step=0.008)

        def flap(u, v, baggy=baggy):
            """The place of a point of the quilted flap that stands up from a shin guard in front of the knee."""
            return mix(0.085, -0.075 + 0.03 * abs(2.0 * u - 1.0) ** 2.2, v), mix(-62.0, 62.0, u) * (1.0 - 0.25 * v)

        pad = shell(baggy, 'KneePad' + side, PAD, flap, lambda u, v: 0.004 + 0.004 * math.sin(math.pi * u) * math.sin(math.pi * v), 12, 8, rim=0.005)
        body.rigid(pad, {calf_bone: 0.8, thigh_bone: 0.2})
        parts = [shell(calf, 'ShinMail' + side, MAIL, lambda u, v: (mix(0.07, long_calf - 0.03, v), mix(-100.0, 100.0, u)), lambda u, v: 0.0072, 16, 8, rim=0.002)]
        for angle in (-78.0, -52.0, -26.0, 0.0, 26.0, 52.0, 78.0):
            parts.append(shell(calf, 'ShinSplint' + side, IRON, lambda u, v, angle=angle: (mix(0.075, long_calf - 0.04, v), angle + mix(-9.5, 9.5, u)),
                               lambda u, v: 0.0098 + 0.0022 * math.sin(math.pi * u), 2, [0.0, 0.04, 0.5, 0.96, 1.0], rim=0.002))
            parts.append(studs(dots(calf, [(0.088, angle), (long_calf - 0.052, angle)], 0.0118), 0.003, GILT, 'ShinRivets'))
        for along in (0.1, long_calf - 0.07):
            parts.append(strap(calf, along, 0.0, 360.0, 0.0122, 0.012, CORD, 'ShinTie' + side, thick=0.003, count=16))
        body.rigid(kit.join(parts, 'ShinGuard' + side), {calf_bone: 1.0})


def samurai():
    """The samurai."""
    body = Body('Samurai', {'gender': 1.0, 'age': 0.5, 'muscle': 0.7, 'weight': 0.5, 'height': 0.5}, {'asian': 1.0, 'caucasian': 0.0, 'african': 0.0},
                'young_asian_male', 0.006186127662658691)
    wide = under(body)
    low, made = cuirass(body)
    tassets(body, low, made)
    shoulders(body)
    sleeves(body)
    legs(body, wide)
    dome, rim = kabuto(body, PLATE, IRON, LACE, GILT, CORD)
    body.cut('HeadCloth', 'body', lambda co, w: w.get('head', 0.0) > 0.5 and (co.y > dome.middle - 0.03 or co.z > rim - 0.03), CLOTH, grow=0.0025,
             holes=[[((0.0, dome.middle - 0.004, 0.0), FRONT), ((0.0, 0.0, rim - 0.006), -UP)]])
    body.hide(lambda co, w: share(w, TORSO + ARMS + LEGS + FEET) > 0.5 and share(w, HEAD) < 0.2)
    return body.finish()
