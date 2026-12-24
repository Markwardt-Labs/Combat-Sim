"""Supports characters.py and is not run directly. The sorcerer: a court sorcerer of the east in a robe with wide
hanging sleeves over the collars of two robes under it and a pleated lower robe, with a sash hung with paper
charms, a string of large beads and a wide straw hat.
"""
import math

from mathutils import Matrix, Vector

import kit
from characters_body import ARMS, Body, FEET, HEAD, LEGS, TORSO, UP, UPPER_ARMS, mix, share
from characters_cloth import Wrapping, collar, drape, gathers, layered, loose, sandals, sash, shoes, skirt, sleeve, tail
from characters_gear import beads, kasa, necklace, slips
from characters_plate import strap
from characters_shapes import band, cord, ribbon

PURPLE, BLACK, DARK, WHITE, RED, STRAW, PAPER, WOOD, THREAD = ('RobePurple', 'RobeBlack', 'TrimBlack', 'CottonWhite', 'Vermilion', 'Straw', 'Charms', 'WoodDark',
                                                               'TrimThread')
SEAM = 0.085
SAG = 0.75


def robe(body, wrapping):
    """The upper robe, which is wrapped left over right and reaches over the shoulders to a seam on the upper
    arms, with its dark collar, the collars of a red and a white robe under it, and a seam down the back."""
    trunk = body.trunk()
    neck, tie, shoulder = wrapping.neck, wrapping.tie, body.joint('upperarm_l')
    taut = trunk.taut(tie, shoulder.z - 0.02)
    holes = [wrapping.opening(), [((0.0, 0.0, neck + 0.03), UP)], [((0.0, 0.0, tie - 0.025), -UP)]]
    for side in ('l', 'r'):
        joint, elbow = body.joint('upperarm_' + side), body.joint('lowerarm_' + side)
        axis = (elbow - joint).normalized()
        above = (UP - axis * UP.dot(axis)).normalized()
        under = joint - above * (body.limb('upperarm_' + side).radius(0.04, 180.0) + 0.014)
        holes.append([(joint + axis * SEAM, axis), (under, above)])
    top = body.cut('Robe', 'helper-tights', lambda co, w: share(w, TORSO + UPPER_ARMS) > 0.5 and co.z > tie - 0.07, PURPLE, grow=0.007, rim=0.004,
                   shape=loose(body, taut, 0.009, shoulder.z - 0.04), holes=holes, fold=gathers(body, trunk, tie, 0.008, 13, 0.2))
    shirt = body.cut('Shirt', 'helper-tights', lambda co, w: share(w, TORSO) > 0.5 and co.z > neck - 0.26, WHITE, grow=0.0025, rim=0.003,
                     holes=[wrapping.opening(0.026), [((0.0, 0.0, neck + 0.024), UP)]])
    over, under = body.cover([top]), body.cover([shirt])
    bands = []
    for side, last in ((1.0, 1.0), (-1.0, 0.42)):
        bands.append(collar(body, taut, over, wrapping.edge(last, 0.013, side), wrapping.edge(0.0, 0.013, side), 0.034, DARK, 'Collar', lift=0.004 * (side > 0.0),
                            nape=neck + 0.01, stitch=(THREAD, 0.018)))
        bands.append(collar(body, trunk, under, wrapping.edge(0.5, -0.004, side), wrapping.edge(0.0, -0.004, side), 0.02, RED, 'CollarRed', thick=0.0025, pad=0.002,
                            lift=0.002 * (side > 0.0), nape=neck + 0.008))
        bands.append(collar(body, trunk, under, wrapping.edge(0.5, -0.02, side), wrapping.edge(0.0, -0.02, side), 0.024, WHITE, 'CollarWhite', thick=0.0025,
                            lift=0.002 * (side > 0.0), nape=neck + 0.006))
    seam = body.lay([trunk.at(mix(tie + 0.03, neck - 0.005, index / 9.0), 180.0, 0.03) for index in range(10)], 0.0006, over)
    bands.append(band([point for point, _ in seam], [normal for _, normal in seam], 0.007, 0.0016, PURPLE, 'BackSeam'))
    high = shoulder.z - 0.075
    for radius, width in ((0.058, 0.02), (0.03, 0.012)):
        around = [trunk.at(high + radius * math.cos(math.radians(turn)), 180.0, 0.03) + Vector((radius * math.sin(math.radians(turn)), 0.0, 0.0))
                  for turn in range(0, 360, 15)]
        laid = body.lay(around, 0.0026, over)
        bands.append(ribbon([point for point, _ in laid], [normal for _, normal in laid], width, THREAD, 'Crest', lift=0.0, closed=True))
    body.follow(kit.join(bands, 'Collars'), bones=TORSO)
    return top, taut, over


def lower(body, wrapping):
    """The lower robe, which falls to the ankles in pressed pleats, and the skirts of the upper robe over it:
    three panels to the knees, open at the sides and crossed in front. Returns the panels and what everything
    that hangs over the lower robe follows, so that it stays in its order."""
    knee, ankle, tie = body.joint('calf_l').z, body.joint('foot_l').z, wrapping.tie
    pleated = skirt(body, 'LowerRobe', tie - 0.02, ankle + 0.045, BLACK, pad=0.011, flare=0.05, pleats=11, depth=0.008, rows=12, sharp=True, hem=0.003,
                    seed=2.0, bind=False)
    outer = body.around([pleated], knee - 0.12, tie + 0.03, 'pleats')
    flow = layered(body.around([pleated], ankle + 0.05, tie + 0.03, 'robe'), drape(body, sag=SAG))
    body.bind(pleated, flow)
    top, bottom = tie - 0.012, knee - 0.03
    panels = []
    for name, span, pad, seed in (('RobeBack', (97.0, 263.0), 0.006, 1.0), ('RobeRight', (-97.0, -14.0), 0.006, 2.0), ('RobeLeft', (-40.0, 97.0), 0.0105, 3.0)):
        panels.append(skirt(body, name, top, bottom, PURPLE, pad=pad, flare=0.02, pleats=6, depth=0.011, span=span, columns=int((span[1] - span[0]) / 5.0), rows=9,
                            trim=(DARK, 0.028), edges=(DARK, 0.02), seed=seed, field=outer, grip=0.1, weights=flow))
    return panels, flow


def sleeves(body):
    """The sleeves: wide, lined in red, with a dark band around their open ends and a seam where they are set
    into the robe, and the narrow white sleeves of the robe under it at the wrists."""
    for side, sign in (('l', 1.0), ('r', -1.0)):
        upper_bone, lower_bone = 'upperarm_' + side, 'lowerarm_' + side
        sleeve(body, side, 'Sleeve' + side, PURPLE, first=SEAM - 0.03, folds=0.011, lining=RED, trim=(DARK, 0.034), seed=sign, stitch=(THREAD, 0.018))
        seam = strap(body.limb(upper_bone), SEAM - 0.006, 0.0, 360.0, 0.0085, 0.012, DARK, 'SleeveSeam' + side, thick=0.002, count=18)
        body.follow(seam, bones=(upper_bone, 'clavicle_' + side))
        body.cut('Cuff' + side, 'helper-tights', lambda co, w, lower_bone=lower_bone: share(w, (lower_bone,)) > 0.35, WHITE, grow=0.0035, rim=0.002)


def waist(body, wrapping, top, panels, weights):
    """The sash: wide and red, with a white cord tied over it, a flat bow at the back whose ends hang down, and
    slips of paper with charms that hang from it. The weights are what the robes under them follow."""
    tie, knee = wrapping.tie, body.joint('calf_l').z
    around = body.around([top] + panels, tie - 0.08, tie + 0.08, 'sash')
    wound = [sash(around, lambda angle: tie, 0.095, RED, 'Sash', thick=0.006, seed=1.0)]
    line = [around.at(tie + 0.004 * math.sin(math.radians(angle * 2.0)), angle, 0.0105) for angle in range(0, 360, 6)]
    wound.append(cord(line, 0.0034, WHITE, 'SashCord', sides=5, closed=True))
    at, out = around.at(tie, 0.0, 0.0115), around.normal(tie, 0.0)
    wound.append(kit.sphere(1.0, at=at + out * 0.003, mat=WHITE, segments=8, rings=5, scale=(0.011, 0.007, 0.009), name='CordKnot'))
    for sign in (-1.0, 1.0):
        ends = [at + out * 0.004, at + out * 0.006 + Vector((sign * 0.012, 0.0, -0.03)), at + out * 0.004 + Vector((sign * 0.017, 0.0, -0.075))]
        wound.append(cord(ends, [0.003, 0.003, 0.005], WHITE, 'CordEnd', sides=5))
    back, away = around.at(tie, 180.0, 0.012), around.normal(tie, 180.0)
    wound.append(kit.sphere(1.0, at=back + away * 0.006, mat=RED, segments=10, rings=6, scale=(0.026, 0.016, 0.034), name='BowKnot'))
    for sign in (-1.0, 1.0):
        side = Vector((sign, 0.0, 0.0))
        loop = [back + away * 0.004, back + side * 0.05 + UP * 0.022 + away * 0.014, back + side * 0.092 + UP * 0.004 + away * 0.017,
                back + side * 0.055 - UP * 0.022 + away * 0.012, back + away * 0.008]
        wound.append(band(loop, away, 0.046, 0.004, RED, 'BowLoop', bevel=0.001))
    body.follow(kit.join(wound, 'Sash'), bones=('pelvis', 'spine_01', 'spine_02'))
    hung = body.around(panels, knee - 0.06, tie, 'skirts')
    for index, (angle, length, drift) in enumerate(((173.0, 0.3, -4.0), (188.0, 0.24, 5.0))):
        body.bind(tail(hung, tie - 0.03, angle, length, 0.05, 0.012 + 0.004 * index, RED, 'BowEnd%d' % index, drift=drift, flare=0.014, seed=index + 2.0,
                       notch=0.04), weights)
    places = [(tie - 0.036, 36.0, 0), (tie - 0.036, 53.0, 1), (tie - 0.036, -48.0, 1), (tie - 0.036, 132.0, 1), (tie - 0.036, 147.0, 0), (tie - 0.036, -140.0, 0)]
    body.bind(slips(hung, places, 0.042, 0.168, PAPER, 'Charms', pad=0.006, rows=7), weights)


def string(body, taut, over):
    """The string of large wooden beads around the neck, with a larger bead and a red tassel where it hangs lowest."""
    neck = body.joint('neck_01').z
    places = necklace(body, taut, over, neck - 0.012, neck - 0.215, 0.0105)
    lowest = places.pop()
    made = [beads(places, 0.0105, WOOD, 'Beads'), kit.sphere(0.0155, at=lowest - UP * 0.004, mat=WOOD, segments=10, rings=6, name='GreatBead'),
            kit.lathe([(0.0, -0.052), (0.01, -0.05), (0.007, -0.004), (0.0, 0.0)], 8, RED, name='BeadTassel', matrix=Matrix.Translation(lowest - UP * 0.018))]
    body.follow(kit.join(made, 'Necklace'), bones=TORSO)


def sorcerer():
    """The sorcerer."""
    body = Body('Sorcerer', {'gender': 1.0, 'age': 0.65, 'muscle': 0.4, 'weight': 0.4, 'height': 0.62}, {'asian': 1.0, 'caucasian': 0.0, 'african': 0.0},
                'middleage_asian_male', 0.007315456867218018, hair='ponytail01')
    wrapping = Wrapping(body)
    top, taut, over = robe(body, wrapping)
    panels, flow = lower(body, wrapping)
    sleeves(body)
    waist(body, wrapping, top, panels, flow)
    string(body, taut, over)
    knee = body.joint('calf_l').z
    body.cut('Leggings', 'helper-tights', lambda co, w: share(w, LEGS) > 0.5 and co.z < knee - 0.06, BLACK, grow=0.004, smooth=0)
    shoes(body, 'Tabi', WHITE, top=0.04, grow=0.005, sole=STRAW, welt=0.013)
    sandals(body, STRAW)
    kasa(body, STRAW, DARK, RED, PAPER)
    body.hide(lambda co, w: share(w, TORSO + ARMS + LEGS + FEET) > 0.5 and share(w, HEAD) < 0.2 and not wrapping.inside(co, 0.004))
    return body.finish()
