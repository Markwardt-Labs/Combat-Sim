namespace Markwardt.CombatSim;

/// <summary>A square of ground that is kept clear of trees and rocks: a court, a forecourt, a green.</summary>
/// <param name="Center">Its middle, as west to east and north to south.</param>
/// <param name="HalfWidth">Half of its size from west to east in meters.</param>
/// <param name="HalfDepth">Half of its size from north to south in meters.</param>
/// <param name="Cover">What it is laid with.</param>
internal sealed record Yard(Vector2 Center, float HalfWidth, float HalfDepth, LaneCover Cover)
{
    /// <summary>Tells how far outside the yard a spot is.</summary>
    /// <param name="spot">The spot, as west to east and north to south.</param>
    /// <returns>The distance to its edge in meters, which is zero or less inside of it.</returns>
    public float Distance(Vector2 spot)
        => MathF.Max(MathF.Abs(spot.X - Center.X) - HalfWidth, MathF.Abs(spot.Y - Center.Y) - HalfDepth);
}
