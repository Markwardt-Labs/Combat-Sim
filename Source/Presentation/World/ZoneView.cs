namespace Markwardt.CombatSim;

/// <summary>Shows a zone: the warning it writes on the ground, with a ring that closes in as the strike comes near, and what gathers over it until then. A hammer of light comes down for a judgement, a burning rock falls for a meteor, charms hang around a seal of thunder, a whirlwind with a dragon in it wanders as a storm, and spikes of rock break out of the ground in an upheaval. The burst of each strike itself is an effect of its own.</summary>
internal sealed partial class ZoneView : EntityView
{
    /// <summary>Builds the picture of a kind of zone.</summary>
    /// <param name="shared">What the views share.</param>
    /// <param name="definition">The kind.</param>
    /// <param name="arena">The map it lies on.</param>
    public ZoneView(ModelKit shared, ZoneDefinition definition, Arena arena)
    {
        kit = shared.Effects();
        this.definition = definition;
        this.arena = arena;
        float reach = definition.Radius;
        figure = definition.Kind switch
        {
            ZoneKind.Judgement => new Vector4(4, 0, 0, 0),
            ZoneKind.ThunderSeal => new Vector4(8, 0, 0, 0),
            ZoneKind.DragonStorm => new Vector4(0, 2.2f, 0, 0),
            ZoneKind.Upheaval => new Vector4(3, 0, 0, 0),
            _ => new Vector4(0, 0, 0, 0)
        };
        mark = kit.Sprite(kit.Box, "ZoneMark", 0.2f);
        mark.Scale = new Vector3(reach * 1.12f, 1 + (reach * 0.3f), reach * 1.12f);
        Color linear = definition.Color.SrgbToLinear();
        kit.Paint(mark, new Vector4(linear.R * 1.6f, linear.G * 1.6f, linear.B * 1.6f, 0.3f));
        kit.Shape(mark, figure);
        AddChild(mark);
        light = new OmniLight3D { Position = new Vector3(0, 1.6f, 0), LightColor = definition.Color, LightEnergy = 0, OmniRange = 4 + (reach * 2), OmniAttenuation = 1.4f, ShadowEnabled = false, LightVolumetricFogEnergy = 1.5f };
        AddChild(light);

        switch (definition.Kind)
        {
            case ZoneKind.Judgement:
                striker = Part(kit.Hammer, "Construct", this, 1.2f, kit.Dense(definition.Color, 1.2f, 0.2f), new Vector4(0, seed, 1, 0.08f), 2);
                Stream(kit.Styles.Drift, new Vector3(0, 0.3f, 0), reach * 1.3f, kit.Glow(kit.Hot(definition.Color), 4), kit.Glow(definition.Color, 1));
                break;

            case ZoneKind.Meteor:
                BuildMeteor();
                break;

            case ZoneKind.ThunderSeal:
                BuildSeal(reach);
                break;

            case ZoneKind.DragonStorm:
                BuildStorm(reach, linear);
                break;

            case ZoneKind.Upheaval:
                BuildSpikes(reach);
                break;
        }
    }

    private readonly EffectKit kit;
    private readonly ZoneDefinition definition;
    private readonly Arena arena;
    private readonly MeshInstance3D mark;
    private readonly OmniLight3D light;
    private readonly List<Node3D> parts = [];
    private readonly List<BurstEmitter> streams = [];
    private readonly List<Vector3> scales = [];
    private readonly Vector3 fall = new(8, 30, 5);
    private readonly Vector4 figure;
    private readonly float seed = GD.Randf() * 10;
    private readonly float settle = 20;
    private ZoneState state = new();
    private int[]? seen;
    private Node3D? striker;
    private Vector3 last;
    private float leaving = -1;
    private float left;
    private bool hasShown;

    /// <inheritdoc />
    public override void _Ready()
        => SetProcess(false);

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        if (!ReferenceEquals(seen, record.Values))
        {
            seen = record.Values;
            state = ZoneState.Read(record.Values);
        }

        float age = (float)Math.Max(0, tick - state.Tick);
        Vector3 place = state.At(state.Tick + age, definition.Speed);
        Position = place with { Y = definition.Speed > 0 ? arena.Floor(place + new Vector3(0, 1, 0)) : place.Y };
        float progress = Math.Clamp(age / definition.Delay, 0, 1);
        float end = definition.Delay + definition.Duration;
        bool isLasting = definition.Duration > 0;

        // A zone that strikes more than once counts down to each strike anew.
        float since = age < definition.Delay ? 1000 : isLasting && age <= end ? (age - definition.Delay) % definition.Interval : age - definition.Delay;
        float flash = Math.Clamp(1 - (since / 14), 0, 1);
        float near = age < definition.Delay || !isLasting || definition.Interval < 24 || age > end ? progress : since / definition.Interval;
        left = Math.Clamp(1 - ((age - end) / settle), 0, 1) * Math.Clamp(age / 5, 0, 1);
        kit.Age(mark, near);
        kit.Shape(mark, new Vector4(figure.X, figure.Y, flash, left));
        float time = age * SimTime.Delta;

        switch (definition.Kind)
        {
            case ZoneKind.Judgement:
                Judge(progress, age);
                break;

            case ZoneKind.Meteor:
                Fall(progress, age, time);
                break;

            case ZoneKind.ThunderSeal:
                Seal(progress, time, flash);
                break;

            case ZoneKind.DragonStorm:
                Storm(progress, time);
                break;

            case ZoneKind.Upheaval:
                Heave(age, flash);
                break;
        }

        last = striker?.GlobalPosition ?? GlobalPosition;
        hasShown = true;
    }

    /// <inheritdoc />
    public override void Leave()
    {
        leaving = 0;

        foreach (BurstEmitter stream in streams)
        {
            stream.Emitting = false;
        }

        SetProcess(true);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        leaving += (float)delta;
        float rest = Math.Clamp(1 - (leaving / 0.25f), 0, 1) * left;
        kit.Shape(mark, new Vector4(figure.X, figure.Y, 0, rest));
        light.LightEnergy *= rest;

        // The spikes of an upheaval stand for as long as their zone and then sink back into the ground.
        if (definition.Kind == ZoneKind.Upheaval)
        {
            float sunk = Math.Clamp((leaving - 0.45f) / 0.7f, 0, 1);

            for (int index = 0; index < parts.Count; index++)
            {
                parts[index].Position = parts[index].Position with { Y = -scales[index].Y * sunk * sunk };
            }
        }
        else
        {
            foreach (Node3D part in parts)
            {
                part.Visible = false;
            }
        }

        if (leaving >= 1.5f)
        {
            QueueFree();
        }
    }

    private void Judge(float progress, float age)
    {
        if (striker is not MeshInstance3D hammer)
        {
            return;
        }

        // It hangs over the place, leaning and turning so that its shape shows from every side, and comes down faster and faster until its head meets the ground flat as the strike lands. It lands an eighth of a turn off the way the zone faces, so that neither whoever called it nor whoever stands beside them sees its head end on.
        float gone = Math.Clamp((age - definition.Delay) / 8, 0, 1);
        hammer.Position = new Vector3(0, 7 * (1 - (progress * progress * progress)), 0);
        hammer.Rotation = new Vector3(0, state.Yaw + (MathF.PI / 4) + ((1 - progress) * (1 - progress) * 7), 0.8f * (1 - MathF.Pow(progress, 6)));
        hammer.Visible = gone < 1;
        kit.Shape(hammer, new Vector4(Mathf.SmoothStep(0, 0.3f, progress) * (1 - gone), seed, 1, 0.08f));
        Flow(age < definition.Delay);
        light.LightEnergy = (1 + (4 * progress * progress)) * (1 - gone) * left;
    }

    private void Fall(float progress, float age, float time)
    {
        if (striker is null)
        {
            return;
        }

        bool isFalling = age < definition.Delay;
        striker.Position = fall * (1 - progress);
        striker.Visible = isFalling;
        parts[0].Rotation = new Vector3(time * 2.1f, time * 1.3f, seed);
        Flow(isFalling && hasShown);
        Vector3 step = hasShown && isFalling ? striker.GlobalPosition - last : Vector3.Zero;

        foreach (BurstEmitter stream in streams)
        {
            stream.Follow(step.LengthSquared() < 100 ? step : Vector3.Zero);
        }

        light.Position = striker.Position;
        light.LightEnergy = isFalling ? 7 * (0.85f + (0.15f * MathF.Sin(time * 27))) * left : 0;
    }

    private void Seal(float progress, float time, float flash)
    {
        float reach = definition.Radius * 0.92f;

        for (int index = 0; index < 4; index++)
        {
            float angle = seed + (index * MathF.PI / 2) + (time * 0.45f);
            Node3D charm = parts[index];
            charm.Position = new Vector3(MathF.Cos(angle) * reach, (1.35f * Mathf.SmoothStep(0, 0.6f, progress)) + (0.08f * MathF.Sin((time * 2.2f) + index)), MathF.Sin(angle) * reach);
            charm.Rotation = new Vector3(0, -angle + (MathF.PI / 2), 0);
            charm.Scale = Vector3.One * MathF.Max(0.001f, left);
        }

        // An arc jumps between two of the charms, or from one of them to the ground, and is gone again within a few pictures.
        for (int index = 4; index < parts.Count; index++)
        {
            float beat = (time * (4.5f + index)) + (index * 0.37f);
            int jump = (int)MathF.Floor(beat);
            Vector3 from = parts[(jump + index) % 4].Position;
            Vector3 to = (jump + index) % 3 == 0 ? new Vector3(0, 0.05f, 0) : parts[(jump + index + 1 + (jump % 2)) % 4].Position;
            Vector3 along = to - from;
            Vector3 side = along.Cross(Vector3.Up).Normalized();
            parts[index].Visible = left > 0 && progress > 0.35f && along.LengthSquared() > 0.01f;
            parts[index].Transform = new Transform3D(new Basis(side * 0.9f, along, side.Cross(along.Normalized()) * 0.9f), from);
            kit.Age((MeshInstance3D)parts[index], (beat - jump) * 0.8f);
        }

        light.LightEnergy = (0.9f + (0.4f * MathF.Sin(time * 23)) + (5 * flash)) * left * Mathf.SmoothStep(0, 0.6f, progress);
    }

    private void Storm(float progress, float time)
    {
        float strength = left * progress;

        for (int index = 0; index < parts.Count; index++)
        {
            parts[index].Visible = strength > 0;
            parts[index].Scale = scales[index] * new Vector3(1, 0.35f + (0.65f * strength), 1);
            kit.Age((MeshInstance3D)parts[index], 1 - strength);
        }

        Flow(strength > 0.5f);
        light.LightEnergy = (2.4f + (0.5f * MathF.Sin(time * 9))) * strength;
    }

    private void Heave(float age, float flash)
    {
        float up = Math.Clamp((age - definition.Delay) / 6, 0, 1);
        float risen = 1 - ((1 - up) * (1 - up) * (1 - up));

        for (int index = 0; index < parts.Count; index++)
        {
            parts[index].Visible = up > 0;
            parts[index].Position = parts[index].Position with { Y = -scales[index].Y * (1 - risen) };
            kit.Shape((MeshInstance3D)parts[index], new Vector4(0.04f + (0.35f * flash * flash), seed + index, 0.3f, 1));
        }

        light.LightEnergy = 2 * flash * left;
    }

    private void BuildMeteor()
    {
        striker = new Node3D();
        AddChild(striker);
        MeshInstance3D rock = Part(kit.Rock, "Meteor", striker, 1.6f, kit.Glow(definition.Color, 1.7f), new Vector4(1, seed, 1, 0), 2);
        rock.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        MeshInstance3D tail = Part(kit.Strip, "Streak", striker, 1, kit.Dense(definition.Color, 1.7f, 0.7f), new Vector4(1, seed, 2.4f, 0.3f), 12);
        Vector3 back = fall.Normalized();
        Vector3 side = back.Cross(Vector3.Right).Normalized();
        tail.Transform = new Transform3D(new Basis(back * 11, side * 4.4f, back.Cross(side) * 4.4f), Vector3.Zero);
        MeshInstance3D halo = Part(kit.Card, "Flash", striker, 6.5f, kit.Glow(definition.Color, 1), new Vector4(0, seed, 0.2f, 0), 2);
        halo.Position = Vector3.Zero;
        Stream(kit.Styles.Fume, Vector3.Zero, 2.6f, kit.Cover(new Color(0.07f, 0.06f, 0.055f), 0.34f), kit.Cover(new Color(0.07f, 0.06f, 0.055f), 0), striker);
        Stream(kit.Styles.Cinders, Vector3.Zero, 2.2f, kit.Glow(kit.Hot(definition.Color, 0.35f), 5), kit.Glow(kit.Deep(definition.Color), 0.8f), striker);
    }

    private void BuildSeal(float reach)
    {
        for (int index = 0; index < 4; index++)
        {
            Node3D charm = new();
            MeshInstance3D paper = kit.Assets.Model("Weapons/Talisman");
            paper.Transform = new Transform3D(new Basis(Vector3.Right, MathF.PI / 2).Scaled(Vector3.One * 2.6f), Vector3.Zero);
            paper.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            charm.AddChild(paper);
            MeshInstance3D halo = kit.Sprite(kit.Card, "Flash");
            halo.Scale = Vector3.One * 1.1f;
            kit.Paint(halo, kit.Glow(definition.Color, 1.6f));
            kit.Shape(halo, new Vector4(0.4f, seed + index, 0.3f, 0));
            charm.AddChild(halo);
            AddChild(charm);
            parts.Add(charm);
        }

        for (int index = 0; index < 3; index++)
        {
            Part(kit.Column, "Beam", this, 1, kit.Glow(kit.Hot(definition.Color), 3.2f), new Vector4(0.8f, seed + (index * 3.3f), 1, 0.08f), reach);
        }
    }

    private void BuildStorm(float reach, Color linear)
    {
        Part(kit.Funnel, "Vortex", this, 1, kit.Glow(definition.Color, 1.5f), new Vector4(1.5f, seed, 1, 1), 2);
        scales[^1] = new Vector3(reach * 0.95f, 7, reach * 0.95f);
        Part(kit.Funnel, "Vortex", this, 1, kit.Glow(kit.Hot(definition.Color), 2), new Vector4(-2.2f, seed + 3, 1.7f, 1), 2);
        scales[^1] = new Vector3(reach * 0.5f, 8, reach * 0.5f);

        for (int index = 0; index < 2; index++)
        {
            float turned = index * MathF.PI;
            MeshInstance3D dragon = Part(kit.Serpent, "Serpent", this, 1, new Vector4(linear.R * 2.4f, linear.G * 2.4f, linear.B * 2.4f, 0.1f), new Vector4(0.22f, seed + turned, 9, 7), 9);
            dragon.Position = new Vector3(0, 0.7f, 0);
            dragon.Rotation = new Vector3(0, turned, 0);
            kit.Coil(dragon, new Vector4(reach * 0.55f, 6 / (MathF.Tau * reach * 0.55f), 4.4f, 5.5f));
        }

        Color water = new(0.72f, 0.8f, 0.86f);
        Stream(kit.Styles.Whirl, new Vector3(0, 0.25f, 0), reach * 0.75f, kit.Cover(water, 0.3f, 2.4f), kit.Cover(water, 0.05f, 1.2f));
        Stream(kit.Styles.Haze, new Vector3(0, 0.3f, 0), reach * 0.9f, kit.Cover(definition.Color.Lerp(water, 0.6f), 0.13f), kit.Cover(water, 0));
    }

    private void BuildSpikes(float reach)
    {
        for (int index = 0; index < 8; index++)
        {
            float angle = seed + (index * 2.4f);
            float away = index == 0 ? 0 : reach * (0.35f + (0.5f * ((index * 0.37f) % 1)));
            float height = index == 0 ? 2.7f : 1.2f + (1.1f * ((index * 0.61f) % 1));
            MeshInstance3D spike = Part(kit.Spike(index), "Meteor", this, 1, kit.Glow(definition.Color, 1.6f), new Vector4(0.2f, seed + index, 0.3f, 1), 1);
            Vector3 lean = new(MathF.Cos(angle) * away * 0.16f, 1, MathF.Sin(angle) * away * 0.16f);
            Vector3 up = lean.Normalized();
            Vector3 side = up.Cross(Vector3.Forward).Normalized();
            spike.Transform = new Transform3D(new Basis(side * height * 1.25f, up * height, side.Cross(up) * height * 1.25f), new Vector3(MathF.Cos(angle) * away, -height, MathF.Sin(angle) * away));
            spike.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            spike.Visible = false;
            scales[^1] = new Vector3(1, height, 1);
        }
    }

    private MeshInstance3D Part(Mesh mesh, string shader, Node3D parent, float size, Vector4 tint, Vector4 look, float margin)
    {
        MeshInstance3D part = kit.Sprite(mesh, shader, margin);
        part.Scale = Vector3.One * size;
        kit.Paint(part, tint);
        kit.Shape(part, look);
        parent.AddChild(part);
        parts.Add(part);
        scales.Add(Vector3.One * size);
        return part;
    }

    private void Stream(BurstStyle style, Vector3 place, float size, Vector4 start, Vector4 end, Node3D? parent = null)
    {
        BurstEmitter stream = new(kit, style, true) { Position = place, Scale = Vector3.One * size };
        stream.Tint(start, end);
        (parent ?? this).AddChild(stream);
        streams.Add(stream);
    }

    private void Flow(bool isOn)
    {
        foreach (BurstEmitter stream in streams)
        {
            if (stream.Emitting != isOn)
            {
                stream.Emitting = isOn;
            }
        }
    }
}
