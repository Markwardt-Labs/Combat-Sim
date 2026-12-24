namespace Markwardt.CombatSim;

/// <summary>A straight way between two places of the map that is kept clear of trees and rocks.</summary>
/// <param name="From">Where it starts, as west to east and north to south.</param>
/// <param name="To">Where it ends.</param>
/// <param name="Width">How wide it is in meters.</param>
/// <param name="Cover">What it is laid with.</param>
internal sealed record Lane(Vector2 From, Vector2 To, float Width, LaneCover Cover)
{
    /// <summary>Tells how far a spot is from the middle line of the lane.</summary>
    /// <param name="spot">The spot, as west to east and north to south.</param>
    /// <returns>The distance in meters.</returns>
    public float Distance(Vector2 spot)
    {
        float along = Math.Clamp((spot - From).Dot(To - From) / (To - From).LengthSquared(), 0, 1);
        return (spot - From.Lerp(To, along)).Length();
    }
}
