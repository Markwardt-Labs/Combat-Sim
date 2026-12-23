namespace Markwardt.CombatSim;

/// <summary>The picture of a projectile, a zone or an orb.</summary>
internal abstract partial class EntityView : Node3D
{
    /// <summary>Shows a moment.</summary>
    /// <param name="record">The entity.</param>
    /// <param name="tick">The time in ticks.</param>
    public abstract void Show(EntityRecord record, double tick);
}
