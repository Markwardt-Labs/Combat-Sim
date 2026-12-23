namespace Markwardt.CombatSim;

/// <summary>Keeps the orbs on the map.</summary>
internal sealed class PickupSystem
{
    private readonly World world;
    private readonly SortedDictionary<int, PickupState> orbs = [];
    private readonly Dictionary<int, int> fading = [];
    private readonly int returnTicks = SimTime.Ticks(20);
    private readonly int essenceTicks = SimTime.Ticks(12);

    /// <summary>Places an orb at every spot of the map.</summary>
    /// <param name="world">The world they lie in.</param>
    public PickupSystem(World world)
    {
        this.world = world;

        foreach (PickupSpot spot in world.Arena.Pickups)
        {
            orbs.Add(world.NextId(), new PickupState { Kind = spot.Kind, Position = spot.Position });
        }
    }

    /// <summary>The orbs by id.</summary>
    public IEnumerable<KeyValuePair<int, PickupState>> States => orbs;

    /// <summary>Leaves the essence of someone who died: life, mana and fury for whoever is near.</summary>
    /// <param name="place">Where they died.</param>
    public void Drop(Vector3 place)
    {
        foreach (PickupKind kind in Enum.GetValues<PickupKind>())
        {
            int id = world.NextId();
            Vector3 spot = place + (Heading.Forward((int)kind * MathF.Tau / 3) * 0.9f);
            orbs.Add(id, new PickupState { Kind = kind, Position = spot with { Y = world.Arena.Floor(spot) }, ReadyTick = world.Tick + 40, IsEssence = true });
            fading.Add(id, world.Tick + essenceTicks);
        }
    }

    /// <summary>Hands orbs to whoever walks into them.</summary>
    public void Step()
    {
        foreach (int id in fading.Where(entry => world.Tick >= entry.Value).Select(entry => entry.Key).ToArray())
        {
            Remove(id);
        }

        foreach ((int id, PickupState orb) in orbs.ToArray())
        {
            if (world.Tick < orb.ReadyTick)
            {
                continue;
            }

            Fighter? taker = world.Fighters.FirstOrDefault(fighter => fighter.State.IsAlive && (fighter.State.Position - orb.Position).Length() < (orb.IsEssence ? 2.6f : 1.4f) && Needs(fighter.State, orb.Kind));

            if (taker is not null)
            {
                orb.ReadyTick = world.Tick + returnTicks;
                Give(taker.State, orb.Kind, orb.IsEssence ? 0.5f : 1);
                world.Emit(GameEventKind.Pickup, null, taker, (int)orb.Kind, orb.Position);

                if (orb.IsEssence)
                {
                    Remove(id);
                }
            }
        }
    }

    private bool Needs(FighterState state, PickupKind kind)
    {
        ClassDefinition definition = world.Content.Classes[(int)state.Class];
        return kind switch
        {
            PickupKind.Health => state.Health < definition.Health,
            PickupKind.Mana => state.Mana < definition.Mana,
            _ => state.Fury < FighterMotor.FullFury
        };
    }

    private void Remove(int id)
    {
        orbs.Remove(id);
        fading.Remove(id);
    }

    private void Give(FighterState state, PickupKind kind, float share)
    {
        ClassDefinition definition = world.Content.Classes[(int)state.Class];

        switch (kind)
        {
            case PickupKind.Health:
                state.Health = MathF.Min(definition.Health, state.Health + (40 * share));
                break;

            case PickupKind.Mana:
                state.Mana = MathF.Min(definition.Mana, state.Mana + (70 * share));
                break;

            default:
                state.Fury = MathF.Min(FighterMotor.FullFury, state.Fury + (50 * share));
                break;
        }
    }
}
