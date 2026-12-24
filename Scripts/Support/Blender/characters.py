"""Builds the bodies of the classes: a MakeHuman body made with MPFB on the game_engine rig, dressed in garments
cut from the fitted helper geometry the body carries, in cloth that hangs in pleats, and in armor and gear shaped
over the outlines of the body.

Run through run.sh from the repository root: sh Scripts/Support/Blender/run.sh Scripts/Support/Blender/characters.py [names] [--quick]
Needs the MakeHuman system assets and packs under Scripts/Support/Data/Sources/MakeHuman. With --quick the
pictures are rough and the hard poses are left out. --box=Name:x,y,z:x,y,z:turn,tilt adds a close picture of
what is between two corners (in meters, on the ground, the front toward -y) from a direction.

The work is in the modules beside this one: characters_body.py (the body, its outlines and weights, export and
pictures), modules for the kinds of parts the classes are made of (such as characters_shapes.py,
characters_cloth.py, characters_plate.py and characters_gear.py), and one module for each class.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import addon_utils

from characters_barbarian import barbarian
from characters_body import Body
from characters_knight import knight
from characters_mage import mage
from characters_martial import martial_artist
from characters_samurai import samurai
from characters_sorcerer import sorcerer

BUILDERS = {'Knight': knight, 'MartialArtist': martial_artist, 'Samurai': samurai, 'Barbarian': barbarian, 'Sorcerer': sorcerer, 'Mage': mage}

if __name__ == '__main__':
    addon_utils.enable('mpfb', default_set=True)
    asked = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    Body.quick = '--quick' in asked
    for option in [name for name in asked if name.startswith('--box=')]:
        label, low, high, view = option[len('--box='):].split(':')
        Body.boxes.append((label, tuple(float(value) for value in low.split(',')), tuple(float(value) for value in high.split(',')),
                           (tuple(float(value) for value in view.split(',')),)))
    for wanted in [name for name in asked if not name.startswith('--')] or list(BUILDERS):
        BUILDERS[wanted]()
