namespace Markwardt.CombatSim;

/// <summary>The weather and the light of the valley: an overcast sky, a low sun behind the clouds, fog between the trees and rain.</summary>
internal sealed partial class Atmosphere : Node3D
{
    /// <summary>Sets up the sky, the light and the rain.</summary>
    /// <param name="assets">Where the sky and the shaders come from.</param>
    /// <param name="quality">How much the picture may cost.</param>
    public Atmosphere(IAssetLibrary assets, GraphicsQuality quality)
    {
        this.assets = assets;
        environment = MakeEnvironment(quality);
        sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-38, 142, 0),
            LightColor = new Color(0.82f, 0.88f, 1),
            LightEnergy = sunEnergy,
            LightAngularDistance = quality >= GraphicsQuality.High ? 2.5f : 0,
            ShadowEnabled = true,
            ShadowBlur = 1.4f,
            DirectionalShadowMode = quality >= GraphicsQuality.Medium ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits,
            DirectionalShadowMaxDistance = quality >= GraphicsQuality.Medium ? 85 : 55,
            DirectionalShadowBlendSplits = quality >= GraphicsQuality.High,
            ShadowOpacity = 0.85f,
            LightVolumetricFogEnergy = 1.2f
        };
        rain = MakeRain(quality);
        ground = new GpuParticlesCollisionHeightField3D
        {
            Size = new Vector3(36, 30, 36),
            Resolution = GpuParticlesCollisionHeightField3D.ResolutionEnum.Resolution512,
            UpdateMode = GpuParticlesCollisionHeightField3D.UpdateModeEnum.WhenMoved,
            HeightfieldMask = 1
        };
        AddChild(new WorldEnvironment { Environment = environment, CameraAttributes = MakeLens(quality) });
        AddChild(sun);

        // Daylight that seeps through the crowns: without it the shade under a tree is black, and a fight in it cannot be read.
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-72, -40, 0),
            LightColor = new Color(0.74f, 0.86f, 0.9f),
            LightEnergy = 0.3f,
            LightSpecular = 0.2f,
            ShadowEnabled = false,
            LightVolumetricFogEnergy = 0
        });
        AddChild(rain);
        AddChild(ground);
        RenderingServer.GlobalShaderParameterSet("wetness", 0.85f);
        RenderingServer.GlobalShaderParameterSet("rain", 1f);
        RenderingServer.GlobalShaderParameterSet("wind", new Vector3(0.8f, 0, 0.45f));
    }

    private readonly IAssetLibrary assets;
    private readonly DirectionalLight3D sun;
    private readonly Godot.Environment environment;
    private readonly GpuParticles3D rain;
    private readonly GpuParticlesCollisionHeightField3D ground;
    private readonly float sunEnergy = 0.95f;
    private float flash;

    /// <summary>Lights the valley up for a moment, as lightning does.</summary>
    /// <param name="strength">How bright the flash is, from 0 to 1.</param>
    public void Flash(float strength)
        => flash = MathF.Max(flash, strength);

    /// <summary>Keeps the rain around the one who looks.</summary>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Follow(Vector3 eye, float delta)
    {
        rain.Position = eye + new Vector3(0, 9, 0);
        Vector3 snapped = (eye / 4).Round() * 4;
        if (!ground.Position.IsEqualApprox(snapped))
        {
            ground.Position = snapped;
        }

        flash = MathF.Max(0, flash - (delta * 3.5f));
        float flicker = flash * (0.6f + (0.4f * MathF.Sin(flash * 40)));
        sun.LightEnergy = sunEnergy + (flicker * 9);
        environment.BackgroundEnergyMultiplier = 0.42f + (flicker * 3);
    }

    private Godot.Environment MakeEnvironment(GraphicsQuality quality)
    {
        Gradient grade = new();
        grade.SetColor(0, new Color(0, 0.012f, 0.02f));
        grade.SetColor(1, new Color(1, 0.985f, 0.95f));
        grade.AddPoint(0.45f, new Color(0.425f, 0.455f, 0.47f));
        return new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky
            {
                SkyMaterial = new PanoramaSkyMaterial { Panorama = assets.Texture("Sky/Overcast.hdr") },
                RadianceSize = Sky.RadianceSizeEnum.Size256,
                ProcessMode = Sky.ProcessModeEnum.Incremental
            },
            SkyRotation = new Vector3(0, 2.1f, 0),
            BackgroundEnergyMultiplier = 0.42f,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightEnergy = 1.3f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1,
            TonemapWhite = 5,
            SsaoEnabled = quality >= GraphicsQuality.Medium,
            SsaoRadius = 1.4f,
            SsaoIntensity = 2.6f,
            SsaoPower = 1.6f,
            SsilEnabled = quality >= GraphicsQuality.Ultra,
            SdfgiEnabled = quality >= GraphicsQuality.High,
            SdfgiUseOcclusion = true,
            SdfgiCascades = 4,
            SdfgiMinCellSize = 0.4f,
            SdfgiEnergy = 1.1f,
            SdfgiYScale = Godot.Environment.SdfgiyScale.Scale75Percent,
            SsrEnabled = quality >= GraphicsQuality.High,
            SsrMaxSteps = 56,
            SsrFadeIn = 0.2f,
            SsrFadeOut = 2.5f,
            SsrDepthTolerance = 0.4f,
            GlowEnabled = true,
            GlowIntensity = 0.75f,
            GlowBloom = 0.04f,
            GlowHdrThreshold = 1.1f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            FogEnabled = true,
            FogMode = Godot.Environment.FogModeEnum.Exponential,
            FogLightColor = new Color(0.4f, 0.47f, 0.5f),
            FogLightEnergy = 0.46f,
            FogAerialPerspective = 0.85f,
            FogSunScatter = 0.15f,
            FogDensity = quality >= GraphicsQuality.Medium ? 0.0045f : 0.012f,
            FogSkyAffect = 0.1f,
            FogHeight = 14,
            FogHeightDensity = 0.012f,
            VolumetricFogEnabled = quality >= GraphicsQuality.Medium,
            VolumetricFogDensity = 0.0075f,
            VolumetricFogAlbedo = new Color(0.55f, 0.63f, 0.66f),
            VolumetricFogAnisotropy = 0.55f,
            VolumetricFogLength = 90,
            VolumetricFogDetailSpread = 1.6f,
            VolumetricFogAmbientInject = 0.26f,
            VolumetricFogSkyAffect = 0.3f,
            VolumetricFogTemporalReprojectionEnabled = true,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.1f,
            AdjustmentSaturation = 0.9f,
            AdjustmentColorCorrection = new GradientTexture1D { Gradient = grade, Width = 128 }
        };
    }

    private CameraAttributesPractical MakeLens(GraphicsQuality quality)
        => new()
        {
            DofBlurFarEnabled = quality >= GraphicsQuality.High,
            DofBlurFarDistance = 55,
            DofBlurFarTransition = 70,
            DofBlurAmount = 0.05f
        };

    private GpuParticles3D MakeRain(GraphicsQuality quality)
    {
        ShaderMaterial streak = new() { Shader = assets.Shader("Rain") };
        ParticleProcessMaterial fall = new()
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(17, 0.5f, 17),
            Direction = new Vector3(0.09f, -1, 0.05f),
            Spread = 1.5f,
            InitialVelocityMin = 19,
            InitialVelocityMax = 24,
            Gravity = new Vector3(0, -6, 0),
            CollisionMode = ParticleProcessMaterial.CollisionModeEnum.HideOnContact,
            SubEmitterMode = ParticleProcessMaterial.SubEmitterModeEnum.AtCollision,
            SubEmitterAmountAtCollision = 1
        };
        ShaderMaterial ring = new() { Shader = assets.Shader("Splash") };
        ParticleProcessMaterial burst = new()
        {
            Direction = Vector3.Up,
            Spread = 0,
            InitialVelocityMin = 0,
            InitialVelocityMax = 0,
            Gravity = Vector3.Zero,
            ScaleMin = 0.7f,
            ScaleMax = 1.3f
        };
        int drops = quality switch { GraphicsQuality.Low => 1500, GraphicsQuality.Medium => 3000, _ => 5000 };
        GpuParticles3D splashes = new()
        {
            Name = "Splashes",
            Amount = drops,
            Lifetime = 0.28f,
            ProcessMaterial = burst,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.34f, 0.34f), Orientation = PlaneMesh.OrientationEnum.Y, Material = ring },
            VisibilityAabb = new Aabb(new Vector3(-40, -40, -40), new Vector3(80, 80, 80)),
            LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        GpuParticles3D drizzle = new()
        {
            Name = "Rain",
            Amount = drops,
            Lifetime = 0.75f,
            ProcessMaterial = fall,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.014f, 0.62f), Material = streak },
            VisibilityAabb = new Aabb(new Vector3(-40, -40, -40), new Vector3(80, 80, 80)),
            LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            TransformAlign = GpuParticles3D.TransformAlignEnum.ZBillboardYToVelocity
        };
        drizzle.AddChild(splashes);
        drizzle.Ready += () => drizzle.SubEmitter = drizzle.GetPathTo(splashes);
        return drizzle;
    }
}
