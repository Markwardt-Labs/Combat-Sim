namespace Markwardt.CombatSim;

/// <summary>Shows a projectile: the arrow, blade or charm that flies, or the fire, light, wind or spirit a spell sends out, each with what it leaves behind in the air and, for magic, a light of its own.</summary>
internal sealed partial class ProjectileView : EntityView
{
    /// <summary>Builds the picture of a kind of projectile.</summary>
    /// <param name="shared">What the views share.</param>
    /// <param name="definition">The kind.</param>
    /// <param name="state">The projectile as it was fired.</param>
    public ProjectileView(ModelKit shared, ProjectileDefinition definition, ProjectileState state)
    {
        kit = shared.Effects();
        this.definition = definition;
        this.state = state;
        AddChild(body);
        Color color = definition.Color;

        switch (definition.Kind)
        {
            case ProjectileKind.Arrow:
                Model("Weapons/Arrow", 1.2f, Basis.Identity);
                Streak(1.7f, 0.07f, 0, 1.1f, 0.5f);
                break;

            case ProjectileKind.PowerArrow:
                Model("Weapons/Arrow", 1.3f, Basis.Identity);
                Halo(0.4f, 2, 0.7f);
                Streak(5, 0.3f, 0.3f, 2.2f, 0.35f, 1.2f, 0.3f);
                Wake(kit.Styles.Wake, kit.Glow(kit.Hot(color), 5), kit.Glow(color, 1));
                Light(2.2f, 5);
                break;

            case ProjectileKind.ThrowingBlade:
                Model("Weapons/Kunai", 1.6f, Basis.Identity);
                Streak(1.2f, 0.06f, 0, 1.5f, 0.5f);
                roll = 16;
                break;

            case ProjectileKind.Talisman:
                // The charm lies flat with its ink up; it flies standing on end, and a second one behind it shows the ink to both sides.
                Model("Weapons/Talisman", 2.3f, new Basis(Vector3.Right, MathF.PI / 2), 0.012f);
                Model("Weapons/Talisman", 2.3f, new Basis(Vector3.Up, MathF.PI) * new Basis(Vector3.Right, MathF.PI / 2), -0.012f);
                Halo(0.5f, 1.4f, 0.2f);
                Streak(1.9f, 0.34f, 0.7f, 1.2f, 0.15f, 1.2f, 0.3f);
                Wake(kit.Styles.Wake, kit.Glow(kit.Hot(color), 4), kit.Glow(color, 0.8f));
                Light(1.6f, 4);
                flutter = 0.22f;
                break;

            case ProjectileKind.ArcaneBolt:
                Orb(0.8f, 2.6f, 0.6f, 0.3f, 1.4f, 0.7f);
                Halo(0.6f, 0.9f, 0);
                Streak(2.7f, 0.44f, 0.6f, 1.4f, 0.2f, 1.2f, 0.5f);
                Wake(kit.Styles.Wake, kit.Glow(kit.Hot(color), 5), kit.Glow(color, 1));
                Light(2.5f, 5);
                break;

            case ProjectileKind.ArcaneOrb:
                Orb(1.8f, 2.4f, 0.8f, 0.34f, 0.8f, 0.75f);
                Orb(1.2f, 1.6f, 0.5f, 0.3f, -1.3f, 0.5f);
                Shell(definition.Radius * 1.05f, 1.4f);
                Streak(2.3f, 0.95f, 0.8f, 1.2f, 0.12f, 1.2f, 0.5f);
                Wake(kit.Styles.Wake, kit.Glow(kit.Hot(color), 5), kit.Glow(color, 1));
                Light(3.5f, 7);
                break;

            case ProjectileKind.Fireball:
                Orb(1.35f, 2.1f, 0.9f, 0.4f, 2.2f, 0.85f);
                Halo(0.95f, 0.6f, 0);
                Streak(3.3f, 0.8f, 1, 1.25f, 0.14f, 2.2f, 0.75f);
                Wake(kit.Styles.Cinders, kit.Glow(kit.Hot(color, 0.35f), 5), kit.Glow(kit.Deep(color), 0.8f));
                Fume(new Color(0.07f, 0.06f, 0.055f), 0.32f);
                Light(4, 7.5f);
                break;

            case ProjectileKind.WindCutter:
                Crescent(0.6f, 1.9f, 0.55f, 0, GD.Randf() < 0.5f ? 0.5f : -0.5f);
                Crescent(0.78f, 0.8f, 0.8f, 0.28f, 0);
                Streak(1.7f, 0.55f, 0.9f, 1, 0.08f, 1.8f);
                Light(0.8f, 3);
                break;

            case ProjectileKind.WindBlade:
                Crescent(1.3f, 2.1f, 0.6f, 0, 0.2f);
                Crescent(1.6f, 0.9f, 0.9f, 0.35f, 0.2f);
                Crescent(1.9f, 0.45f, 1, 0.75f, 0.2f);
                Streak(2.5f, 1.2f, 1, 1.1f, 0.06f, 1.8f);
                Light(1.2f, 4.5f);
                break;

            case ProjectileKind.ChiWave:
                Orb(1.05f, 2.6f, 0.4f, 0.4f, 1.6f, 0.7f);
                Halo(0.8f, 0.8f, 0);
                Rings(3, definition.Radius * 1.35f, 2);
                Streak(1.9f, 0.62f, 0.5f, 1.2f, 0.16f, 1.2f, 0.4f);
                Light(2.5f, 5);
                break;

            case ProjectileKind.SpiritDragon:
                Serpent(1.8f);
                Orb(1.15f, 2.6f, 0.7f, 0.36f, 1.8f, 0.8f);
                Halo(1.3f, 0.8f, 0);
                Wake(kit.Styles.Cinders, kit.Glow(kit.Hot(color, 0.35f), 5), kit.Glow(kit.Deep(color), 0.8f));
                Light(4.5f, 9);
                break;

            default:
                Orb(definition.Radius * 3, 2.6f, 0.6f, 0.35f, 1.4f, 0.7f);
                Streak(2.4f, definition.Radius * 1.8f, 0.6f, 1.4f, 0.2f, 1.2f, 0.5f);
                Light(2.5f, 5);
                break;
        }
    }

    private readonly EffectKit kit;
    private readonly ProjectileDefinition definition;
    private readonly Node3D body = new();
    private readonly List<MeshInstance3D> rings = [];
    private readonly float seed = GD.Randf() * 10;
    private readonly float fade = 0.28f;
    private ProjectileState state;
    private int[]? seen;
    private MeshInstance3D? streak;
    private MeshInstance3D? serpent;
    private BurstEmitter? wake;
    private BurstEmitter? fume;
    private OmniLight3D? light;
    private Vector2 reach;
    private float energy;
    private float roll;
    private float flutter;
    private float time;
    private float leaving = -1;
    private bool hasShown;

    /// <summary>The kind of projectile.</summary>
    public ProjectileKind Kind => definition.Kind;

    /// <summary>The fighter who fired it.</summary>
    public int Shooter => state.Owner;

    /// <summary>The tick at which it was fired.</summary>
    public int Fired => state.Tick;

    /// <inheritdoc />
    public override void _Ready()
        => SetProcess(false);

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        if (!ReferenceEquals(seen, record.Values))
        {
            seen = record.Values;
            state = ProjectileState.Read(record.Values);
        }

        float moment = (float)Math.Max(tick, state.Tick);
        Vector3 place = state.At(moment, definition.Gravity);
        Vector3 velocity = state.VelocityAt(moment, definition.Gravity);
        Vector3 heading = velocity.LengthSquared() > 0.0001f ? velocity.Normalized() : Vector3.Forward;
        Vector3 step = hasShown ? place - Position : Vector3.Zero;
        float flown = (moment - state.Tick) * SimTime.Delta;
        float turned = (roll * flown) + (flutter * MathF.Sin((flown * 9) + seed));
        hasShown = true;
        time = flown;
        Position = place;
        body.Basis = Basis.LookingAt(heading, MathF.Abs(heading.Y) < 0.99f ? Vector3.Up : Vector3.Right) * new Basis(Vector3.Back, turned);

        if (streak is not null)
        {
            // It only grows as long as the way the projectile has come, so that it never reaches back through whoever fired it.
            float length = MathF.Min(reach.X, MathF.Max(0.05f, flown * velocity.Length()));
            Vector3 side = heading.Cross(MathF.Abs(heading.Y) < 0.99f ? Vector3.Up : Vector3.Right).Normalized();
            streak.Transform = new Transform3D(new Basis(heading * -length, side * reach.Y, heading.Cross(side) * -reach.Y), Vector3.Zero);
        }

        // A view that was set back to where its projectile really is has not flown that way, and leaves nothing along it.
        Vector3 trail = step.LengthSquared() < 36 ? step : Vector3.Zero;
        wake?.Follow(trail);
        fume?.Follow(trail);

        for (int index = 0; index < rings.Count; index++)
        {
            float cycle = (flown * 2.4f) + (index / (float)rings.Count);
            kit.Age(rings[index], cycle - MathF.Floor(cycle));
        }

        if (serpent is not null)
        {
            serpent.Scale = new Vector3(1, 1, Math.Clamp(flown / 0.3f, 0.15f, 1));
        }

        if (light is not null)
        {
            light.LightEnergy = energy * (0.86f + (0.14f * MathF.Sin((flown * 31) + seed)));
        }
    }

    /// <inheritdoc />
    public override void Leave()
    {
        // The head is gone at once, under the burst of whatever it struck; what it left in the air thins out behind it.
        leaving = 0;
        wake?.Emitting = false;
        fume?.Emitting = false;

        foreach (Node part in GetChildren())
        {
            if (part is Node3D shown && part != streak && part != wake && part != fume && part != light && (part != body || serpent is null))
            {
                shown.Visible = false;
            }
        }

        SetProcess(true);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        leaving += (float)delta;
        float share = Math.Clamp(leaving / fade, 0, 1);

        if (streak is not null)
        {
            kit.Age(streak, share);
        }

        if (serpent is not null)
        {
            kit.Age(serpent, share);
        }

        if (light is not null)
        {
            light.LightEnergy = energy * (1 - share) * (1 - share);
        }

        if (leaving >= MathF.Max(fade, wake is null && fume is null ? 0 : 1.1f))
        {
            QueueFree();
        }
    }

    private void Model(string name, float size, Basis turned, float behind = 0)
    {
        MeshInstance3D model = kit.Assets.Model(name);
        model.Transform = new Transform3D(turned.Scaled(Vector3.One * size), new Vector3(0, 0, behind));
        model.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        body.AddChild(model);
    }

    private void Orb(float size, float brightness, float wild, float core, float stream, float cover)
    {
        MeshInstance3D orb = kit.Sprite(kit.Card, "Orb");
        orb.Scale = Vector3.One * size;
        kit.Paint(orb, kit.Dense(definition.Color, brightness, cover));
        kit.Shape(orb, new Vector4(wild, seed + rings.Count + GetChildCount(), core, stream));
        AddChild(orb);
    }

    private void Halo(float radius, float brightness, float rays)
    {
        MeshInstance3D halo = kit.Sprite(kit.Card, "Flash");
        halo.Scale = Vector3.One * (radius * 2);
        kit.Paint(halo, kit.Glow(definition.Color, brightness));
        kit.Shape(halo, new Vector4(rays, seed * 0.1f, 0.25f, 0));
        AddChild(halo);
    }

    private void Shell(float radius, float brightness)
    {
        MeshInstance3D shell = kit.Sprite(kit.Globe, "Shell", 0.2f);
        shell.Scale = Vector3.One * radius;
        kit.Paint(shell, kit.Glow(definition.Color, brightness));
        kit.Shape(shell, new Vector4(2.5f, seed, 0.5f, 0.06f));
        AddChild(shell);
    }

    private void Streak(float length, float width, float noise, float brightness, float core, float stream = 1.2f, float cover = 0)
    {
        streak = kit.Sprite(kit.Strip, "Streak", 0.5f);
        reach = new Vector2(length, width);
        kit.Paint(streak, kit.Dense(definition.Color, brightness, cover));
        kit.Shape(streak, new Vector4(noise, seed, stream, core));
        AddChild(streak);
    }

    private void Crescent(float size, float brightness, float fill, float behind, float bank)
    {
        MeshInstance3D blade = kit.Sprite(kit.Crescent, "Crescent", 0.2f);
        blade.Transform = new Transform3D(new Basis(Vector3.Back, bank).Scaled(Vector3.One * size), new Vector3(0, 0, behind));
        kit.Paint(blade, kit.Glow(definition.Color, brightness));
        kit.Shape(blade, new Vector4(fill, seed + behind, 1.5f, 1));
        body.AddChild(blade);
    }

    private void Rings(int count, float radius, float brightness)
    {
        for (int index = 0; index < count; index++)
        {
            MeshInstance3D ring = kit.Sprite(kit.Card, "Ring", 0.2f);
            ring.Scale = Vector3.One * (radius * 2);
            kit.Paint(ring, kit.Glow(definition.Color, brightness));
            kit.Shape(ring, new Vector4(0.25f, 0.09f, seed + index, 0.12f));
            body.AddChild(ring);
            rings.Add(ring);
        }
    }

    private void Serpent(float brightness)
    {
        serpent = kit.Sprite(kit.Serpent, "Serpent", 1.2f);
        Color color = definition.Color;
        Color linear = color.SrgbToLinear();
        kit.Paint(serpent, new Vector4(linear.R * brightness, linear.G * brightness, linear.B * brightness, 0.3f));
        kit.Shape(serpent, new Vector4(0.46f, seed, 9, 10));
        body.AddChild(serpent);
    }

    private void Wake(BurstStyle style, Vector4 start, Vector4 end)
    {
        wake = new BurstEmitter(kit, style, true) { Emitting = true };
        wake.Tint(start, end);
        AddChild(wake);
    }

    private void Fume(Color color, float cover)
    {
        fume = new BurstEmitter(kit, kit.Styles.Fume, true) { Emitting = true };
        fume.Tint(kit.Cover(color, cover), kit.Cover(color, 0));
        AddChild(fume);
    }

    private void Light(float brightness, float range)
    {
        energy = brightness;
        light = new OmniLight3D { LightColor = definition.Color, LightEnergy = brightness, OmniRange = range, OmniAttenuation = 1.4f, ShadowEnabled = false, LightVolumetricFogEnergy = 1.5f };
        AddChild(light);
    }
}
