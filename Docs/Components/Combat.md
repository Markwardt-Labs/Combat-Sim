# Combat

`World` advances everything by one tick: `FighterMotor` moves the fighters and runs their actions, `CombatResolver` decides strikes, `GrabResolver` holds and throws, and `ProjectileSystem`, `ZoneSystem` and `PickupSystem` run the rest. What the moves are is data from `Source/Content/`.

## Actions and moves

A fighter is always in one `FighterAction`, which has a start and an end tick. A move is the action `Move` with the id of a `MoveDefinition`. Its hits, motions, projectiles and effects are placed at ticks after its start, and from its cancel tick on it can be left for the next move, a dodge, a block or a jump.

A button pressed too early is remembered for 14 ticks and used as soon as something may follow, and a string is kept for 20 ticks after a move ends. When several buttons wait, the order of priorities in `FighterMotor` decides.

## Which move a button gives

The situation is checked from the rarest to the most common: riposte after a parry or perfect dodge, flying or plunging in the air, sprint and dodge openings, the follow-up named by the current move, and at last the weapon's first light or heavy. Switching weapons cancels the current move and takes 8 ticks, short enough for the first strike of the other weapon to go on with the combo.

## Resolving a strike

In this order: a victim in the untouchable part of a dodge evades it, which counts as a perfect dodge; an active counter stance turns a melee blow against its owner; a block facing the blow takes it, or parries it within 10 ticks of being raised, unless it cannot be blocked; anything else lands. A strike touches each victim once per hit window.

Damage falls by 9 percent with each hit of a combo, down to 35 percent, and each hit in the air lifts less. The fourteenth hit always knocks down. The count starts over once the victim could act for 24 ticks or got up, so that two attackers cannot hold someone forever. Armor takes the damage without the stagger, except from hits that break armor.

## Grabs

A grab ties two fighters together through `Partner`, and the held one is placed by the holder until a throw or the time limit ends it. Up to three light strikes fit in between. In the first 16 ticks the victim can break free. Being hit from outside also ends it.

## Arriving

A fighter comes back four seconds after its death, at one of the places farthest from everyone. Nothing touches it for 2.5 seconds from its first input on, and for 12 seconds at most while it gives none, since its player may still be looking at a loading screen. Starting a move ends the protection at once.

## Bots

`BotDirector` fills the game up to the wanted number and takes a bot out when a player needs the place. `BotBrain` produces a `FighterInput` like a player's, sees others with a delay, and has no other access to the fight, so bots follow every rule that players do.

What a bot knows of the map is a `NavGrid`: cells of 0.75 meters in which a body can stand, found once by walking the map from the places where fighters enter with `Arena.Floor` and `Arena.Collide` themselves, so that steps, platforms and drops come out as the game has them. While the straight line to the enemy cannot be walked, the bot plans the shortest way through the cells (A*, again every 0.4 seconds), heads for the farthest cell of it that it can walk to straight on, and neither strikes nor shoots. Should it still get nowhere for half a second of trying, it turns aside for a moment.
