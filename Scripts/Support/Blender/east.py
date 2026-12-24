# Supports Scripts/MakeAssets.cs and is not run directly. Builds the models of the eastern shrine
# and garden (torii, lanterns, podium, pavilion, garden walls and dressing) into Assets/Models/East.
# Arguments: model names to build only those, and --preview to also render preview pictures.
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit

import east_common as common
import east_dressing
import east_garden
import east_gate
import east_pavilion
import east_stone

MODELS = {
    'Torii': east_gate.build_torii,
    'Shide': east_gate.build_shide,
    'RopeTassel': east_gate.build_rope_tassel,
    'StoneLantern': east_stone.build_stone_lantern,
    'ShrinePlatform': east_stone.build_shrine_platform,
    'ShrineSteps': east_stone.build_shrine_steps,
    'ShrinePavilion': east_pavilion.build_shrine_pavilion,
    'PaperLantern': east_garden.build_paper_lantern,
    'GardenWall18': east_garden.build_garden_wall_18,
    'GardenWall9': east_garden.build_garden_wall_9,
    'GardenWall12': east_garden.build_garden_wall_12,
    'GardenDeck': east_stone.build_garden_deck,
    'OfferingBox': east_dressing.build_offering_box,
    'WaterBasin': east_dressing.build_water_basin,
    'Hokora': east_dressing.build_hokora,
    'Jizo': east_dressing.build_jizo,
    'SteppingStones': east_dressing.build_stepping_stones,
    'BambooFence': east_dressing.build_bamboo_fence,
    'Nobori': east_dressing.build_nobori,
    'NoboriCloth': east_dressing.build_nobori_cloth,
    'IncenseBurner': east_dressing.build_incense_burner,
}


def main():
    """Builds the models named in the arguments, or all of them."""
    arguments = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    common.OPTIONS['preview'] = '--preview' in arguments
    names = [name for name in arguments if not name.startswith('--')]
    unknown = [name for name in names if name not in MODELS]
    if unknown:
        raise SystemExit('error: unknown model %s (known: %s)' % (', '.join(unknown), ', '.join(MODELS)))
    for name in names or MODELS:
        MODELS[name]()
    kit.reset()


main()
