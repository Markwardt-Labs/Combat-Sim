namespace Markwardt.CombatSim;

/// <summary>Checks how the command line is read.</summary>
/// <param name="testScene">The scene the tests run in.</param>
internal sealed class LaunchOptionsTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Switches and values are told apart, and the last value counts.</summary>
    [Test]
    public void OptionsAreRead()
    {
        LaunchOptions options = new(["--server", "--port=5000", "--bots=3", "--name=A = B", "--port=6000"]);
        options.IsServer.ShouldBeTrue();
        options.IsHost.ShouldBeFalse();
        options.Port.ShouldBe(6000);
        options.Bots.ShouldBe(3);
        options.Name.ShouldBe("A = B");
        options.Join.ShouldBeNull();
    }

    /// <summary>A number that is none counts as not given.</summary>
    [Test]
    public void BadNumbersAreIgnored()
        => new LaunchOptions(["--port=many", "loose"]).Port.ShouldBeNull();
}
