namespace Markwardt.CombatSim;

/// <summary>A move as data: timing in ticks, costs, and everything it does along the way.</summary>
internal sealed record MoveDefinition
{
    /// <summary>The index in <see cref="IGameContent.Moves"/>, which is what the network sends.</summary>
    public int Id { get; init; }

    /// <summary>The unique key.</summary>
    public string Key { get; init; } = "";

    /// <summary>The name shown to players.</summary>
    public required string Name { get; init; }

    /// <summary>The animation family.</summary>
    public required SwingStyle Style { get; init; }

    /// <summary>The whole length.</summary>
    public required int Duration { get; init; }

    /// <summary>When another action may cut the move short.</summary>
    public required int Cancel { get; init; }

    /// <summary>When a jump may cut the move short, to follow a launched victim into the air.</summary>
    public int JumpCancel { get; init; } = int.MaxValue;

    /// <summary>How long the fighter keeps turning toward the aim.</summary>
    public int Track { get; init; } = 8;

    /// <summary>Stamina spent.</summary>
    public float Stamina { get; init; }

    /// <summary>Mana spent.</summary>
    public float Mana { get; init; }

    /// <summary>Ticks before it can be used again.</summary>
    public int Cooldown { get; init; }

    /// <summary>The strikes.</summary>
    public IReadOnlyList<HitDefinition> Hits { get; init; } = [];

    /// <summary>The stretches of movement.</summary>
    public IReadOnlyList<MotionDefinition> Motions { get; init; } = [];

    /// <summary>The projectiles loosed.</summary>
    public IReadOnlyList<ProjectileSpawn> Projectiles { get; init; } = [];

    /// <summary>The zones laid down.</summary>
    public IReadOnlyList<ZoneSpawn> Zones { get; init; } = [];

    /// <summary>What the user gains.</summary>
    public IReadOnlyList<BoonDefinition> Boons { get; init; } = [];

    /// <summary>An instant change of place.</summary>
    public TeleportDefinition? Teleport { get; init; }

    /// <summary>First tick at which light hits no longer interrupt.</summary>
    public int ArmorStart { get; init; }

    /// <summary>Tick at which armor ends.</summary>
    public int ArmorEnd { get; init; }

    /// <summary>First tick at which nothing connects.</summary>
    public int EvadeStart { get; init; }

    /// <summary>Tick at which evasion ends.</summary>
    public int EvadeEnd { get; init; }

    /// <summary>First tick at which a melee hit is turned into <see cref="CounterMove"/>.</summary>
    public int CounterStart { get; init; }

    /// <summary>Tick at which countering ends.</summary>
    public int CounterEnd { get; init; }

    /// <summary>The key of the move a successful counter becomes.</summary>
    public string? CounterMove { get; init; }

    /// <summary>The tick held while the heavy button stays down, or zero.</summary>
    public int ChargeTick { get; init; }

    /// <summary>The most ticks a charge can be held.</summary>
    public int MaxCharge { get; init; }

    /// <summary>The tick held until the feet touch the ground, or zero.</summary>
    public int LandTick { get; init; }

    /// <summary>The tick before which pressing block feints the move.</summary>
    public int Feint { get; init; }

    /// <summary>The share of walking speed kept.</summary>
    public float Control { get; init; }

    /// <summary>The key of the light follow up.</summary>
    public string? NextLight { get; init; }

    /// <summary>The key of the heavy follow up.</summary>
    public string? NextHeavy { get; init; }
}
