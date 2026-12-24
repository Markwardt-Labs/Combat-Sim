namespace Markwardt.CombatSim;

/// <summary>
/// Paces the ticks a client simulates ahead of the host. Every input has to reach the host shortly before the host simulates its
/// tick, so the clock runs a little faster or slower depending on how early the host says inputs arrive.
/// </summary>
internal sealed class ClientClock
{
    private readonly double farOff = 20;
    private double position;
    private double lead;
    private double wobble;
    private double rate = 1;
    private int strays;
    private bool isMeasured;

    /// <summary>The tick to simulate up to.</summary>
    public int Tick => (int)position;

    /// <summary>How far the time has moved from <see cref="Tick"/> toward the next one.</summary>
    public float Fraction => (float)(position - Math.Floor(position));

    /// <summary>How early inputs should arrive, in ticks: more on an unsteady connection.</summary>
    public double WantedLead => Math.Clamp(2.5 + (wobble * 2.5), 3, 12);

    /// <summary>How many ticks of input the host has in hand by its own count, less one that may be under way, and never more than a packet can bring.</summary>
    public int Stock => Math.Clamp((int)Math.Floor(lead) - 1, 1, NetConfig.MaxInputs);

    /// <summary>Starts anew.</summary>
    /// <param name="tick">The tick to start at.</param>
    public void Reset(int tick)
    {
        position = tick;
        isMeasured = false;
        wobble = 0;
        rate = 1;
        strays = 0;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(double delta)
        => position += delta * SimTime.TicksPerSecond * rate;

    /// <summary>Takes in the host's report of how early the newest input arrived, and runs faster or slower to hold the wanted lead.</summary>
    /// <param name="reported">The number of ticks, counted when the host knew of the clock as it is now.</param>
    public void Steer(int reported)
    {
        if (!isMeasured)
        {
            isMeasured = true;
            lead = reported;
        }

        wobble += (Math.Abs(reported - lead) - wobble) * 0.05;
        lead += (reported - lead) * 0.15;

        // Too great a lead makes everything the player does count late, so it is given up faster than a small one is made up.
        rate = 1 - Math.Clamp((lead - WantedLead) * 0.02, -0.12, 0.25);
    }

    /// <summary>
    /// Sets the clock right at once when it is far from where the host's own time puts it, which no change of pace would mend soon
    /// enough: after a frame so long that time was cut from it, or when the host itself fell behind.
    /// </summary>
    /// <param name="due">The tick whose input would reach the host just as it is needed, by the newest snapshot: its tick and the way there and back.</param>
    /// <returns>Whether the clock was set, after which reports made before the host knew of it say nothing.</returns>
    public bool Anchor(double due)
    {
        strays = Math.Abs(position - due - WantedLead) > farOff ? strays + 1 : 0;

        // One snapshot may have waited to be read, so only several in a row are believed.
        if (strays < 3)
        {
            return false;
        }

        // What the reports said meanwhile was the clock being wrong, not the connection being unsteady.
        wobble = 0;
        position = due + WantedLead;
        lead = WantedLead;
        rate = 1;
        strays = 0;
        isMeasured = false;
        return true;
    }
}
