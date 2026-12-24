namespace Markwardt.CombatSim;

/// <summary>Keeps a view for every projectile, zone and orb.</summary>
/// <param name="client">The client.</param>
/// <param name="kit">What the views share.</param>
/// <param name="content">The game content.</param>
/// <param name="arena">The map.</param>
/// <param name="sounds">The sounds.</param>
internal sealed partial class EntityLayer(GameClient client, ModelKit kit, IGameContent content, Arena arena, SoundLayer sounds) : Node3D
{
    private readonly Dictionary<int, EntityView> views = [];
    private readonly Dictionary<int, bool> strangers = [];
    private readonly List<int> gone = [];
    private readonly double blend = 40;
    private WorldFrame shown = WorldFrame.Empty;

    /// <summary>Where models, shaders and the noise come from.</summary>
    [Inject]
    public IAssetLibrary? Assets { get; init; }

    /// <summary>Shows a moment.</summary>
    public void Refresh()
    {
        double tick = client.Timeline.RenderTick;
        WorldFrame latest = client.Frames.Latest;
        shown = client.Frames.Around(tick).From;
        gone.Clear();

        foreach ((int id, EntityView view) in views)
        {
            if (!shown.Entities.ContainsKey(id) && !(latest.Entities.ContainsKey(id) && IsOwnShot(view)))
            {
                gone.Add(id);
            }
        }

        foreach (int id in gone)
        {
            views[id].Leave();
            views.Remove(id);
        }

        if (strangers.Count > 512)
        {
            strangers.Clear();
        }

        Each(shown.Entities, tick, false);

        // The player's own shots leave the hand as soon as the host tells of them.
        Each(latest.Entities, tick, true);
    }

    // The frames hold plain dictionaries, which can be walked without making anything.
    private void Each(IReadOnlyDictionary<int, EntityRecord> entities, double tick, bool isAhead)
    {
        if (entities is Dictionary<int, EntityRecord> plain)
        {
            foreach (KeyValuePair<int, EntityRecord> entry in plain)
            {
                Meet(entry.Key, entry.Value, tick, isAhead);
            }

            return;
        }

        foreach (KeyValuePair<int, EntityRecord> entry in entities)
        {
            Meet(entry.Key, entry.Value, tick, isAhead);
        }
    }

    private void Meet(int id, EntityRecord record, double tick, bool isAhead)
    {
        if (record.Type == EntityType.Fighter)
        {
            return;
        }

        bool isOwn = IsOwnShot(id, record);

        if (isAhead && (!isOwn || shown.Entities.ContainsKey(id)))
        {
            return;
        }

        bool isNew = !views.TryGetValue(id, out EntityView? view);

        if (view is null)
        {
            view = Make(record);
            views.Add(id, view);
            AddChild(view);
        }

        view.Show(record, isOwn && view is ProjectileView shot ? OwnTime(shot.Fired) : tick);

        if (isNew)
        {
            Sound(view);
        }
    }

    private bool IsOwnShot(EntityView view)
        => view is ProjectileView shot && shot.Shooter == client.FighterId;

    private bool IsOwnShot(int id, EntityRecord record)
    {
        if (record.Type != EntityType.Projectile)
        {
            return false;
        }

        if (views.TryGetValue(id, out EntityView? view))
        {
            return IsOwnShot(view);
        }

        // Whose shot it is is read once for a shot that has no view yet, and not again with every picture.
        if (!strangers.TryGetValue(id, out bool isOwn))
        {
            isOwn = ProjectileState.Read(record.Values).Owner == client.FighterId;
            strangers.Add(id, isOwn);
        }

        return isOwn;
    }

    // Begins in the time of the player's own fighter and slips into the time the enemies are shown at, where it has to hit them.
    private double OwnTime(int fired)
    {
        double age = client.PredictedTick - fired;
        return Mathf.Lerp(client.PredictedTick, client.Timeline.RenderTick, Math.Clamp(age / blend, 0, 1));
    }

    private EntityView Make(EntityRecord record)
    {
        kit.Effects(Assets);

        switch (record.Type)
        {
            case EntityType.Projectile:
                ProjectileState shot = ProjectileState.Read(record.Values);
                return new ProjectileView(kit, content.Projectiles[(int)shot.Kind], shot);

            case EntityType.Zone:
                return new ZoneView(kit, content.Zones[(int)ZoneState.Read(record.Values).Kind], arena);

            default:
                return new PickupView(kit, PickupState.Read(record.Values));
        }
    }

    private void Sound(EntityView view)
    {
        if (view is ProjectileView shot)
        {
            sounds.Play(shot.Kind is ProjectileKind.Arrow or ProjectileKind.PowerArrow or ProjectileKind.ThrowingBlade ? SoundKind.Shoot : SoundKind.Magic, view.Position, -4);
        }
        else if (view is ZoneView)
        {
            sounds.Play(SoundKind.Magic, view.Position);
        }
    }
}
