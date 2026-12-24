namespace Markwardt.CombatSim;

/// <summary>
/// What is drawn onto the fight itself: the name and health over every fighter in sight, a quiet mark on whoever the next
/// attack goes for, and a turning reticle on a locked target.
/// </summary>
/// <param name="ui">The look.</param>
/// <param name="moment">What all parts share.</param>
/// <param name="client">The client.</param>
/// <param name="content">The game content.</param>
internal sealed partial class HudMarkers(UiKit ui, HudMoment moment, GameClient client, IGameContent content) : HudPart(ui, moment)
{
    private readonly float sight = 45;
    private readonly Vector3 head = new(0, 2.3f, 0);
    private readonly Vector3 chest = new(0, 1.1f, 0);
    private int lockedId;
    private float lockAge;

    /// <summary>A part of the screen that holds words, in which neither a name nor a mark is drawn over a fighter.</summary>
    public Rect2 Quiet { get; set; }

    /// <inheritdoc />
    public override void Advance()
    {
        int id = Moment.IsLocked && Moment.Target is { } target ? target.Id : 0;
        lockAge = id == lockedId ? lockAge + Moment.Delta : 0;
        lockedId = id;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (GetViewport().GetCamera3D() is not { } camera || client.Arena is not { } arena)
        {
            return;
        }

        foreach (ShownFighter fighter in Moment.Fighters)
        {
            DrawPlate(camera, arena, fighter);
        }

        if (Moment.Target is { } aimed && !camera.IsPositionBehind(aimed.Position + chest))
        {
            Vector2 place = camera.UnprojectPosition(aimed.Position + chest);

            if (Clearance(place) < 1)
            {
                return;
            }

            if (Moment.IsLocked)
            {
                DrawLock(place);
            }
            else
            {
                Ui.Paint.Diamond(this, place, 7, Ui.Night with { A = 0.5f }, 3.5f);
                Ui.Paint.Diamond(this, place, 7, Ui.Ink with { A = 0.6f }, 1.5f);
            }
        }
    }

    private void DrawPlate(Camera3D camera, Arena arena, ShownFighter fighter)
    {
        Vector3 top = fighter.Position + head;
        float distance = camera.GlobalPosition.DistanceTo(top);

        if (fighter.IsOwn || !fighter.State.IsAlive || distance > sight || camera.IsPositionBehind(top) || !arena.IsClear(camera.GlobalPosition, top))
        {
            return;
        }

        bool isLocked = fighter.Id == lockedId;
        float near = Math.Clamp(1 - ((distance - 6) / (sight - 6)), 0, 1);
        float width = MathF.Round(Mathf.Lerp(44, 108, near));
        Vector2 place = camera.UnprojectPosition(top).Round();
        float strength = (isLocked ? 1 : Mathf.Lerp(0.5f, 0.95f, near)) * Clearance(place);

        if (strength <= 0)
        {
            return;
        }

        float share = Math.Clamp(fighter.State.Health / content.Classes[(int)fighter.State.Class].Health, 0, 1);
        string name = client.Roster.TryGetValue(fighter.Id, out RosterName entry) ? entry.Name : "";
        Ui.Paint.Text(this, Ui.Strong, name, place + new Vector2(0, -14), isLocked ? 16 : 14, (isLocked ? Ui.Lantern : Ui.Ink) with { A = strength }, HorizontalAlignment.Center);
        Ui.Paint.Gauge(this, new Rect2(place.X - (width / 2), place.Y - 7, width, 4), share, Moment.Trailing(fighter.Id), share <= 0.25f ? Ui.Ember : Ui.Blood, strength);
    }

    private float Clearance(Vector2 place)
    {
        if (!Quiet.HasArea())
        {
            return 1;
        }

        Vector2 beyond = (place - Quiet.GetCenter()).Abs() - (Quiet.Size / 2);
        return Math.Clamp(MathF.Max(beyond.X, beyond.Y) / 40, 0, 1);
    }

    // Four marks that close in on the target when the lock takes, and then turn slowly around it.
    private void DrawLock(Vector2 place)
    {
        float open = 1 - Math.Clamp(lockAge / 0.24f, 0, 1);
        float reach = 19 + (30 * open * open);
        Color color = Ui.AccentBright with { A = 1 - (0.4f * open) };
        DrawSetTransform(place, (float)Moment.Time * 0.8f);

        for (int corner = 0; corner < 4; corner++)
        {
            float angle = corner * MathF.PI / 2;
            Vector2 away = new(MathF.Cos(angle), MathF.Sin(angle));
            Vector2 side = new(-away.Y, away.X);
            Vector2[] mark = [(away * (reach + 7)) + (side * 7), away * reach, (away * (reach + 7)) - (side * 7)];
            DrawPolyline(mark, Ui.Night with { A = 0.7f }, 4.5f, true);
            DrawPolyline(mark, color, 2, true);
        }

        DrawSetTransform(Vector2.Zero);
        Ui.Paint.Diamond(this, place, 4, Ui.Night with { A = 0.7f });
        Ui.Paint.Diamond(this, place, 2.6f, Ui.Lantern);
    }
}
