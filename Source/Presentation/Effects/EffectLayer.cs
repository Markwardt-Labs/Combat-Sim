namespace Markwardt.CombatSim;

/// <summary>Short lived effects: sparks, shock rings, flashes and floating numbers.</summary>
/// <param name="kit">The shapes.</param>
internal sealed partial class EffectLayer(ModelKit kit) : Node3D
{
    private readonly int maxEffects = 90;

    /// <summary>Throws sparks.</summary>
    /// <param name="place">Where.</param>
    /// <param name="color">Their color.</param>
    /// <param name="count">How many.</param>
    /// <param name="speed">How fast they fly.</param>
    /// <param name="size">How big they are.</param>
    public void Sparks(Vector3 place, Color color, int count, float speed, float size = 0.05f)
    {
        if (GetChildCount() > maxEffects)
        {
            return;
        }

        CpuParticles3D sparks = new()
        {
            Position = place,
            Amount = count,
            Lifetime = 0.45,
            OneShot = true,
            Explosiveness = 1,
            Direction = Vector3.Up,
            Spread = 180,
            InitialVelocityMin = speed * 0.4f,
            InitialVelocityMax = speed,
            Gravity = new Vector3(0, -12, 0),
            ScaleAmountCurve = Fading(),
            Mesh = new BoxMesh { Size = new Vector3(size, size, size * 3), Material = kit.Material(color, 3) },
            ParticleFlagAlignY = true,
            Emitting = true
        };
        AddChild(sparks);
        Expire(sparks, 0.6);
    }

    /// <summary>Spreads a ring along the ground.</summary>
    /// <param name="place">Its middle.</param>
    /// <param name="color">Its color.</param>
    /// <param name="radius">How far it spreads.</param>
    /// <param name="seconds">How long it takes.</param>
    public void Shock(Vector3 place, Color color, float radius, float seconds = 0.35f)
    {
        StandardMaterial3D material = Fleeting(color);
        MeshInstance3D ring = kit.Ring(this, 0.86f, 1, place + new Vector3(0, 0.12f, 0), material);
        ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        ring.Scale = Vector3.One * 0.1f;
        Tween tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", new Vector3(radius, 1, radius), seconds).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(material, "albedo_color:a", 0f, seconds);
        Expire(ring, seconds);
    }

    /// <summary>Swells a ball of light.</summary>
    /// <param name="place">Its middle.</param>
    /// <param name="color">Its color.</param>
    /// <param name="radius">How big it gets.</param>
    /// <param name="seconds">How long it lasts.</param>
    public void Burst(Vector3 place, Color color, float radius, float seconds = 0.25f)
    {
        StandardMaterial3D material = Fleeting(color with { A = 0.4f });
        MeshInstance3D ball = kit.Ball(this, 1, place, material);
        ball.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        ball.Scale = Vector3.One * radius * 0.3f;
        Tween tween = ball.CreateTween().SetParallel();
        tween.TweenProperty(ball, "scale", Vector3.One * radius, seconds).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(material, "albedo_color:a", 0f, seconds);
        OmniLight3D light = new() { Position = place, LightColor = color, LightEnergy = 4, OmniRange = radius * 3 };
        AddChild(light);
        light.CreateTween().TweenProperty(light, "light_energy", 0f, seconds);
        Expire(ball, seconds);
        Expire(light, seconds);
    }

    /// <summary>Raises a pillar of light.</summary>
    /// <param name="place">Its foot.</param>
    /// <param name="color">Its color.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="height">Its height.</param>
    public void Pillar(Vector3 place, Color color, float radius, float height)
    {
        StandardMaterial3D material = Fleeting(color);
        MeshInstance3D pillar = kit.Cylinder(this, radius, radius * 0.7f, height, place + new Vector3(0, height / 2, 0), material);
        pillar.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Tween tween = pillar.CreateTween().SetParallel();
        tween.TweenProperty(pillar, "scale", new Vector3(0.1f, 1, 0.1f), 0.4);
        tween.TweenProperty(material, "albedo_color:a", 0f, 0.4);
        Expire(pillar, 0.4);
    }

    /// <summary>Draws the cut of a clean hit across the victim.</summary>
    /// <param name="place">Where.</param>
    /// <param name="color">Its color.</param>
    /// <param name="length">Its length.</param>
    public void Slash(Vector3 place, Color color, float length)
    {
        StandardMaterial3D material = Fleeting(color);
        MeshInstance3D cut = kit.Box(this, new Vector3(length, 0.035f, 0.035f), place, material, new Vector3(0, GD.Randf() * 360, (GD.Randf() * 100) - 50));
        cut.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Tween tween = cut.CreateTween().SetParallel();
        tween.TweenProperty(cut, "scale", new Vector3(1.5f, 0.1f, 0.1f), 0.16);
        tween.TweenProperty(material, "albedo_color:a", 0f, 0.16);
        Expire(cut, 0.16);
    }

    /// <summary>Lets words float up.</summary>
    /// <param name="place">Where they start.</param>
    /// <param name="words">The words.</param>
    /// <param name="color">Their color.</param>
    /// <param name="size">Their size.</param>
    public void Words(Vector3 place, string words, Color color, int size = 48)
    {
        Label3D label = new()
        {
            Text = words,
            Modulate = color,
            FontSize = size,
            OutlineSize = 10,
            PixelSize = 0.006f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = place + new Vector3((GD.Randf() - 0.5f) * 0.6f, 0, (GD.Randf() - 0.5f) * 0.6f)
        };
        AddChild(label);
        Tween tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "position:y", label.Position.Y + 1.1f, 0.8).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(label, "modulate:a", 0f, 0.4).SetDelay(0.4);
        tween.TweenProperty(label, "outline_modulate:a", 0f, 0.4).SetDelay(0.4);
        Expire(label, 0.8);
    }

    private StandardMaterial3D Fleeting(Color color)
        => new()
        {
            AlbedoColor = color with { A = color.A * 0.7f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };

    private Curve Fading()
    {
        Curve curve = new();
        curve.AddPoint(new Vector2(0, 1));
        curve.AddPoint(new Vector2(1, 0));
        return curve;
    }

    private void Expire(Node node, double seconds)
        => node.CreateTween().TweenCallback(Callable.From(node.QueueFree)).SetDelay(seconds);
}
