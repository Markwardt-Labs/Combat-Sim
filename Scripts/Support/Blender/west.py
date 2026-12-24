# Supports Scripts/MakeAssets.cs and is not run directly. Builds the models of the west group, the
# ruined castle and the village beside it, as Assets/Models/West/<Name>.glb. Without arguments it
# builds every model, with names only those; the word preview also renders preview pictures.
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
import west_castle as castle
import west_parts as parts
import west_props as props
import west_village as village

MODELS = {
    'CastleWallLong': (castle.wall_long, (0.0, -1.6, 0.0),
                       (((-12.0, -1.0, 0.0), (12.0, 1.0, 6.2), ((25.0, 8.0), (200.0, 14.0))),
                        ((2.0, -1.0, 0.0), (9.5, 1.0, 6.2), ((20.0, 6.0), (160.0, 28.0))),
                        ((-12.0, -1.0, 0.0), (-7.0, 1.0, 6.2), ((-25.0, 4.0), (150.0, 10.0))))),
    'CastleWallShort': (castle.wall_short, (0.0, -1.6, 0.0),
                        (((-4.0, -1.0, 0.0), (4.6, 1.0, 6.2), ((25.0, 8.0), (200.0, 14.0))),
                         ((2.0, -1.0, 1.5), (4.6, 1.0, 5.5), ((40.0, 5.0), (75.0, 10.0), (130.0, 20.0))))),
    'CastleTower': (castle.tower, (1.2, -3.4, 0.0),
                    (((-2.9, -2.9, 0.0), (2.9, 2.9, 10.4), ((20.0, 6.0), (200.0, 20.0))),
                     ((-1.6, -3.0, 0.0), (1.6, -2.0, 3.0), ((10.0, 4.0), (-35.0, 8.0))),
                     ((-2.9, -2.9, 0.0), (2.9, 2.9, 10.4), ((150.0, 42.0), (95.0, 3.0))))),
    'CastleTowerRuined': (castle.tower_ruined, (1.2, -3.4, 0.0),
                          (((-2.9, -2.9, 0.0), (2.9, 2.9, 10.4), ((20.0, 6.0), (200.0, 20.0), (-60.0, 10.0))),
                           ((-2.9, -2.9, 0.0), (2.9, 2.9, 10.4), ((60.0, 40.0), (-20.0, 55.0))))),
    'KeepPlatform': (castle.keep_platform, (3.0, -5.8, 0.0),
                     (((-4.8, -5.3, 0.0), (4.8, 5.3, 1.6), ((30.0, 12.0), (200.0, 35.0))),
                      ((2.0, -5.3, 0.0), (4.8, -3.0, 1.6), ((25.0, 12.0), (60.0, 30.0))))),
    'KeepSteps': (castle.keep_steps, (3.4, 0.0, 0.0),
                  (((0.0, -2.9, 0.0), (3.0, 2.9, 1.9), ((60.0, 18.0), (140.0, 30.0), (5.0, 8.0))),)),
    'PillarTall': (castle.pillar_tall, (-1.1, -0.5, 0.0),
                   (((-0.9, -0.9, 0.0), (0.9, 0.9, 3.6), ((30.0, 8.0), (200.0, 20.0))),
                    ((-0.8, -0.8, 0.0), (0.8, 0.8, 1.3), ((20.0, 10.0),)),
                    ((-0.8, -0.8, 0.0), (0.8, 0.8, 3.6), ((30.0, 2.0),)))),
    'PillarMid': (castle.pillar_mid, (-1.1, -0.5, 0.0),
                  (((-0.9, -0.9, 0.0), (0.9, 0.9, 2.1), ((30.0, 8.0), (200.0, 30.0))),)),
    'PillarStump': (castle.pillar_stump, (-1.1, -0.5, 0.0),
                    (((-0.9, -0.9, 0.0), (1.5, 0.9, 1.4), ((30.0, 10.0), (160.0, 30.0))),)),
    'CottageA': (village.cottage_a, (2.0, -4.9, 0.0),
                 (((-3.6, -4.5, 0.0), (3.6, 4.7, 8.4), ((30.0, 8.0), (210.0, 14.0), (-65.0, 22.0))),
                  ((-3.2, -4.5, 0.0), (3.2, -3.9, 4.4), ((8.0, 5.0),)),
                  ((3.0, -4.3, 0.5), (3.6, 0.5, 4.3), ((62.0, 4.0),)))),
    'CottageB': (village.cottage_b, (0.6, -4.2, 0.0),
                 (((-3.6, -3.7, 0.0), (3.6, 3.7, 7.4), ((30.0, 8.0), (210.0, 14.0), (65.0, 30.0))),
                  ((-2.6, -3.7, 0.0), (0.6, -2.9, 3.0), ((10.0, 5.0),)),
                  ((0.3, -3.5, 3.5), (3.4, 0.5, 7.3), ((25.0, 38.0),)))),
    'Crate': (props.crate, (1.3, 0.6, 0.0),
              (((-0.7, -0.7, 0.0), (0.7, 0.7, 1.25), ((30.0, 18.0), (205.0, 32.0), (100.0, 10.0))),)),
    'Barrel': (props.barrel, (1.1, 0.6, 0.0),
               (((-0.5, -0.5, 0.0), (0.5, 0.5, 1.15), ((30.0, 14.0), (200.0, 42.0), (120.0, 4.0))),)),
    'Brazier': (props.brazier, (1.0, 0.7, 0.0),
                (((-0.45, -0.45, 0.0), (0.45, 0.45, 1.2), ((30.0, 12.0), (200.0, 38.0))),
                 ((-0.4, -0.4, 0.65), (0.4, 0.4, 1.2), ((20.0, 32.0),)))),
    'WallTorch': (props.wall_torch, (0.7, 0.2, -1.7),
                  (((-0.3, -0.5, -0.25), (0.3, 0.05, 0.45), ((40.0, 10.0), (-60.0, 25.0), (90.0, 0.0))),
                   ((-0.8, -0.8, -1.7), (0.8, 0.3, 0.5), ((30.0, 8.0),)))),
    'BannerPole': (props.banner_pole, (0.9, 0.2, -2.6),
                   (((-0.7, -2.2, -0.6), (0.7, 0.05, 0.8), ((50.0, 12.0), (-70.0, 20.0), (90.0, 2.0))),
                    ((-0.7, -2.2, 0.0), (0.7, -1.6, 0.8), ((30.0, 15.0),)))),
    'BannerCloth': (props.banner_cloth, (0.9, 0.3, -2.6),
                    (((-0.6, -0.3, -2.6), (0.6, 0.3, 0.1), ((15.0, 5.0), (60.0, 10.0), (165.0, 5.0))),)),
    'Sacks': (props.sacks, (1.1, 0.7, 0.0),
              (((-0.6, -0.5, 0.0), (0.6, 0.5, 0.7), ((30.0, 20.0), (205.0, 30.0), (120.0, 12.0))),)),
    'Rubble': (props.rubble, (1.6, 0.9, 0.0),
               (((-1.25, -1.2, 0.0), (1.25, 1.2, 0.4), ((30.0, 25.0), (200.0, 40.0))),
                ((-0.6, -0.6, 0.0), (0.6, 0.6, 0.4), ((60.0, 18.0),)))),
    'WeaponRack': (props.weapon_rack, (1.3, 0.4, 0.0),
                   (((-0.85, -0.3, 0.0), (0.85, 0.3, 2.4), ((20.0, 10.0), (200.0, 18.0), (75.0, 8.0))),
                    ((-0.5, -0.3, 1.2), (0.6, 0.3, 2.4), ((15.0, 10.0),)),
                    ((-0.85, -0.3, 0.0), (0.0, 0.3, 0.5), ((25.0, 28.0),)))),
    'Well': (village.well, (1.5, -0.9, 0.0),
             (((-1.2, -1.1, 0.0), (1.2, 1.1, 2.9), ((25.0, 10.0), (205.0, 20.0), (-60.0, 38.0))),
              ((-0.9, -0.95, 0.6), (0.95, 0.3, 1.6), ((15.0, 25.0), (75.0, 12.0))))),
    'Cart': (village.cart, (1.2, 1.3, 0.0),
             (((-1.3, -0.8, 0.0), (1.3, 0.8, 1.2), ((30.0, 15.0), (210.0, 25.0), (120.0, 12.0), (-40.0, 32.0))),)),
    'Fence': (village.fence, (0.5, 0.9, 0.0),
              (((-1.5, -0.2, 0.0), (1.5, 0.2, 1.15), ((15.0, 8.0), (195.0, 22.0))),
               ((-0.1, -0.2, 0.3), (1.3, 0.2, 1.15), ((25.0, 12.0),)))),
}

POINTS = {
    'Brazier': {'fire': props.FIRE},
    'WallTorch': {'flame': props.torch_flame()},
    'BannerPole': {'banner hangs from': props.banner_hang()},
}


def preview(name, frames, stand):
    """Renders the preview pictures of the model in the scene, with a figure for scale."""
    people = parts.figure(stand)
    for index, (low, high, views) in enumerate(frames):
        holder = parts.view_box(low, high)
        kit.render('West/%s_%d' % (name, index), [holder], views=views, samples=40)
        kit.bpy.data.objects.remove(holder)
    for person in people:
        kit.bpy.data.objects.remove(person)


def main():
    """Builds the models named on the command line, or all of them."""
    arguments = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = [argument for argument in arguments if argument != 'preview']
    unknown = [name for name in names if name not in MODELS]
    if unknown:
        raise SystemExit('Unknown model: %s' % ', '.join(unknown))
    for name, (build, stand, frames) in MODELS.items():
        if names and name not in names:
            continue
        kit.reset()
        parts.steady()
        model = build()
        low, high = parts.bounds(model)
        print('line %s: size %.2f x %.2f x %.2f, x %.2f to %.2f, y %.2f to %.2f, z %.2f to %.2f, materials %s' % (
            name, high.x - low.x, high.y - low.y, high.z - low.z, low.x, high.x, low.y, high.y, low.z, high.z,
            ', '.join(slot.name for slot in model.data.materials)))
        for label, point in POINTS.get(name, {}).items():
            print('line %s %s: blender (%.3f, %.3f, %.3f), godot (%.3f, %.3f, %.3f)' % (
                name, label, point.x, point.y, point.z, point.x, point.z, 0.0 - point.y))
        kit.export([model], 'Assets/Models/West/%s.glb' % name)
        if 'preview' in arguments:
            preview(name, frames, stand)


main()
