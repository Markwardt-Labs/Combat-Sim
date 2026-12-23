namespace Markwardt.CombatSim;

/// <summary>Two fighters facing each other in the open middle of the map, driven directly without a network.</summary>
internal sealed class Duel
{
    /// <summary>Sets up the duel.</summary>
    /// <param name="attacker">What the first fighter brings.</param>
    /// <param name="victim">What the second fighter brings.</param>
    /// <param name="distance">How far apart they stand.</param>
    public Duel(Loadout? attacker = null, Loadout? victim = null, float distance = 1.5f)
    {
        World = new World(TestGame.Content, 1);
        Attacker = World.Add("Attacker", attacker ?? new Loadout(ClassKind.Knight, WeaponKind.Longsword, WeaponKind.SwordAndShield));
        Victim = World.Add("Victim", victim ?? new Loadout(ClassKind.Knight, WeaponKind.Longsword, WeaponKind.SwordAndShield));
        Place(Attacker, new Vector3(0, 0, 4), 0);
        Place(Victim, new Vector3(0, 0, 4 - distance), MathF.PI);
        World.TakeEvents();
    }

    /// <summary>The world.</summary>
    public World World { get; }

    /// <summary>The fighter that looks along negative Z.</summary>
    public Fighter Attacker { get; }

    /// <summary>The fighter that looks back.</summary>
    public Fighter Victim { get; }

    /// <summary>Everything that happened.</summary>
    public List<GameEvent> Events { get; } = [];

    /// <summary>Holds buttons for a while.</summary>
    /// <param name="ticks">How long.</param>
    /// <param name="attacker">What the first fighter holds.</param>
    /// <param name="victim">What the second fighter holds.</param>
    /// <param name="wish">Where the first fighter wants to go.</param>
    public void Run(int ticks, InputButtons attacker = InputButtons.None, InputButtons victim = InputButtons.None, Vector3 wish = default)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            Attacker.Input = FighterInput.From(attacker, wish, 0, 0);
            Victim.Input = FighterInput.From(victim, Vector3.Zero, MathF.PI, 0);
            World.Step();
            Events.AddRange(World.TakeEvents());
        }
    }

    /// <summary>Counts what happened.</summary>
    /// <param name="kind">The kind of event.</param>
    /// <returns>How often it happened.</returns>
    public int Count(GameEventKind kind)
        => Events.Count(happening => happening.Kind == kind);

    /// <summary>Gets the key of the attacker's current move.</summary>
    /// <returns>The key, or nothing.</returns>
    public string Move()
        => World.Motor.CurrentMove(Attacker.State)?.Key ?? "";

    private void Place(Fighter fighter, Vector3 place, float yaw)
    {
        fighter.State.Position = place;
        fighter.State.Yaw = yaw;
        fighter.State.AimYaw = yaw;
        fighter.State.SafeUntil = 0;
        fighter.Forget();
    }
}
