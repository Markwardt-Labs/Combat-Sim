"""Supports characters.py and is not run directly. The mage: a travelling scholar in a long coat that is open in
front over a grey robe, under a hooded mantle, with a wide belt that carries his pouches, a book, a scroll case
and vials, and an amulet on a chain.
"""
import math

from mathutils import Vector

import kit
from characters_body import ARMS, Body, FEET, FRONT, HEAD, LEGS, TORSO, UP, UPPER_ARMS, ease, mix, share
from characters_cloth import belt, cinch, collar, drape, gathers, hood, loose, shoes, skirt, sleeve
from characters_gear import amulet, book, necklace, pouch, scroll_case, vials
from characters_shapes import arc, band, buckle, cord, studs

BLUE, GREY, WOOL, DARK, THREAD, LEATHER, BRASS, PAPER, GLASS = ('RobeBlue', 'RobeGrey', 'MantleGrey', 'TrimBlack', 'TrimThread', 'LeatherDark', 'Brass', 'Paper',
                                                                'CeramicDark')
SEAM = 0.085
SLOT = 0.03
SLOPE = 0.07


def firm(field, flow, edge, turn, inner=False):
    """What the cloth below the belt follows where a coat is open in front and has a band down each open edge:
    what flow tells for the place on an outline that a point is over, but each band as one piece that goes with
    its outer edge, so that it keeps its width when the knees part. The edge is the angle at which the coat
    opens, and turn the angle that a band covers. What is worn under the coat (inner) goes with a band where it
    lies under one and spans the opening from one band to the other, so that it stays behind them."""
    def weights(co):
        """What a point follows."""
        along, angle = field.place(co)
        if inner and abs(angle) <= edge:
            angle *= (edge + turn) / edge
        elif edge - 3.0 < abs(angle) < edge + turn * 1.2:
            angle = math.copysign(edge + turn, angle)
        return flow(field.at(along, angle))

    return weights


def robes(body, tie):
    """The grey robe underneath, with a band around its neck, and the long blue coat over it, which is open in
    front from the neck to its hem and edged with a dark band that is embroidered. Below the belt only what
    shows of the robe is there, so that nothing of it can come through the coat when the legs move: what is in
    the opening of the coat, which goes with the bands of its edges, and its hem below that of the coat. Returns
    the robe, the upper part of the coat, the bands of its edges, its skirt and the outline that cloth spans over
    the chest."""
    trunk = body.trunk()
    neck, shoulder, ankle = body.joint('neck_01').z, body.joint('upperarm_l'), body.joint('foot_l').z
    taut = trunk.taut(tie, shoulder.z - 0.02)
    tunic = body.cut('Tunic', 'helper-tights', lambda co, w: share(w, TORSO) > 0.5 and co.z > tie - 0.1, GREY, grow=0.003,
                     holes=[[((0.0, 0.0, neck + 0.022), UP)]], fold=gathers(body, trunk, tie, 0.003, 17, 0.25))
    body.follow(belt(trunk, lambda angle: neck + 0.013, 0.02, 0.003, GREY, 'TunicCollar', pad=0.0032, count=24), bones=TORSO)
    under = skirt(body, 'UnderRobe', tie - 0.02, ankle + 0.04, GREY, pad=0.01, flare=0.04, pleats=12, depth=0.012, rows=12, seed=1.0, bind=False)
    outer = body.around([under], ankle + 0.05, tie + 0.03, 'under')
    high, low, pad, wide = tie - 0.012, ankle + 0.1, 0.009, 0.032
    flow, edge, turn = drape(body, sag=0.75), 13.0, 360.0 * wide / outer.girth((high + low) / 2.0, pad)
    body.prune(under, keep=lambda co: co.z < low + 0.03 or abs(outer.place(co)[1]) < edge + turn * 0.85)
    body.bind(under, firm(outer, flow, edge, turn, inner=True))
    holes = [[((SLOT, 0.0, tie), (-1.0, 0.0, SLOPE)), ((-SLOT, 0.0, tie), (1.0, 0.0, SLOPE)), ((0.0, trunk.middle(neck).y, 0.0), FRONT)],
             [((0.0, 0.0, neck + 0.03), UP)], [((0.0, 0.0, tie - 0.025), -UP)]]
    for side in ('l', 'r'):
        joint, elbow = body.joint('upperarm_' + side), body.joint('lowerarm_' + side)
        axis = (elbow - joint).normalized()
        above = (UP - axis * UP.dot(axis)).normalized()
        below = joint - above * (body.limb('upperarm_' + side).radius(0.04, 180.0) + 0.014)
        holes.append([(joint + axis * SEAM, axis), (below, above)])
    top = body.cut('Coat', 'helper-tights', lambda co, w: share(w, TORSO + UPPER_ARMS) > 0.5 and co.z > tie - 0.07, BLUE, grow=0.0075, rim=0.004,
                   shape=loose(body, taut, 0.0095, shoulder.z - 0.04), holes=holes, fold=gathers(body, trunk, tie, 0.008, 13, 0.2))
    over = body.cover([top])
    bands = []
    for side in (1.0, -1.0):
        start = Vector((side * (SLOT + 0.016), tie - 0.02))
        end = Vector((side * (SLOT + SLOPE * (neck + 0.014 - tie) + 0.016), neck + 0.014))
        bands.append(collar(body, taut, over, start, end, 0.032, DARK, 'CoatEdge', stitch=(THREAD, 0.018)))
    seam = body.lay([trunk.at(mix(tie + 0.03, neck - 0.005, index / 9.0), 180.0, 0.03) for index in range(10)], 0.0006, over)
    bands.append(band([point for point, _ in seam], [normal for _, normal in seam], 0.007, 0.0016, BLUE, 'BackSeam'))
    edges = body.follow(kit.join(bands, 'CoatEdges'), bones=TORSO)
    coat = skirt(body, 'CoatSkirt', high, low, BLUE, pad=pad, flare=0.026, pleats=8, depth=0.016, span=(13.0, 347.0), columns=68, rows=12,
                 trim=(DARK, 0.036), edges=(DARK, wide), seed=3.0, field=outer, grip=0.12, stitch=(THREAD, 0.018), weights=firm(outer, flow, edge, turn))
    return tunic, top, edges, coat, taut


def sleeves(body):
    """The sleeves of the coat, wide at their ends with an embroidered band, and those of the robe under it at
    the wrists. Returns the sleeves of the coat."""
    made = []
    for side, sign in (('l', 1.0), ('r', -1.0)):
        lower_bone = 'lowerarm_' + side
        made.append(sleeve(body, side, 'Sleeve' + side, BLUE, first=SEAM - 0.03, wide=0.026, hang=0.1, folds=0.011, lining=DARK, trim=(DARK, 0.034), seed=sign,
                           stitch=(THREAD, 0.018)))
        body.cut('Cuff' + side, 'helper-tights', lambda co, w, lower_bone=lower_bone: share(w, (lower_bone,)) > 0.35, GREY, grow=0.0035, rim=0.002)
    return made


def mantle(body, under):
    """The mantle of grey wool over the shoulders, which lies on what is worn under it and is closed in front by
    two brass discs on a chain, and its hood, which is drawn up. Returns the mantle and the measures of the head."""
    neck, shoulder = body.joint('neck_01').z, body.joint('upperarm_l').z
    field = body.around(under, shoulder - 0.2, neck + 0.05, 'mantle', step=0.005)
    allowed = ('spine_03', 'spine_02', 'clavicle_l', 'clavicle_r', 'upperarm_l', 'upperarm_r', 'neck_01')

    def weights(co):
        """A point of the mantle follows what the body under it follows."""
        found = {bone: value for bone, value in body.near(co).items() if bone in allowed}
        total = sum(found.values())
        return {bone: value / total for bone, value in found.items()} if total > 1e-5 else {'spine_03': 1.0}

    cape = skirt(body, 'Mantle', neck + 0.012, shoulder - 0.13, WOOL, pad=0.0155, flare=0.006, pleats=9, depth=0.007, columns=60, rows=16, rim=0.005,
                 trim=(DARK, 0.016), weights=weights, seed=2.0, field=field, hem=0.009, grip=0.1)
    over = body.cover([cape])
    dome = hood(body, 'Hood', WOOL, over, lining=DARK, trim=(DARK, 0.02), low=0.06, seed=1.0)
    discs = body.lay([field.at(neck - 0.068, sign * 11.0, 0.04) for sign in (1.0, -1.0)], 0.0025, over)
    clasp = [studs(discs, 0.014, BRASS, 'Clasp', sides=10, tall=0.4),
             cord(arc(discs[0][0] + discs[0][1] * 0.004, discs[1][0] + discs[1][1] * 0.004, 0.012, 8), 0.0022, BRASS, 'ClaspChain', sides=4)]
    body.rigid(kit.join(clasp, 'Clasp'), {'spine_03': 1.0})
    return cape, dome


def gear(body, tie, tunic, top, coat, cape, taut):
    """The wide belt with its buckle and hanging end, what hangs from it (two pouches, a book and vials), the
    strap across the chest with the scroll case that lies on it across the back, its upper end on the mantle
    and its lower end on the coat, and the amulet on its chain."""
    around = body.around([top, coat], tie - 0.2, tie + 0.06, 'belt')
    height = tie - 0.004
    cinch([part for part in body.parts if part.name.startswith(('Tunic', 'UnderRobe', 'Coat'))], around, height - 0.032, height + 0.032)
    at, out = around.at(height, -9.0, 0.004), around.normal(height, -9.0)
    tangent = around.at(height, -6.0) - around.at(height, -12.0)
    end = [around.at(height - drop, -14.0 - turn, 0.006 + 0.004 * part) for part, drop, turn in ((0.0, 0.0, 0.0), (0.3, 0.012, 5.0), (0.6, 0.06, 7.0), (1.0, 0.13, 7.5))]
    worn = [belt(around, lambda angle: height, 0.055, 0.0045, LEATHER, 'Belt', pad=0.001), buckle(at, out, tangent, BRASS, 'BeltBuckle', wide=0.05, high=0.066, thick=0.005),
            band(end, around.normal(height - 0.05, -20.0), [0.04, 0.04, 0.04, 0.03], 0.004, LEATHER, 'BeltEnd', bevel=0.001)]
    body.follow(kit.join(worn, 'Belt'), bones=('pelvis', 'spine_01', 'spine_02'))

    def place(angle):
        """Where something hangs from the belt at an angle, and the direction that leaves the hip under it."""
        return around.at(height, angle, 0.006), around.normal(height - 0.07, angle)

    hung = [pouch(*place(52.0), LEATHER, BRASS, 'Pouch'), pouch(*place(150.0), LEATHER, BRASS, 'PouchBack', wide=0.062, tall=0.07, deep=0.03),
            book(*place(-84.0), LEATHER, PAPER, BRASS, lean=5.0), vials(*place(-40.0), GLASS, BRASS, LEATHER)]
    body.rigid(kit.join(hung, 'BeltGear'), {'pelvis': 0.75, 'spine_01': 0.25})
    neck, shoulder = body.joint('neck_01').z, body.joint('upperarm_l').z
    trunk = body.trunk()
    worn = body.cover([top, cape])
    high, low = shoulder + 0.03, tie + 0.045
    guesses = [trunk.at((high + low) / 2.0 - (high - low) / 2.0 * math.sin(math.radians(turn)), turn, 0.05) for turn in range(0, 360, 4)]
    for _ in range(3):
        laid = body.lay(guesses, 0.004, worn)
        guesses = [(laid[index - 1][0] + laid[index][0] * 2.0 + laid[(index + 1) % len(laid)][0]) / 4.0 for index in range(len(laid))]
    laid = body.lay(guesses, 0.0045, worn)
    sling = [band([point for point, _ in laid], [normal for _, normal in laid], 0.03, 0.004, LEATHER, 'Sling', closed=True, bevel=0.001)]
    chest = laid[84]
    sling.append(buckle(chest[0] + chest[1] * 0.004, chest[1], laid[85][0] - laid[83][0], BRASS, 'SlingBuckle', wide=0.03, high=0.04, thick=0.004))
    body.follow(kit.join(sling, 'Sling'), bones=TORSO)
    reach = next(count for count in range(4, 22) if (laid[45 + count][0] - laid[45 - count][0]).length > 0.27)
    first, last = laid[45 - reach][0], laid[45 + reach][0]
    along = (last - first).normalized()
    away = (laid[45][1] - along * laid[45][1].dot(along)).normalized()
    across = UP.cross(away).normalized()
    tilt = math.degrees(math.atan2(along.dot(across), along.dot(away.cross(across))))
    body.rigid(scroll_case((first + last) / 2.0, away, LEATHER, BRASS, tilt=tilt), {'spine_02': 0.6, 'spine_03': 0.4})
    places = necklace(body, taut, body.cover([tunic, top, cape]), neck + 0.025, neck - 0.275, 0.004, power=3.4,
                      off=lambda height: mix(0.03, 0.09, ease(neck + 0.02, neck - 0.03, height)))
    body.follow(amulet(places, Vector((0.0, -1.0, 0.15)), BRASS, BRASS), bones=TORSO)


def mage():
    """The mage."""
    body = Body('Mage', {'gender': 1.0, 'age': 0.85, 'muscle': 0.35, 'weight': 0.42, 'height': 0.55}, {'asian': 0.0, 'caucasian': 1.0, 'african': 0.0},
                'old_caucasian_male', 0.008570551872253418, eyes='grey',
                beard=('packs/bodyparts05/clothes/grinsegold_beard_sigmund_wip', 'grinsegold_beard_sigmund_wip', 'Material_Diffuse_Color1_d.png'))
    tie, neck, knee = body.joint('spine_01').z + 0.01, body.joint('neck_01').z, body.joint('calf_l').z
    tunic, top, edges, coat, taut = robes(body, tie)
    cape, dome = mantle(body, [tunic, top, edges] + sleeves(body))
    gear(body, tie, tunic, top, coat, cape, taut)
    body.cut('Hose', 'helper-tights', lambda co, w: share(w, LEGS) > 0.5 and co.z < knee - 0.06, BLUE, grow=0.004, smooth=0)
    shoes(body, 'Boot', LEATHER, top=0.07, grow=0.008)
    body.hide(lambda co, w: share(w, TORSO + ARMS + LEGS + FEET) > 0.5 and share(w, HEAD) < 0.2 and co.z < neck + 0.02)
    body.hide(lambda co, w: w.get('head', 0.0) > 0.5 and (co.y > dome.middle + 0.04 or co.z > dome.eye + 0.1))
    return body.finish()
