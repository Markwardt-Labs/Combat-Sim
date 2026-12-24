namespace Markwardt.CombatSim;

/// <summary>
/// Measures the real time between frames for the client. The engine caps its own frame time after a long frame, and a client that
/// counted with it would fall behind its host by what was cut and send every input too late until it had caught up.
/// </summary>
internal sealed class FrameClock
{
    private readonly double longest = 1;
    private ulong last;

    /// <summary>Takes the time since the last call.</summary>
    /// <returns>The seconds, never more than one, and none at the first call.</returns>
    public double Lap()
    {
        ulong now = Time.GetTicksUsec();
        double lap = last == 0 ? 0 : Math.Min((now - last) / 1e6, longest);
        last = now;
        return lap;
    }
}
