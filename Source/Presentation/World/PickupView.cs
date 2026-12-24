namespace Markwardt.CombatSim;

/// <summary>Shows a pickup: what it gives hovers and turns over a low plinth in a glow of its color, with motes rising from it, and thins to a ghost over a closing ring while it is spent. What a fallen fighter leaves behind shows as a small flame of the same color instead.</summary>
internal sealed partial class PickupView : EntityView
{
    /// <summary>Builds the picture of a pickup.</summary>
    /// <param name="shared">What the views share.</param>
    /// <param name="state">The pickup.</param>
    public PickupView(ModelKit shared, PickupState state)
    {
        kit = shared.Effects();
        this.state = state;
        tone = kit.Tone(state.Kind);
        hover = state.IsEssence ? 0.4f : 0.44f;
        glow = state.IsEssence ? 1.6f : 1.3f;
        AddChild(item);
        halo = kit.Sprite(kit.Card, "Flash");
        halo.Position = new Vector3(0, state.IsEssence ? 0.22f : 0.36f, 0);
        halo.Scale = Vector3.One * (state.IsEssence ? 0.9f : 1.7f);
        kit.Shape(halo, new Vector4(0, seed, 0.15f, 0));
        item.AddChild(halo);
        motes = new BurstEmitter(kit, kit.Styles.Drift, true) { Position = new Vector3(0, hover + 0.15f, 0), AmountRatio = state.IsEssence ? 0.5f : 1 };
        motes.Tint(kit.Glow(kit.Hot(tone, 0.4f), 3.5f), kit.Glow(tone, 0.9f));
        AddChild(motes);

        if (state.IsEssence)
        {
            Flame(new Vector3(0, -0.12f, 0), 0.42f, 0.66f, tone, 2);
            return;
        }

        AddChild(new MeshInstance3D { Mesh = kit.Plinth, MaterialOverride = kit.Assets.Material("CarvedStone") });
        model = kit.Assets.Model(state.Kind switch
        {
            PickupKind.Health => "Weapons/PickupHealth",
            PickupKind.Mana => "Weapons/PickupMana",
            _ => "Weapons/PickupFury"
        });
        model.Scale = Vector3.One * 1.45f;
        item.AddChild(model);
        pool = Mark("GroundWave", 1.35f, new Vector4(0, 0.5f, seed, 0.6f));
        kit.Age(pool, 0.3f);
        dial = Mark("ZoneMark", 1.05f, new Vector4(0, 0, 0, 1));
        light = new OmniLight3D { Position = new Vector3(0, 1.1f, 0), LightColor = tone, LightEnergy = 0, OmniRange = 5.5f, OmniAttenuation = 1.4f, ShadowEnabled = false, LightVolumetricFogEnergy = 1.5f };
        AddChild(light);

        if (state.Kind == PickupKind.Fury)
        {
            Flame(new Vector3(0.05f, 0.42f, 0), 0.5f, 0.75f, new Color(1, 0.5f, 0.14f), 3.2f);
            Flame(new Vector3(-0.08f, 0.4f, 0.04f), 0.4f, 0.55f, new Color(1, 0.5f, 0.14f), 2.6f);
        }
    }

    private readonly EffectKit kit;
    private readonly Color tone;
    private readonly Node3D item = new();
    private readonly MeshInstance3D halo;
    private readonly BurstEmitter motes;
    private readonly List<MeshInstance3D> flames = [];
    private readonly float seed = GD.Randf() * 10;
    private readonly float hover;
    private readonly float glow;
    private PickupState state;
    private int[]? seen;
    private MeshInstance3D? model;
    private MeshInstance3D? pool;
    private MeshInstance3D? dial;
    private OmniLight3D? light;
    private double before = double.NaN;
    private double waitFrom;
    private int waitFor = -1;
    private float ready;
    private float pop = 1;
    private float leaving = -1;

    /// <inheritdoc />
    public override void _Ready()
        => SetProcess(false);

    /// <inheritdoc />
    public override void Show(EntityRecord record, double tick)
    {
        if (!ReferenceEquals(seen, record.Values))
        {
            seen = record.Values;
            state = PickupState.Read(record.Values);
        }

        float delta = double.IsNaN(before) ? 0 : (float)Math.Clamp((tick - before) * SimTime.Delta, 0, 0.1);
        float time = (float)tick * SimTime.Delta;
        bool isReady = tick >= state.ReadyTick;
        before = tick;
        Position = state.Position;

        // How long the wait is in all is not told, so it counts from when the pickup was first seen spent.
        if (!isReady && waitFor != state.ReadyTick)
        {
            waitFor = state.ReadyTick;
            waitFrom = tick;
        }

        if (isReady && ready < 1 && pop >= 1 && waitFor >= 0)
        {
            pop = 0;
            waitFor = -1;
        }

        ready = Math.Clamp(ready + ((isReady ? delta : -delta) * 3), 0, 1);
        pop = MathF.Min(1, pop + (delta / 0.45f));
        float burst = (1 - pop) * (1 - pop);
        float beat = 0.88f + (0.12f * MathF.Sin((time * 2.6f) + seed));
        float size = state.IsEssence ? 0.35f + (0.65f * ready) : 1;
        item.Position = new Vector3(0, hover + (0.06f * MathF.Sin((time * 1.7f) + seed)), 0);
        item.Rotation = new Vector3(0, time * 0.7f, 0);
        item.Scale = Vector3.One * size;
        halo.Visible = ready > 0.01f;
        halo.Scale = Vector3.One * ((state.IsEssence ? 0.9f : 1.7f) * (1 + (1.3f * burst)));
        kit.Paint(halo, kit.Glow(tone, glow * ready * beat * (1 + (3 * burst))));

        if (motes.Emitting != isReady)
        {
            motes.Emitting = isReady;
        }

        for (int index = 0; index < flames.Count; index++)
        {
            kit.Age(flames[index], 1 - ready);
        }

        if (model is null || pool is null || dial is null || light is null)
        {
            return;
        }

        float wait = isReady ? 1 : (float)Math.Clamp((tick - waitFrom) / Math.Max(1, state.ReadyTick - waitFrom), 0, 1);
        kit.Fade(model, Mathf.Lerp(0.24f, 1, ready));
        pool.Visible = ready > 0.01f;
        kit.Paint(pool, kit.Glow(tone, 1.1f * ready * beat));
        dial.Visible = ready < 0.99f;
        kit.Paint(dial, kit.Glow(tone, 1.3f));
        kit.Age(dial, wait * 0.92f);
        kit.Shape(dial, new Vector4(0, 0, burst, 1 - ready));
        light.Visible = ready > 0.01f;
        light.LightEnergy = 1.2f * ready * beat * (1 + (2.5f * burst));
    }

    /// <inheritdoc />
    public override void Leave()
    {
        leaving = 0;
        motes.Emitting = false;
        SetProcess(true);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        leaving += (float)delta;
        float left = Math.Clamp(1 - (leaving / 0.3f), 0, 1);
        item.Scale = Vector3.One * MathF.Max(left, 0.001f);

        if (light is not null)
        {
            light.LightEnergy *= left;
        }

        if (leaving >= 1.5f)
        {
            QueueFree();
        }
    }

    private void Flame(Vector3 place, float width, float height, Color color, float brightness)
    {
        MeshInstance3D flame = kit.Sprite(kit.Column, "Wisp");
        flame.Transform = new Transform3D(new Basis(Vector3.Right * width, Vector3.Up * height, Vector3.Back * width), place);
        kit.Paint(flame, kit.Glow(color, brightness));
        kit.Shape(flame, new Vector4(seed + flames.Count, 1.5f, 0.36f, 0.45f));
        item.AddChild(flame);
        flames.Add(flame);
    }

    // The room of the mark is low, so that it lies on the ground around the plinth and not over the plinth itself.
    private MeshInstance3D Mark(string shader, float radius, Vector4 look)
    {
        MeshInstance3D mark = kit.Sprite(kit.Box, shader, 0.2f);
        mark.Position = new Vector3(0, 0.02f, 0);
        mark.Scale = new Vector3(radius, 0.16f, radius);
        kit.Shape(mark, look);
        AddChild(mark);
        return mark;
    }
}
