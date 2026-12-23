namespace Markwardt.CombatSim;

/// <summary>Every move, weapon, class, projectile and zone of the game.</summary>
internal interface IGameContent
{
    /// <summary>All moves by id.</summary>
    IReadOnlyList<MoveDefinition> Moves { get; }

    /// <summary>All weapons in the order of their kinds.</summary>
    IReadOnlyList<WeaponDefinition> Weapons { get; }

    /// <summary>All classes in the order of their kinds.</summary>
    IReadOnlyList<ClassDefinition> Classes { get; }

    /// <summary>All projectiles in the order of their kinds.</summary>
    IReadOnlyList<ProjectileDefinition> Projectiles { get; }

    /// <summary>All zones in the order of their kinds.</summary>
    IReadOnlyList<ZoneDefinition> Zones { get; }

    /// <summary>The grab every fighter has.</summary>
    MoveDefinition Grab { get; }

    /// <summary>The follow through of a throw.</summary>
    MoveDefinition Throw { get; }

    /// <summary>The grab in the air, which ends with both falling on the victim's head.</summary>
    MoveDefinition AirGrab { get; }

    /// <summary>The blade anyone can throw.</summary>
    MoveDefinition Blade { get; }

    /// <summary>The heavy attack that ends a weakened enemy.</summary>
    MoveDefinition Execution { get; }

    /// <summary>Finds a move by key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The move.</returns>
    MoveDefinition Move(string key);
}

/// <inheritdoc cref="IGameContent" />
internal sealed class GameContent : IGameContent
{
    private readonly MoveBook book = new();

    /// <summary>Builds all content. The order is part of the network protocol, since moves are sent by index.</summary>
    public GameContent()
    {
        Grab = book.Add("grab", new MoveDefinition
        {
            Name = "Grab",
            Style = SwingStyle.Grab,
            Duration = 44,
            Cancel = 40,
            Track = 11,
            Stamina = 12,
            Motions = [new MotionDefinition(6, 14, 5)],
            Hits = [new HitDefinition { Start = 12, End = 16, Range = 1.5f, Arc = 80, Unblockable = true, Grabs = true }]
        });
        Throw = book.Add("throw", new MoveDefinition { Name = "Throw", Style = SwingStyle.Spin, Duration = 26, Cancel = 20 });
        AirGrab = book.Add("airgrab", new MoveDefinition
        {
            Name = "Falling Star",
            Style = SwingStyle.Grab,
            Duration = 30,
            Cancel = 26,
            Stamina = 10,
            Motions = [new MotionDefinition(2, 14, 6, 2)],
            Hits = [new HitDefinition { Start = 4, End = 14, Range = 1.9f, Arc = 160, Height = 2.4f, Unblockable = true, Grabs = true }]
        });
        Blade = book.Add("blade", new MoveDefinition
        {
            Name = "Throwing Blade",
            Style = SwingStyle.PunchRight,
            Duration = 18,
            Cancel = 11,
            Track = 5,
            Stamina = 5,
            Control = 0.85f,
            Projectiles = [new ProjectileSpawn(5, ProjectileKind.ThrowingBlade)]
        });
        Execution = book.Add("execution", new MoveDefinition
        {
            Name = "Execution",
            Style = SwingStyle.Overhead,
            Duration = 62,
            Cancel = 52,
            Track = 12,
            EvadeStart = 0,
            EvadeEnd = 48,
            Motions = [new MotionDefinition(3, 12, 11)],
            Hits =
            [
                new HitDefinition { Start = 10, End = 13, Range = 2.8f, Arc = 150, Damage = 6, Stun = 50, Knockback = 0, Unblockable = true, BreaksArmor = true },
                new HitDefinition { Start = 19, End = 22, Range = 2.8f, Arc = 150, Damage = 6, Stun = 50, Knockback = 0, Unblockable = true, BreaksArmor = true },
                new HitDefinition { Start = 34, End = 38, Range = 3, Arc = 150, Damage = 45, Reaction = Reaction.Launch, Lift = 7, Knockback = 8, Unblockable = true, BreaksArmor = true, Executes = true }
            ]
        });
        Weapons = new WeaponCatalog(book).Build();
        Classes = new ClassCatalog(book).Build();
        Projectiles = new ProjectileCatalog().Build();
        Zones = new ZoneCatalog().Build();
    }

    /// <inheritdoc />
    public IReadOnlyList<MoveDefinition> Moves => book.Moves;

    /// <inheritdoc />
    public IReadOnlyList<WeaponDefinition> Weapons { get; }

    /// <inheritdoc />
    public IReadOnlyList<ClassDefinition> Classes { get; }

    /// <inheritdoc />
    public IReadOnlyList<ProjectileDefinition> Projectiles { get; }

    /// <inheritdoc />
    public IReadOnlyList<ZoneDefinition> Zones { get; }

    /// <inheritdoc />
    public MoveDefinition Grab { get; }

    /// <inheritdoc />
    public MoveDefinition Throw { get; }

    /// <inheritdoc />
    public MoveDefinition AirGrab { get; }

    /// <inheritdoc />
    public MoveDefinition Blade { get; }

    /// <inheritdoc />
    public MoveDefinition Execution { get; }

    /// <inheritdoc />
    public MoveDefinition Move(string key)
        => book.Find(key);
}
