namespace Markwardt.CombatSim;

/// <summary>The layers of what is drawn, by which a light chooses what it falls on.</summary>
internal static class RenderLayers
{
    /// <summary>Gets the layer of the fighters and what they carry, on top of the one everything is on.</summary>
    public static uint Fighters { get; } = 1 << 9;
}
