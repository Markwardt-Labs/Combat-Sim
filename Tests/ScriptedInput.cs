namespace Markwardt.CombatSim;

/// <summary>Input decided by a test.</summary>
/// <param name="script">Gives the input of each call by its number.</param>
internal sealed class ScriptedInput(Func<int, FighterInput> script) : IInputSource
{
    private int calls;

    /// <inheritdoc />
    public FighterInput Sample()
        => script(calls++);
}
