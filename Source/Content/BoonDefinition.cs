namespace Markwardt.CombatSim;

/// <summary>Something a move grants its own user.</summary>
internal sealed record BoonDefinition
{
    /// <summary>The tick within the move.</summary>
    public int Tick { get; init; }

    /// <summary>A lasting effect.</summary>
    public StatusKind Status { get; init; }

    /// <summary>How long the effect lasts in ticks.</summary>
    public int Ticks { get; init; }

    /// <summary>Health restored at once.</summary>
    public float Heal { get; init; }

    /// <summary>Stamina restored at once.</summary>
    public float Stamina { get; init; }
}
