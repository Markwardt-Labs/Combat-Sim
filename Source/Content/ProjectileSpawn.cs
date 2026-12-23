namespace Markwardt.CombatSim;

/// <summary>A projectile loosed by a move.</summary>
/// <param name="Tick">The tick within the move.</param>
/// <param name="Kind">What flies.</param>
/// <param name="Angle">Degrees to the left of the aim.</param>
internal sealed record ProjectileSpawn(int Tick, ProjectileKind Kind, float Angle = 0);
