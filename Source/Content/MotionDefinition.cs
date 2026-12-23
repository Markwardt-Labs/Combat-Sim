namespace Markwardt.CombatSim;

/// <summary>A stretch of a move during which it carries the fighter.</summary>
/// <param name="Start">First tick within the move.</param>
/// <param name="End">First tick after the stretch.</param>
/// <param name="Forward">Forward speed, negative to back away.</param>
/// <param name="Up">Upward speed given at the start, or zero to leave the feet alone.</param>
/// <param name="Hovers">Whether gravity waits until the stretch is over.</param>
internal sealed record MotionDefinition(int Start, int End, float Forward, float Up = 0, bool Hovers = false);
