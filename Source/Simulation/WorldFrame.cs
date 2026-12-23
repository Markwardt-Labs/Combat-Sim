namespace Markwardt.CombatSim;

/// <summary>Everything in the world at one tick. A frame never changes once made, so frames can be kept and compared.</summary>
/// <param name="Tick">The tick.</param>
/// <param name="Entities">The entities by id.</param>
internal sealed record WorldFrame(int Tick, IReadOnlyDictionary<int, EntityRecord> Entities)
{
    /// <summary>A frame without anything, which full snapshots are measured against.</summary>
    public static WorldFrame Empty { get; } = new(0, new Dictionary<int, EntityRecord>());
}
