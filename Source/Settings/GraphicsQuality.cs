namespace Markwardt.CombatSim;

/// <summary>How much the picture may cost to draw.</summary>
internal enum GraphicsQuality
{
    /// <summary>For weak graphics cards: no fog volumes, no ambient occlusion, short shadows.</summary>
    Low,

    /// <summary>Fog volumes, ambient occlusion and long shadows.</summary>
    Medium,

    /// <summary>Adds bounced light, reflections on wet ground and a soft far distance.</summary>
    High,

    /// <summary>Adds bounced light in screen space and the densest ground cover.</summary>
    Ultra
}
