namespace Markwardt.CombatSim;

/// <summary>Splits packets that are too long for one datagram and puts them together again. A packet that loses a part is lost.</summary>
internal sealed class FragmentAssembler
{
    private readonly int partSize = NetConfig.MaxDatagram - 40;
    private readonly int maxParts = 64;
    private uint sendGroup;
    private uint receiveGroup;
    private ByteString?[] parts = [];

    /// <summary>Splits a serialized packet.</summary>
    /// <param name="data">The bytes of the packet.</param>
    /// <returns>The parts to send, each in a packet of its own.</returns>
    public IReadOnlyList<Fragment> Split(ReadOnlyMemory<byte> data)
    {
        sendGroup++;
        int count = (data.Length + partSize - 1) / partSize;
        return
        [
            .. Enumerable.Range(0, count).Select(index => new Fragment
            {
                Group = sendGroup,
                Index = (uint)index,
                Count = (uint)count,
                Data = ByteString.CopyFrom(data.Slice(index * partSize, Math.Min(partSize, data.Length - (index * partSize))).Span)
            })
        ];
    }

    /// <summary>Takes in a part.</summary>
    /// <param name="fragment">The part.</param>
    /// <returns>The bytes of the packet once its last part has arrived, else null.</returns>
    public byte[]? Join(Fragment fragment)
    {
        if (fragment.Count == 0 || fragment.Count > maxParts || fragment.Index >= fragment.Count || fragment.Group < receiveGroup)
        {
            return null;
        }

        if (fragment.Group > receiveGroup || parts.Length != fragment.Count)
        {
            receiveGroup = fragment.Group;
            parts = new ByteString?[fragment.Count];
        }

        parts[fragment.Index] = fragment.Data;

        if (parts.Any(part => part is null))
        {
            return null;
        }

        byte[] whole = [.. parts.SelectMany(part => part!)];
        parts = [];
        receiveGroup++;
        return whole;
    }
}
