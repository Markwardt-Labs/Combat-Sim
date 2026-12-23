namespace Markwardt.CombatSim;

/// <summary>Measures a connection for display.</summary>
internal sealed class NetStats
{
    private double window;
    private int received;
    private int sent;
    private int snapshots;
    private int firstTick;
    private int lastTick;

    /// <summary>The smoothed round trip in milliseconds, without the time inputs wait at the host.</summary>
    public float Ping { get; private set; }

    /// <summary>Kilobytes received in the last second.</summary>
    public float DownRate { get; private set; }

    /// <summary>Kilobytes sent in the last second.</summary>
    public float UpRate { get; private set; }

    /// <summary>The share of snapshots lost in the last second.</summary>
    public float Loss { get; private set; }

    /// <summary>Counts received bytes.</summary>
    /// <param name="bytes">The number.</param>
    public void Receive(int bytes)
        => received += bytes;

    /// <summary>Counts sent bytes.</summary>
    /// <param name="bytes">The number.</param>
    public void Send(int bytes)
        => sent += bytes;

    /// <summary>Counts a snapshot.</summary>
    /// <param name="tick">Its tick.</param>
    public void Snapshot(int tick)
    {
        snapshots++;
        lastTick = tick;
    }

    /// <summary>Takes in a measured round trip.</summary>
    /// <param name="milliseconds">The time.</param>
    public void RoundTrip(float milliseconds)
        => Ping = Ping == 0 ? milliseconds : Mathf.Lerp(Ping, milliseconds, 0.1f);

    /// <summary>Lets time pass.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(double delta)
    {
        window += delta;

        if (window < 1)
        {
            return;
        }

        int expected = (lastTick - firstTick) / NetConfig.SnapshotInterval;
        DownRate = (float)(received / window / 1024);
        UpRate = (float)(sent / window / 1024);
        Loss = firstTick > 0 && expected > 0 ? Math.Clamp(1 - ((float)snapshots / expected), 0, 1) : 0;
        firstTick = lastTick;
        window = 0;
        received = sent = snapshots = 0;
    }
}
