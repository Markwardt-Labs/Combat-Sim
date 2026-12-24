namespace Markwardt.CombatSim;

/// <summary>Values both ends of a connection must agree on.</summary>
internal static class NetConfig
{
    /// <summary>The protocol version. Raise it with every change to the messages, the state layout, the content or the rules of movement.</summary>
    public static readonly uint Version = 2;

    /// <summary>The port offered by default.</summary>
    public static readonly int DefaultPort = 27960;

    /// <summary>Ticks between snapshots.</summary>
    public static readonly int SnapshotInterval = 2;

    /// <summary>Ticks between input packets. Every tick goes out at once: an input held back would be missing if the next frame hangs.</summary>
    public static readonly int InputInterval = 1;

    /// <summary>The most inputs in one packet.</summary>
    public static readonly int MaxInputs = 16;

    /// <summary>The longest datagram sent, which fits any common path without being split by the network.</summary>
    public static readonly int MaxDatagram = 1200;

    /// <summary>Seconds of silence after which the other end counts as gone.</summary>
    public static readonly int TimeoutSeconds = 12;

    /// <summary>The longest player name.</summary>
    public static readonly int MaxName = 18;

    /// <summary>The longest line of chat.</summary>
    public static readonly int MaxChat = 160;

    /// <summary>Makes a name or line fit to show: trimmed, without control characters and not too long.</summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The longest result.</param>
    /// <returns>The clean text.</returns>
    public static string Clean(string text, int length)
    {
        string clean = string.Concat(text.Where(letter => !char.IsControl(letter))).Trim();
        return clean.Length > length ? clean[..length].TrimEnd() : clean;
    }
}
