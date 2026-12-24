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
    private readonly List<BodyInfo> reckoned = [];
    private readonly int longestReckoning = 15;
    private List<BodyInfo> others = [];
    private int othersTick;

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

    /// <summary>The input of the tick predicted last, which the host repeats for as long as it hears nothing newer.</summary>
    public FighterInput Last { get; private set; }

    /// <summary>Predicts one tick.</summary>
    /// <param name="input">The player's input for it.</param>
    public void Step(FighterInput input)
    {
        Previous = State.Clone();
        Tick++;
        Last = input;
        inputs[Tick] = input;
        motor.Step(State, input, Tick, Others(Tick));
        predicted[Tick] = State.Write();
    }

    /// <summary>Takes in what the host says about the fighter.</summary>
    /// <param name="tick">The tick it was true at.</param>
    /// <param name="values">The fighter as the host sent it.</param>
    /// <param name="bodies">The other living fighters at that tick, with how they moved lately.</param>
    public void Reconcile(int tick, int[] values, List<BodyInfo> bodies)
    {
        others = bodies;
        othersTick = tick;

        if (tick > Tick)
        {
            // Nothing is predicted that far: this is the host's first word, or a frame took so long that the host got ahead.
            State = FighterState.Read(values);
            Previous = State.Clone();
            Tick = tick;
            inputs.Clear();
            predicted.Clear();
            return;
        }

        foreach (int old in inputs.Keys.TakeWhile(old => old <= tick).ToArray())
        {
            inputs.Remove(old);
            predicted.Remove(old, out int[]? guess);

            if (old == tick && guess is not null && guess.AsSpan().SequenceEqual(values))
            {
                return;
            }
        }

        Vector3 guessed = State.Position;
        Vector3 shown = guessed + Error;
        State = FighterState.Read(values);
        Previous = State.Clone();

        foreach ((int repeated, FighterInput input) in inputs)
        {
            Previous = State.Clone();
            motor.Step(State, input, repeated, Others(repeated));
            predicted[repeated] = State.Write();
        }

        Vector3 error = shown - State.Position;

        // What is left of an earlier correction is still fading and is not a new one.
        if (guessed.DistanceTo(State.Position) > 0.02f)
        {
            Corrections++;
        }

        // Small corrections are blended away; a large one is a teleport or a respawn and should look like it.
        Error = error.Length() < 4 ? error : Vector3.Zero;
    }

    // The others are known as the host last told them, some ticks before the one predicted. They are taken to have gone on as they went: whoever runs into someone who walks would otherwise be stopped where that one no longer is, and be put right every time.
    private List<BodyInfo> Others(int tick)
    {
        float seconds = Math.Clamp(tick - othersTick, 0, longestReckoning) * SimTime.Delta;
        reckoned.Clear();

        foreach (BodyInfo other in others)
        {
            reckoned.Add(other.After(seconds));
        }

        return reckoned;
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
