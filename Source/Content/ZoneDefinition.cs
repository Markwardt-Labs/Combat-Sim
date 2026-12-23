namespace Markwardt.CombatSim;

/// <summary>How a kind of zone behaves.</summary>
internal sealed record ZoneDefinition
{
    /// <summary>What it is.</summary>
    public required ZoneKind Kind { get; init; }

    /// <summary>Ticks of warning before it strikes.</summary>
    public required int Delay { get; init; }

    /// <summary>Ticks it stays after its first strike.</summary>
    public int Duration { get; init; }

    /// <summary>Ticks between strikes.</summary>
    public int Interval { get; init; } = 1000;

    /// <summary>Reach in meters.</summary>
    public required float Radius { get; init; }

    /// <summary>Speed at which it travels along its heading.</summary>
    public float Speed { get; init; }

    /// <summary>What each strike does.</summary>
    public required HitDefinition Hit { get; init; }

    /// <summary>Its placeholder color.</summary>
    public required Color Color { get; init; }
}
