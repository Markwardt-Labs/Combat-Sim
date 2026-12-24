namespace Markwardt.CombatSim;

/// <summary>Runs a server at a steady pace on a thread of its own, so that a slow frame of the host's picture never slows the game for others.</summary>
internal sealed class ServerRunner : IDisposable
{
    /// <summary>Starts a server.</summary>
    /// <param name="server">The server, which nothing else may touch from now on.</param>
    /// <param name="transport">The socket it uses, which is closed along with it.</param>
    public ServerRunner(GameServer server, ITransport transport)
    {
        this.server = server;
        this.transport = transport;
        thread = new System.Threading.Thread(Run) { Name = "Game server", IsBackground = true, Priority = ThreadPriority.AboveNormal };
        thread.Start();
    }

    private readonly GameServer server;
    private readonly ITransport transport;
    private readonly System.Threading.Thread thread;
    private volatile bool stopping;

    /// <summary>The port players reach the game on.</summary>
    public int Port => transport.Port;

    /// <summary>What ended the server, if it failed.</summary>
    public Exception? Failure { get; private set; }

    /// <summary>Stops the server after telling the players.</summary>
    public void Dispose()
    {
        stopping = true;
        thread.Join();
        transport.Dispose();
    }

    private void Run()
    {
        try
        {
            Stopwatch watch = Stopwatch.StartNew();
            long steps = 0;

            while (!stopping)
            {
                long due = (long)(watch.Elapsed.TotalSeconds * SimTime.TicksPerSecond);

                // After a long pause, such as a suspended machine, the lost time is skipped instead of played back in a rush.
                steps = Math.Max(steps, due - 30);

                if (steps < due)
                {
                    server.Step();
                    steps++;
                }
                else
                {
                    System.Threading.Thread.Sleep(1);
                }
            }

            server.Close();
        }
        catch (Exception exception)
        {
            Failure = exception;
        }
    }
}
