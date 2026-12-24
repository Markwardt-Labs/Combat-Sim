namespace Markwardt.CombatSim;

/// <summary>How each kind of burst behaves. The first ones are thrown all at once where something happens, the later ones stream from something that lasts: a burning fighter, a flying missile, a pickup.</summary>
internal sealed class EffectStyles
{
    /// <summary>Sparks of steel: bright, quick, falling, and bouncing off the ground.</summary>
    public BurstStyle Sparks { get; } = new() { Amount = 40, Lifetime = 1.1f, Speed = new Vector2(2.5f, 11), Pull = new Vector3(0, -15, 0), Drag = 1.3f, Bounce = 0.45f, Size = new Vector2(0.024f, 0.052f), Stretch = 0.075f, Shrink = 0.5f, Life = new Vector2(0.4f, 1) };

    /// <summary>Embers of a blast: slow, rising and wandering.</summary>
    public BurstStyle Embers { get; } = new() { Amount = 26, Lifetime = 1.7f, Speed = new Vector2(0.5f, 3.2f), Radius = 0.15f, Pull = new Vector3(0, 1.3f, 0), Drag = 1.5f, Swirl = 3, Bounce = 0, Size = new Vector2(0.02f, 0.05f), Stretch = 0.02f, Shrink = 0.9f };

    /// <summary>Drops of blood: thrown along the blow, falling fast and staying where they land.</summary>
    public BurstStyle Drops { get; } = new() { Amount = 34, Lifetime = 0.8f, Draw = BurstDraw.Chip, Speed = new Vector2(2.5f, 8.5f), Pull = new Vector3(0, -14, 0), Drag = 1.6f, Bounce = 0, Size = new Vector2(0.045f, 0.1f), Stretch = 0.055f, Shrink = 0.5f };

    /// <summary>The breath of red mist around a spray of blood.</summary>
    public BurstStyle Gush { get; } = new() { Amount = 7, Lifetime = 0.5f, Draw = BurstDraw.Puff, Speed = new Vector2(0.8f, 2.8f), Pull = new Vector3(0, -2, 0), Drag = 3, Size = new Vector2(0.26f, 0.46f), Swell = 0.6f, Shrink = 0, Grow = 1.4f, Rise = 0.1f, Life = new Vector2(0.6f, 1) };

    /// <summary>Water thrown up from wet ground.</summary>
    public BurstStyle Spray { get; } = new() { Amount = 30, Lifetime = 0.85f, Draw = BurstDraw.Chip, Speed = new Vector2(1.5f, 5.5f), Radius = 0.12f, Squash = 0.3f, Pull = new Vector3(0, -12, 0), Drag = 0.8f, Bounce = 0, Size = new Vector2(0.025f, 0.055f), Stretch = 0.045f, Shrink = 0.6f };

    /// <summary>The little water a running foot kicks up.</summary>
    public BurstStyle Drip { get; } = new() { Amount = 9, Lifetime = 0.5f, Draw = BurstDraw.Chip, Speed = new Vector2(1, 3), Radius = 0.08f, Squash = 0.3f, Pull = new Vector3(0, -12, 0), Drag = 0.8f, Bounce = 0, Size = new Vector2(0.016f, 0.034f), Stretch = 0.045f, Shrink = 0.6f };

    /// <summary>Puffs of mist or dust that roll outward close to the ground.</summary>
    public BurstStyle Mist { get; } = new() { Amount = 7, Lifetime = 1.15f, Draw = BurstDraw.Puff, Speed = new Vector2(0.5f, 2), Radius = 0.2f, Squash = 0.75f, Pull = new Vector3(0, 0.3f, 0), Drag = 2.2f, Bounce = 0, Size = new Vector2(0.3f, 0.55f), Swell = 1, Shrink = 0, Grow = 1.6f, Rise = 0.12f, Life = new Vector2(0.6f, 1) };

    /// <summary>Smoke that rises from a blast.</summary>
    public BurstStyle Smoke { get; } = new() { Amount = 8, Lifetime = 1.9f, Draw = BurstDraw.Puff, Speed = new Vector2(0.5f, 2.2f), Radius = 0.3f, Pull = new Vector3(0, 1, 0), Drag = 1.5f, Bounce = 0, Size = new Vector2(0.5f, 0.9f), Swell = 1, Shrink = 0, Grow = 1.3f, Rise = 0.1f, Life = new Vector2(0.6f, 1) };

    /// <summary>The fire of a blast: clouds of flame that roll outward and upward and are eaten away within a moment.</summary>
    public BurstStyle Blaze { get; } = new() { Amount = 12, Lifetime = 0.75f, Draw = BurstDraw.Puff, Speed = new Vector2(0.8f, 3.4f), Radius = 0.25f, Pull = new Vector3(0, 1.6f, 0), Drag = 3.5f, Bounce = 0, Size = new Vector2(0.5f, 0.9f), Swell = 1, Shrink = 0, Grow = 1.1f, Rise = 0.04f, Life = new Vector2(0.6f, 1) };

    /// <summary>Chips of stone or earth that fall and bounce.</summary>
    public BurstStyle Chips { get; } = new() { Amount = 16, Lifetime = 1.3f, Draw = BurstDraw.Chip, Speed = new Vector2(2.5f, 8), Radius = 0.2f, Pull = new Vector3(0, -18, 0), Drag = 0.5f, Size = new Vector2(0.03f, 0.08f), Stretch = 0.008f, Shrink = 0.3f, Life = new Vector2(0.6f, 1) };

    /// <summary>Shards of light that fly straight and die quickly.</summary>
    public BurstStyle Shards { get; } = new() { Amount = 18, Lifetime = 0.55f, Speed = new Vector2(4, 12), Pull = new Vector3(0, -4, 0), Drag = 3.5f, Size = new Vector2(0.025f, 0.055f), Stretch = 0.06f };

    /// <summary>Streaks of light that race outward close to the ground, as the force of a spell does that goes off all around.</summary>
    public BurstStyle Gust { get; } = new() { Amount = 30, Lifetime = 0.42f, Speed = new Vector2(5, 13), Radius = 0.3f, Squash = 0.93f, Pull = Vector3.Zero, Drag = 4, Bounce = 0, Size = new Vector2(0.03f, 0.06f), Stretch = 0.09f, Shrink = 0.7f, Life = new Vector2(0.5f, 1), Reach = 14 };

    /// <summary>Motes of light that rise slowly, as from one who is healed.</summary>
    public BurstStyle Motes { get; } = new() { Amount = 20, Lifetime = 1.5f, Speed = new Vector2(0.3f, 1.2f), Radius = 0.5f, Pull = new Vector3(0, 1.6f, 0), Drag = 1, Swirl = 1.5f, Bounce = 0, Size = new Vector2(0.03f, 0.06f), Stretch = 0, Shrink = 0.7f, Rise = 0.15f };

    /// <summary>A stream of embers that rise from something that burns.</summary>
    public BurstStyle Cinders { get; } = new() { Amount = 16, Lifetime = 1, Speed = new Vector2(0.3f, 1.5f), Radius = 0.3f, Pull = new Vector3(0, 2.4f, 0), Drag = 1.2f, Swirl = 2.8f, Bounce = 0, Size = new Vector2(0.02f, 0.05f), Stretch = 0.02f, Shrink = 0.9f, Reach = 40 };

    /// <summary>A stream of motes that drift upward from something that glows.</summary>
    public BurstStyle Drift { get; } = new() { Amount = 12, Lifetime = 1.4f, Speed = new Vector2(0.15f, 0.6f), Radius = 0.45f, Pull = new Vector3(0, 1.2f, 0), Drag = 1, Swirl = 1.2f, Bounce = 0, Size = new Vector2(0.025f, 0.05f), Stretch = 0, Shrink = 0.7f, Rise = 0.15f };

    /// <summary>A stream of flakes of frost that sink.</summary>
    public BurstStyle Flakes { get; } = new() { Amount = 20, Lifetime = 1.3f, Speed = new Vector2(0.1f, 0.5f), Radius = 0.5f, Pull = new Vector3(0, -0.9f, 0), Drag = 1, Swirl = 1.4f, Bounce = 0, Size = new Vector2(0.03f, 0.06f), Stretch = 0, Shrink = 0.6f, Rise = 0.1f };

    /// <summary>A stream of low puffs that cling to the ground.</summary>
    public BurstStyle Haze { get; } = new() { Amount = 5, Lifetime = 1.5f, Draw = BurstDraw.Puff, Speed = new Vector2(0.1f, 0.45f), Radius = 0.4f, Squash = 0.8f, Pull = new Vector3(0, 0.15f, 0), Drag = 1.5f, Bounce = 0, Size = new Vector2(0.4f, 0.65f), Shrink = 0, Grow = 1, Rise = 0.2f };

    /// <summary>A stream of long thin streaks that peel off something quick.</summary>
    public BurstStyle Streaks { get; } = new() { Amount = 16, Lifetime = 0.5f, Speed = new Vector2(1.5f, 3.5f), Radius = 0.45f, Pull = Vector3.Zero, Drag = 2, Bounce = 0, Size = new Vector2(0.022f, 0.04f), Stretch = 0.2f, Shrink = 0.8f };

    /// <summary>A stream of glints that hang about someone who is ready to strike back.</summary>
    public BurstStyle Glints { get; } = new() { Amount = 14, Lifetime = 0.9f, Speed = new Vector2(0.1f, 0.5f), Radius = 0.5f, Pull = new Vector3(0, 0.5f, 0), Drag = 1, Swirl = 1.6f, Bounce = 0, Size = new Vector2(0.035f, 0.07f), Stretch = 0, Shrink = 0.9f, Rise = 0.2f };

    /// <summary>A stream of sparkles left along the way of a missile.</summary>
    public BurstStyle Wake { get; } = new() { Amount = 22, Lifetime = 0.6f, Speed = new Vector2(0.1f, 0.9f), Radius = 0.12f, Pull = new Vector3(0, -0.6f, 0), Drag = 2, Swirl = 1.5f, Bounce = 0, Size = new Vector2(0.02f, 0.045f), Stretch = 0.01f, Reach = 50 };

    /// <summary>A stream of smoke left along the way of something that burns as it flies.</summary>
    public BurstStyle Fume { get; } = new() { Amount = 12, Lifetime = 0.9f, Draw = BurstDraw.Puff, Speed = new Vector2(0.1f, 0.6f), Radius = 0.15f, Pull = new Vector3(0, 0.8f, 0), Drag = 1.5f, Bounce = 0, Size = new Vector2(0.3f, 0.5f), Swell = 1, Shrink = 0, Grow = 1.4f, Rise = 0.15f, Reach = 70 };

    /// <summary>A stream of spray flung outward by something that whirls.</summary>
    public BurstStyle Whirl { get; } = new() { Amount = 26, Lifetime = 0.8f, Draw = BurstDraw.Chip, Speed = new Vector2(2, 5), Radius = 1, Squash = 0.6f, Pull = new Vector3(0, -6, 0), Drag = 1, Bounce = 0, Size = new Vector2(0.015f, 0.035f), Stretch = 0.05f, Reach = 14 };
}
