namespace Markwardt.CombatSim;

/// <summary>A player's end of the game: joins a host, predicts the own fighter and keeps what is needed to show the others.</summary>
/// <param name="transport">The socket, which is closed along with the client.</param>
/// <param name="host">The host's address.</param>
/// <param name="content">The game content.</param>
/// <param name="input">The player's input.</param>
/// <param name="name">The player's name.</param>
/// <param name="loadout">What the player fights with.</param>
internal sealed class GameClient(ITransport transport, IPEndPoint host, IGameContent content, IInputSource input, string name, Loadout loadout) : IDisposable
{
    private readonly SnapshotCodec snapshots = new();
    private readonly InputCodec inputs = new();
    private readonly EventCodec events = new();
    private readonly FragmentAssembler fragments = new();
    private readonly ClientClock clock = new();
    private readonly Queue<GameEvent> pending = new();
    private readonly List<ClientCommand> commands = [];
    private readonly Dictionary<int, RosterName> roster = [];
    private readonly int maxStepsPerUpdate = 64;
    private readonly double stallSeconds = 0.1;
    private readonly float fastestDrift = 16;
    private double time;
    private double usualDelta;
    private double staleTime;
    private double heardTime;
    private double joinTime = double.NegativeInfinity;
    private double joinDelay;
    private ulong token;
    private uint session;
    private uint rosterVersion;
    private uint nextCommand;
    private int lastEvent;
    private int sentTick;
    private int arrivedTick;
    private bool isStalled;

    /// <summary>The stage of the connection.</summary>
    public ClientStatus Status { get; private set; } = ClientStatus.Connecting;

    /// <summary>Why the connection is over, in words for the player.</summary>
    public string CloseReason { get; private set; } = "";

    /// <summary>The player's fighter.</summary>
    public int FighterId { get; private set; }

    /// <summary>The map, once joined.</summary>
    public Arena? Arena { get; private set; }

    /// <summary>The own fighter ahead of the host, once the first snapshot is here.</summary>
    public ClientPrediction? Prediction { get; private set; }

    /// <summary>What the host sent.</summary>
    public FrameBuffer Frames { get; } = new();

    /// <summary>The time at which others are shown.</summary>
    public ServerTimeline Timeline { get; } = new();

    /// <summary>Measurements of the connection.</summary>
    public NetStats Stats { get; } = new();

    /// <summary>The names of all fighters by id.</summary>
    public IReadOnlyDictionary<int, RosterName> Roster => roster;

    /// <summary>The predicted time including the part of a tick, for showing the own fighter.</summary>
    public double PredictedTick => Prediction is null ? 0 : Prediction.Tick - 1 + clock.Fraction;

    /// <summary>Lets time pass: handles what has arrived, predicts due ticks and sends input.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Update(double delta)
    {
        if (Status == ClientStatus.Closed)
        {
            return;
        }

        time += delta;

        // While a frame takes far longer than usual the host runs out of input, and says so in reports that are about a wait that is over.
        isStalled = delta > Math.Max(stallSeconds, usualDelta * 4);

        if (isStalled)
        {
            staleTime = time;
        }

        usualDelta += (Math.Min(delta, 1) - usualDelta) * 0.1;

        while (Status != ClientStatus.Closed && transport.TryReceive(out Datagram datagram))
        {
            if (datagram.From.Equals(host))
            {
                Receive(datagram.Data);
            }
        }

        Stats.Advance(delta);

        if (Status == ClientStatus.Connecting)
        {
            Knock();
        }
        else if (Status == ClientStatus.Playing)
        {
            Play(delta);
        }
    }

    /// <summary>Takes the events that are due to be shown.</summary>
    /// <returns>The events in order. Those of the own fighter come at once, others when the shown time reaches them.</returns>
    public IReadOnlyList<GameEvent> TakeEvents()
    {
        List<GameEvent> due = [];
        int count = pending.Count;

        for (int index = 0; index < count; index++)
        {
            GameEvent happening = pending.Dequeue();

            if (happening.Source == FighterId || happening.Target == FighterId || happening.Tick <= Timeline.RenderTick)
            {
                due.Add(happening);
            }
            else
            {
                pending.Enqueue(happening);
            }
        }

        return due;
    }

    /// <summary>Says something to everyone.</summary>
    /// <param name="line">The words.</param>
    public void Chat(string line)
        => commands.Add(new ClientCommand { Id = ++nextCommand, Chat = NetConfig.Clean(line, NetConfig.MaxChat) });

    /// <summary>Changes what the fighter brings into its next life.</summary>
    /// <param name="next">The new loadout.</param>
    public void ChangeLoadout(Loadout next)
        => commands.Add(new ClientCommand { Id = ++nextCommand, Loadout = next.ToMessage() });

    /// <summary>Leaves the game and closes the socket.</summary>
    public void Dispose()
    {
        if (Status == ClientStatus.Playing)
        {
            for (int repeat = 0; repeat < 3; repeat++)
            {
                Send(new ClientPacket { Session = session, Leave = new Leave() });
            }
        }

        Close("Left the game.");
        transport.Dispose();
    }

    private void Knock()
    {
        if (time > NetConfig.TimeoutSeconds)
        {
            Close("The host did not answer.");
        }
        else if (time - joinTime >= 0.3)
        {
            joinTime = time;
            Send(new ClientPacket { Join = new JoinRequest { Version = NetConfig.Version, Token = token, Name = name, Loadout = loadout.ToMessage() } });
        }
    }

    private void Play(double delta)
    {
        if (time - heardTime > NetConfig.TimeoutSeconds)
        {
            Close("The connection to the host was lost.");
            return;
        }

        Timeline.Advance(time);

        if (Prediction is not { } prediction)
        {
            // The host only starts sending once it hears an acknowledgement or its own tick is due, so just keep it from giving up.
            SendInput(0, []);
            return;
        }

        clock.Advance(delta);
        prediction.Settle((float)delta);

        // A snapshot read without delay tells the host's time well enough to see a clock that is far off.
        if (arrivedTick > 0 && !isStalled && clock.Anchor(arrivedTick + (Stats.Ping / 1000 * SimTime.TicksPerSecond) + 1))
        {
            staleTime = time;
        }

        arrivedTick = 0;

        // The oldest ticks of a long frame reach the host after it has played them with the input it had. They repeat that input here as well: a new one would only be corrected, and a button pressed meanwhile would be spent on a tick that is over.
        int late = clock.Tick - prediction.Tick - clock.Stock;

        for (int steps = 0; prediction.Tick < clock.Tick && steps < maxStepsPerUpdate; steps++)
        {
            prediction.Step(steps < late ? prediction.Last : input.Sample());
        }

        if (prediction.Tick - sentTick >= NetConfig.InputInterval)
        {
            sentTick = prediction.Tick;
            (int firstTick, IReadOnlyList<FighterInput> recent) = prediction.Unconfirmed(NetConfig.MaxInputs);
            SendInput(firstTick, recent);
        }
    }

    private void SendInput(int firstTick, IReadOnlyList<FighterInput> recent)
    {
        InputBatch batch = new()
        {
            SnapshotAck = (uint)Frames.Latest.Tick,
            EventAck = (uint)lastEvent,
            RosterAck = rosterVersion,
            ViewDelay = (uint)Math.Clamp((Prediction?.Tick ?? 0) - Timeline.RenderTick, 0, 60),
            Clock = (uint)(time * 1000),
            Ping = (uint)Math.Clamp(MathF.Round(Stats.Ping), 0, 999)
        };
        inputs.Encode(batch, firstTick, recent);
        batch.Commands.AddRange(commands.Take(8));
        Send(new ClientPacket { Session = session, Input = batch });
    }

    private void Receive(ReadOnlyMemory<byte> data)
    {
        Stats.Receive(data.Length);

        try
        {
            Handle(ServerPacket.Parser.ParseFrom(data.Span));
        }
        catch (InvalidProtocolBufferException)
        {
            // Not from a host of this game.
        }
    }

    private void Handle(ServerPacket packet)
    {
        if (Status == ClientStatus.Connecting)
        {
            HandleAnswer(packet);
        }
        else if (Status == ClientStatus.Playing && packet.Session == session)
        {
            heardTime = time;

            switch (packet.BodyCase)
            {
                case ServerPacket.BodyOneofCase.Snapshot:
                    TakeSnapshot(packet.Snapshot);
                    break;

                case ServerPacket.BodyOneofCase.Fragment when fragments.Join(packet.Fragment) is { } whole:
                    ServerPacket joined = ServerPacket.Parser.ParseFrom(whole);

                    if (joined.BodyCase == ServerPacket.BodyOneofCase.Snapshot)
                    {
                        TakeSnapshot(joined.Snapshot);
                    }

                    break;

                case ServerPacket.BodyOneofCase.Closed:
                    Close("The host ended the game.");
                    break;
            }
        }
    }

    private void HandleAnswer(ServerPacket packet)
    {
        switch (packet.BodyCase)
        {
            case ServerPacket.BodyOneofCase.Challenge:
                token = packet.Challenge.Token;
                joinTime = double.NegativeInfinity;
                break;

            case ServerPacket.BodyOneofCase.Accepted:
                session = packet.Session;
                FighterId = (int)packet.Accepted.Fighter;
                Arena = new Arena(packet.Accepted.Seed);
                Status = ClientStatus.Playing;
                heardTime = time;
                joinDelay = time - joinTime;
                break;

            case ServerPacket.BodyOneofCase.Refused:
                Close(packet.Refused.Reason switch
                {
                    RefusalReason.Version => "The host runs a different version of the game.",
                    RefusalReason.Full => "The game is full.",
                    _ => "The host refused."
                });
                break;
        }
    }

    private void TakeSnapshot(Snapshot snapshot)
    {
        if (snapshot.Tick <= Frames.Latest.Tick)
        {
            return;
        }

        WorldFrame? baseline = snapshot.BaselineAge == 0 ? WorldFrame.Empty : Frames.Find((int)(snapshot.Tick - snapshot.BaselineAge));

        if (baseline is null || snapshots.Decode(snapshot, baseline) is not { } frame)
        {
            return;
        }

        Frames.Add(frame);
        arrivedTick = frame.Tick;
        Timeline.Arrive(frame.Tick, time);
        Stats.Snapshot(frame.Tick);
        commands.RemoveAll(command => command.Id <= snapshot.CommandAck);

        if (snapshot.ClockEcho > 0)
        {
            Stats.RoundTrip(MathF.Max(0, (float)(time * 1000) - snapshot.ClockEcho - snapshot.ClockAge));
        }

        TakeRoster(snapshot.Roster);

        foreach (EventMessage message in snapshot.Events)
        {
            if (message.Id > lastEvent)
            {
                lastEvent = (int)message.Id;
                pending.Enqueue(events.Decode(message, frame.Tick));
            }
        }

        if (frame.Entities.TryGetValue(FighterId, out EntityRecord? own) && own.Type == EntityType.Fighter)
        {
            Correct(frame, own, snapshot);
        }
    }

    private void TakeRoster(Roster? names)
    {
        if (names is null)
        {
            return;
        }

        rosterVersion = names.Version;
        roster.Clear();

        foreach (RosterEntry entry in names.Entries)
        {
            roster[(int)entry.Id] = new RosterName(entry.Name, entry.Bot);
        }
    }

    private void Correct(WorldFrame frame, EntityRecord own, Snapshot snapshot)
    {
        List<BodyInfo> bodies = [];
        WorldFrame before = Frames.Around(frame.Tick - 0.5).From;
        float seconds = (frame.Tick - before.Tick) * SimTime.Delta;

        foreach ((int id, EntityRecord record) in frame.Entities)
        {
            if (id != FighterId && record.Type == EntityType.Fighter && FighterState.Read(record.Values) is { IsAlive: true } other)
            {
                // How far it really came since the frame before says more than its velocity, which someone who pushes against a wall keeps.
                Vector3 drift = seconds > 0 && seconds < 0.2f && before.Entities.TryGetValue(id, out EntityRecord? earlier) && earlier.Type == EntityType.Fighter
                    ? Heading.Flat(other.Position - FighterState.Read(earlier.Values).Position) / seconds
                    : Vector3.Zero;
                bodies.Add(BodyInfo.Of(other, content) with { Drift = drift.Length() < fastestDrift ? drift : Vector3.Zero });
            }
        }

        if (Prediction is null)
        {
            Prediction = new ClientPrediction(new FighterMotor(content, Arena!));
            clock.Reset(frame.Tick + (int)(joinDelay * SimTime.TicksPerSecond) + 4);
            staleTime = time;
        }
        else if (snapshot.ClockEcho >= (uint)(staleTime * 1000))
        {
            clock.Steer(snapshot.InputLead);
        }

        Prediction.Reconcile(frame.Tick, own.Values, bodies);
    }

    private void Close(string reason)
    {
        if (Status != ClientStatus.Closed)
        {
            Status = ClientStatus.Closed;
            CloseReason = reason;
        }
    }

    private void Send(ClientPacket packet)
    {
        byte[] data = packet.ToByteArray();
        Stats.Send(data.Length);
        transport.Send(host, data);
    }
}
