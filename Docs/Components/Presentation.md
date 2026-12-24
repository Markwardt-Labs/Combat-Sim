# Presentation

`GameScreen` runs the client and draws what it knows, once per frame: input and aim, `GameClient.Update`, `FighterSampler`, the views, and `EventDirector`, which turns events into effects, sounds and camera moves. Until the valley stands and the first snapshot has arrived, a loading screen covers the picture and the player's input is held back.

## Aim

`AimDirector` steers attacks before the input is sent, and the host only sees the resulting angles. A move without projectiles goes for the best enemy along the push of the stick, or in front of the fighter when nothing is pushed, by distance and angle. A move with projectiles goes for the enemy closest to the middle of the picture and leads them by most of their speed, or to the point behind the middle of the picture.

A lock overrules both until it is let go, and passes to the next enemy at hand when the locked one falls. It has no button for moving on: `FlickReader` tells a quick sideways pull of the mouse or push of the stick from looking around, and the lock then goes to whoever comes next on that side as the camera sees them (`TargetFinder.Beside`). A pull of the mouse is measured by how far it would turn the camera, so that the speed the player has set counts rather than the mouse, and a setting turns the whole of it off for those it gets in the way of.

## Camera

`CameraRig` stays behind the fighter without a shoulder offset, so that attacks in all directions read equally well. It drifts behind a running fighter unless the player has just turned it, follows jumps slowly so that height is visible, and moves in at once when something is in the way but out slowly. With an enemy locked it turns along the line to them, except up close: from straight behind, the own fighter would hide whoever stands in front of it, so within a few meters the camera keeps up to 26 degrees to the side of that line it is on already. Two lights ride with it that fall on fighters alone (`RenderLayers.Fighters`), one from beyond them for an edge and a faint one from the camera, since the valley is kept dark and a dark fighter in front of it would be lost.

## Hit stop

On a hit, both fighters' views hold their pose for a few hundredths of a second while the fight goes on underneath. It is purely visual, since stopping the simulation for two fighters among sixteen would let the others hit them for free.

## Effects

Everything an effect is drawn with is made once by `EffectKit`, which `ModelKit.Effects` hands to every view: the meshes, one material per effect shader and the styles of the particle bursts. What differs between two uses of a shader (a tint, an age and four numbers of shape) is set per instance, so nothing makes a mesh or a material while the game runs. A tint carries light in its color and cover in its alpha (`blend_premul_alpha`): without cover it adds light, with cover it hides what is behind it, so the same shaders draw sparks, smoke and blood. The tone curve washes bright color out to a pale shade, so the body of a flame or a spell is drawn dim with some cover (`EffectKit.Dense`), and only cores and flashes go far above one, where the glow picks them up.

`EffectPalette` holds the brushes: pools of one-shot particle bursts, of sprites (flash, ring, cut, shaft, mark on the ground), of lights without shadows and of floating words. A brush takes the next member of its pool whether it is done or not, so a crowded fight reuses what exists instead of growing. `Burst.gdshader` moves the particles and bounces them off the height of the ground each throw is given. A mark on the ground is a box that finds the ground in the depth buffer, so it follows slopes and steps without a mesh, and it only lands on what lies level, so whoever stands in it is not painted over.

`EffectLayer` has one recipe for each kind of happening and `SpellEffects` one for each kind of projectile and zone; `EventDirector` only chooses. An event tells who struck whom, not where or how, so `BlowReader` takes the place of a blow from the two fighters, its direction from the swing of the striker's move, its weight from the damage and whether it cuts from the weapon. What no event tells (steps and landings in the wet, dodges, a step through the air, a spell that goes off around its caster) `FighterEffects` reads from how a shown fighter changed since the last frame.

`FighterAura` shows what lasts on a fighter (ward, burn, chill, haste, rage, regeneration, a ready riposte, a held blow) and builds each part when a fighter first needs it. `WeaponTrail` keeps where the blade was in the last moments and turns the blade between two of them instead of sliding it, in as many steps as the angle needs, so a swing leaves an arc at any frame rate. `TrailTones` takes its light from the weapon, the move and what the fighter carries.

A status also edges the body in its color (`BodyTint.gdshader`, laid over the model by `FighterRig.Tint`). A blow lights up the whole body for an instant, but what lasts keeps to a thin line at the outline: an unshaded glow is far brighter than a fighter in the dusk, and more of it would drown the body in one color.

`EntityLayer` tells a view whose record is gone to leave instead of freeing it, so the streak of a projectile thins out behind the burst of its impact and the spikes of an upheaval sink back into the ground. A projectile, pickup or zone view reads its record again only when the values change.
