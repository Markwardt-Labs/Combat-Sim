# Assets

Everything the game shows. All of it but the fonts is either made for this project or CC0, so it
may be shipped without attribution; the sources are named here anyway. The fonts are under the SIL
Open Font License, whose text lies next to them and in `THIRD-PARTY-NOTICES.txt`.

## What is where

- `Materials/*.json`: every material by name. Models only carry material names, and the game
  replaces each with the material of that name, so a look is changed here and nowhere else.
- `Textures/<Name>/`: PBR texture sets (`_Color`, `_Normal`, `_ORM`) and foliage pictures
  (`_Color.png` with transparency). `Textures/Sources.md` lists where each set comes from.
- `Models/West`, `Models/East`, `Models/Weapons`: buildings, props, weapons and pickups, built by
  the Blender scripts of this repository.
- `Models/Nature`: trees, bamboo and grass grown by a script, and rocks, stumps, ferns and shrubs
  cut from scans.
- `Characters/`: the bodies of the six classes on the humanoid skeleton, with their own textures.
- `Animations/`: the animation libraries every body shares.
- `Shaders/`: surfaces, terrain, foliage, weather, fire and the glow of a fighter's state.
- `Sky/`: the overcast sky that lights the valley.
- `Interface/Fonts/`: the typefaces of the interface.

## Sources and licenses

| What | Source | License |
| --- | --- | --- |
| Texture sets | [Poly Haven](https://polyhaven.com) and [ambientCG](https://ambientcg.com), see `Textures/Sources.md` | CC0 |
| Sky | Poly Haven HDRI `overcast_soil_puresky` | CC0 |
| Rocks, stumps, ferns, shrubs | Poly Haven scans `rock_moss_set_01`, `rock_moss_set_02`, `tree_stump_01`, `tree_stump_02`, `rock_face_02`, `fern_02`, `shrub_03` | CC0 |
| Leaves, needles, blossoms, grass blades | ambientCG atlases `LeafSet013`, `LeafSet014`, `LeafSet016`, `LeafSet019`, `LeafSet027`, `Foliage001` | CC0 |
| Animations | [Quaternius](https://quaternius.com) Universal Animation Library 1 and 2, see `Animations/License.txt` | CC0 |
| Character bodies, skin, eyes, hair, beards | [MakeHuman](http://www.makehumancommunity.org) system assets and the beards of the CC0 asset pack `bodyparts05`, put together with MPFB 2 | CC0 |
| Buildings, props, weapons, trees, clothes, armor, gear | Made for this project by `Scripts/Support/Blender` | The license of this repository |
| Lacing, embroidery, charms, fur, and the barbarian's hair, beard and skin | Drawn by `Scripts/Support/Textures/characters.py` and `barbarian.py`, the last three over MakeHuman pictures | The license of this repository |
| Fonts | Cinzel and Alegreya Sans, see `Interface/Fonts` | SIL Open Font License 1.1 |

## Making them again

`dotnet run --file Scripts/MakeAssets.cs` rebuilds everything that is generated, and
`dotnet run --file Scripts/MakeAssets.cs -- <stage> [names]` one stage of it. It needs `python3`
with Pillow and Blender 4.0 on the path. What it downloads and what the scripts write while they
work (caches, Blender's settings, preview pictures of every model) goes to the git-ignored
`Scripts/Support/Data/`.

The characters need two things that the script does not fetch, both kept under
`Scripts/Support/Data/`:

- MPFB 2 (`mpfb-2.0-b1.zip` from the releases of `makehumancommunity/mpfb2` on GitHub) unpacked
  into `Blender/scripts/addons/mpfb`.
- The MakeHuman system assets unpacked into `Sources/MakeHuman/system`, and the asset pack named
  above unpacked into `Sources/MakeHuman/packs/bodyparts05` (its `_cc0` archive from the asset pack
  pages of the MakeHuman community site).

A body brings the pictures of its skin, eyes and hair into `Characters/Textures/` only if something
of it still shows them once it is dressed, so a class under a closed helmet leaves none behind.

The animation libraries and the sky are kept as they were downloaded and are not rebuilt.

## Rules for new assets

- A model is geometry only: meters, one mesh, its origin in the middle of its foot on the ground,
  its front toward +Z in Godot, UVs in meters, and no materials of its own beyond their names.
- A new look is a new entry in `Materials/*.json`, not a material inside a model.
- Wood grain and planks run along V. A texture set whose grain runs the other way is marked
  `"turned"` in `Scripts/Support/Textures/sets.json`.
- Foliage is cards with a picture that has holes, and the see-through part of that picture carries
  the mean color of the rest, or its smaller copies darken at every edge.
