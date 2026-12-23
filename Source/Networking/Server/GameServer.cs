namespace Markwardt.CombatSim;

/// <summary>The authority of a hosted game: takes input from players, advances the world and sends everyone what changed.</summary>
internal sealed class GameServer
{
    private readonly ITransport transport;
    private readonly ServerOptions options;
    private readonly BotDirector bots;
    private readonly JoinGate gate = new();
    private readonly SnapshotCodec snapshots = new();
    private readonly InputCodec inputs = new();
    private readonly EventCodec events = new();
    private readonly Dictionary<IPEndPoint, ServerPeer> peers = [];
    private readonly SortedDictionary<int, WorldFrame> history = [];
    private readonly int historyLength = 90;
    private readonly int eventsPerSnapshot = 48;
    private uint rosterVersion = 1;
    private string rosterKey = "";
    private Roster roster = new();

    /// <summary>Opens a game.</summary>
    /// <param name="transport">The socket players reach it on.</param>
    /// <param name="content">The game content.</param>
    /// <param name="options">How it is hosted.</param>
    public GameServer(ITransport transport, IGameContent content, ServerOptions options)
    {
        this.transport = transport;
        this.options = options;
        World = new World(content, options.Seed);
        bots = new BotDirector(World, options.Bots);
    }

    /// <summary>The fight itself.</summary>
    public World World { get; }

    /// <summary>The connected players.</summary>
    public IReadOnlyCollection<ServerPeer> Peers => peers.Values;

    /// <summary>Handles what has arrived, advances the world by one tick and sends snapshots when they are due.</summary>
    public void Step()
    {
        while (transport.TryReceive(out Datagram datagram))
        {
            Receive(datagram);
        }

        DropSilent();
        bots.Step();

        foreach (ServerPeer peer in peers.Values)
        {
            peer.Fighter.Input = peer.TakeInput(World.Tick + 1);
        }

        World.Step();
        IReadOnlyList<GameEvent> happenings = World.TakeEvents();

        foreach (ServerPeer peer in peers.Values)
        {
            peer.AddEvents(happenings);
        }

        if (World.Tick % NetConfig.SnapshotInterval == 0)
        {
            SendSnapshots();
        }
    }

    /// <summary>Tells every player that the game is over.</summary>
    public void Close()
    {
        for (int repeat = 0; repeat < 3; repeat++)
        {
            foreach (ServerPeer peer in peers.Values)
            {
                Send(peer.Address, new ServerPacket { Session = peer.Session, Closed = new Closed() });
            }
        }

        peers.Clear();
    }

    private void Receive(Datagram datagram)
    {
        ClientPacket packet;

        try
        {
            packet = ClientPacket.Parser.ParseFrom(datagram.Data.Span);
        }
        catch (InvalidProtocolBufferException)
        {
            return;
        }

        ServerPeer? peer = peers.GetValueOrDefault(datagram.From);

        switch (packet.BodyCase)
        {
            case ClientPacket.BodyOneofCase.Join:
                Join(datagram.From, packet.Join, peer);
                break;

            case ClientPacket.BodyOneofCase.Input when peer is not null && packet.Session == peer.Session:
                TakeInput(peer, packet.Input);
                break;

            case ClientPacket.BodyOneofCase.Leave when peer is not null && packet.Session == peer.Session:
                Drop(peer);
                break;

            case ClientPacket.BodyOneofCase.Discover when packet.Discover.Padding.Length >= 48:
                Send(datagram.From, new ServerPacket
                {
                    Info = new ServerInfo { Version = NetConfig.Version, Name = NetConfig.Clean(options.Name, 32), Players = (uint)World.Fighters.Count(fighter => !fighter.IsBot), Capacity = (uint)World.MaxFighters }
                });
                break;
        }
    }

    private void Join(IPEndPoint from, JoinRequest request, ServerPeer? peer)
    {
        ulong token = gate.Issue(from);

        if (request.Version != NetConfig.Version)
        {
            Send(from, new ServerPacket { Refused = new JoinRefused { Reason = RefusalReason.Version } });
        }
        else if (request.Token != token)
        {
            Send(from, new ServerPacket { Challenge = new Challenge { Token = token } });
        }
        else if (peer is null && peers.Count >= World.MaxFighters)
        {
            Send(from, new ServerPacket { Refused = new JoinRefused { Reason = RefusalReason.Full } });
        }
        else
        {
            // The answer may have been lost, so a player who asks again is told again.
            peer ??= Admit(from, request);
            Send(from, new ServerPacket { Session = peer.Session, Accepted = new JoinAccepted { Fighter = (uint)peer.Fighter.Id, Seed = options.Seed } });
        }
    }

    private ServerPeer Admit(IPEndPoint from, JoinRequest request)
    {
        string name = NetConfig.Clean(request.Name, NetConfig.MaxName);
        Fighter fighter = World.Add(name.Length == 0 ? "Stranger" : name, (request.Loadout ?? new LoadoutMessage()).ToLoadout());
        ServerPeer peer = new(from, gate.NewSession(), fighter) { HeardTick = World.Tick };
        peers.Add(from, peer);
        return peer;
    }

    private void TakeInput(ServerPeer peer, InputBatch batch)
    {
        peer.HeardTick = World.Tick;
        peer.RosterAck = batch.RosterAck;
        peer.AcknowledgeEvents((int)batch.EventAck);

        // Packets can overtake each other, so only a newer acknowledgement counts.
        if (batch.SnapshotAck >= peer.SnapshotAck && batch.SnapshotAck <= World.Tick)
        {
            peer.SnapshotAck = (int)batch.SnapshotAck;
            peer.Clock = batch.Clock;
            peer.ClockTick = World.Tick;
        }

        peer.Fighter.ViewDelay = (int)Math.Min(batch.ViewDelay, CombatResolver.MaxRewind);
        peer.Fighter.State.Ping = (int)Math.Min(batch.Ping, 999);

        if (batch.FirstTick < int.MaxValue - 1000)
        {
            peer.AddInputs((int)batch.FirstTick, inputs.Decode(batch), World.Tick);
        }

        foreach (ClientCommand command in batch.Commands.OrderBy(command => command.Id))
        {
            if (command.Id == peer.CommandAck + 1)
            {
                peer.CommandAck = command.Id;
                Obey(peer, command);
            }
        }
    }

    private void Obey(ServerPeer peer, ClientCommand command)
    {
        switch (command.BodyCase)
        {
            case ClientCommand.BodyOneofCase.Loadout:
                peer.Fighter.Loadout = command.Loadout.ToLoadout();
                break;

            case ClientCommand.BodyOneofCase.Chat when World.Tick >= peer.ChatTick:
                string line = NetConfig.Clean(command.Chat, NetConfig.MaxChat);
                peer.ChatTick = World.Tick + 30;

                if (line.Length > 0)
                {
                    World.Emit(GameEventKind.Chat, peer.Fighter, null, text: line);
                }

                break;
        }
    }

    private void DropSilent()
    {
        foreach (ServerPeer peer in peers.Values.Where(peer => World.Tick - peer.HeardTick > SimTime.Ticks(NetConfig.TimeoutSeconds)).ToArray())
        {
            Drop(peer);
        }
    }

    private void Drop(ServerPeer peer)
    {
        peers.Remove(peer.Address);
        World.Remove(peer.Fighter.Id);
    }

    private void SendSnapshots()
    {
        WorldFrame frame = World.Capture();
        history[frame.Tick] = frame;

        while (history.Count > historyLength)
        {
            history.Remove(history.Keys.First());
        }

        UpdateRoster();

        foreach (ServerPeer peer in peers.Values)
        {
            Send(peer.Address, new ServerPacket { Session = peer.Session, Snapshot = BuildSnapshot(peer, frame) }, peer.Fragments);
        }
    }

    private Snapshot BuildSnapshot(ServerPeer peer, WorldFrame frame)
    {
        WorldFrame baseline = history.GetValueOrDefault(peer.SnapshotAck) ?? WorldFrame.Empty;
        Snapshot snapshot = new()
        {
            Tick = (uint)frame.Tick,
            BaselineAge = (uint)(baseline.Tick == 0 ? 0 : frame.Tick - baseline.Tick),
            InputLead = Math.Max(peer.NewestInput - frame.Tick, -SimTime.TicksPerSecond),
            CommandAck = peer.CommandAck,
            ClockEcho = peer.Clock,
            ClockAge = (uint)((World.Tick - peer.ClockTick) * 1000 / SimTime.TicksPerSecond),
            Roster = peer.RosterAck == rosterVersion ? null : roster
        };
        snapshots.Encode(snapshot, frame, baseline, peer.Fighter.Id);
        snapshot.Events.AddRange(peer.Events.Take(eventsPerSnapshot).Select(happening => events.Encode(happening, frame.Tick)));
        return snapshot;
    }

    private void UpdateRoster()
    {
        string key = string.Join('\n', World.Fighters.Select(fighter => $"{fighter.Id} {fighter.Name}"));

        if (key == rosterKey)
        {
            return;
        }

        rosterKey = key;
        rosterVersion++;
        roster = new Roster { Version = rosterVersion };
        roster.Entries.AddRange(World.Fighters.Select(fighter => new RosterEntry { Id = (uint)fighter.Id, Name = fighter.Name, Bot = fighter.IsBot }));
    }

    private void Send(IPEndPoint to, ServerPacket packet, FragmentAssembler? fragments = null)
    {
        byte[] data = packet.ToByteArray();

        if (fragments is null || data.Length <= NetConfig.MaxDatagram)
        {
            transport.Send(to, data);
            return;
        }

        foreach (Fragment fragment in fragments.Split(data))
        {
            transport.Send(to, new ServerPacket { Session = packet.Session, Fragment = fragment }.ToByteArray());
        }
    }
}
