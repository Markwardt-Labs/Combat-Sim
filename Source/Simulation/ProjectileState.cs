namespace Markwardt.CombatSim;

/// <summary>
/// A projectile in flight. Its path follows from where and when it was loosed, so nothing about it changes on the wire unless it turns.
/// </summary>
internal sealed class ProjectileState
{
    /// <summary>The number of integers a projectile takes.</summary>
    public static readonly int FieldCount = 9;

    /// <summary>Reads a projectile from its integers.</summary>
    /// <param name="values">The integers.</param>
    /// <returns>The projectile.</returns>
    public static ProjectileState Read(int[] values)
    {
        ProjectileState state = new();
        state.Pass(new FieldStream(values, true));
        return state;
    }

    /// <summary>What it is.</summary>
    public ProjectileKind Kind { get; set; }

    /// <summary>Who loosed it.</summary>
    public int Owner { get; set; }

    /// <summary>When it was at <see cref="Origin"/>.</summary>
    public int Tick { get; set; }

    /// <summary>Where it was at <see cref="Tick"/>.</summary>
    public Vector3 Origin { get; set; }

    /// <summary>Its velocity at <see cref="Tick"/>.</summary>
    public Vector3 Velocity { get; set; }

    /// <summary>Writes the projectile as integers, and rounds it to them.</summary>
    /// <returns>The integers.</returns>
    public int[] Write()
    {
        int[] values = new int[FieldCount];
        Pass(new FieldStream(values, false));
        return values;
    }

    /// <summary>Gets where it is at a time.</summary>
    /// <param name="tick">The time in ticks.</param>
    /// <param name="gravity">The downward acceleration of its kind.</param>
    /// <returns>The position.</returns>
    public Vector3 At(float tick, float gravity)
    {
        float time = (tick - Tick) * SimTime.Delta;
        return Origin + (Velocity * time) - new Vector3(0, gravity * time * time / 2, 0);
    }

    /// <summary>Gets its velocity at a time.</summary>
    /// <param name="tick">The time in ticks.</param>
    /// <param name="gravity">The downward acceleration of its kind.</param>
    /// <returns>The velocity.</returns>
    public Vector3 VelocityAt(float tick, float gravity)
        => Velocity - new Vector3(0, gravity * (tick - Tick) * SimTime.Delta, 0);

    private void Pass(FieldStream stream)
    {
        Origin = stream.Vector(Origin, 256);
        Velocity = stream.Vector(Velocity, 64);
        Tick = stream.Whole(Tick);
        Kind = (ProjectileKind)stream.Whole((int)Kind);
        Owner = stream.Whole(Owner);
    }
}
