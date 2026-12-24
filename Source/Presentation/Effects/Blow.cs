namespace Markwardt.CombatSim;

/// <summary>A blow as the effects need it: where it struck, which way it went and how hard it was.</summary>
/// <param name="Place">Where it struck.</param>
/// <param name="Direction">The way the weapon was going, one unit long.</param>
/// <param name="Away">The way from whoever struck to whoever was struck, flat on the ground and one unit long.</param>
/// <param name="Weight">How heavy it was, from a touch near 0 to a finishing blow at 1 and above.</param>
/// <param name="IsCut">Whether an edge or a point made it, and not a fist, a foot, a staff or a spell.</param>
/// <param name="Ground">The height of the ground under it.</param>
internal readonly record struct Blow(Vector3 Place, Vector3 Direction, Vector3 Away, float Weight, bool IsCut, float Ground)
{
    /// <summary>Gets the place on the ground under the blow.</summary>
    public Vector3 Feet => Place with { Y = Ground };
}
