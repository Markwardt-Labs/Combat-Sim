namespace Markwardt.CombatSim;

/// <summary>One entity as the integers the network carries.</summary>
/// <param name="Type">What it is.</param>
/// <param name="Values">Its fields.</param>
internal sealed record EntityRecord(EntityType Type, int[] Values);
