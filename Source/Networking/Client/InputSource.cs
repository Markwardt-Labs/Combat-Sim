namespace Markwardt.CombatSim;

/// <summary>Where a client gets the player's input from.</summary>
internal interface IInputSource
{
    /// <summary>Takes the input for one tick.</summary>
    /// <returns>The input, including buttons pressed and already let go since the last call.</returns>
    FighterInput Sample();
}
