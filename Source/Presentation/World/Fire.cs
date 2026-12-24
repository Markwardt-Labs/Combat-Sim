namespace Markwardt.CombatSim;

/// <summary>A fire that burns in one place: tongues of flame that turn toward whoever looks, sparks that rise out of the larger ones, and a light that flickers.</summary>
internal sealed partial class Fire : Node3D
{
    /// <summary>Lights a fire.</summary>
    /// <param name="assets">Where the shader and its noise come from.</param>
    /// <param name="size">How large it is: 1 fills a brazier, and a torch is less than half of that.</param>
    /// <param name="quality">How much the picture may cost.</param>
    public Fire(IAssetLibrary assets, float size, GraphicsQuality quality)
    {
        offset = Random.Shared.NextSingle() * 20;
        energy = 0.9f + (1.9f * size);
        ShaderMaterial burning = new() { Shader = assets.Shader("Flame") };
        burning.SetShaderParameter("noise_tex", assets.Noise);
        burning.SetShaderParameter("energy", 3.2f + size);
        MeshInstance3D flame = new()
        {
            Mesh = new QuadMesh { Size = new Vector2(0.62f, 1.05f) * size, CenterOffset = new Vector3(0, 0.47f * size, 0) },
            MaterialOverride = burning,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd = 130,
            ExtraCullMargin = size
        };
        flame.SetInstanceShaderParameter("phase", offset);
        AddChild(flame);
        light = new OmniLight3D
        {
            Position = new Vector3(0, 0.35f * size, 0),
            LightColor = new Color(1, 0.6f, 0.3f),
            LightEnergy = energy,
            LightSpecular = 0.6f,
            OmniRange = 4.5f + (5.5f * size),
            OmniAttenuation = 1.6f,
            LightVolumetricFogEnergy = 1.6f,
            ShadowEnabled = size >= 0.8f && quality >= GraphicsQuality.High,
            OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid,
            ShadowCasterMask = 1,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 55,
            DistanceFadeLength = 15,
            DistanceFadeShadow = 22
        };
        AddChild(light);

        if (size >= 0.8f && quality >= GraphicsQuality.Medium)
        {
            AddChild(Sparks(size));
        }
    }

    private readonly OmniLight3D light;
    private readonly float energy;
    private readonly float offset;
    private double time;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        float beat = ((float)time * 9) + offset;
        light.LightEnergy = energy * (0.84f + (0.1f * MathF.Sin(beat)) + (0.06f * MathF.Sin((beat * 2.3f) + 1.7f)));
    }

    private GpuParticles3D Sparks(float size)
        => new()
        {
            Amount = 14,
            Lifetime = 1.7f,
            Randomness = 0.6f,
            VisibilityAabb = new Aabb(new Vector3(-1.5f, -0.5f, -1.5f), new Vector3(3, 4.5f, 3)),
            VisibilityRangeEnd = 45,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
                EmissionSphereRadius = 0.14f * size,
                Direction = Vector3.Up,
                Spread = 24,
                InitialVelocityMin = 0.6f,
                InitialVelocityMax = 1.7f,
                Gravity = new Vector3(0.25f, 0.5f, 0.1f),
                TurbulenceEnabled = true,
                TurbulenceNoiseStrength = 0.6f,
                TurbulenceNoiseScale = 2.4f,
                ScaleMin = 0.5f,
                ScaleMax = 1.2f,
                Color = new Color(1, 0.55f, 0.2f),
                ColorRamp = new GradientTexture1D
                {
                    Gradient = new Gradient { Offsets = [0, 0.6f, 1], Colors = [Colors.White, new Color(1, 0.6f, 0.4f), new Color(0.5f, 0.1f, 0.05f, 0)] }
                }
            },
            DrawPass1 = new QuadMesh
            {
                Size = new Vector2(0.016f, 0.016f),
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    VertexColorUseAsAlbedo = true,
                    AlbedoColor = new Color(2.4f, 2.4f, 2.4f),
                    AlbedoTexture = new GradientTexture2D
                    {
                        Fill = GradientTexture2D.FillEnum.Radial,
                        FillFrom = new Vector2(0.5f, 0.5f),
                        FillTo = new Vector2(1, 0.5f),
                        Width = 16,
                        Height = 16,
                        Gradient = new Gradient { Offsets = [0, 1], Colors = [Colors.White, Colors.Black] }
                    }
                }
            }
        };
}
