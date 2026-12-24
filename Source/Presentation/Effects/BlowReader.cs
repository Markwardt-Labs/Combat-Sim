namespace Markwardt.CombatSim;

/// <summary>Works out from what is shown how a blow looked that the host only named: where it landed, which way the weapon was going and how heavy it was. The fight itself knows none of this and does not need to.</summary>
/// <param name="client">The client, for the map.</param>
/// <param name="content">The game content.</param>
/// <param name="fighters">The fighters as they are shown.</param>
internal sealed class BlowReader(GameClient client, IGameContent content, FighterLayer fighters)
{
    private readonly Vector3 chest = new(0, 1.1f, 0);
    private readonly float heavy = 30;

    /// <summary>Reads a blow that landed on the target of an event.</summary>
    /// <param name="happening">The event, whose source struck and whose target was struck.</param>
    /// <returns>The blow, on the side of the body that faces whoever struck.</returns>
    public Blow Read(GameEvent happening)
        => Read(fighters.Find(happening.Source)?.Shown, fighters.Find(happening.Target)?.Position ?? happening.Position, happening.Value);

    /// <summary>Reads a blow that landed on a body.</summary>
    /// <param name="striker">Whoever struck, if anybody who did is shown.</param>
    /// <param name="feet">Where whoever was struck stands.</param>
    /// <param name="damage">The damage it did.</param>
    /// <returns>The blow, on the side of the body that faces whoever struck.</returns>
    public Blow Read(ShownFighter? striker, Vector3 feet, int damage)
    {
        Vector3 away = Away(striker, feet);
        (Vector3 direction, bool isCut) = striker is { State: not null } swinging ? Swing(swinging, feet, away) : (away, false);
        Vector3 place = feet + chest - (away * 0.3f) + new Vector3(0, direction.Y * -0.25f, 0);
        return new Blow(place, direction, away, Math.Clamp(damage / heavy, 0.2f, 1.5f), isCut, Ground(feet));
    }

    /// <summary>Reads the clash of a blow that was stopped: blocked by the target of an event, or turned aside by its source.</summary>
    /// <param name="happening">The event.</param>
    /// <param name="isSourceGuarding">Whether the source of the event is the one who stopped the blow.</param>
    /// <returns>The blow, at the place between the two where the weapons met, going from whoever struck to whoever stopped it.</returns>
    public Blow Clash(GameEvent happening, bool isSourceGuarding)
        => Clash(fighters.Find(isSourceGuarding ? happening.Target : happening.Source)?.Shown, fighters.Find(isSourceGuarding ? happening.Source : happening.Target)?.Position ?? happening.Position, happening.Value);

    /// <summary>Reads the clash of a blow that was stopped.</summary>
    /// <param name="striker">Whoever struck, if anybody who did is shown.</param>
    /// <param name="feet">Where whoever stopped the blow stands.</param>
    /// <param name="damage">The damage that still came through.</param>
    /// <returns>The blow, at the place between the two where the weapons met, going from whoever struck to whoever stopped it.</returns>
    public Blow Clash(ShownFighter? striker, Vector3 feet, int damage)
    {
        Vector3 away = Away(striker, feet);
        return new Blow(feet + chest + new Vector3(0, 0.15f, 0) - (away * 0.55f), away, away, Math.Clamp(damage / heavy, 0.2f, 1.5f), true, Ground(feet));
    }

    /// <summary>Reads the crash of the target of an event into a wall it was hurled against.</summary>
    /// <param name="happening">The event.</param>
    /// <returns>The blow, at the back of the body and going the way it flew.</returns>
    public Blow Crash(GameEvent happening)
    {
        FighterView? hurled = fighters.Find(happening.Target);
        Vector3 feet = hurled?.Position ?? happening.Position;

        // Whoever is thrown faces the one who threw, so the wall is behind.
        Vector3 away = hurled is null ? Vector3.Forward : -Heading.Forward(hurled.Shown.Yaw);
        return new Blow(feet + chest + (away * 0.35f), away, away, 1, false, Ground(feet));
    }

    /// <summary>Gets the height of the ground under a place.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The height of what one stands on there.</returns>
    public float Ground(Vector3 place)
        => client.Arena?.Floor(place + new Vector3(0, 1, 0)) ?? place.Y;

    private Vector3 Away(ShownFighter? striker, Vector3 feet)
    {
        if (striker is not { State: not null } from)
        {
            return Vector3.Forward;
        }

        Vector3 gap = Heading.Flat(feet - from.Position);
        return gap.LengthSquared() > 0.0004f ? gap.Normalized() : Heading.Forward(from.Yaw);
    }

    // The way a weapon goes follows from the move its bearer is in; someone far off or at rest has thrown or shot what struck.
    private (Vector3 Direction, bool IsCut) Swing(ShownFighter striker, Vector3 feet, Vector3 away)
    {
        FighterState state = striker.State;

        if (state.Action != FighterAction.Move || state.MoveId >= content.Moves.Count || striker.Position.DistanceTo(feet) > 5)
        {
            return (away, false);
        }

        Vector3 right = Heading.Right(striker.Yaw);
        SwingStyle style = content.Moves[state.MoveId].Style;
        Vector3 direction = style switch
        {
            SwingStyle.SlashLeft => (-right * 0.9f) + new Vector3(0, -0.35f, 0) + (away * 0.2f),
            SwingStyle.SlashRight => (right * 0.9f) + new Vector3(0, -0.35f, 0) + (away * 0.2f),
            SwingStyle.Spin => right + (away * 0.2f),
            SwingStyle.Overhead or SwingStyle.Plunge => new Vector3(0, -1, 0) + (away * 0.25f),
            SwingStyle.Uppercut => new Vector3(0, 1, 0) + (away * 0.25f),
            _ => away
        };
        bool isEdged = state.Weapon is WeaponKind.Longsword or WeaponKind.SwordAndShield or WeaponKind.Greataxe or WeaponKind.Katana or WeaponKind.Naginata or WeaponKind.WarFans;
        bool isSwung = style is SwingStyle.SlashLeft or SwingStyle.SlashRight or SwingStyle.Overhead or SwingStyle.Uppercut or SwingStyle.Thrust or SwingStyle.Spin or SwingStyle.Plunge;
        return (direction.Normalized(), isEdged && isSwung);
    }
}
