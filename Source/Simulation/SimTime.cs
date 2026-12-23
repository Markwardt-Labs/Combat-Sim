namespace Markwardt.CombatSim;

/// <summary>The fixed time step of the simulation.</summary>
internal static class SimTime
{
    /// <summary>Simulation steps per second.</summary>
    public static readonly int TicksPerSecond = 60;

    /// <summary>Seconds in one simulation step.</summary>
    public static readonly float Delta = 1f / 60f;

    /// <summary>Converts seconds to whole ticks.</summary>
    /// <param name="seconds">The duration in seconds.</param>
    /// <returns>The nearest number of ticks.</returns>
    public static int Ticks(float seconds)
        => (int)MathF.Round(seconds * TicksPerSecond);
}
