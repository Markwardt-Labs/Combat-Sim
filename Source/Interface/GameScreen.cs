namespace Markwardt.CombatSim;

/// <summary>A game being played: it runs the client and shows everything the client knows.</summary>
internal sealed partial class GameScreen : Node3D
{
    /// <summary>Makes the screen.</summary>
    /// <param name="client">The client, which is closed along with the screen.</param>
    /// <param name="input">The input the client was given.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="bank">The sounds.</param>
    /// <param name="assets">Where models, materials and textures come from.</param>
    /// <param name="clips">The animations.</param>
    /// <param name="note">A line about the game for the loading screen and the pause menu, such as how others can join it.</param>
    public GameScreen(GameClient client, PlayerInput input, IGameContent content, ISettingsStore settings, ISoundBank bank, IAssetLibrary assets, IClipLibrary clips, string note)
    {
        this.client = client;
        this.input = input;
        this.content = content;
        this.settings = settings;
        this.assets = assets;
        FighterArt art = new(assets, clips);
        effects = new EffectLayer(kit);
        sounds = new SoundLayer(bank);
        fighters = new FighterLayer(kit, content, art, effects, sounds);
        sampler = new FighterSampler(client);
        aim = new AimDirector(content, input, camera);
        hud = new Hud(ui, client, content) { Visible = false };
        pause = new PauseMenu(ui, content, settings, art, note);
        loading = new LoadingScreen(ui, note);
        chatBox = ui.Stack(8, chat, ui.Hints(("Enter", "Enter", "Send"), ("Esc", "Esc", "Close")));
        chatBox.Visible = false;
    }

    private readonly GameClient client;
    private readonly PlayerInput input;
    private readonly IGameContent content;
    private readonly ISettingsStore settings;
    private readonly IAssetLibrary assets;
    private readonly UiKit ui = new();
    private readonly ModelKit kit = new();
    private readonly CameraRig camera = new();
    private readonly FrameClock frames = new();
    private readonly FlickReader flick = new();
    private readonly EffectLayer effects;
    private readonly SoundLayer sounds;
    private readonly FighterLayer fighters;
    private readonly FighterSampler sampler;
    private readonly AimDirector aim;
    private readonly Hud hud;
    private readonly PauseMenu pause;
    private readonly LoadingScreen loading;
    private readonly VBoxContainer chatBox;
    private readonly LineEdit chat = new() { MaxLength = NetConfig.MaxChat, PlaceholderText = "Say something to everyone", CustomMinimumSize = new Vector2(470, 40) };
    private readonly CanvasLayer canvas = new();
    private readonly double leastCover = 1;
    private EventDirector? events;
    private EntityLayer? entities;
    private ArenaView? scenery;
    private IReadOnlyList<ShownFighter> shown = [];
    private bool wasAlive;
    private bool hasEnded;

    /// <summary>Tells that the game is over and why.</summary>
    public event Action<string>? Ended;

    /// <summary>The camera.</summary>
    public CameraRig Camera => camera;

    /// <summary>All fighters as shown in the last frame.</summary>
    public IReadOnlyList<ShownFighter> Shown => shown;

    /// <summary>The client.</summary>
    public GameClient Client => client;

    /// <summary>The menu over the game.</summary>
    public PauseMenu Menu => pause;

    /// <summary>Whether the arena has arrived, everything in it stands and nothing covers it any more.</summary>
    public bool IsReady => loading.IsGone;

    private bool IsBusy => pause.Visible || chatBox.Visible || !loading.IsLifting;

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (Node3D layer in (Node3D[])[camera, effects, sounds, fighters])
        {
            AddChild(layer);
        }

        AddChild(canvas);
        Control root = new() { Theme = ui.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        canvas.AddChild(root);
        chatBox.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        chatBox.OffsetLeft = 40;
        chatBox.OffsetRight = 510;
        chatBox.OffsetTop = -264;
        chatBox.OffsetBottom = -196;

        foreach (Control control in (Control[])[hud, chatBox, pause, loading])
        {
            root.AddChild(control);
        }

        chat.TextSubmitted += Say;
        pause.ResumeWanted += () => Pause(false);
        pause.LeaveWanted += () => End("");
        pause.LoadoutChosen += client.ChangeLoadout;
        camera.MakeCurrent();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        client.Dispose();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && !IsBusy && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            // The move on the screen itself, so that a larger window does not turn the camera more slowly.
            Vector2 turn = motion.ScreenRelative * 0.0028f * settings.Current.Sensitivity;
            camera.Turn(turn);
            flick.Pull(turn.X);
        }
        else if (@event.IsActionPressed(ActionKeys.Menu))
        {
            if (!loading.IsLifting)
            {
                // Nothing is lost by turning back before the fight is in sight.
                End("");
            }
            else if (chatBox.Visible)
            {
                CloseChat();
            }
            else
            {
                Pause(!pause.Visible);
            }
        }
        else if (@event.IsActionPressed(ActionKeys.Chat) && !IsBusy)
        {
            chatBox.Visible = true;
            hud.IsChatting = true;
            chat.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // The chat line has the keyboard, so it would swallow the key that closes it.
        if (chatBox.Visible && @event.IsActionPressed(ActionKeys.Menu))
        {
            CloseChat();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        float seconds = (float)delta;
        ReadInput(seconds);
        client.Update(frames.Lap());

        if (client.Status == ClientStatus.Closed)
        {
            End(client.CloseReason);
            return;
        }

        if (client.Arena is not { } arena)
        {
            loading.Report("Seeking the host");
            return;
        }

        if (entities is null)
        {
            Open(arena);
        }

        shown = sampler.Sample();
        fighters.Show(shown, seconds);
        entities!.Refresh();
        events!.Direct();
        FollowOwn(arena, seconds);
        fighters.ClearAround(camera.Position);
        scenery!.Follow(GetViewport().GetCamera3D()?.GlobalPosition ?? camera.Position, seconds);
        hud.ShowsScores = !IsBusy && Input.IsActionPressed(ActionKeys.Scores);
        hud.Show(shown, aim.Target, aim.Locked is not null, seconds);

        if (!loading.IsLifting)
        {
            Arrive();
        }
    }

    private void Open(Arena arena)
    {
        entities = new EntityLayer(client, kit, content, arena, sounds);
        events = new EventDirector(client, content, fighters, effects, sounds, camera, hud);
        scenery = new ArenaView(arena, assets, settings.Current.Quality);
        AddChild(scenery);
        AddChild(entities);
    }

    // The cover stays until the valley stands and the game has told where the player is, and it never just flashes by.
    private void Arrive()
    {
        bool stands = scenery?.IsReady == true;
        loading.Report(stands ? "Entering the fray" : "Raising the valley");

        if (stands && client.Prediction is not null && loading.Age >= leastCover)
        {
            loading.Lift();
            hud.Visible = true;
            hud.Modulate = Colors.White with { A = 0 };
            hud.CreateTween().TweenProperty(hud, "modulate:a", 1f, 0.7).SetDelay(0.35);
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    private void ReadInput(float delta)
    {
        input.IsActive = !IsBusy;
        input.Read(camera.Yaw);

        if (IsBusy || client.Arena is not { } arena || Own() is not { } own)
        {
            return;
        }

        Vector2 stick = Input.GetVector(ActionKeys.LookLeft, ActionKeys.LookRight, ActionKeys.LookUp, ActionKeys.LookDown);
        camera.Turn(stick * new Vector2(3.6f, 2.2f) * settings.Current.Sensitivity * delta);

        int flicked = flick.Read(stick.X, delta);

        if (Input.IsActionJustPressed(ActionKeys.Lock))
        {
            aim.ToggleLock(own, arena, shown);
        }
        else if (flicked != 0 && settings.Current.FlickLock)
        {
            aim.ShiftLock(own, shown, flicked);
        }

        aim.Aim(own, arena, shown);
    }

    private void FollowOwn(Arena arena, float delta)
    {
        if (Own() is not { } own)
        {
            camera.Circle(arena, delta);
            return;
        }

        if (own.State.IsAlive && !wasAlive)
        {
            camera.Face(own.Yaw);
        }

        wasAlive = own.State.IsAlive;
        camera.Follow(own, aim.Locked, arena, delta);
    }

    private ShownFighter? Own()
    {
        foreach (ShownFighter fighter in shown)
        {
            if (fighter.IsOwn)
            {
                return fighter;
            }
        }

        return null;
    }

    private void Pause(bool isOpen)
    {
        if (isOpen)
        {
            pause.Open();
        }
        else
        {
            pause.Close();
        }

        // The display would only show through the menu and get in the way of reading it.
        hud.Visible = !isOpen;
        Input.MouseMode = isOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    private void Say(string line)
    {
        if (line.Trim().Length > 0)
        {
            client.Chat(line);
        }

        CloseChat();
    }

    private void CloseChat()
    {
        chat.Clear();
        chat.ReleaseFocus();
        chatBox.Visible = false;
        hud.IsChatting = false;
    }

    private void End(string reason)
    {
        if (!hasEnded)
        {
            hasEnded = true;
            Ended?.Invoke(reason);
        }
    }
}
