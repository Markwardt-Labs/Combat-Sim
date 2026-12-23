namespace Markwardt.CombatSim;

/// <summary>A game being played: it runs the client and shows everything the client knows.</summary>
internal sealed partial class GameScreen : Node3D
{
    private readonly GameClient client;
    private readonly PlayerInput input;
    private readonly IGameContent content;
    private readonly ISettingsStore settings;
    private readonly UiKit ui = new();
    private readonly ModelKit kit = new();
    private readonly CameraRig camera = new();
    private readonly EffectLayer effects;
    private readonly SoundLayer sounds;
    private readonly FighterLayer fighters;
    private readonly FighterSampler sampler;
    private readonly AimDirector aim;
    private readonly Hud hud;
    private readonly PauseMenu pause;
    private readonly Label waiting;
    private readonly LineEdit chat = new() { Visible = false, MaxLength = NetConfig.MaxChat, PlaceholderText = "Say something" };
    private readonly CanvasLayer canvas = new();
    private EventDirector? events;
    private EntityLayer? entities;
    private IReadOnlyList<ShownFighter> shown = [];
    private bool wasAlive;
    private bool hasEnded;

    /// <summary>Makes the screen.</summary>
    /// <param name="client">The client, which is closed along with the screen.</param>
    /// <param name="input">The input the client was given.</param>
    /// <param name="content">The game content.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="bank">The sounds.</param>
    /// <param name="note">A line for the pause menu.</param>
    public GameScreen(GameClient client, PlayerInput input, IGameContent content, ISettingsStore settings, ISoundBank bank, string note)
    {
        this.client = client;
        this.input = input;
        this.content = content;
        this.settings = settings;
        effects = new EffectLayer(kit);
        sounds = new SoundLayer(bank);
        fighters = new FighterLayer(kit, content, effects, sounds);
        sampler = new FighterSampler(client);
        aim = new AimDirector(content, input, camera);
        hud = new Hud(client, content);
        pause = new PauseMenu(ui, content, settings, note) { Visible = false };
        waiting = ui.Label("Joining...", 28);
    }

    /// <summary>Tells that the game is over and why.</summary>
    public event Action<string>? Ended;

    /// <summary>The camera.</summary>
    public CameraRig Camera => camera;

    /// <summary>All fighters as shown in the last frame.</summary>
    public IReadOnlyList<ShownFighter> Shown => shown;

    /// <summary>The client.</summary>
    public GameClient Client => client;

    private bool IsBusy => pause.Visible || chat.Visible;

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (Node3D layer in (Node3D[])[camera, effects, sounds, fighters])
        {
            AddChild(layer);
        }

        AddChild(canvas);
        Control root = new() { Theme = ui.MakeTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        canvas.AddChild(root);
        hud.MouseFilter = Control.MouseFilterEnum.Ignore;
        hud.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        waiting.SetAnchorsPreset(Control.LayoutPreset.Center);
        chat.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        chat.Position = new Vector2(28, -200);
        chat.Size = new Vector2(420, 40);

        foreach (Control control in (Control[])[hud, waiting, chat, pause])
        {
            root.AddChild(control);
        }

        chat.TextSubmitted += Say;
        pause.ResumeWanted += () => Pause(false);
        pause.LeaveWanted += () => End("");
        pause.LoadoutChosen += client.ChangeLoadout;
        camera.MakeCurrent();
        Input.MouseMode = Input.MouseModeEnum.Captured;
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
            camera.Turn(motion.Relative * 0.0028f * settings.Current.Sensitivity);
        }
        else if (@event.IsActionPressed(ActionKeys.Menu))
        {
            if (chat.Visible)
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
            chat.Visible = true;
            chat.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // The chat line has the keyboard, so it would swallow the key that closes it.
        if (chat.Visible && @event.IsActionPressed(ActionKeys.Menu))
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
        client.Update(delta);

        if (client.Status == ClientStatus.Closed)
        {
            End(client.CloseReason);
            return;
        }

        if (client.Arena is not { } arena)
        {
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
        hud.ShowsScores = !IsBusy && Input.IsActionPressed(ActionKeys.Scores);
        hud.Show(shown, aim.Target, aim.Locked is not null, seconds);
    }

    private void Open(Arena arena)
    {
        entities = new EntityLayer(client, kit, content, arena, sounds);
        events = new EventDirector(client, content, fighters, effects, sounds, camera, hud);
        AddChild(new ArenaView(arena, kit));
        AddChild(entities);
        waiting.Visible = false;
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

        if (Input.IsActionJustPressed(ActionKeys.Lock))
        {
            aim.ToggleLock(own, arena, shown);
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
        pause.Visible = isOpen;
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
        chat.Visible = false;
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
