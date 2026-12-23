namespace Markwardt.CombatSim;

/// <summary>How a strike ended.</summary>
internal enum StrikeOutcome
{
    /// <summary>It passed through.</summary>
    Evaded,

    /// <summary>It was blocked.</summary>
    Blocked,

    /// <summary>It was parried or countered.</summary>
    Turned,

    /// <summary>It connected.</summary>
    Landed
}
