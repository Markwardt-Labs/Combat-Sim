namespace Markwardt.CombatSim;

/// <summary>
/// Turns typed state into a fixed list of integers and back. A type describes its fields once, by assigning each property from
/// the stream, and that single description serves both directions.
/// </summary>
/// <param name="values">The integers to fill or to read.</param>
/// <param name="reading">Whether the integers are the source.</param>
internal sealed class FieldStream(int[] values, bool reading)
{
    private int index;

    /// <summary>The number of fields passed so far.</summary>
    public int Count => index;

    /// <summary>The number of fields before the ones only the owner is told, or null when there are none.</summary>
    public int? PublicCount { get; private set; }

    /// <summary>Marks every following field as known to the owner only.</summary>
    public void MarkPrivate()
        => PublicCount = index;

    /// <summary>Passes a whole number.</summary>
    /// <param name="value">The current value.</param>
    /// <returns>The value to keep.</returns>
    public int Whole(int value)
    {
        if (!reading)
        {
            values[index] = value;
        }

        return values[index++];
    }

    /// <summary>Passes a fraction, rounded to a grid.</summary>
    /// <param name="value">The current value.</param>
    /// <param name="steps">Grid steps in one unit.</param>
    /// <returns>The value to keep.</returns>
    public float Fraction(float value, float steps)
        => Whole((int)MathF.Round(value * steps)) / steps;

    /// <summary>Passes an angle in 65536ths of a turn.</summary>
    /// <param name="value">The current value in radians.</param>
    /// <returns>The value to keep.</returns>
    public float Angle(float value)
        => Whole((int)MathF.Round(Heading.Wrap(value) * FighterInput.AngleSteps / MathF.Tau)) * MathF.Tau / FighterInput.AngleSteps;

    /// <summary>Passes a vector, rounded to a grid.</summary>
    /// <param name="value">The current value.</param>
    /// <param name="steps">Grid steps in one unit.</param>
    /// <returns>The value to keep.</returns>
    public Vector3 Vector(Vector3 value, float steps)
        => new(Fraction(value.X, steps), Fraction(value.Y, steps), Fraction(value.Z, steps));

    /// <summary>Passes a truth value.</summary>
    /// <param name="value">The current value.</param>
    /// <returns>The value to keep.</returns>
    public bool Truth(bool value)
        => Whole(value ? 1 : 0) != 0;
}
