namespace Markwardt.CombatSim;

/// <summary>Something on the map that is only there to be seen: it stops nobody and nothing, so the fight never depends on it.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Position">Where it is fixed: its foot on the ground, its fixing on a wall or the point it hangs from.</param>
/// <param name="Yaw">How far it is turned about the upright axis in radians. At zero its front faces south.</param>
internal sealed record Decor(DecorKind Kind, Vector3 Position, float Yaw);
