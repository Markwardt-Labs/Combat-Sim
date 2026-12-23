namespace Markwardt.CombatSim;

/// <summary>
/// Paces the ticks a client simulates ahead of the host. Every input has to reach the host shortly before the host simulates its
/// tick, so the clock runs a little faster or slower depending on how early the host says inputs arrive.
/// </summary>
internal sealed class ClientClock
{
    private readonly double jumpError = 20;
    private double position;
    private double lead;
    private double wobble;
    private double rate = 1;
    private double settling;
    private bool isMeasured;

    /// <summary>The tick to simulate up to.</summary>
    public int Tick => (int)position;

    /// <summary>How far the time has moved from <see cref="Tick"/> toward the next one.</summary>
    public float Fraction => (float)(position - Math.Floor(position));

    /// <summary>How early inputs should arrive, in ticks: more on an unsteady connection.</summary>
    public double WantedLead => Math.Clamp(2.5 + (wobble * 2.5), 3, 12);

    /// <summary>Starts anew.</summary>
    /// <param name="tick">The tick to start at.</param>
    public void Reset(int tick)
    {
        position = tick;
        isMeasured = false;
        wobble = 0;
        rate = 1;
        settling = 0.5;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(double delta)
    {
        position += delta * SimTime.TicksPerSecond * rate;
        settling = Math.Max(0, settling - delta);
    }

    /// <summary>Takes in the host's report of how early the newest input arrived.</summary>
    /// <param name="reported">The number of ticks.</param>
    public void Steer(int reported)
    {
        if (!isMeasured)
        {
            isMeasured = true;
            lead = reported;
        }

        wobble += (Math.Abs(reported - lead) - wobble) * 0.05;
        lead += (reported - lead) * 0.15;
        double error = lead - WantedLead;

        // What the host reports now was caused a round trip ago, so after a jump it has to be ignored for a while.
        if (error < -jumpError && settling <= 0)
        {
            position -= error;
            lead = WantedLead;
            settling = 1;
        }
        else
        {
            rate = settling > 0 ? 1 : 1 - Math.Clamp(error * 0.02, -0.12, 0.12);
        }
    }
}
