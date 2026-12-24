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
    private bool hasEntered;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        // A scenario that lost its game would otherwise wait forever for frames of a screen that is gone.
        if (hasEntered && main.Screen is null)
        {
            hasEntered = false;
            GD.PrintErr("The game ended before the scenario did.");
            GetTree().Quit(1);
        }
    }

    /// <inheritdoc />
    public override async void _Ready()
    {
        DirAccess.MakeDirRecursiveAbsolute(options.Out);

        switch (options.Auto)
        {
            case "menu":
                await ShowMenu();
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

            case "tour":
                await Tour();
                break;

            case "effects":
                await ShowEffects();
                break;

            default:
                GD.PrintErr($"There is no scenario '{options.Auto}'.");
                break;
        }

        GetTree().Quit();
    }

    // The title once the valley behind it stands, then every page behind it, and at last a notice.
    private async Task ShowMenu()
    {
        if (main.GetChildren().OfType<MainMenu>().FirstOrDefault() is not { } menu)
        {
            GD.PrintErr("There is no menu to show.");
            return;
        }

        for (int frame = 0; frame < 600 && !menu.IsSettled; frame++)
        {
            await Wait(0.05);
        }

        await Wait(0.4);
        await Shoot("menu");

        foreach (string page in menu.Pages)
        {
            menu.Open(page);
            await Wait(0.7);
            await Shoot($"menu_{page}");
            menu.Back();
        }

        menu.Notify("The host closed the game.", "Returned to the menu");
        await Wait(0.3);
        await Shoot("menu_notice");
    }

    // Every weapon in the hands of one of the classes: two rows, each seen from the front and from behind.
    private async Task ShowGallery()
    {
        (Node3D stage, Camera3D camera) = SetStage(new Vector3(0, 1.3f, -4.6f), 0);
        camera.Fov = 50;
        ModelKit kit = new();
        FighterArt art = new(main.Assets, main.Clips);
        List<FighterView>[] rows = [[], []];

        foreach (WeaponDefinition weapon in content.Weapons)
        {
            ClassDefinition kind = content.Classes.FirstOrDefault(candidate => candidate.Weapons.Contains(weapon.Kind)) ?? content.Classes[(int)weapon.Kind % content.Classes.Count];
            int place = (int)weapon.Kind % 5;
            FighterView view = new(kit, content, art);
            stage.AddChild(view);
            rows[(int)weapon.Kind / 5].Add(view);
            FighterState state = new() { Class = kind.Kind, Primary = weapon.Kind, Health = 100, ActionTick = 0 };
            Vector3 spot = new((place - 2) * 1.35f, 0, 0);

            for (int frame = 0; frame < 20; frame++)
            {
                view.Show(new ShownFighter(1, state, spot, 0, 100, false), 0.05f);
            }
        }

        for (int row = 0; row < rows.Length; row++)
        {
            foreach (FighterView view in rows.SelectMany(views => views))
            {
                view.Visible = rows[row].Contains(view);
            }

            camera.Position = new Vector3(0, 1.3f, -4.6f);
            camera.RotationDegrees = new Vector3(-4, 180, 0);
            await Wait(0.3);
            await Shoot($"gallery_front{row + 1}");
            camera.Position = new Vector3(0, 1.5f, 4.6f);
            camera.RotationDegrees = new Vector3(-6, 0, 0);
            await Wait(0.2);
            await Shoot($"gallery_back{row + 1}");
        }
    }

    // One weapon's moves as a film strip: rows of moves, columns of moments.
    private async Task ShowMoves()
    {
        (Node3D stage, Camera3D camera) = SetStage(new Vector3(0, 9.5f, -15), 0);
        camera.RotationDegrees = new Vector3(-24, 180, 0);
        camera.Fov = 33;
        ModelKit kit = new();
        FighterArt art = new(main.Assets, main.Clips);
        string[] keys = (options.Moves ?? "katana.light1,katana.light2,katana.finisher,katana.launcher,katana.light4").Split(',');

        for (int row = 0; row < keys.Length; row++)
        {
            MoveDefinition move = content.Move(keys[row]);
            WeaponKind weapon = content.Weapons.FirstOrDefault(candidate => candidate.Light.Key.Split('.')[0] == keys[row].Split('.')[0])?.Kind ?? WeaponKind.Katana;

            for (int column = 0; column < 7; column++)
            {
                FighterView view = new(kit, content, art);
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
        FighterArt art = new(main.Assets, main.Clips);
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
                FighterView view = new(kit, content, art);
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
        await Wait(0.5);
        await Shoot("fight_loading");
        await Enter();
        await Wait(1);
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

            // A press that is to be seen as new in the next frame has to come in as an event.
            if (step % 42 == 9)
            {
                Input.ParseInputEvent(new InputEventAction { Action = ActionKeys.Lock, Pressed = true });
                await Wait(0.05);
                Input.ParseInputEvent(new InputEventAction { Action = ActionKeys.Lock, Pressed = false });
            }
            else if (step % 42 is 11 or 12 or 25 or 26)
            {
                // A flick of the mouse to each side in turn moves the lock on.
                Input.ParseInputEvent(new InputEventMouseMotion { ScreenRelative = new Vector2(step % 2 == 0 ? 700 : -700, 0) });
            }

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
            screen.Client.Chat("Well met in the rain.");
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Enter, Pressed = true });
            await Wait(0.5);
            await Shoot("fight_chat");
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true });
            await Wait(0.1);
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true });
            await Wait(0.3);
            await Shoot("fight_menu");

            foreach (string page in screen.Menu.Pages)
            {
                screen.Menu.Turn(page);
                await Wait(0.5);
                await Shoot($"fight_menu_{page}");
                screen.Menu.Back();
            }

            screen.Menu.AskToLeave();
            await Wait(0.2);
            await Shoot("fight_menu_leave");
        }

        hasEntered = false;
        main.Leave("");
        await Wait(0.2);
    }

    // The landmarks of the map, each seen from a place where a player might stand.
    private async Task Tour()
    {
        main.Host(options.Port ?? 0, options.Bots ?? 0, options.Seed ?? 3, options.Name ?? "Tester");
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        await Enter();
        if (main.Screen?.Client.Arena is not { } arena)
        {
            GD.PrintErr("The arena never arrived.");
            return;
        }

        Camera3D camera = new() { Fov = 62, Far = 900 };
        main.Screen.AddChild(camera);
        camera.MakeCurrent();
        (string Name, Vector3 Eye, Vector3 Target)[] views =
        [
            ("circle", new Vector3(0, 2.4f, 21), new Vector3(0, 1.6f, 0)),
            ("avenue", new Vector3(11, 2, -2.5f), new Vector3(42, 4.5f, -4)),
            ("shrine", new Vector3(26, 2.2f, 4), new Vector3(42, 4.5f, -4)),
            ("hall", new Vector3(45, 3.1f, 0.5f), new Vector3(33, 3.4f, -7)),
            ("gate", new Vector3(-17, 2.2f, 7), new Vector3(-42, 4, 4)),
            ("bailey", new Vector3(-33, 2.6f, 13), new Vector3(-49, 3, -2)),
            ("village", new Vector3(-17.5f, 2.2f, -24.5f), new Vector3(-31, 2.2f, -38)),
            ("garden", new Vector3(21, 2.2f, 29), new Vector3(31, 1.8f, 39)),
            ("woods", new Vector3(-8, 1.9f, 40), new Vector3(-20, 3, 60)),
            ("valley", new Vector3(0, 40, 82), new Vector3(0, 0, 0))
        ];
        string[] wanted = options.Moves?.Split(',') ?? [];
        foreach ((string name, Vector3 spot, Vector3 target) in views)
        {
            if (wanted.Length > 0 && !wanted.Contains(name))
            {
                continue;
            }

            bool isHigh = spot.Y > 20;
            Vector3 eye = spot with { Y = spot.Y + (isHigh ? 0 : arena.Floor(new Vector3(spot.X, 30, spot.Z))) };
            camera.LookAtFromPosition(eye, target with { Y = target.Y + (isHigh ? 0 : arena.TerrainHeight(target.X, target.Z)) });
            await Wait(1.2);
            double card = 0;
            double drawing = 0;
            int frames = 24;
            for (int frame = 0; frame < frames; frame++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()) / frames;
                drawing += RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()) / frames;
            }

            await Shoot($"tour_{name}");
            GD.Print($"{name}: card {card:0.0} ms, drawing {drawing:0.0} ms, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} calls, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} primitives");
        }

        hasEntered = false;
        main.Leave("");
        await Wait(0.2);
    }

    // Every effect of the fight on a stage in the middle of the map, each in a picture of the frame in which it tells the most.
    private async Task ShowEffects()
    {
        main.Host(options.Port ?? 0, options.Bots ?? 0, options.Seed ?? 3, options.Name ?? "Tester");
        await Enter();

        if (main.Screen is not { } screen || screen.Client.Arena is not { } arena || screen.GetChildren().OfType<EffectLayer>().FirstOrDefault() is not { } effects || screen.GetChildren().OfType<FighterLayer>().FirstOrDefault() is not { } fighters)
        {
            GD.PrintErr("The arena never arrived.");
            return;
        }

        foreach (CanvasLayer layer in screen.GetChildren().OfType<CanvasLayer>())
        {
            layer.Visible = false;
        }

        EffectStage stage = new(effects, content, new FighterArt(main.Assets, main.Clips), arena, new BlowReader(screen.Client, content, fighters));
        screen.AddChild(stage);
        string[] wanted = options.Moves?.Split(',') ?? [];
        await Wait(1.5);

        foreach (string act in stage.Acts)
        {
            if (wanted.Length > 0 && !wanted.Contains(act))
            {
                continue;
            }

            foreach ((string name, double moment) in stage.Play(act))
            {
                // The picture is of the first frame that has reached the moment, since most of an effect is over within a few of them.
                while (stage.Clock + GetProcessDeltaTime() < moment)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }

                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                string path = $"{options.Out.TrimEnd('/')}/effects_{act}{name}.png";
                GetViewport().GetTexture().GetImage().SavePng(path);
                GD.Print($"Wrote {Godot.ProjectSettings.GlobalizePath(path)} at {stage.Clock:0.00} s for {moment:0.00} s");
            }

            await Wait(0.4);
        }

        stage.Clear();
        GD.Print($"{Engine.GetFramesPerSecond()} fps");
        hasEntered = false;
        main.Leave("");
        await Wait(0.2);
    }

    // Waits until the arena has arrived and everything in it stands.
    private async Task Enter()
    {
        for (int frame = 0; frame < 600 && main.Screen?.IsReady != true; frame++)
        {
            await Wait(0.05);
        }

        hasEntered = main.Screen is not null;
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
