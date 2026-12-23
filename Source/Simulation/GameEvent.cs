namespace Markwardt.CombatSim;

/// <summary>Something that happened once, sent to every client until it is acknowledged.</summary>
internal sealed record GameEvent
{
    /// <summary>A number that grows with every event.</summary>
    public int Id { get; init; }

    /// <summary>When it happened.</summary>
    public required int Tick { get; init; }

    /// <summary>What happened.</summary>
    public required GameEventKind Kind { get; init; }

    /// <summary>Who caused it, or zero.</summary>
    public int Source { get; init; }

    /// <summary>Who it happened to, or zero.</summary>
    public int Target { get; init; }

    /// <summary>A number whose meaning depends on the kind.</summary>
    public int Value { get; init; }

    /// <summary>Where it happened.</summary>
    public Vector3 Position { get; init; }

    /// <summary>Words that belong to it.</summary>
    public string Text { get; init; } = "";
}
