namespace Markwardt.CombatSim;

/// <summary>The whole fight, as only the host runs it: every fighter, projectile, zone and orb, advanced in fixed steps.</summary>
internal sealed class World
{
    /// <summary>The most fighters, players and bots together.</summary>
    public static readonly int MaxFighters = 16;

    /// <summary>Builds a world on the map of a seed.</summary>
    /// <param name="content">The game content.</param>
    /// <param name="seed">The seed.</param>
    public World(IGameContent content, uint seed)
    {
        Content = content;
        Arena = new Arena(seed);
        Motor = new FighterMotor(content, Arena);
        Combat = new CombatResolver(this);
        Grabs = new GrabResolver(this);
        Projectiles = new ProjectileSystem(this);
        Zones = new ZoneSystem(this);
        Pickups = new PickupSystem(this);
        random = new Random((int)seed);
    }

    private readonly SortedDictionary<int, Fighter> fighters = [];
    private readonly List<BodyInfo> others = [];
    private readonly List<GameEvent> events = [];
    private readonly Random random;
    private int lastEntity;
    private int lastEvent;

    /// <summary>The game content.</summary>
    public IGameContent Content { get; }

    /// <summary>The map.</summary>
    public Arena Arena { get; }

    /// <summary>The rules of a single fighter.</summary>
    public FighterMotor Motor { get; }

    /// <summary>The rules of strikes.</summary>
    public CombatResolver Combat { get; }

    /// <summary>The rules of grabs.</summary>
    public GrabResolver Grabs { get; }

    /// <summary>The projectiles.</summary>
    public ProjectileSystem Projectiles { get; }

    /// <summary>The zones.</summary>
    public ZoneSystem Zones { get; }

    /// <summary>The orbs.</summary>
    public PickupSystem Pickups { get; }

    /// <summary>The tick simulated last. It starts high enough that times in the past are never negative.</summary>
    public int Tick { get; private set; } = 100;

    /// <summary>All fighters in the order of their ids.</summary>
    public IReadOnlyCollection<Fighter> Fighters => fighters.Values;

    /// <summary>Finds a fighter.</summary>
    /// <param name="id">The entity id.</param>
    /// <returns>The fighter, or null when there is none.</returns>
    public Fighter? Find(int id)
        => fighters.GetValueOrDefault(id);

    /// <summary>Hands out an entity id.</summary>
    /// <returns>An id never used before.</returns>
    public int NextId()
        => ++lastEntity;

    /// <summary>Adds a fighter and lets it enter the map.</summary>
    /// <param name="name">The player's name.</param>
    /// <param name="loadout">What it fights with.</param>
    /// <param name="isBot">Whether the computer plays it.</param>
    /// <returns>The fighter.</returns>
    public Fighter Add(string name, Loadout loadout, bool isBot = false)
    {
        Fighter fighter = new(NextId(), name, isBot) { Loadout = loadout.Sanitize() };
        fighters.Add(fighter.Id, fighter);
        Emit(GameEventKind.Join, fighter, null, text: name);
        Spawn(fighter);
        return fighter;
    }

    /// <summary>Removes a fighter.</summary>
    /// <param name="id">The entity id.</param>
    public void Remove(int id)
    {
        if (Find(id) is { } fighter)
        {
            Grabs.Release(fighter);
            fighters.Remove(id);
            Emit(GameEventKind.Leave, null, null, text: fighter.Name);
        }
    }

    /// <summary>Records something that happened.</summary>
    /// <param name="kind">What happened.</param>
    /// <param name="source">Who caused it.</param>
    /// <param name="target">Who it happened to.</param>
    /// <param name="value">A number whose meaning depends on the kind.</param>
    /// <param name="place">Where it happened, when not at the target.</param>
    /// <param name="text">Words that belong to it.</param>
    public void Emit(GameEventKind kind, Fighter? source, Fighter? target, int value = 0, Vector3? place = null, string text = "")
        => events.Add(new GameEvent
        {
            Id = ++lastEvent,
            Tick = Tick,
            Kind = kind,
            Source = source?.Id ?? 0,
            Target = target?.Id ?? 0,
            Value = value,
            Position = place ?? (target ?? source)?.State.Position ?? Vector3.Zero,
            Text = text
        });

    /// <summary>Takes the events since the last call.</summary>
    /// <returns>The events in order.</returns>
    public IReadOnlyList<GameEvent> TakeEvents()
    {
        GameEvent[] taken = [.. events];
        events.Clear();
        return taken;
    }

    /// <summary>Advances the world by one tick.</summary>
    public void Step()
    {
        Tick++;

        foreach (Fighter fighter in fighters.Values)
        {
            StepFighter(fighter);
        }

        foreach (Fighter fighter in fighters.Values)
        {
            fighter.Remember(Tick);
        }

        foreach (Fighter fighter in fighters.Values)
        {
            Combat.StepMove(fighter);
            Grabs.Step(fighter);
        }

        Projectiles.Step();
        Zones.Step();
        Pickups.Step();
    }

    /// <summary>Ends a fighter's life.</summary>
    /// <param name="victim">The fighter.</param>
    public void Kill(Fighter victim)
    {
        Fighter? killer = Tick - victim.LastHurtTick < SimTime.Ticks(8) ? Find(victim.LastAttacker) : null;
        Grabs.Release(victim);
        victim.State.Health = 0;
        victim.State.Deaths++;
        victim.State.Buffered = InputButtons.None;
        Motor.Begin(victim.State, FighterAction.Dead, Tick, Tick + SimTime.Ticks(4));

        if (killer is not null)
        {
            killer.State.Kills++;
        }

        Emit(GameEventKind.Death, killer, victim);
        Pickups.Drop(victim.State.Position);
    }

    /// <summary>Takes a picture of the world for the network.</summary>
    /// <returns>The frame.</returns>
    public WorldFrame Capture()
    {
        Dictionary<int, EntityRecord> entities = [];

        foreach (Fighter fighter in fighters.Values)
        {
            entities.Add(fighter.Id, new EntityRecord(EntityType.Fighter, fighter.State.Write()));
        }

        foreach ((int id, ProjectileState projectile) in Projectiles.States)
        {
            entities.Add(id, new EntityRecord(EntityType.Projectile, projectile.Write()));
        }

        foreach ((int id, ZoneState zone) in Zones.States)
        {
            entities.Add(id, new EntityRecord(EntityType.Zone, zone.Write()));
        }

        foreach ((int id, PickupState orb) in Pickups.States)
        {
            entities.Add(id, new EntityRecord(EntityType.Pickup, orb.Write()));
        }

        return new WorldFrame(Tick, entities);
    }

    private void StepFighter(Fighter fighter)
    {
        FighterState state = fighter.State;

        if (!state.IsAlive && Tick >= state.ActionEnd)
        {
            Spawn(fighter);
        }

        others.Clear();

        foreach (Fighter other in fighters.Values)
        {
            if (other != fighter && other.State.IsAlive)
            {
                others.Add(BodyInfo.Of(other.State, Content));
            }
        }

        Motor.Step(state, fighter.Input, Tick, others);

        if (fighter.Hurled && state.Action == FighterAction.Launched && state.Impact > 5)
        {
            fighter.Hurled = false;
            Emit(GameEventKind.WallSplat, Find(fighter.LastAttacker), fighter, 10);
            Combat.Hurt(fighter, Find(fighter.LastAttacker), 10);
        }

        fighter.Hurled &= state.IsReeling;
        fighter.FreeTicks = state.IsReeling ? 0 : fighter.FreeTicks + 1;

        // A gap of a few ticks between hits does not make a new combo, or damage and stun would never wear off.
        if (fighter.FreeTicks > 24 || state.Action == FighterAction.GetUp)
        {
            fighter.ComboHits = 0;
        }

        if (state.IsAlive && Tick < state.BurnUntil && Tick % 20 == 0)
        {
            Combat.Hurt(fighter, Find(fighter.LastAttacker), 1.5f);
        }
    }

    private void Spawn(Fighter fighter)
    {
        FighterState state = fighter.State;
        ClassDefinition kind = Content.Classes[(int)fighter.Loadout.Class];
        Vector3 place = ChooseSpawn(fighter);
        Motor.Begin(state, FighterAction.None, Tick);
        state.Class = fighter.Loadout.Class;
        state.Primary = fighter.Loadout.Primary;
        state.Secondary = fighter.Loadout.Secondary;
        state.Slot = 0;
        state.Position = place;
        state.Velocity = Vector3.Zero;
        state.Yaw = Heading.Of(-place);
        state.AimYaw = state.Yaw;
        state.Grounded = true;
        state.Health = kind.Health;
        state.Stamina = kind.Stamina;
        state.Mana = kind.Mana;
        state.SafeUntil = Tick + FighterMotor.WaitTicks;
        state.RiposteUntil = state.RageUntil = state.HasteUntil = state.AegisUntil = 0;
        state.RegenerationUntil = state.BurnUntil = state.ChillUntil = 0;
        state.Skill1Ready = state.Skill2Ready = state.Skill3Ready = state.Special1Ready = state.Special2Ready = 0;
        state.ComboUntil = state.StaminaPause = state.ParryReady = 0;
        fighter.ComboHits = 0;
        fighter.LastAttacker = 0;
        fighter.Forget();
        Emit(GameEventKind.Spawn, null, fighter);
    }

    private Vector3 ChooseSpawn(Fighter fighter)
    {
        Vector3[] living = [.. fighters.Values.Where(other => other != fighter && other.State.IsAlive).Select(other => other.State.Position)];
        Vector3[] candidates = [.. Arena.Spawns.OrderByDescending(spawn => living.Length == 0 ? 0 : living.Min(position => position.DistanceTo(spawn)))];

        // Any of the most remote places will do, so that it stays a surprise, but never one next to an enemy.
        return candidates[random.Next(living.Length == 0 ? candidates.Length : Math.Min(4, candidates.Length))];
    }
}
