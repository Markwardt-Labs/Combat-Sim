namespace Markwardt.CombatSim;

/// <summary>Estimates the host's current tick and how far behind it others have to be shown for their movement to be known.</summary>
internal sealed class ServerTimeline
{
    private double offset;
    private double jitter = 0.5;
    private double shown;
    private bool isStarted;

    /// <summary>The time at which others are shown, in ticks.</summary>
    public double RenderTick => shown;

    /// <summary>How far others are shown behind the newest news, in ticks.</summary>
    public double Delay => Math.Clamp(NetConfig.SnapshotInterval + 1.5 + (jitter * 3), 4, 14);

    /// <summary>Takes in the arrival of a snapshot.</summary>
    /// <param name="tick">The snapshot's tick.</param>
    /// <param name="time">The local time in seconds.</param>
    public void Arrive(int tick, double time)
    {
        double measured = tick - (time * SimTime.TicksPerSecond);

        if (!isStarted || Math.Abs(measured - offset) > 45)
        {
            offset = measured;
            shown = tick - Delay;
            isStarted = true;
        }

        jitter += (Math.Abs(measured - offset) - jitter) * 0.05;
        offset += (measured - offset) * 0.08;
    }

    /// <summary>Moves the shown time forward, never backward.</summary>
    /// <param name="time">The local time in seconds.</param>
    public void Advance(double time)
        => shown = Math.Max(shown, (time * SimTime.TicksPerSecond) + offset - Delay);
}
