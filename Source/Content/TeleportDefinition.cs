namespace Markwardt.CombatSim;

/// <summary>An instant change of place within a move.</summary>
/// <param name="Tick">The tick within the move.</param>
/// <param name="Distance">How far it goes in the direction of movement.</param>
/// <param name="BehindTarget">Whether it first looks for someone along the aim to appear behind.</param>
internal sealed record TeleportDefinition(int Tick, float Distance, bool BehindTarget = false);
