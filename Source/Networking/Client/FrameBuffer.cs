namespace Markwardt.CombatSim;

/// <summary>Keeps the frames received from the host, both as baselines for the next ones and to show the time between them.</summary>
internal sealed class FrameBuffer
{
    private readonly List<WorldFrame> frames = [];
    private readonly int capacity = 128;

    /// <summary>The newest frame, or an empty one.</summary>
    public WorldFrame Latest => frames.Count > 0 ? frames[^1] : WorldFrame.Empty;

    /// <summary>Adds a frame newer than all others.</summary>
    /// <param name="frame">The frame.</param>
    public void Add(WorldFrame frame)
    {
        frames.Add(frame);

        if (frames.Count > capacity)
        {
            frames.RemoveAt(0);
        }
    }

    /// <summary>Finds the frame of a tick.</summary>
    /// <param name="tick">The tick.</param>
    /// <returns>The frame, or null when it never arrived or is too old.</returns>
    public WorldFrame? Find(int tick)
        => frames.FindLast(frame => frame.Tick == tick);

    /// <summary>Finds the frames around a time.</summary>
    /// <param name="tick">The time in ticks.</param>
    /// <returns>The frame before, the frame after, and how far the time is between them.</returns>
    public (WorldFrame From, WorldFrame To, float Weight) Around(double tick)
    {
        int after = frames.FindIndex(frame => frame.Tick >= tick);

        if (after < 0)
        {
            return (Latest, Latest, 0);
        }

        if (after == 0)
        {
            return (frames[0], frames[0], 0);
        }

        WorldFrame from = frames[after - 1];
        WorldFrame to = frames[after];
        return (from, to, (float)((tick - from.Tick) / (to.Tick - from.Tick)));
    }
}
