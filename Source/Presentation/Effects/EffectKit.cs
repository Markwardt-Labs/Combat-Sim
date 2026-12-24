namespace Markwardt.CombatSim;

/// <summary>What the effects of one game are built from, made once and shared by all of them: the meshes, the materials of the effect shaders, and the way a color of the game becomes light.</summary>
/// <param name="assets">Where shaders, models and the noise come from.</param>
internal sealed class EffectKit(IAssetLibrary assets)
{
    private readonly Dictionary<string, ShaderMaterial> looks = [];
    private readonly Mesh?[] spikes = new Mesh?[4];
    private readonly EffectShapes shapes = new();
    private readonly HashSet<string> plain = ["Flash", "Slash", "Mote"];
    private readonly HashSet<string> marks = ["GroundWave", "ZoneMark"];
    private readonly StringName noise = "noise_tex";
    private readonly StringName tint = "tint";
    private readonly StringName age = "age";
    private readonly StringName look = "look";
    private readonly StringName coil = "coil";
    private readonly StringName fade = "fade";
    private TrailTones? tones;
    private ShaderMaterial? chip;
    private Mesh? card;
    private Mesh? strip;
    private Mesh? column;
    private Mesh? box;
    private Mesh? globe;
    private Mesh? crescent;
    private Mesh? serpent;
    private Mesh? funnel;
    private Mesh? rock;
    private Mesh? hammer;
    private Mesh? plinth;

    /// <summary>Where shaders, models and the noise come from.</summary>
    public IAssetLibrary Assets => assets;

    /// <summary>How each kind of burst behaves.</summary>
    public EffectStyles Styles { get; } = new();

    /// <summary>A flat card of one by one around its middle.</summary>
    public Mesh Card => card ??= new QuadMesh();

    /// <summary>A flat card of one by one that runs from its origin along its first axis.</summary>
    public Mesh Strip => strip ??= new QuadMesh { CenterOffset = new Vector3(0.5f, 0, 0) };

    /// <summary>A flat card of one by one that stands on its origin.</summary>
    public Mesh Column => column ??= new QuadMesh { CenterOffset = new Vector3(0, 0.5f, 0) };

    /// <summary>A box that reaches one unit from its middle to every side, the room in which a mark is laid onto the ground.</summary>
    public Mesh Box => box ??= new BoxMesh { Size = new Vector3(2, 2, 2) };

    /// <summary>A ball of one unit in radius.</summary>
    public Mesh Globe => globe ??= new SphereMesh { Radius = 1, Height = 2, RadialSegments = 32, Rings = 16 };

    /// <summary>A blade of wind that flies toward -Z.</summary>
    public Mesh Crescent => crescent ??= shapes.Crescent();

    /// <summary>The body of a dragon of spirit that flies toward -Z, six meters long.</summary>
    public Mesh Serpent => serpent ??= shapes.Serpent(6, 0.3f);

    /// <summary>The funnel of a whirlwind, one unit high and one in radius.</summary>
    public Mesh Funnel => funnel ??= shapes.Funnel();

    /// <summary>A lump of rock of about one unit in radius.</summary>
    public Mesh Rock => rock ??= shapes.Rock(1.7f);

    /// <summary>A war hammer that hangs head down from its origin.</summary>
    public Mesh Hammer => hammer ??= shapes.Hammer();

    /// <summary>A low stone plinth.</summary>
    public Mesh Plinth => plinth ??= shapes.Plinth(0.62f, 0.26f);

    /// <summary>The material that draws a drop, a chip of stone or a shard of a burst.</summary>
    public ShaderMaterial Chip
    {
        get
        {
            if (chip is null)
            {
                chip = new ShaderMaterial { Shader = assets.Shader("Mote") };
                chip.SetShaderParameter("core", 0.45f);
            }

            return chip;
        }
    }

    /// <summary>Gets one of a few spikes of rock, each one unit high.</summary>
    /// <param name="index">Which of them.</param>
    /// <returns>The mesh.</returns>
    public Mesh Spike(int index)
    {
        int which = Math.Abs(index) % spikes.Length;
        return spikes[which] ??= shapes.Spike(3.1f + (which * 7.7f));
    }

    /// <summary>Gets the material of an effect shader, shared by everything that uses it. What differs from one use to the next is set on what is drawn with it.</summary>
    /// <param name="shader">The name of the shader under <c>Assets/Shaders</c>.</param>
    /// <returns>The material.</returns>
    public ShaderMaterial Look(string shader)
    {
        if (!looks.TryGetValue(shader, out ShaderMaterial? material))
        {
            material = new ShaderMaterial { Shader = assets.Shader(shader) };

            if (!plain.Contains(shader))
            {
                material.SetShaderParameter(noise, assets.Noise);
            }

            // A mark on the ground lies under everything else that glows, whatever the distance of its box says.
            if (marks.Contains(shader))
            {
                material.RenderPriority = -8;
            }

            looks.Add(shader, material);
        }

        return material;
    }

    /// <summary>Gets the material that draws the particles of a burst.</summary>
    /// <param name="draw">How they are drawn.</param>
    /// <returns>The material.</returns>
    public ShaderMaterial Draw(BurstDraw draw)
        => draw switch
        {
            BurstDraw.Puff => Look("Puff"),
            BurstDraw.Chip => Chip,
            _ => Look("Mote")
        };

    /// <summary>Makes the material that moves the particles of one emitter.</summary>
    /// <param name="style">How they behave.</param>
    /// <returns>A new material, since every emitter is thrown in its own direction and color.</returns>
    public ShaderMaterial Process(BurstStyle style)
    {
        ShaderMaterial process = new() { Shader = assets.Shader("Burst") };
        process.SetShaderParameter("speed", style.Speed);
        process.SetShaderParameter("radius", style.Radius);
        process.SetShaderParameter("squash", style.Squash);
        process.SetShaderParameter("pull", style.Pull);
        process.SetShaderParameter("drag", style.Drag);
        process.SetShaderParameter("swirl", style.Swirl);
        process.SetShaderParameter("bounce", style.Bounce);
        process.SetShaderParameter("size", style.Size);
        process.SetShaderParameter("swell", style.Swell);
        process.SetShaderParameter("stretch", style.Stretch);
        process.SetShaderParameter("shrink", style.Shrink);
        process.SetShaderParameter("grow", style.Grow);
        process.SetShaderParameter("rise", style.Rise);
        process.SetShaderParameter("life", style.Life);
        return process;
    }

    /// <summary>Makes something drawn with an effect shader.</summary>
    /// <param name="mesh">Its mesh.</param>
    /// <param name="shader">The name of the shader.</param>
    /// <param name="margin">How far the shader may move the mesh out of its own bounds, in meters.</param>
    /// <returns>A new node that casts no shadow.</returns>
    public MeshInstance3D Sprite(Mesh mesh, string shader, float margin = 1)
        => new()
        {
            Mesh = mesh,
            MaterialOverride = Look(shader),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = margin,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled
        };

    /// <summary>Turns a color into light that is added to the picture.</summary>
    /// <param name="color">The color as the game names it.</param>
    /// <param name="energy">How bright it is: above one it blooms.</param>
    /// <returns>The tint for an effect shader.</returns>
    public Vector4 Glow(Color color, float energy)
    {
        Color linear = color.SrgbToLinear();
        return new Vector4(linear.R * energy, linear.G * energy, linear.B * energy, 0);
    }

    /// <summary>Turns a color into something that covers what lies behind it, like smoke, dust or blood.</summary>
    /// <param name="color">The color as the game names it.</param>
    /// <param name="cover">How much it hides, from 0 to 1.</param>
    /// <param name="energy">How bright it is itself.</param>
    /// <returns>The tint for an effect shader.</returns>
    public Vector4 Cover(Color color, float cover, float energy = 1)
    {
        Color linear = color.SrgbToLinear();
        return new Vector4(linear.R * energy * cover, linear.G * energy * cover, linear.B * energy * cover, cover);
    }

    /// <summary>Turns a color into light that also hides part of what lies behind it, as a flame or the heart of a spell does. Under a gray sky plain light washes out to a pale shade of itself; what stands in front of the sky keeps its color.</summary>
    /// <param name="color">The color as the game names it.</param>
    /// <param name="energy">How bright it is.</param>
    /// <param name="cover">How much it hides, from 0 to 1.</param>
    /// <returns>The tint for an effect shader.</returns>
    public Vector4 Dense(Color color, float energy, float cover)
    {
        Color linear = color.SrgbToLinear();
        return new Vector4(linear.R * energy, linear.G * energy, linear.B * energy, cover);
    }

    /// <summary>Gets the pale, hot shade of a color, as the heart of a flame has it.</summary>
    /// <param name="color">The color.</param>
    /// <param name="share">How far toward white it goes, from 0 to 1.</param>
    /// <returns>The paler color.</returns>
    public Color Hot(Color color, float share = 0.6f)
        => color.Lerp(Colors.White, share);

    /// <summary>Gets the yellow a fire of some color burns with at its heart.</summary>
    /// <param name="color">The color of the fire.</param>
    /// <returns>The brighter color, turned toward yellow.</returns>
    public Color Flame(Color color)
        => Color.FromHsv(Mathf.PosMod(color.H + 0.06f, 1), Math.Min(color.S, 0.82f), 1);

    /// <summary>Gets the deep shade of a color, as a spark has it when it dies.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The darker and fuller color.</returns>
    public Color Deep(Color color)
        => Color.FromHsv(color.H, Math.Min(1, (color.S * 1.25f) + 0.1f), color.V * 0.55f);

    /// <summary>Gets the color of what a pickup gives: red for health, blue for mana and the gold of fire for fury, as their models and their bars on the screen are.</summary>
    /// <param name="kind">The kind of pickup.</param>
    /// <returns>The color.</returns>
    public Color Tone(PickupKind kind)
        => kind switch
        {
            PickupKind.Health => new Color(1, 0.3f, 0.22f),
            PickupKind.Mana => new Color(0.35f, 0.62f, 1),
            _ => new Color(1, 0.68f, 0.22f)
        };

    /// <summary>Gets the color of a status, the same one the body of a fighter glows in while it lasts.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The color.</returns>
    public Color Tone(StatusKind status)
        => status switch
        {
            StatusKind.Rage => new Color(1, 0.2f, 0.08f),
            StatusKind.Haste => new Color(0.5f, 1, 0.75f),
            StatusKind.Aegis => new Color(1, 0.85f, 0.35f),
            StatusKind.Regeneration => new Color(0.55f, 1, 0.5f),
            StatusKind.Burn => new Color(1, 0.45f, 0.1f),
            StatusKind.Chill => new Color(0.5f, 0.78f, 1),
            _ => new Color(0.9f, 0.95f, 1)
        };

    /// <summary>Sets the tint of something drawn with an effect shader.</summary>
    /// <param name="sprite">What is drawn.</param>
    /// <param name="value">The tint, from <see cref="Glow" /> or <see cref="Cover" />.</param>
    public void Paint(GeometryInstance3D sprite, Vector4 value)
        => sprite.SetInstanceShaderParameter(tint, value);

    /// <summary>Sets how far something drawn with an effect shader is through its life.</summary>
    /// <param name="sprite">What is drawn.</param>
    /// <param name="share">From 0 at its start to 1 at its end.</param>
    public void Age(GeometryInstance3D sprite, float share)
        => sprite.SetInstanceShaderParameter(age, share);

    /// <summary>Winds the body of a dragon of spirit about the upright axis.</summary>
    /// <param name="sprite">What is drawn with the serpent shader.</param>
    /// <param name="value">How wide the coil is, how many turns the body makes, how far its head is above its tail and how fast it circles.</param>
    public void Coil(GeometryInstance3D sprite, Vector4 value)
        => sprite.SetInstanceShaderParameter(coil, value);

    /// <summary>Thins out a model of the asset library, as every solid surface of the game can be.</summary>
    /// <param name="model">The model.</param>
    /// <param name="share">How much of it is left, from 0 to 1.</param>
    public void Fade(GeometryInstance3D model, float share)
        => model.SetInstanceShaderParameter(fade, share);

    /// <summary>Gets what chooses the light of the weapon trails.</summary>
    /// <param name="content">The game content.</param>
    /// <returns>The chooser, the same one for every fighter.</returns>
    public TrailTones Trails(IGameContent content)
        => tones ??= new TrailTones(content, this);

    /// <summary>Sets the four numbers by which an effect shader varies its picture, whose meaning each shader names.</summary>
    /// <param name="sprite">What is drawn.</param>
    /// <param name="value">The numbers.</param>
    public void Shape(GeometryInstance3D sprite, Vector4 value)
        => sprite.SetInstanceShaderParameter(look, value);
}
