namespace Markwardt.CombatSim;

/// <summary>Moves projectiles and lets them strike.</summary>
/// <param name="world">The world they fly through.</param>
internal sealed class ProjectileSystem(World world)
{
    private readonly SortedDictionary<int, Shot> shots = [];

    /// <summary>The projectiles in flight by id.</summary>
    public IEnumerable<KeyValuePair<int, ProjectileState>> States => shots.Select(pair => KeyValuePair.Create(pair.Key, pair.Value.State));

    /// <summary>Looses a projectile.</summary>
    /// <param name="owner">Who loosed it.</param>
    /// <param name="kind">What it is.</param>
    /// <param name="origin">Where it starts.</param>
    /// <param name="direction">The unit direction it flies in.</param>
    /// <param name="power">A factor on its damage.</param>
    public void Add(Fighter owner, ProjectileKind kind, Vector3 origin, Vector3 direction, float power)
    {
        ProjectileDefinition definition = world.Content.Projectiles[(int)kind];
        ProjectileState state = new() { Kind = kind, Owner = owner.Id, Tick = world.Tick, Origin = origin, Velocity = direction * definition.Speed };
        state.Write();
        shots.Add(world.NextId(), new Shot(state, definition, power, world.Tick + definition.Lifetime));
    }

    /// <summary>Advances every projectile by one tick.</summary>
    public void Step()
    {
        foreach ((int id, Shot shot) in shots.ToArray())
        {
            if (!Advance(shot))
            {
                shots.Remove(id);
            }
        }
    }

    private bool Advance(Shot shot)
    {
        ProjectileState state = shot.State;
        ProjectileDefinition definition = shot.Definition;

        if (world.Tick >= shot.EndTick)
        {
            return false;
        }

        if (definition.Homing > 0 && world.Tick - state.Tick >= 4)
        {
            Seek(state, definition);
        }

        Vector3 from = state.At(world.Tick - 1, definition.Gravity);
        Vector3 to = state.At(world.Tick, definition.Gravity);
        float length = (to - from).Length();
        Vector3 direction = length > 0.0001f ? (to - from) / length : Vector3.Forward;
        float clear = world.Arena.Cast(from, direction, length);
        Vector3 end = from + (direction * clear);

        foreach (Fighter victim in world.Fighters)
        {
            if (victim.Id == state.Owner || !victim.State.IsAlive || shot.Struck.Contains(victim.Id) || Gap(from, end, victim.State.Position) > definition.Radius + Arena.BodyRadius)
            {
                continue;
            }

            if (definition.Blast > 0)
            {
                Burst(shot, end);
                return false;
            }

            StrikeOutcome outcome = Hit(shot, victim, state.Origin);

            if (outcome == StrikeOutcome.Turned)
            {
                Reflect(shot, victim, end);
                return true;
            }

            if (outcome != StrikeOutcome.Evaded)
            {
                shot.Struck.Add(victim.Id);
            }

            if (outcome == StrikeOutcome.Blocked || (outcome == StrikeOutcome.Landed && !definition.Pierces))
            {
                world.Emit(GameEventKind.Impact, null, victim, (int)state.Kind, end);
                return false;
            }
        }

        if (clear < length - 0.001f)
        {
            Burst(shot, end);
            return false;
        }

        return true;
    }

    private StrikeOutcome Hit(Shot shot, Fighter victim, Vector3 origin)
        => world.Combat.Resolve(new Strike(world.Find(shot.State.Owner), shot.Definition.Hit, origin, shot.Power, false), victim);

    private void Burst(Shot shot, Vector3 place)
    {
        world.Emit(GameEventKind.Impact, null, null, (int)shot.State.Kind, place);

        if (shot.Definition.Blast <= 0)
        {
            return;
        }

        foreach (Fighter victim in world.Fighters)
        {
            Vector3 chest = victim.State.Position + new Vector3(0, 1, 0);

            if (victim.Id != shot.State.Owner && victim.State.IsAlive && (chest - place).Length() <= shot.Definition.Blast + Arena.BodyRadius && world.Arena.IsClear(place + new Vector3(0, 0.3f, 0), chest))
            {
                Hit(shot, victim, place);
            }
        }
    }

    // A parried projectile flies back at whoever loosed it and now belongs to the one who parried.
    private void Reflect(Shot shot, Fighter parrier, Vector3 place)
    {
        Fighter? shooter = world.Find(shot.State.Owner);
        Vector3 direction = shooter is not null
            ? (shooter.State.Position + new Vector3(0, 1.1f, 0) - place).Normalized()
            : -shot.State.Velocity.Normalized();
        shot.State.Owner = parrier.Id;
        shot.State.Origin = place;
        shot.State.Tick = world.Tick;
        shot.State.Velocity = direction * shot.Definition.Speed;
        shot.State.Write();
        shot.Struck.Clear();
        shot.EndTick = world.Tick + shot.Definition.Lifetime;
    }

    private void Seek(ProjectileState state, ProjectileDefinition definition)
    {
        Vector3 place = state.At(world.Tick, definition.Gravity);
        Vector3 heading = state.Velocity.Normalized();
        Fighter? target = world.Fighters
            .Where(fighter => fighter.Id != state.Owner && fighter.State.IsAlive)
            .Select(fighter => (Fighter: fighter, Offset: fighter.State.Position + new Vector3(0, 1.1f, 0) - place))
            .Where(candidate => candidate.Offset.Length() is > 0.5f and < 20 && candidate.Offset.Normalized().Dot(heading) > 0.1f)
            .OrderBy(candidate => candidate.Offset.Length())
            .Select(candidate => candidate.Fighter)
            .FirstOrDefault();

        if (target is not null)
        {
            Vector3 wanted = (target.State.Position + new Vector3(0, 1.1f, 0) - place).Normalized();
            float angle = heading.AngleTo(wanted);
            float turn = definition.Homing * (world.Tick - state.Tick) * SimTime.Delta;
            heading = angle > 0.001f && angle < 3.1f ? heading.Slerp(wanted, MathF.Min(1, turn / angle)).Normalized() : heading;
        }

        // Starting anew one tick back keeps the last stretch of the old path part of this tick's sweep.
        state.Origin = place - (heading * definition.Speed * SimTime.Delta);
        state.Velocity = heading * definition.Speed;
        state.Tick = world.Tick - 1;
        state.Write();
    }

    private float Gap(Vector3 from, Vector3 to, Vector3 feet)
    {
        Vector3 low = feet + new Vector3(0, 0.35f, 0);
        Vector3 high = feet + new Vector3(0, Arena.BodyHeight - 0.35f, 0);
        Vector3[] nearest = Geometry3D.GetClosestPointsBetweenSegments(from, to, low, high);
        return nearest[0].DistanceTo(nearest[1]);
    }

    private sealed class Shot(ProjectileState state, ProjectileDefinition definition, float power, int endTick)
    {
        public ProjectileState State => state;

        public ProjectileDefinition Definition => definition;

        public float Power => power;

        public int EndTick { get; set; } = endTick;

        public HashSet<int> Struck { get; } = [];
    }
}
