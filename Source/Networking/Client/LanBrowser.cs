namespace Markwardt.CombatSim;

/// <summary>Finds games on the local network by asking everyone on it.</summary>
/// <param name="transport">The socket, which is closed along with the browser.</param>
/// <param name="port">The port hosts are asked on.</param>
internal sealed class LanBrowser(ITransport transport, int port) : IDisposable
{
    private readonly Dictionary<IPEndPoint, (FoundGame Game, double Time)> games = [];
    private double time;
    private double askTime = double.NegativeInfinity;

    /// <summary>The games that answered lately.</summary>
    public IReadOnlyList<FoundGame> Games => [.. games.Values.Select(entry => entry.Game).OrderBy(game => game.Name).ThenBy(game => game.Address.ToString())];

    /// <summary>Lets time pass: asks again now and then and takes in answers.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Update(double delta)
    {
        time += delta;

        if (time - askTime >= 1)
        {
            askTime = time;
            byte[] question = new ClientPacket { Discover = new Discover { Padding = ByteString.CopyFrom(new byte[64]) } }.ToByteArray();
            transport.Send(new IPEndPoint(IPAddress.Broadcast, port), question);
        }

        while (transport.TryReceive(out Datagram datagram))
        {
            TakeAnswer(datagram);
        }

        foreach (IPEndPoint silent in games.Where(entry => time - entry.Value.Time > 3.5).Select(entry => entry.Key).ToArray())
        {
            games.Remove(silent);
        }
    }

    /// <summary>Closes the socket.</summary>
    public void Dispose()
        => transport.Dispose();

    private void TakeAnswer(Datagram datagram)
    {
        try
        {
            if (ServerPacket.Parser.ParseFrom(datagram.Data.Span).Info is { } info)
            {
                games[datagram.From] = (new FoundGame(datagram.From, NetConfig.Clean(info.Name, 32), (int)info.Players, (int)info.Capacity, info.Version == NetConfig.Version), time);
            }
        }
        catch (InvalidProtocolBufferException)
        {
            // Something else lives on that port.
        }
    }
}
