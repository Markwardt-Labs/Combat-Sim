namespace Markwardt.CombatSim;

/// <summary>What the views of one game share. Whoever shows a game makes one and hands it to every view, which is how they all come to build their effects from the same meshes and materials.</summary>
internal sealed class ModelKit
{
    private EffectKit? effects;

    /// <summary>Gets what the effects are built from, and makes it at the first call.</summary>
    /// <param name="assets">Where shaders, models and the noise come from. Whoever may be the first to ask has to name it.</param>
    /// <returns>The kit, the same one for everything that was handed this object.</returns>
    /// <exception cref="InvalidOperationException">Nobody has named the assets yet.</exception>
    public EffectKit Effects(IAssetLibrary? assets = null)
        => effects ??= new EffectKit(assets ?? throw new InvalidOperationException("The effects were asked for before anybody named the assets."));
}
