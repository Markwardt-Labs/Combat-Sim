namespace Markwardt.CombatSim;

/// <summary>Sends and receives datagrams that may get lost, doubled or overtaken.</summary>
internal interface ITransport : IDisposable
{
    /// <summary>The local port.</summary>
    int Port { get; }

    /// <summary>Sends a datagram without waiting.</summary>
    /// <param name="to">The receiver.</param>
    /// <param name="data">The bytes.</param>
    void Send(IPEndPoint to, ReadOnlySpan<byte> data);

    /// <summary>Takes the next received datagram, if there is one.</summary>
    /// <param name="datagram">The datagram.</param>
    /// <returns>Whether there was one.</returns>
    bool TryReceive(out Datagram datagram);
}

/// <summary>An IPv4 UDP socket that receives in the background.</summary>
[ExcludeFromCodeCoverage]
internal sealed class UdpTransport : ITransport
{
    private readonly Socket socket;
    private readonly ConcurrentQueue<Datagram> received = new();
    private readonly CancellationTokenSource stopping = new();
    private readonly int maxQueued = 4096;

    /// <summary>Opens a socket.</summary>
    /// <param name="port">The local port, or zero for any free one.</param>
    /// <exception cref="SocketException">The port is taken.</exception>
    public UdpTransport(int port = 0)
    {
        socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
        {
            EnableBroadcast = true,
            ReceiveBufferSize = 1 << 20,
            SendBufferSize = 1 << 20
        };

        try
        {
            socket.Bind(new IPEndPoint(IPAddress.Any, port));
        }
        catch
        {
            socket.Dispose();
            throw;
        }

        Port = ((IPEndPoint)socket.LocalEndPoint!).Port;
        _ = Task.Run(() => Receive(stopping.Token));
    }

    /// <inheritdoc />
    public int Port { get; }

    /// <inheritdoc />
    public void Send(IPEndPoint to, ReadOnlySpan<byte> data)
    {
        try
        {
            socket.SendTo(data, SocketFlags.None, to);
        }
        catch (SocketException)
        {
            // An unreachable receiver looks the same as a lost datagram, which the protocol handles.
        }
        catch (ObjectDisposedException)
        {
        }
    }

    /// <inheritdoc />
    public bool TryReceive(out Datagram datagram)
        => received.TryDequeue(out datagram);

    /// <inheritdoc />
    public void Dispose()
    {
        stopping.Cancel();
        socket.Dispose();
    }

    private async Task Receive(CancellationToken cancellation = default)
    {
        byte[] buffer = new byte[65536];
        IPEndPoint any = new(IPAddress.Any, 0);

        while (!cancellation.IsCancellationRequested)
        {
            try
            {
                SocketReceiveFromResult result = await socket.ReceiveFromAsync(buffer, SocketFlags.None, any, cancellation);

                if (received.Count < maxQueued)
                {
                    received.Enqueue(new Datagram((IPEndPoint)result.RemoteEndPoint, buffer.AsMemory(0, result.ReceivedBytes).ToArray()));
                }
            }
            catch (SocketException)
            {
                // Windows reports a receiver that went away on the next receive, which must not end the loop.
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
        }
    }
}
