# Assets

How models, materials and textures reach the screen. What the files are and where they come from is in `Assets/README.md`.

## Materials by name

A model carries geometry and the names of its materials, nothing else. `AssetLibrary` reads every `Assets/Materials/*.json` and replaces each material of a loaded mesh with the one of that name, built once and shared. A look is therefore changed in one place for every model that uses it, a model never has to be exported again for it, and the Blender scripts that build the models read the same files for their previews.

An entry names a texture set (`set`) or a plain colour (`tint`), the size of one tile in meters, and what the surface shader should do with it: moss, paint over wood, glow, sway in the wind, two sides. `kind: foliage` makes it a leaf material instead. `MaterialDefinition` lists every option.

## Surfaces

`Surface.gdshader` and its two-sided twin share `SurfaceCore.gdshaderinc`, so every solid thing answers the weather the same way:

- **Rain.** The global `wetness` darkens what is rough and polishes it, more on what faces the sky.
- **Moss.** Grows where a surface faces up, near the ground and in its crevices, by how readily the material takes it, and climbs trunks in patches on the weather side.
- **Ground.** Each instance is told the height of the ground under it, so moss and dirt gather at its foot wherever it stands.
- **Wind.** `Wind.gdshaderinc` leans everything that grows by the same gusts, so a trunk and its leaves move together.

The terrain has its own shader, which blends forest floor, leaf litter, dirt, mud, cobbles and paving by the picture that `GroundPainter` paints.

## Foliage

Leaves are cards with a picture that has holes (`Foliage.gdshader`). Three things keep them from looking like cards:

- The cards of a crown carry normals that point out of the crown, so it is lit as one rounded mass, and the shader turns them toward the sky a little, since an overcast day lights the underside of a crown through its gaps.
- The holes are read from a sharper copy of the picture than the colour is, and what the smaller copies lose of thin leaves is made up for, so a crown neither melts into blocks nor thins out in the distance.
- The edge of every hole is one pixel wide and handed to multisampling, which smooths it without sorting anything.

Vegetation is on its own render layer, so that the rain falls through it and firelight throws no shadows of whole crowns.

## Characters

A class is a parametric human body on a fixed rig that a script dresses, so its proportions, its clothes and its gear are numbers that can be changed and built again, and no class is sculpted by hand.

- **Fitted to the body.** The body is measured into outlines around its trunk and limbs. Plates, straps, belts and hems are shaped over those outlines with a gap, so they sit on this body whatever its build, and cloth takes the outline of something that hangs or is pulled tight instead of clinging.
- **Weights from the skin.** A garment follows what the skin next to it follows, a rigid piece such as a helmet or a pouch follows bones as a whole, and layered robes share one set of weights so that they cannot cross each other in a wide stance.
- **Covered skin is gone.** What a garment hides is cut out of the body, so nothing can poke through in a hard pose. A full build pictures the result at rest and in three hard poses to check exactly that.
- **One skeleton.** Only the mesh differs between classes: bone names and rest pose stay those of the rig, which is what lets every clip and every weapon fit every body.

Thin things that would cost too many triangles are cards with a picture that has holes, shown by the `hair` kind: hair and beards, fur tufts planted over a hide, the lacing of lamellar armor, embroidery and paper charms.

## Detail in the distance

Every tree has a twin with a third of its cards, each larger, which takes over beyond a distance that the graphics quality sets. The woods on the hills are simpler models still. Ground cover is drawn in batches per patch of ground and shrinks into the ground at the edge of its range instead of popping.
