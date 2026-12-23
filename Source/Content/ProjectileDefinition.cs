namespace Markwardt.CombatSim;

/// <summary>How a kind of projectile flies and what it does on impact.</summary>
internal sealed record ProjectileDefinition
{
    /// <summary>What it is.</summary>
    public required ProjectileKind Kind { get; init; }

    /// <summary>Speed in meters per second.</summary>
    public required float Speed { get; init; }

    /// <summary>Radius of its body.</summary>
    public required float Radius { get; init; }

    /// <summary>Ticks before it fades.</summary>
    public required int Lifetime { get; init; }

    /// <summary>Downward acceleration.</summary>
    public float Gravity { get; init; }

    /// <summary>How fast it turns toward victims in radians per second.</summary>
    public float Homing { get; init; }

    /// <summary>Radius of the blast on impact, or zero for a single victim.</summary>
    public float Blast { get; init; }

    /// <summary>Whether it flies on through its victims.</summary>
    public bool Pierces { get; init; }

    /// <summary>What an impact does.</summary>
    public required HitDefinition Hit { get; init; }

    /// <summary>Its placeholder color.</summary>
    public required Color Color { get; init; }
}
