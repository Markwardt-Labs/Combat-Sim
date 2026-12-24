namespace Markwardt.CombatSim;

/// <summary>What a player asks for during one tick, already on the grid the network uses so that host and client simulate the same values.</summary>
internal readonly record struct FighterInput
{
    /// <summary>Steps of a full turn on the wire.</summary>
    public static readonly float AngleSteps = 65536f;

    /// <summary>Largest movement value on the wire.</summary>
    public static readonly int MoveSteps = 127;

    /// <summary>Builds an input from world values.</summary>
    /// <param name="buttons">The held buttons.</param>
    /// <param name="wish">The wanted world direction of movement.</param>
    /// <param name="yaw">The aim yaw in radians.</param>
    /// <param name="pitch">The aim pitch in radians.</param>
    /// <returns>The input on the network grid.</returns>
    public static FighterInput From(InputButtons buttons, Vector3 wish, float yaw, float pitch)
    {
        Vector3 flat = Heading.Flat(wish);
        flat = flat.LengthSquared() > 1 ? flat.Normalized() : flat;
        return new FighterInput
        {
            Buttons = buttons,
            MoveX = (int)MathF.Round(flat.Dot(Heading.Right(yaw)) * MoveSteps),
            MoveY = (int)MathF.Round(flat.Dot(Heading.Forward(yaw)) * MoveSteps),
            Yaw = (int)MathF.Round(Heading.Wrap(yaw) * AngleSteps / MathF.Tau),
            Pitch = (int)MathF.Round(Math.Clamp(pitch, -1.5f, 1.5f) * AngleSteps / MathF.Tau)
        };
    }

    /// <summary>The held buttons.</summary>
    public InputButtons Buttons { get; init; }

    /// <summary>Movement to the right of the aim, from -127 to 127.</summary>
    public int MoveX { get; init; }

    /// <summary>Movement along the aim, from -127 to 127.</summary>
    public int MoveY { get; init; }

    /// <summary>The aim yaw in 65536ths of a turn.</summary>
    public int Yaw { get; init; }

    /// <summary>The aim pitch in 65536ths of a turn, positive upward.</summary>
    public int Pitch { get; init; }

    /// <summary>The aim yaw in radians.</summary>
    public float YawAngle => Yaw * MathF.Tau / AngleSteps;

    /// <summary>The aim pitch in radians.</summary>
    public float PitchAngle => Pitch * MathF.Tau / AngleSteps;

    /// <summary>The wanted world direction of movement, no longer than one.</summary>
    public Vector3 Wish
    {
        get
        {
            Vector3 wish = ((Heading.Right(YawAngle) * MoveX) + (Heading.Forward(YawAngle) * MoveY)) / MoveSteps;
            return wish.LengthSquared() > 1 ? wish.Normalized() : wish;
        }
    }

    /// <summary>Forces every value into its legal range, for input off the network.</summary>
    /// <returns>A legal input.</returns>
    public FighterInput Sanitize()
        => new()
        {
            Buttons = Buttons & InputButtons.All,
            MoveX = Math.Clamp(MoveX, -MoveSteps, MoveSteps),
            MoveY = Math.Clamp(MoveY, -MoveSteps, MoveSteps),
            Yaw = Math.Clamp(Yaw, -32768, 32768),
            Pitch = Math.Clamp(Pitch, -16384, 16384)
        };
}
