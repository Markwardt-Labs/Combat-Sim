# Usage

## Hosting

Choose a name, a fighter and two weapons, set the port and the number of bots, and press **Host game**. Others on the same network see the game in their list under **Join** when it uses the default port, 27960. Anyone else enters your address, with `:port` behind it if it is not the default. For players outside your network, forward the UDP port on your router to your machine.

The game ends for everyone when the host leaves.

## Joining

Pick a game from the list, or enter an address such as `192.168.1.20` or `example.org:27960`, and press **Join game**. Host and players need the same version of the game.

## Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move, look | WASD, mouse | Left stick, right stick |
| Light attack | Left click | X |
| Heavy attack | E, first side button | Y |
| Block, parry | Right click | Left trigger |
| Dodge, hold to sprint | Shift | Right shoulder |
| Jump | Space | A |
| Grab, throw | F | Right trigger |
| Special move of the weapon | R | Left shoulder |
| Throwing blade | G, second side button | B |
| Skills | 1, 2, 3 | D-pad left, up, right |
| Ultimate | 4, X | Press left stick |
| Switch weapon | Q, wheel | D-pad down |
| Lock on | T, middle click | Press right stick |
| Scores | Tab | Back |
| Chat | Enter | |
| Menu | Esc | Start |

## Fighting

- **Aim.** Attacks go for the enemy in the direction you push, and close a small gap by themselves. Shots go for whoever is in the middle of the picture. A diamond marks the target. A lock keeps one enemy in view, and the next one when that enemy falls.
- **Combos.** Lights chain. A heavy after one light launches, and after two or more it finishes the string. Heavies chain into each other, and holding the first one charges it. Attacking out of a sprint or a dodge gives other openings. Repeated hits on the same victim do less and less damage.
- **Air.** Jump after a launched enemy and go on with lights. In the air, heavy plunges down, the special move is a flying strike, and grab seizes an enemy in the air and drops them on their head. Running into a wall while jumping runs along it, and another jump leaps off.
- **Defence.** Blocking stops everything from the front but costs stamina, and an empty bar breaks the guard. A block raised just before the blow is a parry: the attacker reels and you may riposte with a light or heavy attack. A dodge that slips through a blow opens the same riposte. Out of a struck guard you can dodge, or strike back at once with an attack.
- **Grabs.** A grab goes through a block. Strike the victim up to three times with lights, then throw them where you push. The victim can press grab at once to break free. Walls hurt whoever is thrown into them.
- **Executions.** A heavy attack on a reeling enemy with a quarter of their health or less ends it.
- **Weapons.** Switching cuts a move short, so a combo can go on with the other weapon. Any fighter can take any two weapons.
- **Magic and fury.** Skills cost mana and need time to come back. Fighting fills the fury bar, and a full one pays for the ultimate.
- **Orbs.** Orbs on the map and those left by the fallen restore health, mana and fury.
- **Death.** You return after four seconds, safe for a moment until you attack. A fighter or weapons chosen in the menu count from the next life.

## Launch options

Options for the game come after `--`, for example `Markwardt.CombatSim.x86_64 -- --join=192.168.1.20`.

| Option | Effect |
| --- | --- |
| `--host` | Hosts and plays at once |
| `--join=<address[:port]>` | Joins at once |
| `--server` | Only hosts, without a player |
| `--port=<number>` | The port to host on |
| `--bots=<number>` | How many bots fight along. They make room for players |
| `--name=<text>` | The name of the player, or of the dedicated server |
| `--seed=<number>` | The map to host. The same number always gives the same map |

## Dedicated server

Run the game without a window as `Markwardt.CombatSim.x86_64 --headless -- --server --port=27960 --bots=4`. Everyone, including you, then joins as a player.
