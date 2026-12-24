"""Supports characters.py and is not run directly. The knight: a late plate harness over mail and a padded jack,
with a red arming skirt, a sword belt and a closed helm.
"""
import math

from mathutils import Matrix, Vector

import kit
from characters_body import ARMS, Body, FRONT, LEGS, TORSO, UP, UPPER_ARMS, bump, ease, hands, mix, share
from characters_cloth import belt, shoes, skirt, tilted
from characters_plate import close_helm, dots, edged, keel, lames, lip, shell, strap
from characters_shapes import band, block, buckle, facing, sheet, studs

STEEL, WORN, LEATHER, BRASS = 'SteelDark', 'SteelWorn', 'LeatherBrown', 'Brass'


def padding(body):
    """What is worn under the plates: a padded jack, and mail over the shoulders and upper arms."""
    waist, knees, shoulder = body.joint('spine_01').z, body.joint('calf_l').z, body.joint('upperarm_l').z
    body.cut('Jack', 'helper-tights',
             lambda co, w: share(w, ARMS) > 0.5 or (share(w, TORSO + LEGS) > 0.5 and knees - 0.1 < co.z < waist + 0.15),
             'Gambeson', grow=0.003)
    body.cut('Mail', 'helper-tights',
             lambda co, w: (share(w, TORSO) > 0.5 and co.z > shoulder - 0.2) or share(w, UPPER_ARMS) > 0.5,
             'Chainmail', grow=0.0065)
    body.cut('Gloves', 'body', lambda co, w: hands(w) > 0.5, 'LeatherBlack', grow=0.0018, smooth=0)


def cuirass(body):
    """The breastplate with its plackart, the backplate with its lames, and the straps that hold them together."""
    trunk = body.trunk()
    waist, neck, shoulder = body.joint('spine_01').z, body.joint('neck_01').z, body.joint('upperarm_l').z
    low = waist - 0.005
    upper, middle, lower = {'spine_03': 0.75, 'spine_02': 0.25}, {'spine_02': 0.6, 'spine_01': 0.4}, {'spine_01': 0.65, 'spine_02': 0.35}

    def form(height, angle):
        """How far the breastplate stands off the chest: rounded out low at the front, with a keel down the middle."""
        part = (height - waist) / (neck - 0.08 - waist)
        front = max(0.0, math.cos(math.radians(angle))) ** 2
        return 0.011 + 0.014 * bump(part, 0.36, 0.6) * front + 0.0055 * keel(angle, 15.0) * (0.3 + 0.7 * bump(part, 0.4, 0.7))

    def top(angle):
        """The upper edge at the front: low at the throat, up to the straps and down under the arms."""
        side = abs(angle)
        if side < 28.0:
            return mix(neck - 0.082, neck - 0.06, ease(0.0, 28.0, side))
        return mix(neck - 0.06, shoulder - 0.105, ease(28.0, 80.0, side))

    def crest(angle):
        """The upper edge of the plackart: a point at the middle that falls away to the sides."""
        return waist + 0.065 + 0.13 * max(0.0, 1.0 - abs(angle) / 96.0) ** 1.7

    def breast(u, v):
        """The place of a point of the breastplate."""
        angle = -100.0 + 200.0 * u
        return mix(waist + 0.05, top(angle), v), angle

    def belly(u, v):
        """The place of a point of the plackart."""
        angle = -101.0 + 202.0 * u
        return mix(low, crest(angle), v), angle

    body.rigid(shell(trunk, 'Breast', STEEL, breast, lambda u, v: form(*breast(u, v)) - 0.005 * ease(0.2, 0.0, v) + 0.003 * ease(0.93, 1.0, v),
                     32, edged(14, 0.05)), upper)
    plackart = shell(trunk, 'Plackart', STEEL, belly,
                     lambda u, v: form(*belly(u, v)) + 0.0045 + 0.005 * ease(0.14, 0.0, v) + 0.0015 * ease(0.9, 1.0, v), 32, edged(9, 0.07))
    tip = [(trunk.at(crest(0.0) - 0.016, 0.0, form(crest(0.0) - 0.016, 0.0) + 0.005), FRONT)]
    tip += dots(trunk, [(low + 0.022, angle) for angle in (-78.0, -52.0, -26.0, 26.0, 52.0, 78.0)], 0.0165)
    body.rigid(kit.join([plackart, studs(tip, 0.0045, BRASS, 'PlackartRivets')], 'Plackart'), middle)

    def nape(angle):
        """The upper edge at the back."""
        side = abs(angle - 180.0)
        if side < 30.0:
            return mix(neck - 0.036, neck - 0.05, ease(0.0, 30.0, side))
        return mix(neck - 0.05, shoulder - 0.105, ease(30.0, 78.0, side))

    def chevron(angle, height):
        """An edge across the back that comes down to a point at the spine."""
        return waist + height - 0.075 * max(0.0, 1.0 - abs(angle - 180.0) / 82.0) ** 1.25

    def spine(height, angle):
        """How far the backplate stands off: swelling over the shoulder blades, with a channel down the spine."""
        side = abs(angle - 180.0)
        part = (height - waist) / (neck - waist)
        return 0.0105 + 0.004 * bump(side, 42.0, 34.0) * bump(part, 0.62, 0.3) - 0.003 * keel(side, 12.0) * bump(part, 0.45, 0.5)

    edges = [(nape, lambda angle: chevron(angle, 0.215)), (lambda angle: chevron(angle, 0.235), lambda angle: chevron(angle, 0.145)),
             (lambda angle: chevron(angle, 0.165), lambda angle: mix(chevron(angle, 0.075), low + 0.035, 0.45)),
             (lambda angle: mix(chevron(angle, 0.095), low + 0.055, 0.45), lambda angle: low)]
    for index, ((above, below), weights) in enumerate(zip(edges, (upper, upper, middle, lower))):
        def place(u, v, above=above, below=below):
            """The place of a point of a plate of the back."""
            angle = 99.0 + 162.0 * u
            return mix(below(angle), above(angle), v), angle

        plate = shell(trunk, 'Back%d' % index, STEEL if index == 0 else WORN, place,
                      lambda u, v, place=place, index=index: spine(*place(u, v)) - 0.0035 * index + 0.004 * (1.0 - v) + 0.003 * ease(0.93, 1.0, v) * (index == 0),
                      28, edged(12 if index == 0 else 5, 0.08))
        heads = dots(trunk, [(place(u, 0.25)[0], place(u, 0.25)[1]) for u in (0.1, 0.9)], 0.012 - 0.0035 * index + 0.003)
        body.rigid(kit.join([plate, studs(heads, 0.004, BRASS, 'BackRivets')], 'Back%d' % index), weights)
    for sign in (-1.0, 1.0):
        for height, weights in ((waist + 0.045, middle), (waist + 0.17, upper)):
            body.rigid(strap(trunk, height, sign * 84.0, sign * 116.0, 0.0165, 0.018, LEATHER, 'SideStrap', clasp=0.3, count=6), weights)
        start = trunk.at(neck - 0.075, sign * 27.0, 0.0)
        end = trunk.at(neck - 0.06, 180.0 - sign * 27.0, 0.0)
        path = [start.lerp(end, index / 11.0) + UP * 0.07 * math.sin(math.pi * index / 11.0) for index in range(12)]
        laid = body.lay(path, 0.0125)
        over = band([point for point, _ in laid], [normal for _, normal in laid], 0.024, 0.003, LEATHER, 'ShoulderStrap', bevel=0.001)
        clasp = buckle(laid[1][0] + laid[1][1] * 0.002, laid[1][1], laid[2][0] - laid[0][0], BRASS, wide=0.022, high=0.03)
        body.follow(kit.join([over, clasp], 'ShoulderStrap'), bones=('spine_03', 'clavicle_l', 'clavicle_r'))


def gorget(body):
    """The collar of plates between the cuirass and the helm."""
    trunk = body.trunk()
    neck = body.joint('neck_01').z

    def collar(u, v):
        """The collar stands around the neck and spreads onto the shoulders below."""
        angle = u * 360.0
        return trunk.at(neck + 0.012, angle, 0.011 + 0.045 * ease(0.55, 0.0, v) ** 1.6) + UP * (mix(-0.05, 0.03, v) - 0.012)

    body.rigid(sheet(collar, 32, [0.0, 0.12, 0.3, 0.5, 0.75, 1.0], WORN, 'Collar', closed=True, rim=0.003, inside=(0.0, 0.0, neck), smooth=35.0),
               {'spine_03': 0.6, 'neck_01': 0.4})
    for name, middle, wide, top, bottom in (('BibFront', 0.0, 62.0, neck - 0.035, neck - 0.115), ('BibBack', 180.0, 70.0, neck - 0.01, neck - 0.085)):
        def place(u, v, middle=middle, wide=wide, top=top, bottom=bottom):
            """The place of a point of a plate that lies on the chest or on the back below the collar."""
            angle = middle - wide + 2.0 * wide * u
            return mix(top + 0.03 * abs(2.0 * u - 1.0) ** 2, bottom + 0.045 * abs(2.0 * u - 1.0) ** 1.5, v), angle

        plate = shell(trunk, name, STEEL, place, lambda u, v: 0.0185 + 0.004 * v + 0.003 * keel((u - 0.5) * 100.0, 9.0) + 0.002 * ease(0.9, 1.0, v),
                      18, edged(6, 0.08))
        heads = dots(trunk, [place(u, 0.78) for u in (0.2, 0.8)], 0.0225)
        body.rigid(kit.join([plate, studs(heads, 0.004, BRASS, 'BibRivets')], name), {'spine_03': 1.0})


def hips(body):
    """The fauld and its tassets, the edge of the mail under them, the red skirt and the sword belt."""
    waist, hips = body.joint('spine_01').z, body.joint('thigh_l').z
    hung = body.lower().hung(waist)
    made = []
    for plate, part in lames(hung, 'Fauld', WORN, 3, waist + 0.014, waist - 0.105, 0.0, 360.0, 0.01, step=0.004, flare=0.0035,
                             overlap=0.014, columns=48, up=True, closed=True, rivets=(BRASS, 0.0038, [index / 12.0 + 1.0 / 24.0 for index in range(12)]),
                             shape=lambda u, v, part: 0.022 * part * v * max(bump(u, 0.0, 0.09), bump(u, 1.0, 0.09))):
        made.append(body.rigid(plate, {'spine_01': 0.5 * (1.0 - part), 'pelvis': 0.5 + 0.5 * part}))
    edge = waist - 0.098
    for side, sign in (('l', 1.0), ('r', -1.0)):
        def place(u, v, sign=sign):
            """The place of a point of a tasset, which ends in a point."""
            return mix(edge, waist - 0.265 - 0.055 * (1.0 - abs(2.0 * u - 1.0)) ** 0.9, v), sign * mix(9.0, 61.0, u)

        def stand(u, v):
            """A tasset hangs off the fauld, creased down its middle."""
            return 0.0235 + 0.012 * v + 0.005 * max(0.0, 1.0 - abs(2.0 * u - 1.0) / 0.3) ** 1.5 + 0.002 * lip(v, 0.08) + 0.002 * lip(u, 0.08)

        tasset = shell(hung, 'Tasset' + side, STEEL, place, stand, 12, edged(9, 0.06), both=True)
        extras = [tasset]
        for at in (0.26, 0.74):
            height, angle = place(at, 0.0)
            points = [hung.at(height + 0.03 - 0.055 * index / 4.0, angle, 0.0215 + 0.003 * index / 4.0) for index in range(5)]
            extras.append(band(points, [hung.normal(height, angle)] * 5, 0.016, 0.0028, LEATHER, 'TassetStrap', bevel=0.001))
            extras.append(buckle(points[2] + hung.normal(height, angle) * 0.002, hung.normal(height, angle), UP, BRASS, wide=0.017, high=0.022))
        thigh = 'thigh_' + side
        body.bind(kit.join(extras, 'Tasset' + side),
                  lambda co, thigh=thigh: {thigh: 0.45 + 0.55 * ease(edge, edge - 0.06, co.z), 'pelvis': 0.55 - 0.55 * ease(edge, edge - 0.06, co.z)})
    skirt(body, 'MailSkirt', waist - 0.085, hips - 0.1, 'Chainmail', pad=0.012, flare=0.006, pleats=11, depth=0.003, columns=64, rows=5, hem=0.003)
    for start, end in ((4.0, 176.0), (184.0, 356.0)):
        skirt(body, 'Skirt', waist - 0.09, hips - 0.275, 'SurcoatRed', pad=0.0085, flare=0.016, pleats=17, depth=0.0065, span=(start, end),
              columns=44, rows=8, trim=('TrimGold', 0.024), seed=start)
    around = body.around(made, waist - 0.14, waist + 0.03, 'fauld')
    height = tilted(waist - 0.035, 0.055, 90.0)
    strapped = [belt(around, height, 0.03, 0.0045, LEATHER, 'SwordBelt')]
    at, out = around.at(height(-14.0), -14.0, 0.004), around.normal(height(-14.0), -14.0)
    along = around.at(height(-10.0), -10.0) - around.at(height(-18.0), -18.0)
    strapped.append(buckle(at, out, along, BRASS, 'BeltBuckle', wide=0.034, high=0.044, thick=0.005))
    tongue = [at + out * 0.004 + along.normalized() * 0.012, at + out * 0.01 + along.normalized() * 0.03 - UP * 0.012,
              at + out * 0.009 + along.normalized() * 0.022 - UP * 0.05, at + out * 0.012 + along.normalized() * 0.026 - UP * 0.1,
              at + out * 0.016 + along.normalized() * 0.022 - UP * 0.15]
    strapped.append(band(tongue, out, [0.026, 0.026, 0.026, 0.025, 0.02], 0.004, LEATHER, 'BeltEnd', bevel=0.001))
    strapped.append(block((0.022, 0.006, 0.024), facing(tongue[-1] - UP * 0.004, out), BRASS, 'BeltChape', bevel=0.002))
    body.rigid(kit.join(strapped, 'SwordBelt'), {'pelvis': 0.75, 'spine_01': 0.25})
    hang = around.at(height(-128.0), -128.0, 0.012)
    away = around.normal(height(-128.0), -128.0)
    pouch = [block((0.085, 0.04, 0.09), facing(hang - UP * 0.055 + away * 0.014, away), 'LeatherWorn', 'Pouch', bevel=0.012),
             block((0.09, 0.012, 0.05), facing(hang - UP * 0.03 + away * 0.034, away), LEATHER, 'PouchFlap', bevel=0.005),
             block((0.02, 0.008, 0.05), facing(hang + away * 0.004, away), LEATHER, 'PouchLoop', bevel=0.002),
             studs([(hang - UP * 0.047 + away * 0.04, away)], 0.006, BRASS, 'PouchStud', sides=8)]
    body.rigid(kit.join(pouch, 'Pouch'), {'pelvis': 1.0})
    grip = around.at(height(-74.0), -74.0, 0.02)
    side = around.normal(height(-74.0), -74.0)
    down = (Vector((0.0, -0.22, -1.0)) + side * 0.12).normalized()
    dagger = [kit.lathe([(0.0, 0.0), (0.007, 0.004), (0.011, 0.03), (0.0165, 0.235), (0.0, 0.237)], 10, 'LeatherBlack', name='Sheath',
                        matrix=kit.frame(grip + down * 0.215, grip - down * 0.02)),
              kit.lathe([(0.0, 0.0), (0.0185, 0.0), (0.0185, 0.012), (0.0, 0.012)], 10, BRASS, name='SheathMouth', matrix=kit.frame(grip - down * 0.012, grip - down * 0.03)),
              kit.lathe([(0.0, 0.0), (0.0095, 0.0), (0.0075, 0.03), (0.0, 0.031)], 8, BRASS, name='SheathChape', matrix=kit.frame(grip + down * 0.222, grip + down * 0.19)),
              kit.lathe([(0.0, 0.0), (0.024, 0.0), (0.024, 0.006), (0.011, 0.008), (0.012, 0.075), (0.024, 0.078), (0.024, 0.085), (0.0, 0.086)], 10,
                        'WoodDark', name='DaggerGrip', matrix=kit.frame(grip - down * 0.026, grip - down * 0.12)),
              block((0.018, 0.008, 0.04), facing(grip + down * 0.02 - side * 0.012, side), LEATHER, 'DaggerLoop', bevel=0.002)]
    body.rigid(kit.join(dagger, 'Dagger'), {'pelvis': 0.9, 'thigh_r': 0.1})


def legs(body):
    """Cuisses, poleyns with their wings, greaves and sabatons over leather boots."""
    shoes(body, 'Boot', 'LeatherBlack', grow=0.008, sole='LeatherWorn')
    for side, sign in (('l', 1.0), ('r', -1.0)):
        thigh_bone, calf_bone, foot_bone = 'thigh_' + side, 'calf_' + side, 'foot_' + side
        thigh, calf = body.limb(thigh_bone), body.limb(calf_bone)
        hip, knee, ankle = body.joint(thigh_bone), body.joint(calf_bone), body.joint(foot_bone)
        long_thigh, long_calf = (knee - hip).length, (ankle - knee).length

        def cuisse(u, v, long_thigh=long_thigh):
            """The place of a point of a cuisse: over the front and the outer side of the thigh."""
            return mix(0.2 - 0.03 * math.sin(math.pi * u), long_thigh - 0.07, v), mix(-72.0, 128.0, u)

        plate = shell(thigh, 'Cuisse' + side, STEEL, cuisse,
                      lambda u, v: 0.0095 + 0.004 * keel(mix(-72.0, 128.0, u) - 12.0, 20.0) + 0.0025 * lip(v, 0.07) + 0.002 * lip(u, 0.06), 18, edged(9, 0.06))
        parts = [plate]
        for along in (0.25, long_thigh - 0.12):
            parts.append(strap(thigh, along, 122.0, 294.0, 0.005, 0.02, LEATHER, 'CuisseStrap', clasp=0.12, count=14))
        parts.append(studs(dots(thigh, [(0.25, -60.0), (0.25, 118.0), (long_thigh - 0.12, -60.0), (long_thigh - 0.12, 118.0)], 0.011), 0.004, BRASS, 'CuisseRivets'))
        body.rigid(kit.join(parts, 'Cuisse' + side), {thigh_bone: 1.0})

        axis = (ankle - hip).normalized()
        bend = body.span('knee_' + side, knee - axis * 0.12, knee + axis * 0.12, FRONT, (sign, 0.0, 0.0), (thigh_bone, calf_bone))
        cop = shell(bend, 'Poleyn' + side, STEEL, lambda u, v: (mix(0.068, 0.172, v), mix(-80.0, 80.0, u)),
                    lambda u, v: 0.0175 + 0.014 * math.sin(math.pi * v) ** 0.8 * math.cos(math.radians(mix(-80.0, 80.0, u))) ** 0.8
                    + 0.004 * keel(mix(-80.0, 80.0, u), 12.0) + 0.002 * lip(v, 0.1), 14, edged(8, 0.07))

        def wing(u, v):
            """The wing of a poleyn: a fan on the outer side that narrows to a point behind the knee."""
            angle = mix(66.0, 152.0, u)
            half = mix(0.058, 0.012, u ** 1.6)
            return 0.12 + (2.0 * v - 1.0) * half, angle

        fan = shell(bend, 'PoleynWing' + side, STEEL, wing,
                    lambda u, v: 0.0185 + 0.018 * u ** 1.3 + 0.007 * (1.0 - abs(2.0 * v - 1.0)) * ease(0.0, 0.5, u), 8, 6, both=True, creases=((), (0.5,)))
        heads = studs(dots(bend, [(0.12, -72.0), (0.12, 72.0)], 0.0195), 0.0055, BRASS, 'PoleynRivets', sides=8)
        body.rigid(kit.join([cop, fan, heads], 'Poleyn' + side), {thigh_bone: 0.5, calf_bone: 0.5})
        for name, first, last, weights in (('KneeUpper', 0.03, 0.085, {thigh_bone: 0.8, calf_bone: 0.2}), ('KneeLower', 0.155, 0.21, {thigh_bone: 0.2, calf_bone: 0.8})):
            body.rigid(shell(bend, name + side, WORN, lambda u, v, first=first, last=last: (mix(first, last, v), mix(-74.0, 74.0, u)),
                             lambda u, v: 0.0138 + 0.0015 * lip(v, 0.2), 12, [0.0, 0.15, 0.5, 0.85, 1.0]), weights)

        def shin(u, v, long_calf=long_calf):
            """The place of a point of the front of a greave."""
            return mix(0.05 - 0.018 * math.sin(math.pi * u), long_calf - 0.012, v), mix(-100.0, 100.0, u)

        front = shell(calf, 'Greave' + side, STEEL, shin,
                      lambda u, v: 0.0085 + 0.004 * keel(mix(-100.0, 100.0, u), 16.0) + 0.006 * ease(0.86, 1.0, v) + 0.002 * lip(v, 0.05), 18, edged(10, 0.05))
        back = shell(calf, 'GreaveBack' + side, WORN, lambda u, v: (mix(0.065, long_calf - 0.012, v), mix(84.0, 276.0, u)),
                     lambda u, v: 0.0065 + 0.005 * ease(0.86, 1.0, v) + 0.0015 * lip(v, 0.05), 16, edged(10, 0.05))
        parts = [front, back]
        for along in (0.13, 0.3):
            parts.append(strap(calf, along, -75.0, -118.0, 0.01, 0.016, LEATHER, 'GreaveStrap', clasp=0.45, count=4))
            parts.append(block((0.012, 0.006, 0.034), facing(calf.at(along, 97.0, 0.0105), calf.normal(along, 97.0), calf.axis), BRASS, 'GreaveHinge', bevel=0.0015))
        body.rigid(kit.join(parts, 'Greave' + side), {calf_bone: 1.0})

        ball = body.joint('ball_' + side)
        start = Vector((ankle.x, ankle.y - 0.025, body.floor + 0.03))
        toe = min(vertex.co.y for vertex, info in zip(body.base.data.vertices, body.info) if 'body' in info and info.get('ball_' + side, 0.0) > 0.5)
        end = Vector((ball.x, toe - 0.012, body.floor + 0.022))
        foot = body.span('foot_' + side, start, end, UP, (sign, 0.0, 0.0), (foot_bone, 'ball_' + side))
        reach = (end - start).length
        turn = (ball.y - start.y) / (end.y - start.y) * reach
        count = 6
        for index in range(count):
            first, last = reach * index / count - (0.012 if index else 0.0), reach * (index + 1) / count

            def lame(u, v, first=first, last=last, index=index):
                """A lame of a sabaton, the last of which closes over the toes."""
                angle = mix(-104.0, 104.0, u)
                along = mix(first, last, v)
                round_off = math.sqrt(max(0.0, 1.0 - ease(reach - 0.05, reach, along) ** 2)) if index == count - 1 else 1.0
                out = 0.0125 + 0.0035 * (1.0 - v) + 0.003 * keel(angle, 22.0)
                return foot.middle(along) + (foot.at(along, angle, out) - foot.middle(along)) * max(round_off, 0.05)

            plate = sheet(lame, 12, [0.0, 0.2, 0.5, 0.8, 1.0] if index < count - 1 else [0.0, 0.2, 0.45, 0.65, 0.8, 0.9, 0.96, 1.0], STEEL if index % 2 == 0 else WORN,
                          'Sabaton%d%s' % (index, side), rim=0.0025, inside=foot.middle((first + last) / 2.0), smooth=35.0)
            body.rigid(plate, {foot_bone: 1.0} if (first + last) / 2.0 < turn else {'ball_' + side: 1.0})


def arms(body):
    """Pauldrons of several lames, rerebraces, couters with their wings, vambraces and gauntlets."""
    trunk = body.trunk()
    for side, sign in (('l', 1.0), ('r', -1.0)):
        clavicle, upper_bone, lower_bone, hand_bone = 'clavicle_' + side, 'upperarm_' + side, 'lowerarm_' + side, 'hand_' + side
        shoulder, elbow, wrist = body.joint(upper_bone), body.joint(lower_bone), body.joint(hand_bone)
        upper, lower = body.limb(upper_bone), body.limb(lower_bone)
        long_upper, long_lower = (elbow - shoulder).length, (wrist - elbow).length
        out = body.arm_out(side)
        axis = (elbow - shoulder).normalized()
        cap = body.span('shoulder_' + side, shoulder - axis * 0.1, shoulder + axis * 0.17, out, FRONT, (clavicle, upper_bone, lower_bone),
                        middle=(-0.03, 0.0))
        large = side == 'l'
        reach = 122.0 if large else 108.0

        def dome(u, v):
            """The place of a point of the main plate of a pauldron."""
            return mix(0.045 + 0.022 * abs(2.0 * u - 1.0) ** 2, 0.168, v), mix(-reach, reach, u)

        main = shell(cap, 'Pauldron' + side, STEEL, dome,
                     lambda u, v: 0.0175 + 0.006 * math.sin(math.pi * v) + 0.004 * keel(mix(-reach, reach, u), 14.0) + 0.0035 * ease(0.8, 1.0, v) + 0.002 * lip(u, 0.06),
                     20, edged(9, 0.06), both=True)
        parts = [main, studs(dots(cap, [dome(u, 0.82) for u in (0.07, 0.93)], 0.0215), 0.0048, BRASS, 'PauldronRivets', sides=8)]
        if large:
            def fin(u, v):
                """The upright guard along the neck side of the left pauldron."""
                along, angle = dome(mix(0.24, 0.76, u), 0.0)
                foot = cap.at(along + 0.006, angle, 0.0185)
                rise = 0.034 * math.sin(math.pi * u) ** 0.45 * v
                return foot + (UP * 0.85 + Vector((sign * 0.5, 0.0, 0.0))).normalized() * rise + cap.normal(along, angle) * 0.01 * v ** 2

            parts.append(sheet(fin, 14, [0.0, 0.3, 0.65, 0.9, 1.0], STEEL, 'Haute' + side, rim=0.003, both=True, inside=shoulder + UP * 0.02, smooth=35.0))
        body.rigid(kit.join(parts, 'Pauldron' + side), {clavicle: 0.5, upper_bone: 0.5})
        for index, (first, last, wide, share_arm) in enumerate(((0.0, 0.035, 62.0, 0.12), (0.022, 0.058, 80.0, 0.28))):
            plate = shell(cap, 'PauldronNeck%d%s' % (index, side), WORN, lambda u, v, first=first, last=last, wide=wide: (mix(first, last, v), mix(-wide, wide, u)),
                          lambda u, v, index=index: 0.0125 + 0.002 * index + 0.003 * (1.0 - v), 12, [0.0, 0.15, 0.5, 0.85, 1.0], both=True)
            body.rigid(plate, {clavicle: 1.0 - share_arm, upper_bone: share_arm})
        for plate, part in lames(cap, 'PauldronLame' + side, WORN, 3, 0.158, 0.248, lambda part: -reach + 10.0 + 8.0 * part, lambda part: reach - 10.0 - 8.0 * part,
                                 0.0135, step=0.0038, overlap=0.013, columns=16, both=True, rivets=(BRASS, 0.0036, (0.08, 0.92))):
            body.rigid(plate, {clavicle: 0.3 - 0.3 * part, upper_bone: 0.7 + 0.3 * part})
        disc = trunk.at(shoulder.z - 0.075, sign * 64.0, 0.034)
        away = (trunk.normal(shoulder.z - 0.075, sign * 64.0) + FRONT * 0.5).normalized()
        besagew = kit.lathe([(0.0, -0.003), (0.037, -0.003), (0.034, 0.0), (0.012, 0.005), (0.004, 0.008), (0.0, 0.02)], 14, STEEL, name='Besagew' + side, smooth=28.0,
                            matrix=facing(disc, away) @ Matrix.Rotation(math.radians(-90.0), 4, 'X'))
        body.rigid(besagew, {clavicle: 0.65, upper_bone: 0.35})

        cannon = shell(upper, 'Rerebrace' + side, STEEL, lambda u, v: (mix(0.125, long_upper - 0.058, v), u * 360.0),
                       lambda u, v: 0.0095 + 0.003 * keel((u * 360.0 + 180.0) % 360.0 - 180.0, 18.0) + 0.002 * lip(v, 0.08), 20, edged(7, 0.08), closed=True)
        body.rigid(kit.join([cannon, strap(upper, 0.16, 110.0, 250.0, 0.0105, 0.016, LEATHER, 'RerebraceStrap', clasp=0.5, count=8)], 'Rerebrace' + side), {upper_bone: 1.0})

        fore = (wrist - elbow).normalized()
        along = (axis + fore).normalized()
        bend = body.span('elbow_' + side, elbow - along * 0.09, elbow + along * 0.09, out, FRONT, (upper_bone, lower_bone))
        cop = shell(bend, 'Couter' + side, STEEL, lambda u, v: (mix(0.045, 0.135, v), mix(-168.0, 18.0, u)),
                    lambda u, v: 0.011 + 0.016 * math.sin(math.pi * v) ** 0.8 * math.sin(math.pi * u) ** 0.7 + 0.002 * lip(v, 0.1), 14, edged(7, 0.08), both=True)

        def wing(u, v):
            """The wing of a couter, which shields the bend of the elbow."""
            angle = mix(4.0, 124.0, u)
            half = mix(0.03, 0.05, math.sin(math.pi * u) ** 0.7) * (1.0 - 0.75 * u ** 3)
            return 0.09 + (2.0 * v - 1.0) * half, angle

        fan = shell(bend, 'CouterWing' + side, STEEL, wing,
                    lambda u, v: 0.0125 + 0.014 * u ** 1.4 + 0.006 * (1.0 - abs(2.0 * v - 1.0)) * ease(0.0, 0.4, u), 10, 6, both=True, creases=((), (0.5,)))
        heads = studs(dots(bend, [(0.09, 8.0), (0.09, -160.0)], 0.0135), 0.005, BRASS, 'CouterRivets', sides=8)
        body.rigid(kit.join([cop, fan, heads], 'Couter' + side), {upper_bone: 0.5, lower_bone: 0.5})

        tube = shell(lower, 'Vambrace' + side, STEEL, lambda u, v: (mix(0.048, long_lower - 0.05, v), u * 360.0),
                     lambda u, v: 0.0085 + 0.003 * keel((u * 360.0 + 180.0) % 360.0 - 180.0, 20.0) + 0.0025 * lip(v, 0.08), 20, edged(8, 0.07), closed=True)
        parts = [tube]
        for place in (0.085, long_lower - 0.095):
            parts.append(strap(lower, place, 130.0, 230.0, 0.0095, 0.015, LEATHER, 'VambraceStrap', clasp=0.5, count=6))
        cuff = shell(lower, 'Cuff' + side, WORN, lambda u, v: (mix(long_lower - 0.1, long_lower - 0.004, v), u * 360.0),
                     lambda u, v: mix(0.03, 0.0075, ease(0.0, 1.0, v) ** 0.8) + 0.002 * ease(0.1, 0.0, v), 20, [0.0, 0.06, 0.3, 0.6, 0.85, 1.0], closed=True, both=True)
        parts.append(cuff)
        parts.append(studs(dots(lower, [(long_lower - 0.03, angle) for angle in (-60.0, 0.0, 60.0)], 0.0125), 0.0035, BRASS, 'CuffRivets'))
        body.rigid(kit.join(parts, 'Vambrace' + side), {lower_bone: 1.0})
        body.cut('HandPlate' + side, 'body', lambda co, w, side=side: sum(value for bone, value in w.items() if bone.endswith('_' + side)) > 0.5 and hands(w) > 0.6,
                 STEEL, grow=0.0048, smooth=0, rim=0.002, facing=lambda co, w, normal, out=out: normal.dot(out) > 0.28)
        knuckles = [body.joint(name + '_01_' + side) + out * 0.014 for name in ('index', 'middle', 'ring', 'pinky')]
        body.rigid(band(knuckles, out, 0.024, 0.004, WORN, 'Knuckles' + side, bevel=0.0015), {hand_bone: 1.0})


def knight():
    """The knight."""
    body = Body('Knight', {'gender': 1.0, 'age': 0.55, 'muscle': 0.75, 'weight': 0.55, 'height': 0.6, 'proportions': 0.6},
                {'asian': 0.0, 'caucasian': 1.0, 'african': 0.0}, 'young_caucasian_male', 0.00778353214263916)
    padding(body)
    cuirass(body)
    gorget(body)
    hips(body)
    legs(body)
    arms(body)
    close_helm(body, STEEL, WORN)
    body.strip()
    body.hide(lambda co, w: True)
    return body.finish()
