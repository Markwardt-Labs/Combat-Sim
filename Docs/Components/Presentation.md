# Presentation

`GameScreen` runs the client and draws what it knows, once per frame: input and aim, `GameClient.Update`, `FighterSampler`, the views, and `EventDirector`, which turns events into effects, sounds and camera moves.

## Aim

`AimDirector` steers attacks before the input is sent, and the host only sees the resulting angles. A move without projectiles goes for the best enemy along the push of the stick, or in front of the fighter when nothing is pushed, by distance and angle. A move with projectiles goes for the enemy closest to the middle of the picture and leads them by most of their speed, or to the point behind the middle of the picture.

## Camera

`CameraRig` stays behind the fighter without a shoulder offset, so that attacks in all directions read equally well. It drifts behind a running fighter unless the player has just turned it, turns with a locked enemy, follows jumps slowly so that height is visible, and moves in at once when something is in the way but out slowly.

## Animation

There are no animation files. `PoseBook` holds key poses as joint angles, and `FighterAnimator` blends between them by the ticks of the current move, so the weapon passes through the target when the hit is active, whatever the timing in the content. `FighterRig` puts the angles on a skeleton of nodes, and `WeaponTrail` draws a ribbon through the path of the blade, filling in the curve between frames.

## Hit stop

On a hit, both fighters' views hold their pose for a few hundredths of a second while the fight goes on underneath. It is purely visual, since stopping the simulation for two fighters among sixteen would let the others hit them for free.
