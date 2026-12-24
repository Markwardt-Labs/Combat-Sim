namespace Markwardt.CombatSim;

/// <summary>What the view of every fighter is built from.</summary>
/// <param name="assets">The assets.</param>
/// <param name="clips">The animations.</param>
internal sealed class FighterArt(IAssetLibrary assets, IClipLibrary clips)
{
    /// <summary>The assets.</summary>
    public IAssetLibrary Assets => assets;

    /// <summary>The animations.</summary>
    public IClipLibrary Clips => clips;

    /// <summary>How strikes are played.</summary>
    public SwingBook Swings { get; } = new();

    /// <summary>How weapons are carried.</summary>
    public WeaponRack Weapons { get; } = new();
}
