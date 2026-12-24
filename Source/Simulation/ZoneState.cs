namespace Markwardt.CombatSim;

/// <summary>A zone on the ground, whose whole course follows from where and when it began.</summary>
internal sealed class ZoneState
{
    /// <summary>The number of integers a zone takes.</summary>
    public static readonly int FieldCount = 7;

    /// <summary>Reads a zone from its integers.</summary>
    /// <param name="values">The integers.</param>
    /// <returns>The zone.</returns>
    public static ZoneState Read(int[] values)
    {
        ZoneState state = new();
        state.Pass(new FieldStream(values, true));
        return state;
    }

    /// <summary>What it is.</summary>
    public ZoneKind Kind { get; set; }

    /// <summary>Who laid it down.</summary>
    public int Owner { get; set; }

    /// <summary>When it began.</summary>
    public int Tick { get; set; }

    /// <summary>Where it began.</summary>
    public Vector3 Origin { get; set; }

    /// <summary>The direction it travels in.</summary>
    public float Yaw { get; set; }

    /// <summary>Writes the zone as integers, and rounds it to them.</summary>
    /// <returns>The integers.</returns>
    public int[] Write()
    {
        int[] values = new int[FieldCount];
        Pass(new FieldStream(values, false));
        return values;
    }

    /// <summary>Gets where it is at a time, at the height it began.</summary>
    /// <param name="tick">The time in ticks.</param>
    /// <param name="speed">The speed of its kind.</param>
    /// <returns>The position.</returns>
    public Vector3 At(float tick, float speed)
        => Origin + (Heading.Forward(Yaw) * (speed * (tick - Tick) * SimTime.Delta));

    private void Pass(FieldStream stream)
    {
        Origin = stream.Vector(Origin, 256);
        Yaw = stream.Angle(Yaw);
        Tick = stream.Whole(Tick);
        Kind = (ZoneKind)stream.Whole((int)Kind);
        Owner = stream.Whole(Owner);
    }
}
