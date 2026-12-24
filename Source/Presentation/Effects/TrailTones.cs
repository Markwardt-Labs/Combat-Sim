namespace Markwardt.CombatSim;

/// <summary>Chooses the light a weapon leaves in the air: the white of steel for a blade, something softer for wood and fists, and the color of whatever the blow carries when it is more than a plain one.</summary>
internal sealed class TrailTones
{
    /// <summary>Notes which moves are more than a plain blow.</summary>
    /// <param name="content">The game content.</param>
    /// <param name="kit">What the effects are built from.</param>
    public TrailTones(IGameContent content, EffectKit kit)
    {
        this.content = content;
        this.kit = kit;

        foreach (ClassDefinition job in content.Classes)
        {
            skills.Add(job.Ultimate.Id);

            foreach (MoveDefinition skill in job.Skills)
            {
                skills.Add(skill.Id);
            }
        }

        foreach (WeaponDefinition weapon in content.Weapons)
        {
            skills.Add(weapon.Special.Id);
            ripostes.Add(weapon.Riposte.Id);
        }
    }

    private readonly IGameContent content;
    private readonly EffectKit kit;
    private readonly HashSet<int> skills = [];
    private readonly HashSet<int> ripostes = [];
    private readonly Color steel = new(0.86f, 0.93f, 1);
    private readonly Color wood = new(0.85f, 0.84f, 0.78f);
    private readonly Color arcane = new(0.7f, 0.55f, 1);
    private readonly Color charged = new(1, 0.6f, 0.25f);
    private readonly Color riposte = new(1, 0.85f, 0.4f);
    private readonly Color rage = new(1, 0.32f, 0.12f);

    /// <summary>Gets the tint of the trail of a fighter's weapon.</summary>
    /// <param name="shown">The fighter as it is shown.</param>
    /// <returns>The tint for the trail shader.</returns>
    public Vector4 Of(ShownFighter shown)
    {
        FighterState state = shown.State;
        MoveDefinition? move = state.Action == FighterAction.Move && state.MoveId < content.Moves.Count ? content.Moves[state.MoveId] : null;
        StatusKind carried = Carried(move);

        // Light of a color hides a little of what lies behind it, or it would wash out to white against the sky.
        return shown.Tick < state.RageUntil ? kit.Dense(rage, 2.4f, 0.3f)
            : carried is StatusKind.Burn or StatusKind.Chill ? kit.Dense(kit.Tone(carried), 2.4f, 0.3f)
            : state.Charge > 0 ? kit.Dense(charged, 2.4f, 0.3f)
            : move is not null && ripostes.Contains(move.Id) ? kit.Dense(riposte, 2.4f, 0.3f)
            : move is not null && skills.Contains(move.Id) ? kit.Dense(content.Classes[(int)state.Class].Accent, 2.2f, 0.3f)
            : state.Weapon switch
            {
                WeaponKind.ArcaneStaff => kit.Dense(arcane, 1.6f, 0.25f),
                WeaponKind.Fists or WeaponKind.BoStaff or WeaponKind.Longbow => kit.Glow(wood, 0.7f),
                _ => kit.Glow(steel, 1.5f)
            };
    }

    private StatusKind Carried(MoveDefinition? move)
    {
        if (move is null)
        {
            return StatusKind.None;
        }

        for (int index = 0; index < move.Hits.Count; index++)
        {
            if (move.Hits[index].Status != StatusKind.None)
            {
                return move.Hits[index].Status;
            }
        }

        return StatusKind.None;
    }
}
