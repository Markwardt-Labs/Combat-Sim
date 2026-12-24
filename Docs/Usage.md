# Usage

## Hosting

Choose a class and two weapons under **Fighter**. Under **Host game**, enter your name, set the port and the number of bots, and press **Host game**. Others on the same network see the game in their list under **Join game** when it uses the default port, 27960. Anyone else enters your address, with `:port` behind it if it is not the default. For players outside your network, forward the UDP port on your router to your machine.

The game ends for everyone when the host leaves.

## Joining

Under **Join game**, pick a game from the list, or enter an address such as `192.168.1.20` or `example.org:27960` and press **Join game**. Host and players need the same version of the game. A game that cannot be reached, or that ends, leads back to the menu, which says why.

## Menus

Every entry of the main menu opens a page, and Esc, or B on a gamepad, goes back one step everywhere. **Settings** holds fullscreen, the quality of the picture (which counts from the next match), the volume, the speed of the camera and whether a flick moves a lock on, and keeps them between sessions. **Controls** lists the keys and buttons below.

While a game loads, Esc turns back to the menu. In a game, Esc or Start opens a menu over the fight, which goes on meanwhile. Its **Fighter** page counts from your next life, and **Leave match** asks before it gives up your score.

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
| Next enemy while locked | Flick the mouse aside | Flick the right stick aside |
| Scores | Tab | Back |
| Chat | Enter | |
| Menu | Esc | Start |

## Fighting

- **Aim.** Attacks go for the enemy in the direction you push, and close a small gap by themselves. Shots go for whoever is in the middle of the picture. A diamond marks the target. A lock keeps one enemy in view, moves on to the next one on the side you flick the look to, and takes the next one at hand when that enemy falls. A turning mark shows it, and the name and health of the locked enemy stand at the top of the screen.
- **Combos.** Lights chain. A heavy after one light launches, and after two or more it finishes the string. Heavies chain into each other, and holding the first one charges it. Attacking out of a sprint or a dodge gives other openings. Repeated hits on the same victim do less and less damage.
- **Air.** Jump after a launched enemy and go on with lights. In the air, heavy plunges down, the special move is a flying strike, and grab seizes an enemy in the air and drops them on their head. Running into a wall while jumping runs along it, and another jump leaps off.
- **Defence.** Blocking stops everything from the front but costs stamina, and an empty bar breaks the guard. A block raised just before the blow is a parry: the attacker reels and you may riposte with a light or heavy attack. A dodge that slips through a blow opens the same riposte. Out of a struck guard you can dodge, or strike back at once with an attack.
- **Grabs.** A grab goes through a block. Strike the victim up to three times with lights, then throw them where you push. The victim can press grab at once to break free. Walls hurt whoever is thrown into them.
- **Executions.** A heavy attack on a reeling enemy with a quarter of their health or less ends it.
- **Weapons.** Switching cuts a move short, so a combo can go on with the other weapon. Any fighter can take any two weapons.
- **Magic and fury.** Skills cost mana and need time to come back. Fighting fills the fury bar, and a full one pays for the ultimate.
- **Pickups.** On the stone plinths around the map, a gourd that glows red restores health, a blue crystal mana and a brazier of coals fury. A taken one comes back when the dial on its plinth has filled. The fallen leave small flames in the same colors.
- **On screen.** Bottom left: health, stamina and mana, with whatever lasts on you above them. Bottom middle: the special move of the weapon, the three skills and the ultimate with their keys and the time until they are back, over the fury bar. Bottom right: the weapon in hand and the one put away. Top right: who slew whom. Tab holds the standings.
- **Death.** You return after four seconds. Nothing touches you until a moment after you first move, or until you attack; standing still keeps that for twelve seconds at most. A fighter or weapons chosen in the menu count from the next life.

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
