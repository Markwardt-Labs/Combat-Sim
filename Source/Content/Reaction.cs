namespace Markwardt.CombatSim;

/// <summary>How a clean hit moves its victim.</summary>
internal enum Reaction
{
    /// <summary>Damage only.</summary>
    None,

    /// <summary>A stagger on the feet.</summary>
    Stagger,

    /// <summary>Thrown into the air, open to juggling.</summary>
    Launch,

    /// <summary>Swept to the ground.</summary>
    Knockdown
}
