namespace Markwardt.CombatSim;

/// <summary>A place where an orb appears.</summary>
/// <param name="Kind">What the orb restores.</param>
/// <param name="Position">Where it floats.</param>
internal readonly record struct PickupSpot(PickupKind Kind, Vector3 Position);
