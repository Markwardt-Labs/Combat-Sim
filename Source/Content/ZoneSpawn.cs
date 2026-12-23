namespace Markwardt.CombatSim;

/// <summary>A zone laid down by a move.</summary>
/// <param name="Tick">The tick within the move.</param>
/// <param name="Kind">What is laid down.</param>
/// <param name="Forward">Meters ahead of the fighter, or the longest reach when aimed.</param>
/// <param name="Aimed">Whether it lands where the aim meets the ground.</param>
internal sealed record ZoneSpawn(int Tick, ZoneKind Kind, float Forward, bool Aimed = false);
