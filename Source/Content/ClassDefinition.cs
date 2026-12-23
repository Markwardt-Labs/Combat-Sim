namespace Markwardt.CombatSim;

/// <summary>A class: its body, its passive traits and its skills.</summary>
internal sealed record ClassDefinition
{
    /// <summary>What it is.</summary>
    public required ClassKind Kind { get; init; }

    /// <summary>The name shown to players.</summary>
    public required string Name { get; init; }

    /// <summary>One line about how it plays.</summary>
    public required string Description { get; init; }

    /// <summary>Full health.</summary>
    public required float Health { get; init; }

    /// <summary>Full stamina.</summary>
    public required float Stamina { get; init; }

    /// <summary>Full mana.</summary>
    public required float Mana { get; init; }

    /// <summary>Running speed.</summary>
    public required float Speed { get; init; }

    /// <summary>How much blocking costs compared to others.</summary>
    public float GuardCost { get; init; } = 1;

    /// <summary>How much throws hurt compared to others.</summary>
    public float ThrowPower { get; init; } = 1;

    /// <summary>The three skills.</summary>
    public required IReadOnlyList<MoveDefinition> Skills { get; init; }

    /// <summary>The ultimate.</summary>
    public required MoveDefinition Ultimate { get; init; }

    /// <summary>The weapons suggested for it.</summary>
    public required IReadOnlyList<WeaponKind> Weapons { get; init; }

    /// <summary>The main placeholder color.</summary>
    public required Color Color { get; init; }

    /// <summary>The accent placeholder color.</summary>
    public required Color Accent { get; init; }
}
