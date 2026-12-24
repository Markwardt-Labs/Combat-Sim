namespace Markwardt.CombatSim;

/// <summary>A host and its players on a simulated network, all advanced together.</summary>
internal sealed class TestGame
{
    private static readonly GameContent shared = new();

    /// <summary>The game content.</summary>
    public static IGameContent Content => shared;

    /// <summary>Opens a game.</summary>
    /// <param name="bots">How many bots fill it.</param>
    public TestGame(int bots = 0)
    {
        transport = Network.Open();
        Server = new GameServer(transport, shared, new ServerOptions { Bots = bots });
    }

    private readonly List<GameClient> clients = [];
    private readonly ITransport transport;

    /// <summary>The network.</summary>
    public SimulatedNetwork Network { get; } = new();

    /// <summary>The host.</summary>
    public GameServer Server { get; }

    /// <summary>Lets a player ask to join.</summary>
    /// <param name="name">The player's name.</param>
    /// <param name="script">The player's input by tick.</param>
    /// <returns>The player's client.</returns>
    public GameClient Join(string name, Func<int, FighterInput>? script = null)
    {
        GameClient client = new(Network.Open(), new IPEndPoint(IPAddress.Loopback, transport.Port), Content, new ScriptedInput(script ?? (_ => default)), name, new Loadout(ClassKind.Samurai, WeaponKind.Katana, WeaponKind.Longbow));
        clients.Add(client);
        return client;
    }

    /// <summary>Lets time pass while one player's game hangs, which then gets all of it in a single frame.</summary>
    /// <param name="stalled">The client that hangs.</param>
    /// <param name="ticks">The number of ticks.</param>
    public void Stall(GameClient stalled, int ticks)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            Network.Advance(SimTime.Delta);
            Server.Step();

            foreach (GameClient client in clients.Where(client => client != stalled))
            {
                client.Update(SimTime.Delta);
            }
        }

        stalled.Update(ticks * SimTime.Delta);
    }

    /// <summary>Lets time pass that one player's game never hears of, as when the engine cuts a very long frame short.</summary>
    /// <param name="skipped">The client that misses it.</param>
    /// <param name="ticks">The number of ticks.</param>
    public void Skip(GameClient skipped, int ticks)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            Network.Advance(SimTime.Delta);
            Server.Step();

            foreach (GameClient client in clients.Where(client => client != skipped))
            {
                client.Update(SimTime.Delta);
            }
        }
    }

    /// <summary>Lets time pass for the players while the host hangs.</summary>
    /// <param name="ticks">The number of ticks.</param>
    public void Hang(int ticks)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            Network.Advance(SimTime.Delta);

            foreach (GameClient client in clients)
            {
                client.Update(SimTime.Delta);
            }
        }
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="ticks">The number of ticks.</param>
    public void Run(int ticks)
    {
        for (int tick = 0; tick < ticks; tick++)
        {
            Network.Advance(SimTime.Delta);
            Server.Step();

            foreach (GameClient client in clients)
            {
                client.Update(SimTime.Delta);
            }
        }
    }
}
