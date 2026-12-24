namespace Markwardt.CombatSim;

/// <summary>
/// Shows a fighter standing at ease with what was chosen for it, on a small lit stage of its own. The picture is drawn at the
/// size of the window rather than that of the layout, so that it stays sharp however the interface is stretched.
/// </summary>
internal sealed partial class FighterPreview : Control
{
    /// <summary>Sets up the stage.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="content">The game content.</param>
    /// <param name="art">What the body is built from.</param>
    public FighterPreview(UiKit ui, IGameContent content, FighterArt art)
    {
        this.ui = ui;
        view = new FighterView(new ModelKit(), content, art);
        CustomMinimumSize = new Vector2(280, 320);
        MouseDefaultCursorShape = CursorShape.Drag;
        Node3D scene = new();
        Vector3 eye = new(0, eyeHeight + 0.25f, -eyeDistance);
        Camera3D camera = new() { Fov = lens, Near = 0.2f, Far = 40, Transform = new Transform3D(Basis.LookingAt(new Vector3(0, eyeHeight, 0) - eye), eye) };
        scene.AddChild(camera);
        scene.AddChild(view);
        scene.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.ClearColor,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.56f, 0.66f, 0.72f),
                AmbientLightEnergy = 1.1f,
                TonemapMode = Godot.Environment.ToneMapper.Agx,
                TonemapWhite = 5
            }
        });

        // A cool light from the front, as under the clouds of the valley, and a warm one from behind, as from a lantern.
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, 205, 0), LightColor = new Color(0.84f, 0.92f, 1), LightEnergy = 2.7f, ShadowEnabled = true });
        scene.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-18, -35, 0), LightColor = new Color(1, 0.68f, 0.4f), LightEnergy = 2.8f });
        stage.AddChild(scene);
        AddChild(stage);
        AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        picture.Texture = stage.GetTexture();
        VisibilityChanged += Wake;
        Resized += QueueRedraw;
    }

    private readonly UiKit ui;
    private readonly SubViewport stage = new()
    {
        OwnWorld3D = true,
        TransparentBg = true,
        Msaa3D = Viewport.Msaa.Msaa4X,
        Size = new Vector2I(480, 600),
        RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
    };

    private readonly TextureRect picture = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
    private readonly FighterView view;
    private readonly FighterState state = new() { Health = 100, Grounded = true };
    private readonly float eyeHeight = 0.92f;
    private readonly float eyeDistance = 4.5f;
    private readonly float lens = 30;
    private double tick;
    private double time;
    private float turn = 0.4f;
    private bool isTurned;

    /// <summary>Changes what the fighter is and carries.</summary>
    /// <param name="loadout">The class and weapons.</param>
    /// <param name="slot">Which of the two weapons is in hand, 0 or 1.</param>
    public void Dress(Loadout loadout, int slot)
    {
        state.Class = loadout.Class;
        state.Primary = loadout.Primary;
        state.Secondary = loadout.Secondary;
        state.Slot = slot;
    }

    /// <inheritdoc />
    public override void _Ready()
        => Wake();

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        float scale = Math.Clamp(GetViewport().GetFinalTransform().Scale.X, 0.5f, 3);
        Vector2I wanted = new((int)MathF.Round(Size.X * scale), (int)MathF.Round(Size.Y * scale));

        if (wanted.X >= 16 && wanted.Y >= 16 && stage.Size != wanted)
        {
            stage.Size = wanted;
        }

        time += delta;
        tick += delta * SimTime.TicksPerSecond;
        float sway = isTurned ? 0 : 0.14f * MathF.Sin((float)time * 0.45f);
        view.Show(new ShownFighter(1, state, Vector3.Zero, turn + sway, tick, false), (float)delta);
    }

    /// <inheritdoc />
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } motion)
        {
            turn = Heading.Wrap(turn + (motion.Relative.X * 0.012f));
            isTurned = true;
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        // The feet stand this far below the middle of the picture, by the lens of the camera.
        float height = 2 * eyeDistance * MathF.Tan(Mathf.DegToRad(lens / 2));
        Vector2 feet = new(Size.X / 2, Size.Y * (0.5f + (eyeHeight / height)));
        float metre = Size.Y / height;
        ui.Paint.Glow(this, new Vector2(Size.X / 2, Size.Y * 0.46f), new Vector2(metre * 1.25f, Size.Y * 0.52f), new Color(0.56f, 0.7f, 0.74f, 0.2f), new Color(0.56f, 0.7f, 0.74f, 0));
        ui.Paint.Glow(this, feet, new Vector2(metre * 0.95f, metre * 0.2f), ui.Night with { A = 0.85f }, ui.Night with { A = 0 });
        Vector2[] rim = [.. Enumerable.Range(0, 49).Select(step => feet + (new Vector2(MathF.Cos(step * MathF.Tau / 48), MathF.Sin(step * MathF.Tau / 48)) * new Vector2(metre * 0.78f, metre * 0.16f)))];
        DrawPolyline(rim, ui.Lantern with { A = 0.26f }, 1.2f, true);
    }

    // The stage is only drawn while someone can see it.
    private void Wake()
        => stage.RenderTargetUpdateMode = IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
}
