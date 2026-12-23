namespace Markwardt.CombatSim;

/// <summary>A fighter on the host: the shared state plus what only the host keeps.</summary>
/// <param name="id">The entity id.</param>
/// <param name="name">The player's name.</param>
/// <param name="isBot">Whether the computer plays it.</param>
internal sealed class Fighter(int id, string name, bool isBot)
{
    private readonly Vector3[] history = new Vector3[32];
    private readonly HashSet<(int Hit, int Target)> struck = [];
    private int struckSerial;

    /// <summary>The entity id.</summary>
    public int Id => id;

    /// <summary>The player's name.</summary>
    public string Name => name;

    /// <summary>Whether the computer plays it.</summary>
    public bool IsBot => isBot;

    /// <summary>The state the network carries.</summary>
    public FighterState State { get; } = new();

    /// <summary>What the player asks for in the next step.</summary>
    public FighterInput Input { get; set; }

    /// <summary>How many ticks in the past the player sees others.</summary>
    public int ViewDelay { get; set; }

    /// <summary>What it brings into its next life.</summary>
    public Loadout Loadout { get; set; }

    /// <summary>Clean hits taken in the current combo.</summary>
    public int ComboHits { get; set; }

    /// <summary>For how many ticks it has been free to act.</summary>
    public int FreeTicks { get; set; }

    /// <summary>Who hurt it last.</summary>
    public int LastAttacker { get; set; }

    /// <summary>When it was hurt last.</summary>
    public int LastHurtTick { get; set; }

    /// <summary>Whether running into something solid hurts, until it lands.</summary>
    public bool Hurled { get; set; }

    /// <summary>Remembers the current position, to be found again by <see cref="PositionAt"/>.</summary>
    /// <param name="tick">The current tick.</param>
    public void Remember(int tick)
        => history[tick % history.Length] = State.Position;

    /// <summary>Forgets the past, after a jump to somewhere else.</summary>
    public void Forget()
        => Array.Fill(history, State.Position);

    /// <summary>Gets a recent position.</summary>
    /// <param name="tick">The tick, at most 31 ago.</param>
    /// <returns>The position.</returns>
    public Vector3 PositionAt(int tick)
        => history[tick % history.Length];

    /// <summary>Records that a strike of the current move reached someone, so that it does so only once.</summary>
    /// <param name="hit">The index of the strike in the move.</param>
    /// <param name="target">The id of the victim.</param>
    /// <returns>Whether this is the first time.</returns>
    public bool TryStrike(int hit, int target)
    {
        if (struckSerial != State.MoveSerial)
        {
            struckSerial = State.MoveSerial;
            struck.Clear();
        }

        return struck.Add((hit, target));
    }
}
