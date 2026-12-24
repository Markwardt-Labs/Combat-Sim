namespace Markwardt.CombatSim;

/// <summary>Watches what the fighters do from one picture to the next and shows what the host sends no event for: the water a dodge, a landing or a run throws up, a body that goes down, a blessing that takes hold, a spell that goes off around its caster and a step through the air.</summary>
/// <param name="content">The game content.</param>
/// <param name="effects">The effects.</param>
internal sealed class FighterEffects(IGameContent content, EffectLayer effects)
{
    private readonly Dictionary<int, (FighterAction Action, int ActionTick, float Elapsed, bool Grounded, float Fall, Vector3 Position, float Run, bool IsLeft)> last = [];
    private readonly float stride = 1.7f;

    /// <summary>Looks at a fighter as it is shown now.</summary>
    /// <param name="fighter">The fighter.</param>
    public void Watch(ShownFighter fighter)
    {
        FighterState state = fighter.State;
        bool isKnown = last.TryGetValue(fighter.Id, out (FighterAction Action, int ActionTick, float Elapsed, bool Grounded, float Fall, Vector3 Position, float Run, bool IsLeft) before);
        float run = before.Run;
        bool isLeft = before.IsLeft;

        if (isKnown && state.IsAlive)
        {
            Vector3 heading = Heading.Flat(state.Velocity);
            Vector3 going = heading.LengthSquared() > 0.01f ? heading.Normalized() : Vector3.Zero;

            if (state.Action != before.Action)
            {
                Begin(fighter, going);
            }

            if (state.Grounded && !before.Grounded && before.Fall < -5)
            {
                effects.Splash(fighter.Position, Vector3.Zero, Math.Clamp(-before.Fall / 14, 0.2f, 1));
            }

            if (state.Action == FighterAction.Move && state.MoveId < content.Moves.Count)
            {
                bool isSame = before.Action == FighterAction.Move && before.ActionTick == state.ActionTick;
                Moments(fighter, content.Moves[state.MoveId], isSame ? before.Elapsed : -1, before.Position);
            }

            if (state is { Grounded: true, Sprinting: true, Action: FighterAction.None })
            {
                run += Heading.Flat(fighter.Position - before.Position).Length();

                if (run >= stride)
                {
                    run = 0;
                    isLeft = !isLeft;
                    effects.Step(fighter.Position + (Heading.Right(fighter.Yaw) * (isLeft ? -0.16f : 0.16f)), going);
                }
            }
        }

        last[fighter.Id] = (state.Action, state.ActionTick, fighter.Elapsed, state.Grounded, state.Velocity.Y, fighter.Position, run, isLeft);
    }

    /// <summary>Forgets a fighter who is gone.</summary>
    /// <param name="id">The entity id.</param>
    public void Forget(int id)
        => last.Remove(id);

    private void Begin(ShownFighter fighter, Vector3 going)
    {
        switch (fighter.State.Action)
        {
            case FighterAction.Dodge or FighterAction.WallRun:
                effects.Splash(fighter.Position, -going, 0.35f);
                break;

            case FighterAction.Knockdown:
                effects.Slam(fighter.Position, 0.55f);
                break;
        }
    }

    // What a move does at a set tick shows in the picture in which the fighter has passed that tick.
    private void Moments(ShownFighter fighter, MoveDefinition move, float before, Vector3 from)
    {
        float now = fighter.Elapsed;
        StatusKind gift = StatusKind.None;

        for (int index = 0; index < move.Boons.Count; index++)
        {
            BoonDefinition boon = move.Boons[index];
            gift = boon.Status == StatusKind.None ? gift : boon.Status;

            if (before < boon.Tick && now >= boon.Tick)
            {
                effects.Boon(fighter.Position, boon.Status);
            }
        }

        for (int index = 0; index < move.Hits.Count; index++)
        {
            HitDefinition hit = move.Hits[index];

            if (hit.Arc < 360 || before >= hit.Start || now < hit.Start)
            {
                continue;
            }

            if (move.Style == SwingStyle.Plunge)
            {
                effects.Slam(fighter.Position, Math.Clamp(hit.Damage / 24, 0.4f, 1));
            }
            else if (move.Style is SwingStyle.Cast or SwingStyle.Raise or SwingStyle.Stance)
            {
                effects.Spells.Pulse(fighter.Position, hit.Range, content.Classes[(int)fighter.State.Class].Accent, gift == StatusKind.None ? hit.Status : gift);
            }
        }

        // A step through the air shows as a leap no body could make in one picture, whenever the host lets it happen.
        if (move.Teleport is not null && before >= 0 && from.DistanceSquaredTo(fighter.Position) > 6.25f)
        {
            effects.Blink(from, fighter.Position, content.Classes[(int)fighter.State.Class].Accent);
        }
    }
}
