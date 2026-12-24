namespace Markwardt.CombatSim;

/// <summary>What the parts of the screen display share: the frame they draw, and a few things worked out once for all of them.</summary>
internal sealed class HudMoment
{
    private readonly BindingNames bindings = new();
    private readonly Dictionary<(StringName Action, bool IsPad), string> keys = [];
    private readonly Dictionary<int, GaugeTrail> trails = [];

    /// <summary>All fighters as shown in this frame.</summary>
    public IReadOnlyList<ShownFighter> Fighters { get; set; } = [];

    /// <summary>The player's own fighter as predicted, or null before the game has told of it.</summary>
    public FighterState? Own { get; set; }

    /// <summary>The tick the own fighter is predicted at.</summary>
    public int Tick { get; set; }

    /// <summary>Who the next attack goes for.</summary>
    public ShownFighter? Target { get; set; }

    /// <summary>Whether the target is locked on rather than merely the one in front.</summary>
    public bool IsLocked { get; set; }

    /// <summary>The seconds the display has been shown for.</summary>
    public double Time { get; set; }

    /// <summary>The seconds since the last frame.</summary>
    public float Delta { get; set; }

    /// <summary>Whether the player last used a gamepad rather than the keyboard and mouse.</summary>
    public bool UsesPad { get; set; }

    /// <summary>Names the control an action is on, for whatever the player has in hand.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A few letters to write on the picture of a key.</returns>
    public string Key(StringName action)
    {
        if (!keys.TryGetValue((action, UsesPad), out string? name))
        {
            name = bindings.Short(action, UsesPad);
            keys.Add((action, UsesPad), name);
        }

        return name;
    }

    /// <summary>Takes note of how much health a fighter has, so that what it just lost can be shown.</summary>
    /// <param name="id">The fighter.</param>
    /// <param name="share">Its health as a share of the most it can have.</param>
    public void Follow(int id, float share)
    {
        if (!trails.TryGetValue(id, out GaugeTrail? trail))
        {
            trail = new GaugeTrail();
            trails.Add(id, trail);
        }

        trail.Follow(share, Delta);
    }

    /// <summary>Tells how much health a fighter had a moment ago.</summary>
    /// <param name="id">The fighter.</param>
    /// <returns>Its health as a share of the most it can have, or zero for a fighter never seen.</returns>
    public float Trailing(int id)
        => trails.TryGetValue(id, out GaugeTrail? trail) ? trail.Share : 0;

    /// <summary>Drops what was kept about fighters that are gone.</summary>
    public void Forget()
    {
        if (trails.Count <= Fighters.Count)
        {
            return;
        }

        foreach (int id in trails.Keys.Where(id => !Fighters.Any(fighter => fighter.Id == id)).ToArray())
        {
            trails.Remove(id);
        }
    }
}
