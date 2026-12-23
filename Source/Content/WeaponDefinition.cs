namespace Markwardt.CombatSim;

/// <summary>A weapon: its moves by situation and how well it guards.</summary>
internal sealed record WeaponDefinition
{
    /// <summary>What it is.</summary>
    public required WeaponKind Kind { get; init; }

    /// <summary>The name shown to players.</summary>
    public required string Name { get; init; }

    /// <summary>One line about how it plays.</summary>
    public required string Description { get; init; }

    /// <summary>The opening light attack.</summary>
    public required MoveDefinition Light { get; init; }

    /// <summary>The opening heavy attack.</summary>
    public required MoveDefinition Heavy { get; init; }

    /// <summary>The attack out of a sprint.</summary>
    public required MoveDefinition Sprint { get; init; }

    /// <summary>The attack out of a dodge.</summary>
    public required MoveDefinition Dodge { get; init; }

    /// <summary>The light attack in the air.</summary>
    public required MoveDefinition Air { get; init; }

    /// <summary>The special in the air: a dash that cuts through the distance.</summary>
    public required MoveDefinition Flying { get; init; }

    /// <summary>The heavy attack in the air.</summary>
    public required MoveDefinition Plunge { get; init; }

    /// <summary>The counterattack after a parry or a perfect dodge.</summary>
    public required MoveDefinition Riposte { get; init; }

    /// <summary>The special move.</summary>
    public required MoveDefinition Special { get; init; }

    /// <summary>The share of damage a block still lets through.</summary>
    public float Chip { get; init; } = 0.15f;

    /// <summary>How much stamina blocking costs compared to the guard damage of a hit.</summary>
    public float GuardCost { get; init; } = 1;

    /// <summary>Movement speed compared to the class.</summary>
    public float Speed { get; init; } = 1;

    /// <summary>Whether it is mostly fired from afar.</summary>
    public bool Ranged { get; init; }
}
