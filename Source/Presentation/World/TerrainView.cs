namespace Markwardt.CombatSim;

/// <summary>The ground of an arena and the hills around it, covered by the terrain shader.</summary>
internal sealed partial class TerrainView : MeshInstance3D
{
    /// <summary>Shows the ground.</summary>
    /// <param name="surface">The surface of the ground as <see cref="TerrainShape.Build"/> made it.</param>
    /// <param name="cover">What covers the ground where, as <see cref="GroundPainter.Paint"/> painted it.</param>
    /// <param name="assets">Where the textures come from.</param>
    public TerrainView(Godot.Collections.Array surface, Image cover, IAssetLibrary assets)
    {
        ArrayMesh mesh = new();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, surface);
        Mesh = mesh;
        MaterialOverride = Cover(assets, cover);
        CastShadow = ShadowCastingSetting.On;
    }

    private ShaderMaterial Cover(IAssetLibrary assets, Image cover)
    {
        ShaderMaterial material = new() { Shader = assets.Shader("Terrain") };
        material.SetShaderParameter("control", ImageTexture.CreateFromImage(cover));
        material.SetShaderParameter("extent", GroundPainter.Extent);
        material.SetShaderParameter("noise_tex", assets.Noise);
        foreach ((string layer, string set) in ((string, string)[])[("floor", "ForestFloor"), ("litter", "LeafLitter"), ("dirt", "Dirt"), ("mud", "Mud"), ("cobble", "MossyCobble"), ("tiles", "ShrineStone"), ("rock", "MossyRock")])
        {
            material.SetShaderParameter($"{layer}_color", assets.Texture($"Textures/{set}/{set}_Color.jpg"));
            material.SetShaderParameter($"{layer}_normal", assets.Texture($"Textures/{set}/{set}_Normal.jpg"));
            material.SetShaderParameter($"{layer}_orm", assets.Texture($"Textures/{set}/{set}_ORM.jpg"));
        }

        return material;
    }
}
