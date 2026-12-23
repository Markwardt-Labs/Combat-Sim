namespace Markwardt.CombatSim;

/// <summary>Keeps a view for every projectile, zone and orb.</summary>
/// <param name="client">The client.</param>
/// <param name="kit">The shapes.</param>
/// <param name="content">The game content.</param>
/// <param name="arena">The map.</param>
/// <param name="sounds">The sounds.</param>
internal sealed partial class EntityLayer(GameClient client, ModelKit kit, IGameContent content, Arena arena, SoundLayer sounds) : Node3D
{
    private readonly Dictionary<int, EntityView> views = [];
    private readonly double blend = 40;

    /// <summary>Shows a moment.</summary>
    public void Refresh()
    {
        double tick = client.Timeline.RenderTick;
        WorldFrame frame = client.Frames.Around(tick).From;

        foreach (int gone in views.Keys.Where(id => !frame.Entities.ContainsKey(id) && !IsOwnShot(client.Frames.Latest.Entities.GetValueOrDefault(id))).ToArray())
        {
            views[gone].QueueFree();
            views.Remove(gone);
        }

        foreach ((int id, EntityRecord record) in frame.Entities)
        {
            if (record.Type != EntityType.Fighter)
            {
                Show(id, record, IsOwnShot(record) ? OwnTime(record) : tick);
            }
        }

        // The player's own shots leave the hand as soon as the host tells of them.
        foreach ((int id, EntityRecord record) in client.Frames.Latest.Entities)
        {
            if (IsOwnShot(record) && !frame.Entities.ContainsKey(id))
            {
                Show(id, record, OwnTime(record));
            }
        }
    }

    private void Show(int id, EntityRecord record, double tick)
    {
        if (!views.TryGetValue(id, out EntityView? view))
        {
            view = Make(record);
            views.Add(id, view);
            AddChild(view);
            view.Show(record, tick);
            Sound(record, view.Position);
        }

        view.Show(record, tick);
    }

    private bool IsOwnShot(EntityRecord? record)
        => record is { Type: EntityType.Projectile } && ProjectileState.Read(record.Values).Owner == client.FighterId;

    // Begins in the time of the player's own fighter and slips into the time the enemies are shown at, where it has to hit them.
    private double OwnTime(EntityRecord record)
    {
        double age = client.PredictedTick - ProjectileState.Read(record.Values).Tick;
        return Mathf.Lerp(client.PredictedTick, client.Timeline.RenderTick, Math.Clamp(age / blend, 0, 1));
    }

    private EntityView Make(EntityRecord record)
        => record.Type switch
        {
            EntityType.Projectile => new ProjectileView(kit, content.Projectiles[(int)ProjectileState.Read(record.Values).Kind]),
            EntityType.Zone => new ZoneView(kit, content.Zones[(int)ZoneState.Read(record.Values).Kind], arena),
            _ => new PickupView(kit, PickupState.Read(record.Values))
        };

    private void Sound(EntityRecord record, Vector3 place)
    {
        if (record.Type == EntityType.Projectile)
        {
            bool isPlain = ProjectileState.Read(record.Values).Kind is ProjectileKind.Arrow or ProjectileKind.PowerArrow or ProjectileKind.ThrowingBlade;
            sounds.Play(isPlain ? SoundKind.Shoot : SoundKind.Magic, place, -4);
        }
        else if (record.Type == EntityType.Zone)
        {
            sounds.Play(SoundKind.Magic, place);
        }
    }
}
