namespace Markwardt.CombatSim;

/// <summary>How a game is hosted.</summary>
internal sealed record ServerOptions
{
    /// <summary>The name shown to players looking for a game.</summary>
    public string Name { get; init; } = "Combat Sim";

    /// <summary>The seed of the map.</summary>
    public uint Seed { get; init; } = 1;

    /// <summary>How many bots fill the map.</summary>
    public int Bots { get; init; }
}
