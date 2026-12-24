namespace Markwardt.CombatSim;

/// <summary>How one named material looks, as written in <c>Assets/Materials/*.json</c>.</summary>
internal sealed record MaterialDefinition
{
    /// <summary>The shader family: <c>surface</c>, <c>foliage</c>, <c>skin</c>, <c>hair</c> or <c>eye</c>.</summary>
    public string Kind { get; init; } = "surface";

    /// <summary>The picture foliage, a skin, hair or an eye is shown with, as a path under <c>Assets</c>. Those kinds have no texture set.</summary>
    public string? Color { get; init; }

    /// <summary>The normal map of foliage, as a path under <c>Assets</c>, or nothing for flat leaves.</summary>
    public string? Normal { get; init; }

    /// <summary>The texture set under <c>Assets/Textures</c>, or nothing for a plain color.</summary>
    public string? Set { get; init; }

    /// <summary>How many meters one repeat of the texture set covers.</summary>
    public float Size { get; init; } = 1;

    /// <summary>A color as <c>rrggbb</c> that multiplies the texture, or the plain color without one.</summary>
    public string? Tint { get; init; }

    /// <summary>The roughness of a material without a texture set.</summary>
    public float Rough { get; init; } = 0.7f;

    /// <summary>A factor on the roughness of the texture set.</summary>
    public float RoughScale { get; init; } = 1;

    /// <summary>How metallic the material is, or nothing to take it from the texture set.</summary>
    public float? Metal { get; init; }

    /// <summary>A paint color as <c>rrggbb</c> that covers the texture set, chipped where it is worn.</summary>
    public string? Paint { get; init; }

    /// <summary>How readily moss grows on it, from 0 to 1.</summary>
    public float Moss { get; init; }

    /// <summary>Gets how far the moss climbs what stands upright, in patches on the side the weather comes from, from 0 to 1. Only where <see cref="Moss"/> grows at all.</summary>
    public float Climb { get; init; }

    /// <summary>How much rain darkens and polishes it, from 0 to 1.</summary>
    public float Wet { get; init; } = 1;

    /// <summary>The color as <c>rrggbb</c> of the light it gives off.</summary>
    public string? Glow { get; init; }

    /// <summary>The strength of the light it gives off.</summary>
    public float Energy { get; init; } = 2;

    /// <summary>Whether both sides of its faces are drawn.</summary>
    public bool Sided { get; init; }

    /// <summary>How much it sways in the wind below the origin of its model.</summary>
    public float Sway { get; init; }

    /// <summary>How far it leans with the wind for every meter above the origin of its model, as a plant does.</summary>
    public float Lean { get; init; }

    /// <summary>How far the leaves of foliage tremble in the wind, in meters.</summary>
    public float Flutter { get; init; }

    /// <summary>How much light passes through foliage, from 0 to 1.</summary>
    public float Through { get; init; } = 0.3f;

    /// <summary>The distance from the camera in meters at which foliage on the ground has shrunk away, or 0 to always show it.</summary>
    public float Reach { get; init; }

    /// <summary>The strength of the relief of its normal map.</summary>
    public float Relief { get; init; } = 1;
}
