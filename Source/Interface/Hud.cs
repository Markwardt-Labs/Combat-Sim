namespace Markwardt.CombatSim;

/// <summary>
/// Everything drawn over the fight. It owns the parts, hands every frame to them, and passes on what the fight reports: deaths
/// to the list of kills, what was said and who came or went to the lines of talk.
/// </summary>
internal sealed partial class Hud : Control
{
    /// <summary>Builds the display.</summary>
    /// <param name="ui">The look.</param>
    /// <param name="client">The client.</param>
    /// <param name="content">The game content.</param>
    public Hud(UiKit ui, GameClient client, IGameContent content)
    {
        this.client = client;
        this.content = content;
        vignette = new HudVignette(ui, moment, content);
        markers = new HudMarkers(ui, moment, client, content);
        feed = new HudFeed(ui, moment);
        chat = new HudChat(ui, moment);
        combo = new HudCombo(ui, moment);
        notices = new HudNotices(ui, moment);
        scores = new HudScores(ui, moment, client, content) { Visible = false };
        parts.AddRange(
        [
            vignette,
            markers,
            new HudNet(ui, moment, client),
            new HudTarget(ui, moment, client, content),
            feed,
            chat,
            new HudVitals(ui, moment, content),
            new HudSkills(ui, moment, content),
            new HudWeapons(ui, moment, content),
            combo,
            notices,
            scores
        ]);

        foreach (HudPart part in parts)
        {
            AddChild(part);
        }
    }

    private readonly GameClient client;
    private readonly IGameContent content;
    private readonly HudMoment moment = new();
    private readonly HudVignette vignette;
    private readonly HudMarkers markers;
    private readonly HudFeed feed;
    private readonly HudChat chat;
    private readonly HudCombo combo;
    private readonly HudNotices notices;
    private readonly HudScores scores;
    private readonly List<HudPart> parts = [];

    /// <summary>Who killed the player last, or nothing.</summary>
    public string Killer
    {
        get => notices.Killer;
        set => notices.Killer = value;
    }

    /// <summary>Whether to show the scores.</summary>
    public bool ShowsScores
    {
        get => scores.Visible;
        set => scores.Visible = value;
    }

    /// <summary>Whether the player is writing to the others, which keeps what was said in view.</summary>
    public bool IsChatting
    {
        get => chat.IsOpen;
        set => chat.IsOpen = value;
    }

    /// <summary>Lists a death, and hails the player for one of their own.</summary>
    /// <param name="killer">Who did it, or nothing when the victim fell by itself.</param>
    /// <param name="victim">Who died.</param>
    /// <param name="isMine">Whether the player did it.</param>
    /// <param name="isMe">Whether the player died.</param>
    public void ReportDeath(string killer, string victim, bool isMine, bool isMe)
    {
        feed.Add(killer, victim, isMine, isMe);

        if (isMine)
        {
            notices.Hail(victim);
        }
    }

    /// <summary>Shows a line that someone said.</summary>
    /// <param name="name">Who said it.</param>
    /// <param name="text">The line.</param>
    public void Say(string name, string text)
        => chat.Add(name, text, Colors.White);

    /// <summary>Shows a line that nobody said, such as a coming or a going.</summary>
    /// <param name="text">The line.</param>
    /// <param name="color">Its color.</param>
    public void Tell(string text, Color color)
        => chat.Add("", text, color);

    /// <summary>Adds a hit of the player to the combo.</summary>
    /// <param name="damage">Its damage.</param>
    public void CountHit(int damage)
        => combo.Count(damage);

    /// <summary>Reddens the edges of the screen for a moment.</summary>
    /// <param name="strength">How much, up to one.</param>
    public void FlashHurt(float strength)
        => vignette.Flash(strength);

    /// <summary>Shows a moment.</summary>
    /// <param name="shown">All fighters.</param>
    /// <param name="aimed">Who the next attack goes for.</param>
    /// <param name="locked">Whether that is a lock.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Show(IReadOnlyList<ShownFighter> shown, ShownFighter? aimed, bool locked, float delta)
    {
        moment.Fighters = shown;
        moment.Target = aimed;
        moment.IsLocked = locked;
        moment.Delta = delta;
        moment.Time += delta;
        moment.Own = client.Prediction?.State;
        moment.Tick = client.Prediction?.Tick ?? 0;

        foreach (ShownFighter fighter in shown)
        {
            moment.Follow(fighter.Id, Math.Clamp(fighter.State.Health / content.Classes[(int)fighter.State.Class].Health, 0, 1));
        }

        moment.Forget();
        markers.Quiet = notices.Cover;

        foreach (HudPart part in parts)
        {
            part.Advance();
            part.QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // The pictures of keys follow whatever the player last had in hand.
        if (@event is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.5f or < -0.5f })
        {
            moment.UsesPad = true;
        }
        else if (@event is InputEventKey or InputEventMouseButton)
        {
            moment.UsesPad = false;
        }
    }
}
