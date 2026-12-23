namespace Markwardt.CombatSim;

/// <summary>A network in memory with a clock of its own that delays, loses, doubles and reorders datagrams.</summary>
internal sealed class SimulatedNetwork
{
    private readonly Random random = new(5);
    private readonly Dictionary<int, SimulatedTransport> transports = [];
    private readonly List<(double Time, IPEndPoint From, IPEndPoint To, byte[] Data)> travelling = [];
    private double time;
    private int lastPort = 1000;

    /// <summary>The shortest delay one way in seconds.</summary>
    public double Delay { get; set; }

    /// <summary>The most that is added to the delay at random.</summary>
    public double Jitter { get; set; }

    /// <summary>The share of datagrams lost.</summary>
    public double Loss { get; set; }

    /// <summary>The longest datagram sent so far.</summary>
    public int Longest { get; private set; }

    /// <summary>Opens a socket on the network.</summary>
    /// <returns>The socket.</returns>
    public ITransport Open()
    {
        SimulatedTransport transport = new(this, ++lastPort);
        transports.Add(transport.Port, transport);
        return transport;
    }

    /// <summary>Lets time pass and delivers what is due.</summary>
    /// <param name="delta">The seconds that pass.</param>
    public void Advance(double delta)
    {
        time += delta;

        foreach ((double Time, IPEndPoint From, IPEndPoint To, byte[] Data) item in travelling.Where(item => item.Time <= time).OrderBy(item => item.Time).ToArray())
        {
            travelling.Remove(item);
            transports.GetValueOrDefault(item.To.Port)?.Deliver(new Datagram(item.From, item.Data));
        }
    }

    private void Send(IPEndPoint from, IPEndPoint to, ReadOnlySpan<byte> data)
    {
        Longest = Math.Max(Longest, data.Length);

        for (int copy = random.NextDouble() < Loss / 4 ? 2 : 1; copy > 0; copy--)
        {
            if (random.NextDouble() >= Loss)
            {
                travelling.Add((time + Delay + (random.NextDouble() * Jitter), from, to, data.ToArray()));
            }
        }
    }

    private sealed class SimulatedTransport(SimulatedNetwork network, int port) : ITransport
    {
        private readonly Queue<Datagram> received = new();

        public int Port => port;

        public void Send(IPEndPoint to, ReadOnlySpan<byte> data)
            => network.Send(new IPEndPoint(IPAddress.Loopback, port), to, data);

        public bool TryReceive(out Datagram datagram)
            => received.TryDequeue(out datagram);

        public void Deliver(Datagram datagram)
            => received.Enqueue(datagram);

        public void Dispose()
            => network.transports.Remove(port);
    }
}
