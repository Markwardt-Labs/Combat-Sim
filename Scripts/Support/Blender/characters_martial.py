"""Supports characters.py and is not run directly. The martial artist: a woman in a wrapped jacket over an
under-shirt, with a sash tied at the hip, loose trousers bound at the shins, wrapped hands and cloth shoes.
"""
import math

from mathutils import Vector

import kit
from characters_body import ARMS, Body, FEET, FRONT, HEAD, LEGS, TORSO, UP, UPPER_ARMS, ease, fingers, hands, mix, share
from characters_cloth import Wrapping, collar, creases, drape, gathers, loose, mouth, sash, shoes, skirt, tail, trousers, wrap
from characters_gear import bun
from characters_plate import shell, strap
from characters_shapes import band, circle, cord

RED, TRIM, BLACK, PALE, WHITE = 'JacketRed', 'TrimBlack', 'CottonBlack', 'CottonPale', 'CottonWhite'


def jacket(body, wrapping):
    """The jacket: a body that is pulled tight by the sash, the under-shirt that shows at the neck, the collar
    bands that cross over the chest, and the hem that hangs below the sash in four panels."""
    trunk = body.trunk()
    neck, tie, shoulder = wrapping.neck, wrapping.tie, body.joint('upperarm_l')
    taut = trunk.taut(tie, shoulder.z - 0.02)
    holes = [wrapping.opening(), [((0.0, 0.0, neck + 0.03), UP)], [((0.0, 0.0, tie - 0.025), -UP)]]
    for side, sign in (('l', 1.0), ('r', -1.0)):
        joint, elbow = body.joint('upperarm_' + side), body.joint('lowerarm_' + side)
        axis = (elbow - joint).normalized()
        above = (UP - axis * UP.dot(axis)).normalized()
        under = joint - above * (body.limb('upperarm_' + side).radius(0.04, 180.0) + 0.014)
        holes.append([(joint - Vector((sign * 0.012, 0.0, 0.0)), (sign, 0.0, 0.0)), (under, above)])
    vest = body.cut('Jacket', 'helper-tights', lambda co, w: share(w, TORSO + UPPER_ARMS) > 0.5 and co.z > tie - 0.07, RED, grow=0.006,
                    rim=0.004, shape=loose(body, taut, 0.008, shoulder.z - 0.04), holes=holes, fold=gathers(body, trunk, tie, 0.009, 15, 0.19))
    shirt = body.cut('Shirt', 'helper-tights', lambda co, w: share(w, TORSO) > 0.5 and co.z > neck - 0.22, WHITE, grow=0.0025, rim=0.003,
                     holes=[wrapping.opening(0.017), [((0.0, 0.0, neck + 0.022), UP)]])
    over, under = body.cover([vest]), body.cover([shirt])
    bands = [collar(body, taut, over, wrapping.edge(1.0, 0.013), wrapping.edge(0.0, 0.013), 0.034, TRIM, 'CollarLeft', lift=0.004, nape=neck + 0.01),
             collar(body, taut, over, wrapping.edge(0.42, 0.013, -1.0), wrapping.edge(0.0, 0.013, -1.0), 0.034, TRIM, 'CollarRight', nape=neck + 0.01),
             collar(body, trunk, under, wrapping.edge(0.5, -0.006), wrapping.edge(0.0, -0.006), 0.022, WHITE, 'ShirtLeft', thick=0.0025, lift=0.002,
                    nape=neck + 0.006),
             collar(body, trunk, under, wrapping.edge(0.5, -0.006, -1.0), wrapping.edge(0.0, -0.006, -1.0), 0.022, WHITE, 'ShirtRight', thick=0.0025,
                    nape=neck + 0.006)]
    seam = body.lay([trunk.at(mix(tie + 0.03, neck - 0.005, index / 9.0), 180.0, 0.03) for index in range(10)], 0.0006, over)
    bands.append(band([point for point, _ in seam], [normal for _, normal in seam], 0.007, 0.0016, RED, 'BackSeam'))
    body.follow(kit.join(bands, 'Collar'), bones=TORSO)

    hip = body.joint('thigh_l').z
    top, bottom = tie - 0.012, hip - 0.15
    panels = [skirt(body, 'HemBack', top, bottom, RED, pad=0.009, flare=0.012, pleats=9, depth=0.006, span=(97.0, 263.0), columns=30, rows=7,
                    trim=(TRIM, 0.02), edges=(TRIM, 0.018), seed=1.0),
              skirt(body, 'HemRight', top, bottom, RED, pad=0.008, flare=0.01, pleats=9, depth=0.005, span=(-97.0, -14.0), columns=16, rows=7,
                    trim=(TRIM, 0.02), edges=(TRIM, 0.018), seed=2.0),
              skirt(body, 'HemLeft', top, bottom, RED, pad=0.0125, flare=0.013, pleats=9, depth=0.006, span=(-40.0, 97.0), columns=26, rows=7,
                    trim=(TRIM, 0.02), edges=(TRIM, 0.018), seed=3.0)]
    return vest, panels


def sleeves(body):
    """The sleeves, which end on the forearms in turned-back cuffs, and the wrappings of the forearms and hands."""
    for side, sign in (('l', 1.0), ('r', -1.0)):
        clavicle, upper_bone, lower_bone, hand_bone = 'clavicle_' + side, 'upperarm_' + side, 'lowerarm_' + side, 'hand_' + side
        shoulder, elbow, wrist = body.joint(upper_bone), body.joint(lower_bone), body.joint(hand_bone)
        lower = body.limb(lower_bone)
        axis, fore = (elbow - shoulder).normalized(), (wrist - elbow).normalized()
        long_upper, long_lower = (elbow - shoulder).length, (wrist - elbow).length
        hem = long_lower * 0.52

        above = (UP - axis * UP.dot(axis)).normalized()
        under = shoulder - above * (body.limb(upper_bone).radius(0.04, 180.0) + 0.03)

        def near(co, w, shoulder=shoulder, under=under, above=above, sign=sign, upper_bone=upper_bone, lower_bone=lower_bone):
            """Whether a point of the body belongs to this sleeve: the arm, and the shoulder that the jacket leaves open."""
            return share(w, (upper_bone, lower_bone)) > 0.5 or ((co.x - shoulder.x) * sign > -0.06 and (co - under).dot(above) > 0.0
                                                                 and share(w, TORSO + UPPER_ARMS) > 0.5)

        def grow(co, w, shoulder=shoulder, axis=axis):
            """A sleeve lies close at the shoulder and widens toward its end."""
            return 0.0035 + 0.0085 * ease(0.03, 0.2, (co - shoulder).dot(axis))

        body.cut('Sleeve' + side, 'helper-tights', near, RED, grow=grow, rim=0.003, smooth=2,
                 holes=[[(shoulder - Vector((sign * 0.04, 0.0, 0.0)), (-sign, 0.0, 0.0))], [(elbow + fore * hem, fore)]],
                 fold=creases(body, side, 0.012, 0.055, seed=sign))
        cuff = shell(lower, 'Cuff' + side, TRIM, lambda u, v, hem=hem: (mix(hem - 0.042, hem + 0.004, v), u * 360.0),
                     lambda u, v: 0.0195 + 0.0015 * math.sin(math.pi * v), 22, [0.0, 0.08, 0.5, 0.92, 1.0], closed=True, both=True)
        dark = mouth(lower, hem + 0.002, 0.019, 0.003, 0.03, BLACK, 'SleeveMouth' + side)
        body.rigid(kit.join([cuff, dark], 'Cuff' + side), {lower_bone: 1.0})

        body.cut('ArmWrap' + side, 'helper-tights', lambda co, w, lower_bone=lower_bone: share(w, (lower_bone,)) > 0.35, PALE, grow=0.002, smooth=1)
        body.cut('HandWrap' + side, 'body',
                 lambda co, w, side=side: sum(value for bone, value in w.items() if bone.endswith('_' + side)) > 0.5 and hands(w) > 0.5 and fingers(w) < 0.3,
                 PALE, grow=0.0018, smooth=0)
        strips = [wrap(lower, hem - 0.01, long_lower - 0.004, 5.2, 0.03, 0.0048, PALE, 'ArmStrip' + side, start=40.0 * sign, hand=sign)]
        strips.append(strap(lower, long_lower - 0.012, 0.0, 360.0, 0.0062, 0.022, PALE, 'WristStrip' + side, thick=0.002, count=14))
        body.follow(kit.join(strips, 'ArmStrips' + side), bones=(lower_bone, hand_bone))
        out = body.arm_out(side)
        grip = body.joint('middle_01_' + side)
        palm = body.span('palm_' + side, wrist, grip, out, FRONT, (hand_bone,), source='body', least=0.4, step=0.006)
        reach = (grip - wrist).length
        bound = [strap(palm, reach * 0.84, 0.0, 360.0, 0.0028, 0.03, PALE, 'PalmStrip' + side, thick=0.002, count=16),
                 strap(palm, lambda angle: reach * (0.5 + 0.2 * math.cos(math.radians(angle - 60.0))), 0.0, 360.0, 0.0034, 0.026, PALE, 'PalmCross' + side,
                       thick=0.002, count=16)]
        body.rigid(kit.join(bound, 'PalmStrips' + side), {hand_bone: 1.0})


def waist(body, wrapping, vest, panels):
    """The sash: wound twice around the waist over the jacket and tied at the left hip, with its ends hanging."""
    tie = wrapping.tie
    around = body.around([vest] + panels, tie - 0.07, tie + 0.07, 'sash')
    wound = [sash(around, lambda angle: tie - 0.004 * math.cos(math.radians(angle - 40.0)), 0.074, TRIM, 'Sash', thick=0.0055, seed=1.0),
             sash(around, lambda angle: tie + 0.012 + 0.012 * math.cos(math.radians(angle - 40.0)), 0.04, TRIM, 'SashOver', pad=0.0045, thick=0.004, seed=2.0)]
    line = [around.at(tie + 0.004 + 0.006 * math.cos(math.radians(angle - 40.0)), angle, 0.0105) for angle in range(0, 360, 6)]
    wound.append(cord(line, 0.0032, PALE, 'SashCord', sides=5, closed=True))
    body.follow(kit.join(wound, 'Sash'), bones=('pelvis', 'spine_01', 'spine_02'))
    at, out = around.at(tie, 42.0, 0.011), around.normal(tie, 42.0)
    knot = [kit.sphere(1.0, at=at + out * 0.006, mat=TRIM, segments=10, rings=6, scale=(0.027, 0.02, 0.033), name='Knot'),
            kit.sphere(1.0, at=at + out * 0.012 + UP * 0.004, mat=TRIM, segments=8, rings=5, scale=(0.034, 0.012, 0.014), name='KnotBar')]
    body.follow(kit.join(knot, 'Knot'), bones=('pelvis', 'spine_01'), whole=True)
    hung = body.lower().hung(tie)
    for index, (angle, length, drift) in enumerate(((38.0, 0.34, -6.0), (50.0, 0.27, 7.0))):
        end = tail(hung, tie - 0.012, angle, length, 0.036, 0.02 + 0.004 * index, TRIM, 'SashEnd%d' % index, drift=drift, flare=0.012, seed=index + 1.0,
                   notch=0.05)
        body.bind(end, drape(body))


def legs(body):
    """The trousers, gathered below the knees into the wrappings of the shins, and the cloth shoes."""
    trousers(body, 'Trousers', BLACK, 0.16, pad=0.011, puff=0.009, folds=0.0075, count=8)
    shoes(body, 'Shoe', BLACK, top=0.035, grow=0.006, sole=WHITE, welt=0.011, fine=0)
    for side, sign in (('l', 1.0), ('r', -1.0)):
        calf_bone = 'calf_' + side
        calf = body.limb(calf_bone)
        long_calf = (body.joint('foot_' + side) - body.joint(calf_bone)).length
        ankle = body.joint('foot_' + side).z
        body.cut('ShinWrap' + side, 'helper-tights', lambda co, w, calf_bone=calf_bone, ankle=ankle: share(w, (calf_bone,)) > 0.4 and co.z > ankle + 0.005,
                 PALE, grow=0.0025)
        strips = [wrap(calf, 0.165, long_calf - 0.066, 6.5, 0.042, 0.0055, PALE, 'ShinStrip' + side, start=-30.0 * sign, hand=sign),
                  strap(calf, 0.162, 0.0, 360.0, 0.0085, 0.018, TRIM, 'ShinTie' + side, thick=0.003, count=16)]
        body.follow(kit.join(strips, 'ShinStrips' + side), bones=(calf_bone,))


def hair(body):
    """Her hair is drawn back and tied up in a knot at the back of the head, with a red ribbon around it."""
    low, high = body.head_box()
    body.prune(body.extras[-1], pick=lambda least, most: least.y < high.y - 0.02)
    away = Vector((0.0, 0.78, 0.62)).normalized()
    at = Vector((0.0, high.y + 0.006, high.z - 0.056)) + away * 0.022
    knot = [bun(at, away, 0.037, 'Hair_ponytail01')]
    base = at - away * 0.02
    rim = circle(base, away, 0.03, 12)
    knot.append(band(rim, [(point - base).normalized() for point in rim], 0.013, 0.003, RED, 'Ribbon', closed=True))
    for sign in (-1.0, 1.0):
        start = base - UP * 0.024 + Vector((sign * 0.008, 0.004, 0.0))
        points = [start, start + Vector((sign * 0.012, 0.012, -0.04)), start + Vector((sign * 0.021, 0.018, -0.085)),
                  start + Vector((sign * 0.024, 0.02, -0.125))]
        knot.append(band(points, Vector((0.0, 1.0, 0.25)).normalized(), [0.014, 0.015, 0.016, 0.012], 0.0016, RED, 'RibbonEnd'))
    body.rigid(kit.join(knot, 'HairKnot'), {'head': 1.0})


def martial_artist():
    """The martial artist."""
    body = Body('MartialArtist', {'gender': 0.0, 'age': 0.45, 'muscle': 0.65, 'weight': 0.4, 'height': 0.62, 'cupsize': 0.3, 'firmness': 0.6},
                {'asian': 1.0, 'caucasian': 0.0, 'african': 0.0}, 'young_asian_female', 0.005550861358642578, hair='ponytail01')
    wrapping = Wrapping(body)
    vest, panels = jacket(body, wrapping)
    sleeves(body)
    waist(body, wrapping, vest, panels)
    legs(body)
    hair(body)
    body.hide(lambda co, w: share(w, TORSO + ARMS + LEGS + FEET) > 0.5 and share(w, HEAD) < 0.2 and not wrapping.inside(co, 0.004))
    return body.finish()
