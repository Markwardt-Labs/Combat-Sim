namespace Markwardt.CombatSim;

/// <summary>The real sockets.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class UdpTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A hosted game is joined over UDP on this machine and answers someone looking for games.</summary>
    /// <returns>A task for the waiting.</returns>
    [Test]
    public async Task AGameIsJoinedOverUdp()
    {
        UdpTransport transport = new();
        using ServerRunner runner = new(new GameServer(transport, TestGame.Content, new ServerOptions { Bots = 2, Name = "Here" }), transport);
        IPEndPoint host = new(IPAddress.Loopback, runner.Port);
        using GameClient client = new(new UdpTransport(), host, TestGame.Content, new ScriptedInput(_ => default), "Ada", default);
        using UdpTransport asking = new();
        asking.Send(host, new ClientPacket { Discover = new Discover { Padding = ByteString.CopyFrom(new byte[64]) } }.ToByteArray());
        Stopwatch watch = Stopwatch.StartNew();
        double last = 0;

        while (watch.Elapsed.TotalSeconds < 5 && client.Frames.Latest.Tick < 200)
        {
            await Task.Delay(5);
            client.Update(watch.Elapsed.TotalSeconds - last);
            last = watch.Elapsed.TotalSeconds;
        }

        runner.Failure.ShouldBeNull();
        client.Status.ShouldBe(ClientStatus.Playing);
        client.Frames.Latest.Tick.ShouldBeGreaterThanOrEqualTo(200);
        client.Roster.Count.ShouldBe(3);
        asking.TryReceive(out Datagram answer).ShouldBeTrue();
        ServerPacket.Parser.ParseFrom(answer.Data.Span).Info.Name.ShouldBe("Here");
    }
}
