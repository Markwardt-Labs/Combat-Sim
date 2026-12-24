namespace Markwardt.CombatSim;

/// <summary>Hosts and players on a network that behaves badly.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class SessionTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Two players join, see each other and share a map.</summary>
    [Test]
    public void PlayersJoinAndSeeEachOther()
    {
        TestGame game = new();
        GameClient first = game.Join("Ada");
        GameClient second = game.Join("Bo");
        game.Run(120);
        first.Status.ShouldBe(ClientStatus.Playing);
        second.Status.ShouldBe(ClientStatus.Playing);
        first.FighterId.ShouldNotBe(second.FighterId);
        first.Roster.Values.Select(entry => entry.Name).ShouldBe(["Ada", "Bo"], ignoreOrder: true);
        FighterState seen = FighterState.Read(first.Frames.Latest.Entities[second.FighterId].Values);
        seen.Position.DistanceTo(second.Prediction!.State.Position).ShouldBeLessThan(0.1f);
    }

    /// <summary>A player alone predicts exactly what the host decides, whatever they do.</summary>
    [Test]
    public void PredictionMatchesTheHost()
    {
        TestGame game = new();
        game.Network.Delay = 0.05;
        GameClient client = game.Join("Ada", Wander);
        game.Run(180);
        int corrections = client.Prediction.ShouldNotBeNull().Corrections;
        game.Run(1200);
        client.Prediction.Corrections.ShouldBe(corrections);
        client.Prediction.Tick.ShouldBeGreaterThan(game.Server.World.Tick);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeLessThan(12);
    }

    /// <summary>A frame that takes far too long costs no correction and does not upset the clock: the ticks it left behind repeat the input the host played them with.</summary>
    [Test]
    public void ALongFrameIsRiddenOut()
    {
        TestGame game = new();
        game.Network.Delay = 0.02;
        GameClient client = game.Join("Ada", Wander);
        game.Run(180);
        int corrections = client.Prediction.ShouldNotBeNull().Corrections;

        foreach (int ticks in (int[])[3, 6, 14, 9, 30])
        {
            game.Stall(client, ticks);
            game.Run(120);
        }

        client.Prediction.Corrections.ShouldBe(corrections);
        client.Prediction.Tick.ShouldBeGreaterThan(game.Server.World.Tick);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeLessThan(12);
    }

    /// <summary>A clock that lost time, or that ran on while the host hung, is set right within a second instead of sending every input late or far too early.</summary>
    [Test]
    public void AClockFarOffIsSetRight()
    {
        TestGame game = new();
        game.Network.Delay = 0.02;
        GameClient client = game.Join("Ada", Wander);
        game.Run(180);
        int usual = client.Prediction.ShouldNotBeNull().Tick - game.Server.World.Tick;
        game.Skip(client, 50);
        game.Run(1);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeLessThan(1);
        game.Run(60);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeInRange(usual - 3, usual + 3);
        game.Hang(50);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeGreaterThan(usual + 30);
        game.Run(75);
        (client.Prediction.Tick - game.Server.World.Tick).ShouldBeInRange(usual - 3, usual + 3);
    }

    /// <summary>Someone who is run into all the while is seldom put right: the client reckons with where the other is by now, not with where the host last saw them.</summary>
    [Test]
    public void AShoveCostsLittle()
    {
        TestGame game = new();
        game.Network.Delay = 0.03;
        GameClient? chaser = null;
        GameClient prey = game.Join("Ada", tick => FighterInput.From(InputButtons.None, Heading.Forward(tick * 0.01f) * 0.6f, tick * 0.01f, 0));
        chaser = game.Join("Bo", _ => Chase(game.Server.World, chaser, prey));
        game.Run(120);
        game.Server.World.Find(prey.FighterId)!.State.Position = new Vector3(0, 0, 4);
        game.Server.World.Find(chaser.FighterId)!.State.Position = new Vector3(7, 0, 4);
        game.Run(120);
        int before = prey.Prediction.ShouldNotBeNull().Corrections;
        int chaserBefore = chaser.Prediction.ShouldNotBeNull().Corrections;
        int touching = 0;

        for (int tick = 0; tick < 1200; tick++)
        {
            game.Run(1);
            float distance = game.Server.World.Find(prey.FighterId)!.State.Position.DistanceTo(game.Server.World.Find(chaser.FighterId)!.State.Position);
            touching += distance < (Arena.BodyRadius * 2) + 0.05f ? 1 : 0;
        }

        touching.ShouldBeGreaterThan(900);
        (prey.Prediction.Corrections - before).ShouldBeLessThan(15);
        (chaser.Prediction.Corrections - chaserBefore).ShouldBeLessThan(15);
    }

    /// <summary>Loss, jitter and doubled packets are ridden out: both ends still agree, and every event arrives exactly once.</summary>
    [Test]
    public void ABadConnectionIsRiddenOut()
    {
        TestGame game = new(3);
        game.Network.Delay = 0.06;
        game.Network.Jitter = 0.03;
        game.Network.Loss = 0.1;
        GameClient client = game.Join("Ada", Wander);
        List<GameEvent> seen = [];

        for (int second = 0; second < 40; second++)
        {
            game.Run(60);
            seen.AddRange(client.TakeEvents());
        }

        client.Status.ShouldBe(ClientStatus.Playing);
        seen.Count.ShouldBeGreaterThan(20);
        seen.Select(happening => happening.Id).Distinct().Count().ShouldBe(seen.Count);
        int newest = seen.Max(happening => happening.Id);
        seen.Count.ShouldBeGreaterThan((int)((newest - seen.Min(happening => happening.Id)) * 0.9));
        client.Stats.Loss.ShouldBeInRange(0.01f, 0.3f);
        client.Frames.Latest.Tick.ShouldBeGreaterThan(game.Server.World.Tick - 20);
        game.Network.Longest.ShouldBeLessThanOrEqualTo(NetConfig.MaxDatagram);
    }

    /// <summary>A full fight stays small on the wire.</summary>
    [Test]
    public void AFullFightIsCheap()
    {
        TestGame game = new(15);
        GameClient client = game.Join("Ada", Wander);
        game.Run(600);
        client.Stats.DownRate.ShouldBeInRange(0.5f, 30);
        client.Stats.UpRate.ShouldBeInRange(0.2f, 5);
        GD.Print($"16 fighters: {client.Stats.DownRate:0.0} KiB/s down, {client.Stats.UpRate:0.0} KiB/s up, longest datagram {game.Network.Longest}");
    }

    /// <summary>Chat and a new loadout reach the host although packets are lost.</summary>
    [Test]
    public void CommandsArrive()
    {
        TestGame game = new();
        game.Network.Loss = 0.3;
        GameClient first = game.Join("Ada");
        GameClient second = game.Join("Bo");
        game.Run(200);
        first.ChangeLoadout(new Loadout(ClassKind.Barbarian, WeaponKind.Greataxe, WeaponKind.Fists));
        first.Chat("  hello\u0007 there ");
        List<GameEvent> heard = [];

        for (int round = 0; round < 10; round++)
        {
            game.Run(20);
            heard.AddRange(second.TakeEvents());
        }

        heard.Single(happening => happening.Kind == GameEventKind.Chat).Text.ShouldBe("hello there");
        game.Server.World.Find(first.FighterId)!.Loadout.Class.ShouldBe(ClassKind.Barbarian);
    }

    /// <summary>Leaving, vanishing and closing are all noticed.</summary>
    [Test]
    public void EndingsAreNoticed()
    {
        TestGame game = new();
        GameClient leaving = game.Join("Ada");
        GameClient staying = game.Join("Bo");
        GameClient vanishing = game.Join("Cy");
        game.Run(60);
        game.Server.Peers.Count.ShouldBe(3);
        leaving.Dispose();
        game.Run(10);
        game.Server.Peers.Count.ShouldBe(2);
        game.Network.Loss = 1;
        game.Run(SimTime.Ticks(NetConfig.TimeoutSeconds) + 40);
        game.Server.Peers.ShouldBeEmpty();
        staying.Status.ShouldBe(ClientStatus.Closed);
        vanishing.CloseReason.ShouldContain("lost");
    }

    /// <summary>A host that closes says so.</summary>
    [Test]
    public void ClosingTellsThePlayers()
    {
        TestGame game = new();
        GameClient client = game.Join("Ada");
        game.Run(60);
        game.Server.Close();
        game.Run(3);
        client.Status.ShouldBe(ClientStatus.Closed);
        client.CloseReason.ShouldContain("ended");
    }

    /// <summary>The seventeenth player is refused, and bots make room for people.</summary>
    [Test]
    public void AFullGameRefuses()
    {
        TestGame game = new(8);
        GameClient[] clients = [.. Enumerable.Range(0, 16).Select(index => game.Join($"P{index}"))];
        game.Run(60);
        clients.ShouldAllBe(client => client.Status == ClientStatus.Playing);
        game.Server.World.Fighters.Count(fighter => fighter.IsBot).ShouldBe(0);
        GameClient late = game.Join("Late");
        game.Run(30);
        late.CloseReason.ShouldContain("full");
    }

    /// <summary>Garbage and forged packets change nothing.</summary>
    [Test]
    public void GarbageIsIgnored()
    {
        TestGame game = new();
        GameClient client = game.Join("Ada");
        game.Run(60);
        ITransport attacker = game.Network.Open();
        Random random = new(3);
        IPEndPoint host = new(IPAddress.Loopback, 1001);

        for (int round = 0; round < 500; round++)
        {
            byte[] noise = new byte[random.Next(200)];
            random.NextBytes(noise);
            attacker.Send(host, noise);
        }

        attacker.Send(host, new ClientPacket { Session = 1, Leave = new Leave() }.ToByteArray());
        attacker.Send(host, new ClientPacket { Join = new JoinRequest { Version = NetConfig.Version, Token = 12345, Name = "Mallory" } }.ToByteArray());
        game.Run(60);
        client.Status.ShouldBe(ClientStatus.Playing);
        game.Server.Peers.Count.ShouldBe(1);
    }

    /// <summary>Someone with another version is told so.</summary>
    [Test]
    public void AnotherVersionIsRefused()
    {
        TestGame game = new();
        ITransport old = game.Network.Open();
        old.Send(new IPEndPoint(IPAddress.Loopback, 1001), new ClientPacket { Join = new JoinRequest { Version = 999 } }.ToByteArray());
        game.Run(3);
        old.TryReceive(out Datagram answer).ShouldBeTrue();
        ServerPacket.Parser.ParseFrom(answer.Data.Span).Refused.Reason.ShouldBe(RefusalReason.Version);
    }

    private FighterInput Chase(World world, GameClient? self, GameClient prey)
    {
        if (self is null || world.Find(self.FighterId) is not { } own || world.Find(prey.FighterId) is not { } other)
        {
            return default;
        }

        Vector3 offset = other.State.Position - own.State.Position;
        return FighterInput.From(InputButtons.None, Heading.Flat(offset).Normalized(), Heading.Of(offset), 0);
    }

    private FighterInput Wander(int tick)
    {
        InputButtons[] presses = [InputButtons.Light, InputButtons.Heavy, InputButtons.Dodge, InputButtons.Jump, InputButtons.Skill1, InputButtons.Swap, InputButtons.Special, InputButtons.Block, InputButtons.Skill3];
        InputButtons press = tick % 23 < 3 ? presses[tick / 23 % presses.Length] : InputButtons.None;
        InputButtons sprint = tick % 400 > 250 ? InputButtons.Sprint : InputButtons.None;
        float yaw = tick * 0.013f;
        return FighterInput.From(press | sprint, Heading.Forward(yaw + (0.4f * MathF.Sin(tick * 0.02f))), yaw, 0.1f * MathF.Sin(tick * 0.05f));
    }
}
