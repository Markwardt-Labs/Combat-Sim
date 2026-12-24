# Animation

How a fighter's state becomes a body in motion. The fight itself knows nothing of animations: it only has actions with start and end ticks, and everything here is derived from those.

## One skeleton for every body

Every character model and both animation libraries are imported onto Godot's humanoid profile, so all of them rest in the same pose with the same bone axes. `BodyFrame` reads that rest pose once per model, and a `BodyClip` stores rotations against it, so any clip fits any body and a taller class simply takes longer steps.

`ClipLibrary` samples the animations of `Assets/Animations` into `BodyClip`s at a steady rate when they are first asked for. From then on a pose at any moment is two array reads and a blend, without the engine's animation player: sixteen fighters cost almost nothing, and a pose can be asked for at any time, in any order, which the timing below needs.

## The pose is a function of the state

`FighterAnimator` makes a `BodyPose` from the fighter's action, the ticks since it began and its speed, and from nothing else apart from a short blend out of whatever was shown when the action changed. Two clients therefore show the same fighter the same way, a correction from the host never leaves an animation half played, and a view can be created in the middle of anything.

## Strikes keep the timing of the fight

`SwingBook` names, for each kind of strike, a part of an animation and the moment in it where the blow lands, which was measured from the animation. `FighterAnimator` lays that moment on the tick at which the move hits and stretches or cuts the wind-up before it to the move's own. What a player sees before a strike is therefore exactly the time they have to answer it, whatever the content says the move's timing is, and a move can be retimed in the content without touching an animation.

What no animation has is added by posing limbs directly (`SwingOverlay`): a thrust, a kick, a raised guard, a plunge.

## Hands and weapons

`WeaponRack` says for each weapon which models are carried, where on the model the hands hold it, how it is turned in the hand and which stance goes with it. `FighterRig` puts the model into the right hand, and for a weapon held in both hands bends the left arm with `ArmSolver` until that hand is on its place on the weapon, since no stored animation can know where a weapon of another length has its grip. The fingers close around whatever is held.

The stance clips only give the legs and the trunk, eased toward plain standing by the weapon's `Rise`, because the library has a single armed stance and it is far too low and wide for most weapons. Where the weapon waits is the weapon's guard instead: a place for the right hand and a direction for the weapon, which the same solver holds while the fighter stands, walks and jumps and lets go of at a sprint. A new weapon therefore needs numbers, not an animation.

## What is only for the eye

The short freeze on a hit and the rim glow of a status (`BodyTint.gdshader`) are added by `FighterView` and never reach the fight.
