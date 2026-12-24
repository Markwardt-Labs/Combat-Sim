# Supports Scripts/MakeAssets.cs and is not run directly. Builds the weapon, shield, projectile and
# pickup models of the game into Assets/Models/Weapons: every model, or only the ones that are
# named. With --quick the preview pictures are left out.
import os
import sys

from mathutils import noise

# Keeps Python from leaving compiled copies of these scripts in a __pycache__ folder next to them.
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
import weapons_blades as blades
import weapons_hafted as hafted
import weapons_items as items
import weapons_parts as parts

MODELS = {
    'Longsword': blades.longsword,
    'ArmingSword': blades.arming_sword,
    'Katana': blades.katana,
    'Saya': blades.saya,
    'Naginata': blades.naginata,
    'Kunai': blades.kunai,
    'Greataxe': hafted.greataxe,
    'BoStaff': hafted.bo_staff,
    'ArcaneStaff': hafted.arcane_staff,
    'Longbow': hafted.longbow,
    'Arrow': hafted.arrow,
    'KiteShield': items.kite_shield,
    'WarFan': items.war_fan,
    'Talisman': items.talisman,
    'PickupHealth': items.pickup_health,
    'PickupMana': items.pickup_mana,
    'PickupFury': items.pickup_fury,
}


def main():
    """Builds the models named after `--`, or all of them."""
    arguments = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    parts.QUICK[0] = '--quick' in arguments
    names = [argument for argument in arguments if not argument.startswith('--')] or list(MODELS)
    for name in names:
        kit.reset()
        # Blender seeds the noise behind kit.roughen anew in every session: without a fixed seed
        # a model would come out a little different at every build.
        noise.seed_set(1)
        MODELS[name]()


main()
