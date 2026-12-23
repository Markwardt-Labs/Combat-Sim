namespace Markwardt.CombatSim;

/// <summary>
/// Simulates the player's own fighter ahead of the host so that input is felt at once, and corrects it whenever the host decided
/// otherwise by starting from the host's state and repeating the inputs since.
/// </summary>
/// <param name="motor">The same rules the host uses.</param>
internal sealed class ClientPrediction(FighterMotor motor)
{
    private readonly SortedDictionary<int, FighterInput> inputs = [];
    private readonly Dictionary<int, int[]> predicted = [];
    private List<BodyInfo> others = [];

    /// <summary>The fighter as predicted.</summary>
    public FighterState State { get; private set; } = new();

    /// <summary>The fighter one tick earlier, to show the time between ticks.</summary>
    public FighterState Previous { get; private set; } = new();

    /// <summary>The tick predicted last.</summary>
    public int Tick { get; private set; }

    /// <summary>What still has to be hidden of the last correction, fading to nothing.</summary>
    public Vector3 Error { get; private set; }

    /// <summary>How often the host decided differently.</summary>
    public int Corrections { get; private set; }

    /// <summary>Predicts one tick.</summary>
    /// <param name="input">The player's input for it.</param>
    public void Step(FighterInput input)
    {
        Previous = State.Clone();
        Tick++;
        inputs[Tick] = input;
        motor.Step(State, input, Tick, others);
        predicted[Tick] = State.Write();
    }

    /// <summary>Takes in what the host says about the fighter.</summary>
    /// <param name="tick">The tick it was true at.</param>
    /// <param name="values">The fighter as the host sent it.</param>
    /// <param name="bodies">The other living fighters at that tick.</param>
    public void Reconcile(int tick, int[] values, List<BodyInfo> bodies)
    {
        others = bodies;

        foreach (int old in inputs.Keys.TakeWhile(old => old <= tick).ToArray())
        {
            inputs.Remove(old);
            predicted.Remove(old, out int[]? guess);

            if (old == tick && guess is not null && guess.AsSpan().SequenceEqual(values))
            {
                return;
            }
        }

        Vector3 shown = State.Position + Error;
        bool hadState = Tick > 0;
        State = FighterState.Read(values);
        Previous = State.Clone();

        if (Tick <= tick)
        {
            Tick = tick;
            inputs.Clear();
        }

        foreach ((int repeated, FighterInput input) in inputs)
        {
            Previous = State.Clone();
            motor.Step(State, input, repeated, others);
            predicted[repeated] = State.Write();
        }

        Vector3 error = shown - State.Position;

        if (hadState && error.Length() > 0.02f)
        {
            Corrections++;
        }

        // Small corrections are blended away; a large one is a teleport or a respawn and should look like it.
        Error = hadState && error.Length() < 4 ? error : Vector3.Zero;
    }

    /// <summary>Fades the last correction.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Settle(float delta)
        => Error = Error.Length() < 0.005f ? Vector3.Zero : Error * MathF.Exp(-14 * delta);

    /// <summary>Gets the inputs the host has not confirmed, up to a number.</summary>
    /// <param name="count">The most to return, newest kept.</param>
    /// <returns>The first tick and the inputs from there on.</returns>
    public (int FirstTick, IReadOnlyList<FighterInput> Inputs) Unconfirmed(int count)
    {
        FighterInput[] recent = [.. inputs.Values.TakeLast(count)];
        return (Tick - recent.Length + 1, recent);
    }
}
