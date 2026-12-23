namespace Markwardt.CombatSim;

/// <summary>Timed effects on a fighter, both helpful and harmful.</summary>
internal enum StatusKind
{
    /// <summary>No effect.</summary>
    None,

    /// <summary>More damage and no flinching from light hits.</summary>
    Rage,

    /// <summary>Faster movement and stamina recovery.</summary>
    Haste,

    /// <summary>Much less damage taken.</summary>
    Aegis,

    /// <summary>Health recovers over time.</summary>
    Regeneration,

    /// <summary>Health burns away over time.</summary>
    Burn,

    /// <summary>Slower movement.</summary>
    Chill
}
