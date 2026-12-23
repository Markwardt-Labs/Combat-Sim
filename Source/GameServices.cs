namespace Markwardt.CombatSim;

/// <summary>
/// Composition root autoload. In Debug builds, launching with <c>--run-tests</c> runs the GoDotTest suite instead of building the
/// service container.
/// </summary>
internal sealed partial class GameServices : ServiceManager
{
#if DEBUG
    private static bool testsStarted;

    /// <inheritdoc />
    protected override bool IsTestLaunch()
        => TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests;

    /// <inheritdoc />
    protected override void OnTestLaunch()
    {
        if (!testsStarted)
        {
            testsStarted = true;
            _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, TestEnvironment.From(OS.GetCmdlineArgs()));
        }
    }
#endif
}
