namespace Markwardt.CombatSim;

/// <summary>Builds placeholder models out of simple shapes.</summary>
internal sealed class ModelKit
{
    private readonly Dictionary<(Color Color, float Glow, float Metal), StandardMaterial3D> materials = [];

    /// <summary>Gets a plain material, shared by everything that looks the same.</summary>
    /// <param name="color">The color, translucent when its alpha is below one.</param>
    /// <param name="glow">How strongly it shines.</param>
    /// <param name="metal">How metallic it is.</param>
    /// <returns>The material.</returns>
    public StandardMaterial3D Material(Color color, float glow = 0, float metal = 0)
    {
        if (!materials.TryGetValue((color, glow, metal), out StandardMaterial3D? material))
        {
            material = new StandardMaterial3D
            {
                AlbedoColor = color,
                Metallic = metal,
                Roughness = metal > 0 ? 0.35f : 0.85f,
                EmissionEnabled = glow > 0,
                Emission = color,
                EmissionEnergyMultiplier = glow,
                Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                CullMode = color.A < 1 ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back
            };
            materials.Add((color, glow, metal), material);
        }

        return material;
    }

    /// <summary>Adds a box.</summary>
    /// <param name="parent">The node to add it to.</param>
    /// <param name="size">Its size.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="material">Its material.</param>
    /// <param name="turn">Its turn in degrees.</param>
    /// <returns>The new node.</returns>
    public MeshInstance3D Box(Node3D parent, Vector3 size, Vector3 place, Material material, Vector3 turn = default)
        => Add(parent, new BoxMesh { Size = size }, place, material, turn);

    /// <summary>Adds an upright cylinder or cone.</summary>
    /// <param name="parent">The node to add it to.</param>
    /// <param name="bottom">Its lower radius.</param>
    /// <param name="top">Its upper radius.</param>
    /// <param name="height">Its height.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="material">Its material.</param>
    /// <param name="turn">Its turn in degrees.</param>
    /// <param name="sides">How many sides it has.</param>
    /// <returns>The new node.</returns>
    public MeshInstance3D Cylinder(Node3D parent, float bottom, float top, float height, Vector3 place, Material material, Vector3 turn = default, int sides = 14)
        => Add(parent, new CylinderMesh { BottomRadius = bottom, TopRadius = top, Height = height, RadialSegments = sides, Rings = 1 }, place, material, turn);

    /// <summary>Adds an upright capsule.</summary>
    /// <param name="parent">The node to add it to.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="height">Its whole height.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="material">Its material.</param>
    /// <returns>The new node.</returns>
    public MeshInstance3D Capsule(Node3D parent, float radius, float height, Vector3 place, Material material)
        => Add(parent, new CapsuleMesh { Radius = radius, Height = height, RadialSegments = 14, Rings = 4 }, place, material, Vector3.Zero);

    /// <summary>Adds a ball.</summary>
    /// <param name="parent">The node to add it to.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="material">Its material.</param>
    /// <param name="stretch">A factor on each side.</param>
    /// <returns>The new node.</returns>
    public MeshInstance3D Ball(Node3D parent, float radius, Vector3 place, Material material, Vector3? stretch = null)
    {
        MeshInstance3D ball = Add(parent, new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 16, Rings = 8 }, place, material, Vector3.Zero);
        ball.Scale = stretch ?? Vector3.One;
        return ball;
    }

    /// <summary>Adds a ring lying flat.</summary>
    /// <param name="parent">The node to add it to.</param>
    /// <param name="inner">Its inner radius.</param>
    /// <param name="outer">Its outer radius.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="material">Its material.</param>
    /// <param name="turn">Its turn in degrees.</param>
    /// <returns>The new node.</returns>
    public MeshInstance3D Ring(Node3D parent, float inner, float outer, Vector3 place, Material material, Vector3 turn = default)
        => Add(parent, new TorusMesh { InnerRadius = inner, OuterRadius = outer, Rings = 40, RingSegments = 8 }, place, material, turn);

    private MeshInstance3D Add(Node3D parent, Mesh mesh, Vector3 place, Material material, Vector3 turn)
    {
        MeshInstance3D instance = new() { Mesh = mesh, MaterialOverride = material, Position = place, RotationDegrees = turn };
        parent.AddChild(instance);
        return instance;
    }
}
