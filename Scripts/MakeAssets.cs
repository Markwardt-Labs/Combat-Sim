#:package Markwardt.ScriptUtilities@0.2.0
#:property TreatWarningsAsErrors=true

// Rebuilds the generated assets of the game (texture sets, scanned rocks and plants, foliage, trees,
// buildings, props, weapons and characters) from their CC0 sources with the Python and Blender
// scripts in Scripts/Support, then lets Godot import them. Needs python3 with Pillow and Blender 4.0
// on the path; Assets/README.md says what the characters need on top of that. File-based app
// (dotnet run) - run from the repo root: `dotnet run --file Scripts/MakeAssets.cs` rebuilds
// everything, and `dotnet run --file Scripts/MakeAssets.cs -- <stage> [arguments]` only one stage
// (textures, scans, foliage, nature, west, east, weapons, characters or import), with the arguments
// handed to its script, such as the names of the models to build.

using Markwardt.ScriptUtilities;

string data = "Scripts/Support/Data";
string textures = "Scripts/Support/Textures";
string blender = "Scripts/Support/Blender";
string[] scans = ["rock_moss_set_01", "rock_moss_set_02", "tree_stump_01", "tree_stump_02", "rock_face_02", "fern_02", "shrub_03"];
string[] order = ["textures", "scans", "foliage", "nature", "west", "east", "weapons", "characters", "import"];

async Task Python(string script, params string[] arguments)
    => (await Script.Run("python3", ["-I", $"{textures}/{script}", .. arguments])).Verify();

async Task Blender(string script, params string[] arguments)
    => (await Script.Run("sh", [$"{blender}/run.sh", $"{blender}/{script}", .. arguments])).Verify();

async Task Import()
    => (await Script.Run("godot", "--headless", "--import")).Verify();

async Task Make(string stage, string[] rest)
{
    Script.Log($"Making {stage}");
    switch (stage)
    {
        case "textures":
            await Python("fetch.py", [$"{textures}/sets.json", $"{data}/Sources/Textures", "Assets/Textures", .. rest]);
            break;
        case "scans":
            await Python("scans.py", [$"{data}/Sources/Scans", "2k", .. scans]);
            await Blender("scans.py", rest);
            break;
        case "foliage":
            await Python("foliage.py", [$"{data}/Sources/Atlases", "Assets/Textures", .. rest]);
            break;
        case "nature":
            await Blender("nature.py", rest);
            break;
        case "west":
            await Blender("west.py", rest);
            break;
        case "east":
            await Blender("east.py", rest);
            break;
        case "weapons":
            // Without names every weapon is built, and the preview pictures of all of them would take many minutes.
            await Blender("weapons.py", rest.Length == 0 ? ["--quick"] : rest);
            break;
        case "characters":
            await Python("characters.py", "Assets/Characters/Textures");
            await Python("barbarian.py", "Assets/Characters/Textures", $"{data}/Sources/MakeHuman");
            await Blender("characters.py", rest);
            break;
        case "import":
            // The import settings can only be set on files that Godot has imported once, and only count on the import after that.
            await Import();
            await Python("imports.py", "Assets/Textures");
            await Python("imports.py", "Assets/Models/Nature");
            await Import();
            break;
        default:
            Script.Error($"There is no stage '{stage}'. The stages are: {string.Join(", ", order)}.");
            Environment.Exit(1);
            break;
    }
}

if (args.Length > 0)
{
    await Make(args[0], args[1..]);
}
else
{
    foreach (string stage in order)
    {
        await Make(stage, []);
    }
}
