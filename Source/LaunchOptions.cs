namespace Markwardt.CombatSim;

/// <summary>What the command line asks for, after the <c>--</c> that separates the game's options from the engine's.</summary>
internal sealed class LaunchOptions
{
    private readonly Dictionary<string, string> values;

    /// <summary>Reads options of the form <c>--name</c> or <c>--name=value</c>.</summary>
    /// <param name="arguments">The arguments.</param>
    public LaunchOptions(IEnumerable<string> arguments)
        => values = arguments
            .Where(argument => argument.StartsWith("--", StringComparison.Ordinal))
            .Select(argument => argument[2..].Split('=', 2))
            .GroupBy(parts => parts[0])
            .ToDictionary(group => group.Key, group => group.Last().Length > 1 ? group.Last()[1] : "");

    /// <summary>Whether to only host, without a player or a picture.</summary>
    public bool IsServer => values.ContainsKey("server");

    /// <summary>Whether to host and play at once, skipping the menu.</summary>
    public bool IsHost => values.ContainsKey("host");

    /// <summary>The address to join at once, or null.</summary>
    public string? Join => values.GetValueOrDefault("join");

    /// <summary>The port to host on, or null.</summary>
    public int? Port => Number("port");

    /// <summary>The number of bots, or null.</summary>
    public int? Bots => Number("bots");

    /// <summary>The seed of the map, or null for a random one.</summary>
    public int? Seed => Number("seed");

    /// <summary>The player's name, or null.</summary>
    public string? Name => values.GetValueOrDefault("name");

    /// <summary>The scripted scenario to run, or null.</summary>
    public string? Auto => values.GetValueOrDefault("auto");

    /// <summary>The keys of the moves a scripted scenario shows, separated by commas, or null.</summary>
    public string? Moves => values.GetValueOrDefault("moves");

    /// <summary>The folder scripted scenarios write pictures to.</summary>
    public string Out => values.GetValueOrDefault("out") ?? "user://shots";

    private int? Number(string name)
        => int.TryParse(values.GetValueOrDefault(name), out int number) ? number : null;
}
