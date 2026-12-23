namespace Markwardt.CombatSim;

/// <summary>One strike: its shape, when it is live within a move, and what it does.</summary>
internal sealed record HitDefinition
{
    /// <summary>First live tick within the move.</summary>
    public int Start { get; init; }

    /// <summary>Last live tick within the move.</summary>
    public int End { get; init; }

    /// <summary>Reach in meters from the center of the strike.</summary>
    public float Range { get; init; } = 2;

    /// <summary>Full width in degrees; 360 strikes all around.</summary>
    public float Arc { get; init; } = 360;

    /// <summary>How far ahead of the attacker the strike is centered.</summary>
    public float Offset { get; init; }

    /// <summary>How far above and below the attacker the strike reaches.</summary>
    public float Height { get; init; } = 2.2f;

    /// <summary>Health taken by a clean hit.</summary>
    public float Damage { get; init; }

    /// <summary>Stamina taken from a blocking victim.</summary>
    public float GuardDamage { get; init; }

    /// <summary>What a clean hit does to the victim's footing.</summary>
    public Reaction Reaction { get; init; } = Reaction.Stagger;

    /// <summary>How long a stagger lasts in ticks.</summary>
    public int Stun { get; init; } = 22;

    /// <summary>Speed the victim is pushed away at.</summary>
    public float Knockback { get; init; } = 3;

    /// <summary>Upward speed of a launch.</summary>
    public float Lift { get; init; }

    /// <summary>Whether blocking does nothing against it.</summary>
    public bool Unblockable { get; init; }

    /// <summary>Whether it interrupts armored moves.</summary>
    public bool BreaksArmor { get; init; }

    /// <summary>Whether it seizes the victim instead of striking.</summary>
    public bool Grabs { get; init; }

    /// <summary>Whether it does full damage however long the combo is.</summary>
    public bool Executes { get; init; }

    /// <summary>An effect a clean hit leaves.</summary>
    public StatusKind Status { get; init; }

    /// <summary>How long the effect lasts in ticks.</summary>
    public int StatusTicks { get; init; }
}
