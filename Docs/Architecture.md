# Architecture

## The host decides everything

One machine simulates the fight and all others show it. Peer to peer lockstep was rejected because everyone would wait for the slowest connection, and trusting each client with its own hits was rejected because it invites cheating and lets two players both win the same exchange. The price is that a hit is only certain after a round trip, which the presentation hides.

A hosting player joins their own server through the loopback address like everyone else. That costs a few milliseconds of delay for the host and in return there is a single code path, which every test and every game exercises.

## The simulation knows nothing of the engine

`Source/Simulation/` and `Source/Content/` are plain C# with Godot's math types and their own terrain and collision. The host runs them on a thread of its own at 60 ticks per second, whatever the frame rate, and tests run whole battles in moments. Godot's physics was rejected because the client has to repeat many ticks of its own fighter within one frame, exactly as the host computed them, and the engine's physics step can neither be repeated nor run apart from the scene. The map is therefore made of simple shapes generated from a seed, so that only the seed crosses the network.

## Prediction by the same code

The player's own fighter runs through `FighterMotor` on the client at once and again on the host. The client rounds its state to the precision of the network after every tick, so an undisturbed prediction is identical to the host's result, bit for bit, and any difference means that something really happened. Only then does the client start over from the host's state and repeat its inputs.

Being hit cannot be predicted, and neither are hits on others: a hit shown and then taken back feels worse than one that comes a moment later.

## Others are shown in the past, and struck there

Other fighters are drawn a little behind the newest snapshot, between two known states. Guessing ahead was rejected since fighters change direction all the time. To keep a blow fair for the attacker, the host checks melee hits against where the victim was in the attacker's picture as well as where they are now, up to a quarter of a second back. Projectiles are not rewound, since they can be seen coming and dodged.

## One unreliable stream instead of two channels

State is sent as differences against the last snapshot the client confirmed, so a lost packet needs no repetition: the next one covers it. What must arrive, such as events, names and chat, rides along in every packet until it is confirmed. A separate reliable channel, or a library that has one, would add waiting for lost packets, which is what a fast fight cannot afford.

Protobuf carries it all. Its variable length integers make small differences one byte each, and unset fields cost nothing, so no hand-written bit packing is needed. A battle of 16 takes each player roughly 10 KiB per second down and 2 to 3 up.

## Moves are data

Every attack is a record of ticks: when it can hit, how it moves the fighter, what may interrupt it, what follows. Combos, riposte, launchers and skills are links between such records. The animation reads the same record, so that a swing always matches its hit. A script per move was rejected since it could not be predicted and tested in one way.

## Looks are data, and the art is made by scripts

A model is bare geometry whose surfaces only name a material, and the materials are described in a few JSON files and built at start. One description then serves every model that wears it, a look is tuned without opening a model, and wetness, moss and wind come from a handful of shared shaders instead of being painted into each asset. Carrying materials inside the models was rejected because every exporter writes them differently and none of them knows of rain.

The models themselves, the bodies and most textures are written by scripts from free sources (CC0 scans, texture sets and a parametric human) rather than bought or drawn by hand, so that a whole kind of asset can be changed in one place and made again. The cost is that nothing is sculpted, which bounds how fine a single object gets.

## Clips for the body, ticks for the blade

The bodies are moved by motion clips retargeted onto one shared skeleton, but a strike is not played from a clip: its swing is laid over the body from the ticks of the move, the same record the host decides hits by, so that the weapon is in the target when the hit counts, whatever the timing in the content. Playing whole attack clips was rejected because their timing would then be a second truth beside the move data.

## Sounds from code

All sounds are synthesized waves made at start, so that nothing has to be licensed. Replacing them touches only `Source/Audio/`.
