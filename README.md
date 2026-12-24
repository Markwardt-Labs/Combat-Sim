[![Release](https://img.shields.io/github/v/release/Markwardt-Labs/Combat-Sim?label=Release)](https://github.com/Markwardt-Labs/Combat-Sim/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Build](https://github.com/Markwardt-Labs/Combat-Sim/actions/workflows/build.yml/badge.svg)](https://github.com/Markwardt-Labs/Combat-Sim/actions/workflows/build.yml)

# Combat Sim

A third-person action combat game for up to 16 players, built with Godot 4.7.2 and C#, with the camera and pace of the classic ninja action games. Knights, barbarians and mages meet samurai, martial artists and sorcerers on one open map, where everyone fights everyone and the fallen come back a few seconds later. Fighters chain combos, launch and juggle, block, parry, counter, dodge, grab, throw, run along walls, cast magic and switch between two of ten weapons in the middle of a string. One player hosts, the others join over UDP, and bots fill the gaps. The valley is a dark, rain-soaked place between a ruined castle and an overgrown shrine, built from CC0 sources and models made here; the sound is still synthesized in code.

## Requirements

- Windows 10 or 11, 64-bit, or Linux, x86-64 (glibc-based distro), with graphics that support Vulkan. No separate .NET runtime install is needed.
- To host for players outside your own network: UDP port 27960 (or the one you choose) forwarded to the host.

## Installing

Download the `.zip` for your platform from the latest [Release](https://github.com/Markwardt-Labs/Combat-Sim/releases/latest) and extract the whole of it. The executable needs the files and folders beside it.

- **Windows** - extract `Markwardt.CombatSim-windows.zip` and run `Markwardt.CombatSim.exe`.
- **Linux** - extract `Markwardt.CombatSim-linux.zip`, mark the program executable if needed (`chmod +x Markwardt.CombatSim.x86_64`), and run it.

## Documentation

| File | Covers |
| --- | --- |
| [Docs/Usage.md](Docs/Usage.md) | Player guide: hosting, joining, controls, how fighting works, launch options, dedicated server |
| [Docs/Architecture.md](Docs/Architecture.md) | Design decisions and their reasons |
| [Docs/Project.md](Docs/Project.md) | Repository tooling: scripts, running from source, scripted scenarios, publishing, CI |
| [Docs/Components/](Docs/Components) | One file per complex internal component: networking, combat, presentation, animation, scenery, assets, interface |

## License

[MIT](LICENSE). Released builds include third-party software and fonts listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). The art in `Assets/` is made from CC0 sources, which [Assets/README.md](Assets/README.md) lists.
