namespace Markwardt.CombatSim;

/// <summary>Everything drawn over the fight: gauges, skills, names, the feed, the combo counter and the scores.</summary>
/// <param name="client">The client.</param>
/// <param name="content">The game content.</param>
internal sealed partial class Hud(GameClient client, IGameContent content) : Control
{
    private readonly Font font = ThemeDB.FallbackFont;
    private readonly List<(string Text, Color Color, double Time)> lines = [];
    private readonly Color shade = new(0.03f, 0.03f, 0.05f, 0.7f);
    private readonly double lineTime = 9;
    private IReadOnlyList<ShownFighter> fighters = [];
    private ShownFighter? target;
    private bool isLocked;
    private double time;
    private int comboHits;
    private int comboDamage;
    private double comboTime = -10;
    private float hurt;
    private float shownHealth;

    /// <summary>Who killed the player last, or nothing.</summary>
    public string Killer { get; set; } = "";

    /// <summary>Whether to show the scores.</summary>
    public bool ShowsScores { get; set; }

    /// <summary>Adds a line to the feed.</summary>
    /// <param name="text">The line.</param>
    /// <param name="color">Its color.</param>
    public void AddLine(string text, Color color)
    {
        lines.Add((text, color, time));

        if (lines.Count > 9)
        {
            lines.RemoveAt(0);
        }
    }

    /// <summary>Adds a hit of the player to the combo.</summary>
    /// <param name="damage">Its damage.</param>
    public void CountHit(int damage)
    {
        bool goesOn = time - comboTime < 1.8;
        comboHits = goesOn ? comboHits + 1 : 1;
        comboDamage = goesOn ? comboDamage + damage : damage;
        comboTime = time;
    }

    /// <summary>Reddens the edges of the screen for a moment.</summary>
    /// <param name="strength">How much, up to one.</param>
    public void FlashHurt(float strength)
        => hurt = MathF.Max(hurt, strength);

    /// <summary>Shows a moment.</summary>
    /// <param name="shown">All fighters.</param>
    /// <param name="aimed">Who the next attack goes for.</param>
    /// <param name="locked">Whether that is a lock.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Show(IReadOnlyList<ShownFighter> shown, ShownFighter? aimed, bool locked, float delta)
    {
        fighters = shown;
        target = aimed;
        isLocked = locked;
        time += delta;
        hurt = MathF.Max(0, hurt - (delta * 2));
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawNames();
        DrawFeed();
        DrawConnection();

        if (client.Prediction is { } prediction)
        {
            DrawHurt(prediction.State);
            DrawGauges(prediction.State);
            DrawSkills(prediction.State, prediction.Tick);
            DrawCombo();
            DrawNotices(prediction.State, prediction.Tick);
        }

        if (ShowsScores)
        {
            DrawScores();
        }
    }

    private void DrawNames()
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }

        foreach (ShownFighter fighter in fighters)
        {
            Vector3 head = fighter.Position + new Vector3(0, 2.3f, 0);
            float distance = camera.GlobalPosition.DistanceTo(head);

            if (fighter.IsOwn || !fighter.State.IsAlive || distance > 45 || camera.IsPositionBehind(head) || client.Arena is not { } arena || !arena.IsClear(camera.GlobalPosition, head))
            {
                continue;
            }

            Vector2 place = camera.UnprojectPosition(head);
            float width = Math.Clamp(700 / distance, 46, 110);
            float share = Math.Clamp(fighter.State.Health / content.Classes[(int)fighter.State.Class].Health, 0, 1);
            string name = client.Roster.TryGetValue(fighter.Id, out RosterName entry) ? entry.Name : "";
            Write(name, place + new Vector2(0, -12), 15, Colors.White, HorizontalAlignment.Center);
            DrawRect(new Rect2(place.X - (width / 2) - 1, place.Y - 7, width + 2, 7), shade);
            DrawRect(new Rect2(place.X - (width / 2), place.Y - 6, width * share, 5), share <= 0.25f ? new Color(1, 0.6f, 0.15f) : new Color(0.85f, 0.2f, 0.18f));
        }

        if (target is { } aimed && !camera.IsPositionBehind(aimed.Position))
        {
            DrawMark(camera.UnprojectPosition(aimed.Position + new Vector3(0, 1.1f, 0)));
        }
    }

    private void DrawMark(Vector2 place)
    {
        float size = isLocked ? 13 : 7;
        Color color = isLocked ? new Color(1, 0.3f, 0.25f, 0.95f) : new Color(1, 1, 1, 0.45f);
        Vector2[] corners = [place + new Vector2(0, -size), place + new Vector2(size, 0), place + new Vector2(0, size), place + new Vector2(-size, 0), place + new Vector2(0, -size)];
        DrawPolyline(corners, color, 2, true);
    }

    private void DrawFeed()
    {
        float bottom = 40;

        foreach ((string text, Color color, double born) in lines.Where(line => time - line.Time < lineTime))
        {
            float strength = (float)Math.Clamp((lineTime - (time - born)) / 2, 0, 1);
            Write(text, new Vector2(Size.X - 24, bottom), 17, color with { A = strength }, HorizontalAlignment.Right);
            bottom += 24;
        }
    }

    private void DrawConnection()
        => Write($"{client.Stats.Ping:0} ms   loss {client.Stats.Loss * 100:0}%   {client.Stats.DownRate:0.0} / {client.Stats.UpRate:0.0} KiB/s   {Engine.GetFramesPerSecond():0} fps", new Vector2(16, 24), 13, new Color(1, 1, 1, 0.5f));

    private void DrawHurt(FighterState state)
    {
        float share = state.Health / content.Classes[(int)state.Class].Health;
        float danger = state.IsAlive && share < 0.25f ? 0.18f + (0.1f * MathF.Sin((float)time * 6)) : 0;
        float strength = MathF.Max(hurt * 0.4f, danger);

        if (strength <= 0.01f)
        {
            return;
        }

        float depth = 110;
        Color red = new(0.75f, 0.05f, 0.03f, strength);
        Color none = red with { A = 0 };
        DrawPolygon([Vector2.Zero, new Vector2(Size.X, 0), new Vector2(Size.X, depth), new Vector2(0, depth)], [red, red, none, none]);
        DrawPolygon([new Vector2(0, Size.Y - depth), new Vector2(Size.X, Size.Y - depth), Size, new Vector2(0, Size.Y)], [none, none, red, red]);
        DrawPolygon([Vector2.Zero, new Vector2(depth, 0), new Vector2(depth, Size.Y), new Vector2(0, Size.Y)], [red, none, none, red]);
        DrawPolygon([new Vector2(Size.X - depth, 0), new Vector2(Size.X, 0), Size, new Vector2(Size.X - depth, Size.Y)], [none, red, red, none]);
    }

    private void DrawGauges(FighterState state)
    {
        ClassDefinition kind = content.Classes[(int)state.Class];
        Vector2 corner = new(28, Size.Y - 128);
        shownHealth = Mathf.Lerp(shownHealth, state.Health, 0.06f);
        Write(kind.Name, corner + new Vector2(0, -10), 18, new Color(0.92f, 0.88f, 0.8f));
        Bar(corner, new Vector2(380, 24), state.Health / kind.Health, new Color(0.8f, 0.17f, 0.15f), shownHealth / kind.Health);
        Write($"{MathF.Max(0, MathF.Ceiling(state.Health)):0}", corner + new Vector2(8, 18), 16, Colors.White);
        Bar(corner + new Vector2(0, 30), new Vector2(330, 13), state.Stamina / kind.Stamina, new Color(0.35f, 0.75f, 0.3f));
        Bar(corner + new Vector2(0, 48), new Vector2(330, 13), state.Mana / kind.Mana, new Color(0.25f, 0.45f, 0.95f));
        bool isFull = state.Fury >= FighterMotor.FullFury;
        float glow = isFull ? 0.75f + (0.25f * MathF.Sin((float)time * 8)) : 1;
        Bar(corner + new Vector2(0, 66), new Vector2(330, 13), state.Fury / FighterMotor.FullFury, new Color(glow, 0.72f * glow, 0.2f * glow));

        WeaponDefinition held = content.Weapons[(int)state.Weapon];
        WeaponDefinition stowed = content.Weapons[(int)(state.Slot == 0 ? state.Secondary : state.Primary)];
        Write(held.Name, corner + new Vector2(0, 104), 20, Colors.White);
        Write($"[Q] {stowed.Name}", corner + new Vector2(200, 104), 15, new Color(1, 1, 1, 0.5f));
    }

    private void DrawSkills(FighterState state, int tick)
    {
        ClassDefinition kind = content.Classes[(int)state.Class];
        MoveDefinition special = content.Weapons[(int)state.Weapon].Special;
        (string Key, MoveDefinition Move, int Ready)[] slots =
        [
            ("R", special, state.Slot == 0 ? state.Special1Ready : state.Special2Ready),
            ("1", kind.Skills[0], state.Skill1Ready),
            ("2", kind.Skills[1], state.Skill2Ready),
            ("3", kind.Skills[2], state.Skill3Ready),
            ("4", kind.Ultimate, 0)
        ];
        float width = 118;
        Vector2 corner = new((Size.X / 2) - (width * slots.Length / 2), Size.Y - 78);

        for (int index = 0; index < slots.Length; index++)
        {
            (string key, MoveDefinition move, int ready) = slots[index];
            Rect2 slot = new(corner + new Vector2(index * width, 0), new Vector2(width - 8, 52));
            bool isUltimate = index == slots.Length - 1;
            bool isAffordable = isUltimate ? state.Fury >= FighterMotor.FullFury : state.Mana >= move.Mana && (move.Stamina <= 0 || state.Stamina >= 1);
            float left = Math.Clamp((ready - tick) / (float)Math.Max(1, move.Cooldown), 0, 1);
            DrawRect(slot, shade);

            if (left > 0)
            {
                DrawRect(new Rect2(slot.Position, new Vector2(slot.Size.X * left, slot.Size.Y)), new Color(0.35f, 0.35f, 0.42f, 0.6f));
                Write($"{(ready - tick) / (float)SimTime.TicksPerSecond:0.0}", slot.Position + new Vector2(slot.Size.X - 6, 18), 14, Colors.White, HorizontalAlignment.Right);
            }

            bool isReady = isAffordable && left <= 0;
            DrawRect(slot, isReady ? (isUltimate ? new Color(1, 0.75f, 0.25f) : new Color(0.85f, 0.82f, 0.75f, 0.8f)) : new Color(0.35f, 0.35f, 0.38f, 0.6f), false, 2);
            Color ink = isReady ? Colors.White : new Color(0.6f, 0.6f, 0.62f);
            Write(key, slot.Position + new Vector2(7, 18), 15, new Color(1, 0.8f, 0.45f));
            Write(move.Name, slot.Position + new Vector2(7, 41), 12, ink, width: slot.Size.X - 10);
        }
    }

    private void DrawCombo()
    {
        float age = (float)(time - comboTime);

        if (comboHits < 2 || age > 1.8f)
        {
            return;
        }

        float strength = Math.Clamp((1.8f - age) * 2, 0, 1);
        int size = 44 + (int)(18 * MathF.Max(0, 1 - (age * 6)));
        Vector2 place = new(Size.X - 60, Size.Y * 0.42f);
        Write($"{comboHits} HITS", place, size, new Color(1, 0.85f, 0.35f, strength), HorizontalAlignment.Right);
        Write($"{comboDamage} damage", place + new Vector2(0, 28), 20, new Color(1, 1, 1, strength * 0.8f), HorizontalAlignment.Right);
    }

    private void DrawNotices(FighterState state, int tick)
    {
        Vector2 middle = new(Size.X / 2, Size.Y * 0.66f);

        if (!state.IsAlive)
        {
            float left = MathF.Max(0, (state.ActionEnd - tick) / (float)SimTime.TicksPerSecond);
            Write(Killer.Length > 0 ? $"Slain by {Killer}" : "You fell", new Vector2(middle.X, Size.Y * 0.36f), 46, new Color(1, 0.35f, 0.3f), HorizontalAlignment.Center);
            Write($"Back in {left:0.0}   [Esc] change fighter", new Vector2(middle.X, (Size.Y * 0.36f) + 40), 20, Colors.White, HorizontalAlignment.Center);
        }
        else if (state.Action == FighterAction.Grabbed && tick - state.ActionTick <= 16)
        {
            Write("[F] BREAK FREE", middle, 30, new Color(1, 0.6f, 0.4f), HorizontalAlignment.Center);
        }
        else if (tick < state.RiposteUntil)
        {
            Write("RIPOSTE", middle, 30, new Color(1, 0.88f, 0.4f), HorizontalAlignment.Center);
        }
        else if (state.Fury >= FighterMotor.FullFury)
        {
            Write($"[4] {content.Classes[(int)state.Class].Ultimate.Name}", new Vector2(middle.X, Size.Y - 96), 18, new Color(1, 0.78f, 0.3f), HorizontalAlignment.Center);
        }
    }

    private void DrawScores()
    {
        ShownFighter[] ranked = [.. fighters.OrderByDescending(fighter => fighter.State.Kills).ThenBy(fighter => fighter.State.Deaths)];
        float width = 620;
        Vector2 corner = new((Size.X - width) / 2, 110);
        DrawRect(new Rect2(corner, new Vector2(width, 60 + (ranked.Length * 28))), new Color(0.03f, 0.03f, 0.05f, 0.88f));
        Vector2 row = corner + new Vector2(24, 34);
        float[] columns = [0, 250, 410, 480, 572];

        foreach ((string title, float column) in ((string[])["Fighter", "Class", "Kills", "Deaths", "Ping"]).Zip(columns))
        {
            Write(title, row + new Vector2(column, 0), 15, new Color(1, 0.8f, 0.5f), column > 300 ? HorizontalAlignment.Right : HorizontalAlignment.Left);
        }

        foreach (ShownFighter fighter in ranked)
        {
            row.Y += 28;
            RosterName entry = client.Roster.GetValueOrDefault(fighter.Id);
            Color ink = fighter.IsOwn ? new Color(1, 0.9f, 0.55f) : Colors.White;
            Write(entry.Name ?? "", row, 17, ink);
            Write(content.Classes[(int)fighter.State.Class].Name, row + new Vector2(columns[1], 0), 17, ink);
            Write(fighter.State.Kills.ToString(), row + new Vector2(columns[2], 0), 17, ink, HorizontalAlignment.Right);
            Write(fighter.State.Deaths.ToString(), row + new Vector2(columns[3], 0), 17, ink, HorizontalAlignment.Right);
            Write(entry.IsBot ? "bot" : fighter.State.Ping.ToString(), row + new Vector2(columns[4], 0), 17, ink, HorizontalAlignment.Right);
        }
    }

    private void Bar(Vector2 place, Vector2 size, float share, Color color, float trailing = 0)
    {
        DrawRect(new Rect2(place - Vector2.One, size + (Vector2.One * 2)), shade);

        if (trailing > share)
        {
            DrawRect(new Rect2(place, new Vector2(size.X * Math.Clamp(trailing, 0, 1), size.Y)), new Color(1, 0.85f, 0.7f, 0.7f));
        }

        DrawRect(new Rect2(place, new Vector2(size.X * Math.Clamp(share, 0, 1), size.Y)), color);
    }

    private void Write(string text, Vector2 place, int size, Color color, HorizontalAlignment alignment = HorizontalAlignment.Left, float width = -1)
    {
        float length = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        Vector2 start = place - new Vector2(alignment switch { HorizontalAlignment.Center => length / 2, HorizontalAlignment.Right => length, _ => 0 }, 0);
        DrawString(font, start + (Vector2.One * 1.5f), text, HorizontalAlignment.Left, width, size, new Color(0, 0, 0, color.A * 0.8f));
        DrawString(font, start, text, HorizontalAlignment.Left, width, size, color);
    }
}
