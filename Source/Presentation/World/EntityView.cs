namespace Markwardt.CombatSim;

/// <summary>The picture of a projectile, a zone or an orb.</summary>
internal abstract partial class EntityView : Node3D
{
    /// <summary>Shows a moment.</summary>
    /// <param name="record">The entity.</param>
    /// <param name="tick">The time in ticks.</param>
    public abstract void Show(EntityRecord record, double tick);

    /// <summary>Tells the view that what it shows is gone from the game. The view frees itself, at once or as soon as what it leaves behind has faded.</summary>
    public virtual void Leave()
        => QueueFree();
}
