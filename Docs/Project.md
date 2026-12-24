# Project

Documentation for this repository's own tooling and workflow.

## Requirements

Godot 4.7.2 (.NET build) as `godot` on the path, the .NET 10 SDK, and Git LFS. Images, models, fonts, audio and archives are stored in LFS (the patterns are in `.gitattributes`); without it a clone holds small pointer files in their place and the import fails. Run `git lfs install` before cloning, or `git lfs install && git lfs pull` in an existing clone.

## Layout

The game is a single project, `CombatSim.csproj`, at the root beside its solution file (so `dotnet format` must be given the project): code in `Source/`, tests in `Tests/` (compiled in Debug builds only), the main scene in `Scenes/`, and models, textures, materials and shaders in `Assets/`, which has its own `README.md`. The messages in `Source/Networking/Protocol/combat.proto` are turned into C# by the build.

## Scripts

`Scripts/` holds file-based C# apps, run from the root with `dotnet run --file Scripts/<Name>.cs` (without `--file`, `dotnet run` runs the game project instead).

- `Scripts/Run.cs` - builds, imports the assets and starts the game.
- `Scripts/Reimport.cs` - clears Godot's imported assets and shader caches and imports again.
- `Scripts/MakeAssets.cs` - makes the textures, models and characters in `Assets/` again from their sources, all of them or one stage (`-- <stage>`). Needs Blender 4, Python 3 with Pillow, and for the characters the downloads named in `Assets/README.md`.
- `Scripts/Publish.cs` - cuts a release (see Publishing below). A manual, human-only action; needs the `gh` command line tool.

## Trying multiplayer on one machine

Start one game with `godot --path . -- --host --bots=2` and another with `godot --path . -- --join=127.0.0.1`. Both share the same settings file; give the second one a separate one by setting `XDG_DATA_HOME` to another folder.

## Scripted scenarios

`AutoPilot` plays the game by itself and writes pictures, which shows on a virtual display what a change looks like: `xvfb-run -a -s "-screen 0 1600x900x24" godot --audio-driver Dummy --path . -- --auto=<scenario> --out=<folder>`.

- `menu` - the title, every page behind it, and a notice.
- `gallery` - the weapons and classes from the front and from behind.
- `states` - being hit, thrown, blocking, dodging, running and so on.
- `moves` - moments of moves side by side, chosen with `--moves=katana.light1,katana.finisher`.
- `tour` - flies to the places of the map, all of them or those named with `--moves=circle,shrine`.
- `effects` - plays every effect on a stage in the middle of the map and pictures each in the frame in which it tells the most: blows, blocks, parries, grabs, deaths, statuses, weapon trails, every projectile with its impact, every zone, and the pickups. `--moves=hit,shotFireball,zoneMeteor` plays only the acts named; `EffectStage.Acts` lists them.
- `fight` - hosts a game with bots, or joins one with `--join`, and attacks whoever is closest for half a minute, locking on, moving the lock on with flicks of the mouse and letting go on the way. Pictures the loading screen, the standings, the fight, the chat line and the pause menu with its pages, and reports the number of corrections, the traffic and the time per frame.

The frame rate on a virtual display is limited by copying the picture, not by the game.

## Publishing

Run `Scripts/Publish.cs` locally to cut a release:

1. It prompts for the version to publish (e.g. `1.2.3`).
2. It creates the GitHub Release (and its underlying tag) for that version locally via `gh release create` - done locally because a repo ruleset blocks the default `GITHUB_TOKEN` from creating tags.
3. It dispatches `build.yml`'s `workflow_dispatch` trigger with the version as input. The workflow verifies the dispatcher has Admin permission on the repo, refuses to run from anything but `main`, exports Windows and Linux builds via Godot's own export system, adds `LICENSE` and `THIRD-PARTY-NOTICES.txt`, zips each and uploads them as release assets.
4. It waits for that run to finish, rolling the release/tag back if the workflow fails, so a failed publish never leaves one behind. If it can't confirm the run happened at all, it leaves the release in place instead, rather than risk deleting one that's still running.

The export presets are in `export_presets.cfg`.

## Workflows

- `.github/workflows/build.yml` - on every push/PR to `main`, builds in locked mode and in the `ExportRelease` configuration, verifies formatting (`dotnet format CombatSim.csproj --verify-no-changes`, never applies fixes), and runs the test suite inside Godot; its `publish` job (see Publishing above) only runs on `workflow_dispatch`, gated on the dispatcher having Admin permission on the repo and the run being on `main`. LFS files are kept in the Actions cache and only what it lacks is downloaded, since downloads count against the repository owner's monthly LFS quota. Both jobs install .NET 10 into a private `DOTNET_INSTALL_DIR`, so that Godot cannot roll forward to a newer runtime shipped with the runner image.

## Local exports

Exporting from a local checkout (`godot --headless --export-release ...`) restores the smaller `ExportRelease` package set over `packages.lock.json`. Discard that change before committing; the publish job is unaffected, since it exports from a fresh checkout.
