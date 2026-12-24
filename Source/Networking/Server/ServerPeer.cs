namespace Markwardt.CombatSim;

/// <summary>What the host keeps about one connected player.</summary>
/// <param name="address">Where the player is.</param>
/// <param name="session">The secret both ends put into every packet.</param>
/// <param name="fighter">The player's fighter.</param>
internal sealed class ServerPeer(IPEndPoint address, uint session, Fighter fighter)
{
    private readonly Dictionary<int, FighterInput> inputs = [];
    private readonly Queue<GameEvent> events = new();
    private readonly int maxEvents = 512;

    /// <summary>Where the player is.</summary>
    public IPEndPoint Address => address;

    /// <summary>The secret both ends put into every packet.</summary>
    public uint Session => session;

    /// <summary>The player's fighter.</summary>
    public Fighter Fighter => fighter;

    /// <summary>Splits packets to the player.</summary>
    public FragmentAssembler Fragments { get; } = new();

    /// <summary>When the player was last heard.</summary>
    public int HeardTick { get; set; }

    /// <summary>The newest snapshot the player has.</summary>
    public int SnapshotAck { get; set; }

    /// <summary>The newest roster the player has.</summary>
    public uint RosterAck { get; set; }

    /// <summary>The newest command carried out.</summary>
    public uint CommandAck { get; set; }

    /// <summary>The newest tick there was ever input for, whether it came in time or not, which tells how the player's clock stands.</summary>
    public int NewestInput { get; private set; }

    /// <summary>The player's clock in the newest packet.</summary>
    public uint Clock { get; set; }

    /// <summary>When that packet arrived.</summary>
    public int ClockTick { get; set; }

    /// <summary>When the player may chat again.</summary>
    public int ChatTick { get; set; }

    /// <summary>The events not yet acknowledged, oldest first.</summary>
    public IEnumerable<GameEvent> Events => events;

    /// <summary>Keeps inputs for the ticks they are meant for.</summary>
    /// <param name="firstTick">The tick of the first input.</param>
    /// <param name="batch">The inputs.</param>
    /// <param name="currentTick">The tick simulated last. Inputs for it or before come too late.</param>
    public void AddInputs(int firstTick, IReadOnlyList<FighterInput> batch, int currentTick)
    {
        for (int index = 0; index < batch.Count; index++)
        {
            int tick = firstTick + index;

            if (tick > currentTick + SimTime.TicksPerSecond)
            {
                continue;
            }

            NewestInput = Math.Max(NewestInput, tick);

            if (tick > currentTick)
            {
                inputs[tick] = batch[index];
            }
        }
    }

    /// <summary>Takes the input for a tick. When it has not arrived, the last one is assumed to go on.</summary>
    /// <param name="tick">The tick about to be simulated.</param>
    /// <returns>The input.</returns>
    public FighterInput TakeInput(int tick)
        => inputs.Remove(tick, out FighterInput input) ? input : fighter.Input;

    /// <summary>Adds events to send.</summary>
    /// <param name="happenings">The events in order.</param>
    public void AddEvents(IReadOnlyList<GameEvent> happenings)
    {
        foreach (GameEvent happening in happenings)
        {
            if (events.Count >= maxEvents)
            {
                events.Dequeue();
            }

            events.Enqueue(happening);
        }
    }

    /// <summary>Drops the events the player has.</summary>
    /// <param name="id">The newest acknowledged event.</param>
    public void AcknowledgeEvents(int id)
    {
        while (events.TryPeek(out GameEvent? oldest) && oldest.Id <= id)
        {
            events.Dequeue();
        }
    }
}
