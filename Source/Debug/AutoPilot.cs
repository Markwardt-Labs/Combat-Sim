namespace Markwardt.CombatSim;

/// <summary>
/// Plays scripted scenarios through the real input and writes pictures of them, to check the game without hands or a display.
/// </summary>
/// <param name="main">The game.</param>
/// <param name="options">The launch options.</param>
/// <param name="content">The game content.</param>
internal sealed partial class AutoPilot(Main main, LaunchOptions options, IGameContent content) : Node
{
    private readonly StringName[] actions = [ActionKeys.Light, ActionKeys.Light, ActionKeys.Light, ActionKeys.Heavy, ActionKeys.Dodge, ActionKeys.Skill1, ActionKeys.Light, ActionKeys.Heavy, ActionKeys.Jump, ActionKeys.Light, ActionKeys.Grab, ActionKeys.Special, ActionKeys.Swap, ActionKeys.Block, ActionKeys.Skill2, ActionKeys.Blade, ActionKeys.Skill3, ActionKeys.Ultimate];

    /// <inheritdoc />
    public override async void _Ready()
    {
        DirAccess.MakeDirRecursiveAbsolute(options.Out);

        switch (options.Auto)
        {
            case "menu":
                await Wait(0.6);
                await Shoot("menu");
                break;

            case "gallery":
                await ShowGallery();
                break;

            case "moves":
                await ShowMoves();
                break;

            case "states":
                await ShowStates();
                break;

            case "fight":
                await Fight();
                break;

            default:
                GD.PrintErr($"There is no scenario '{options.Auto}'.");
                break;
        }

        GetTree().Quit();
    }

    // Every class in a row, each with one of the weapons, seen from the front and from behind.
    private async Task ShowGallery()
    {
        (Node3D stage, Camera3D camera) = SetStage(new Vector3(0, 1.5f, -6.2f), 0);
        ModelKit kit = new();
        PoseBook book = new();

        foreach (WeaponDefinition weapon in content.Weapons)
        {
            ClassDefinition kind = content.Classes[(int)weapon.Kind % content.Classes.Count];
            int place = (int)weapon.Kind % 5;
            FighterView view = new(kit, content, book) { };
            stage.AddChild(view);
            FighterState state = new() { Class = kind.Kind, Primary = weapon.Kind, Health = 100, ActionTick = 0 };
            Vector3 spot = new((place - 2) * 1.7f, 0, (int)weapon.Kind < 5 ? 0 : 2.2f);

            for (int frame = 0; frame < 20; frame++)
            {
                view.Show(new ShownFighter(1, state, spot, 0, 100, false), 0.05f);
            }
        }

        await Wait(0.3);
        await Shoot("gallery_front");
        camera.Position = new Vector3(0, 1.9f, 8.5f);
        camera.RotationDegrees = new Vector3(-5, 0, 0);
        await Shoot("gallery_back");
    }

    // One weapon's moves as a film strip: rows of moves, columns of moments.
    private async Task ShowMoves()
    {
        (Node3D stage, Camera3D camera) = SetStage(new Vector3(0, 9.5f, -15), 0);
        camera.RotationDegrees = new Vector3(-24, 180, 0);
        camera.Fov = 33;
        ModelKit kit = new();
        PoseBook book = new();
        string[] keys = (options.Moves ?? "katana.light1,katana.light2,katana.finisher,katana.launcher,katana.light4").Split(',');

        for (int row = 0; row < keys.Length; row++)
        {
            MoveDefinition move = content.Move(keys[row]);
            WeaponKind weapon = content.Weapons.FirstOrDefault(candidate => candidate.Light.Key.Split('.')[0] == keys[row].Split('.')[0])?.Kind ?? WeaponKind.Katana;

            for (int column = 0; column < 7; column++)
            {
                FighterView view = new(kit, content, book);
                stage.AddChild(view);
                FighterState state = new() { Class = (ClassKind)(row % 6), Primary = weapon, Health = 100, Action = FighterAction.Move, MoveId = move.Id };
                int first = move.Hits.Count > 0 ? move.Hits[0].Start : 14;
                float moment = column < 3 ? first * column / 3f : first + ((move.Duration - first) * (column - 3) / 4f);
                Vector3 spot = new((3 - column) * 1.9f, 0, row * 2.4f);

                for (int frame = 0; frame <= 24; frame++)
                {
                    view.Show(new ShownFighter(1, state, spot, 0.5f, moment * frame / 24, false), 1 / 40f);
                }
            }
        }

        await Shoot($"moves_{keys[0].Split('.')[0]}");
    }

    // What happens to a fighter besides attacking: rows of states, columns of moments.
    private async Task ShowStates()
    {
        (Node3D stage, Camera3D camera) = SetStage(new Vector3(0, 9.5f, -15), 0);
        camera.RotationDegrees = new Vector3(-24, 180, 0);
        camera.Fov = 33;
        ModelKit kit = new();
        PoseBook book = new();
        FighterAction[][] rows =
        [
            [FighterAction.Block, FighterAction.Parried, FighterAction.GuardBroken, FighterAction.Stagger, FighterAction.Swap, FighterAction.GetUp, FighterAction.Dropping],
            [FighterAction.Dodge, FighterAction.Dodge, FighterAction.Dodge, FighterAction.Dodge, FighterAction.WallRun, FighterAction.WallRun, FighterAction.WallRun],
            [FighterAction.Launched, FighterAction.Launched, FighterAction.Knockdown, FighterAction.Knockdown, FighterAction.Dead, FighterAction.Dead, FighterAction.Grabbing],
            [FighterAction.None, FighterAction.None, FighterAction.None, FighterAction.None, FighterAction.None, FighterAction.None, FighterAction.Grabbed]
        ];

        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < 7; column++)
            {
                FighterView view = new(kit, content, book);
                stage.AddChild(view);
                FighterAction action = rows[row][column];
                bool isRunning = action == FighterAction.None && column > 1;
                Vector3 velocity = isRunning ? new Vector3(0, 0, column == 5 ? 5 : -6.5f - column) : new Vector3(0, action is FighterAction.Launched ? 4 - (column * 6) : 0, action == FighterAction.Dodge ? -9 : 0);
                FighterState state = new() { Class = (ClassKind)(column % 6), Primary = (WeaponKind)(column % 10), Health = 100, Action = action, Velocity = velocity, Grounded = action is not (FighterAction.Launched or FighterAction.WallRun or FighterAction.Dropping), MotionYaw = column * MathF.PI / 2, ActionEnd = 30 };
                Vector3 spot = new((3 - column) * 1.9f, action == FighterAction.Launched ? 0.7f : 0, row * 2.6f);

                for (int frame = 0; frame <= 24 + column; frame++)
                {
                    view.Show(new ShownFighter(1, state, spot, 0.5f, (6 + (column * 3)) * frame / 24.0, false), 1 / 40f);
                }
            }
        }

        await Shoot("states");
    }

    private async Task Fight()
    {
        if (options.Join is { } address)
        {
            main.Join(address, options.Name ?? "Tester");
        }
        else
        {
            main.Host(options.Port ?? 0, options.Bots ?? 7, options.Seed ?? 3, options.Name ?? "Tester");
        }

        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        await Wait(1.5);
        Press(ActionKeys.Lock, true);
        await Wait(0.05);
        Press(ActionKeys.Lock, false);
        Press(ActionKeys.Forward, true);
        Press(ActionKeys.Scores, true);
        await Wait(0.2);
        await Shoot("fight_scores");
        Press(ActionKeys.Scores, false);

        for (int step = 0; step < 90 && main.Screen is not null; step++)
        {
            FaceNearest();
            StringName action = actions[step % actions.Length];
            Press(action, true);
            await Wait(action == ActionKeys.Block ? 0.4 : 0.06);
            Press(action, false);
            await Wait(0.22);

            if (step % 6 == 5)
            {
                await Shoot($"fight_{options.Name}{step / 6:00}");
            }
        }

        if (main.Screen is { } screen)
        {
            GD.Print($"Corrections {screen.Client.Prediction?.Corrections}, ping {screen.Client.Stats.Ping:0.0} ms, {screen.Client.Stats.DownRate:0.0} KiB/s down, {Engine.GetFramesPerSecond()} fps");
            GD.Print($"Frame {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0} ms, drawing {RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()):0.0} ms, card {RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()):0.0} ms, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} calls");
            Press(ActionKeys.Forward, false);
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true });
            await Wait(0.3);
            await Shoot("fight_menu");
        }

        main.Leave("");
        await Wait(0.2);
    }

    // Runs after whoever is closest, as a player would.
    private void FaceNearest()
    {
        if (main.Screen is not { } screen)
        {
            return;
        }

        foreach (ShownFighter own in screen.Shown.Where(fighter => fighter.IsOwn))
        {
            foreach (ShownFighter enemy in screen.Shown.Where(fighter => !fighter.IsOwn && fighter.State.IsAlive).OrderBy(fighter => fighter.Position.DistanceTo(own.Position)).Take(1))
            {
                screen.Camera.Face(Heading.Of(enemy.Position - own.Position));
            }
        }
    }

    private (Node3D Stage, Camera3D Camera) SetStage(Vector3 place, float yaw)
    {
        foreach (Node child in main.GetChildren().Where(child => child is MainMenu))
        {
            child.QueueFree();
        }

        Node3D stage = new();
        AddChild(stage);
        Camera3D camera = new() { Position = place, RotationDegrees = new Vector3(-6, 180 + yaw, 0), Fov = 60 };
        stage.AddChild(camera);
        camera.MakeCurrent();
        stage.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-45, 150, 0), ShadowEnabled = true });
        stage.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.35f, 0.38f, 0.42f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.5f } });
        stage.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(60, 60) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.48f) } });
        return (stage, camera);
    }

    private void Press(StringName action, bool isDown)
    {
        if (isDown)
        {
            Input.ActionPress(action);
        }
        else
        {
            Input.ActionRelease(action);
        }
    }

    private async Task Wait(double seconds)
        => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private async Task Shoot(string name)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string path = $"{options.Out.TrimEnd('/')}/{name}.png";
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"Wrote {Godot.ProjectSettings.GlobalizePath(path)}");
    }
}
