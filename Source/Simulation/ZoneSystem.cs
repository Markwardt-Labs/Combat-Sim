namespace Markwardt.CombatSim;

/// <summary>Runs zones: their warning, their strikes and their travel.</summary>
/// <param name="world">The world they lie in.</param>
internal sealed class ZoneSystem(World world)
{
    private readonly SortedDictionary<int, ZoneState> zones = [];

    /// <summary>The zones by id.</summary>
    public IEnumerable<KeyValuePair<int, ZoneState>> States => zones;

    /// <summary>Lays down a zone.</summary>
    /// <param name="owner">Who it belongs to.</param>
    /// <param name="kind">What it is.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="yaw">The direction it travels in.</param>
    public void Add(Fighter owner, ZoneKind kind, Vector3 place, float yaw)
    {
        ZoneState state = new() { Kind = kind, Owner = owner.Id, Tick = world.Tick, Origin = place, Yaw = yaw };
        state.Write();
        zones.Add(world.NextId(), state);
    }

    /// <summary>Advances every zone by one tick.</summary>
    public void Step()
    {
        foreach ((int id, ZoneState zone) in zones.ToArray())
        {
            ZoneDefinition definition = world.Content.Zones[(int)zone.Kind];
            int live = world.Tick - zone.Tick - definition.Delay;

            if (live >= 0 && live <= definition.Duration && live % definition.Interval == 0)
            {
                Strike(zone, definition);
            }

            // The extra ticks give clients, who see the past, time to show the strike.
            if (live > definition.Duration + 20)
            {
                zones.Remove(id);
            }
        }
    }

    private void Strike(ZoneState zone, ZoneDefinition definition)
    {
        Vector3 center = zone.At(world.Tick, definition.Speed);
        center.Y = world.Arena.Floor(center + new Vector3(0, 1, 0));
        world.Emit(GameEventKind.ZoneStrike, null, null, (int)zone.Kind, center);

        foreach (Fighter victim in world.Fighters)
        {
            Vector3 offset = victim.State.Position - center;

            if (victim.Id != zone.Owner && victim.State.IsAlive && Heading.Flat(offset).Length() <= definition.Radius + Arena.BodyRadius && MathF.Abs(offset.Y) <= definition.Hit.Height)
            {
                world.Combat.Resolve(new Strike(world.Find(zone.Owner), definition.Hit, center, 1, false), victim);
            }
        }
    }
}
