namespace Markwardt.CombatSim;

/// <summary>Turns frames into differences against an earlier frame, and back.</summary>
internal sealed class SnapshotCodec
{
    /// <summary>Writes the differences between two frames into a snapshot.</summary>
    /// <param name="snapshot">The snapshot to fill.</param>
    /// <param name="frame">The frame to send.</param>
    /// <param name="baseline">The frame the receiver already has.</param>
    /// <param name="owner">The receiver's own fighter, whose private fields are included.</param>
    public void Encode(Snapshot snapshot, WorldFrame frame, WorldFrame baseline, int owner)
    {
        foreach ((int id, EntityRecord record) in frame.Entities)
        {
            EntityRecord? known = Known(baseline, id, record.Type);
            int visible = record.Type == EntityType.Fighter && id != owner ? FighterState.PublicFieldCount : record.Values.Length;
            EntityDelta delta = new() { Id = (uint)id, Type = (uint)record.Type };

            for (int index = 0; index < visible; index++)
            {
                int change = unchecked(record.Values[index] - (known?.Values[index] ?? 0));

                if (change != 0)
                {
                    delta.Changed |= 1UL << index;
                    delta.Values.Add(change);
                }
            }

            if (delta.Changed != 0 || known is null)
            {
                snapshot.Entities.Add(delta);
            }
        }

        snapshot.Removed.AddRange(baseline.Entities.Keys.Where(id => !frame.Entities.ContainsKey(id)).Select(id => (uint)id));
    }

    /// <summary>Rebuilds the frame a snapshot describes.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="baseline">The frame its differences are measured against.</param>
    /// <returns>The frame, or null when the snapshot makes no sense.</returns>
    public WorldFrame? Decode(Snapshot snapshot, WorldFrame baseline)
    {
        Dictionary<int, EntityRecord> entities = new(baseline.Entities);

        foreach (uint removed in snapshot.Removed)
        {
            entities.Remove((int)removed);
        }

        foreach (EntityDelta delta in snapshot.Entities)
        {
            EntityType type = (EntityType)delta.Type;
            int length = FieldCount(type);

            if (length == 0 || (length < 64 && delta.Changed >> length != 0) || delta.Values.Count != System.Numerics.BitOperations.PopCount(delta.Changed))
            {
                return null;
            }

            int[] values = Known(baseline, (int)delta.Id, type)?.Values.ToArray() ?? new int[length];
            int next = 0;

            for (int index = 0; index < length; index++)
            {
                if ((delta.Changed & (1UL << index)) != 0)
                {
                    values[index] = unchecked(values[index] + delta.Values[next++]);
                }
            }

            entities[(int)delta.Id] = new EntityRecord(type, values);
        }

        return new WorldFrame((int)snapshot.Tick, entities);
    }

    private EntityRecord? Known(WorldFrame baseline, int id, EntityType type)
        => baseline.Entities.TryGetValue(id, out EntityRecord? record) && record.Type == type ? record : null;

    private int FieldCount(EntityType type)
        => type switch
        {
            EntityType.Fighter => FighterState.FieldCount,
            EntityType.Projectile => ProjectileState.FieldCount,
            EntityType.Zone => ZoneState.FieldCount,
            EntityType.Pickup => PickupState.FieldCount,
            _ => 0
        };
}
