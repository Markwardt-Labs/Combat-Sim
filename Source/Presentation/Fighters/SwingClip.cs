namespace Markwardt.CombatSim;

/// <summary>
/// How one strike of a move is played: which part of which animation, and which moment of it is the hit. The time before that
/// moment is stretched or cut to the move's own wind-up, so that what is seen keeps the timing of the fight.
/// </summary>
internal sealed record SwingClip
{
    /// <summary>The animation.</summary>
    public required string Clip { get; init; }

    /// <summary>The moment the strike begins at, in seconds of the animation. Later than the hit for a part played backward.</summary>
    public float Start { get; init; }

    /// <summary>The moment that is the hit.</summary>
    public required float Impact { get; init; }

    /// <summary>The moment the strike ends at, or null for the end of the animation.</summary>
    public float? End { get; init; }

    /// <summary>How long before the hit the animation plays at its own speed whatever the wind-up, which keeps the blow quick.</summary>
    public float Snap { get; init; } = 0.12f;

    /// <summary>An animation to go through before the strike while there is time, or null.</summary>
    public string? Lead { get; init; }

    /// <summary>An animation that follows the strike, or null to stay at its end.</summary>
    public string? Recover { get; init; }

    /// <summary>What is posed on top.</summary>
    public SwingOverlay Overlay { get; init; }

    /// <summary>How firmly the hands are closed, from 0 to 1.</summary>
    public float Grip { get; init; } = 1;

    /// <summary>Whether the second hand stays on the weapon.</summary>
    public bool KeepsHold { get; init; } = true;
}
