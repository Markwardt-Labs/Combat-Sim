namespace Markwardt.CombatSim;

/// <summary>
/// Chooses the pose of a fighter from its state. Swings follow the timing data of the move, so what players see before a strike is
/// exactly how long they have to answer it.
/// </summary>
/// <param name="content">The game content.</param>
/// <param name="book">The key poses.</param>
internal sealed class FighterAnimator(IGameContent content, PoseBook book)
{
    private float stride;

    /// <summary>Gets the pose for a moment.</summary>
    /// <param name="shown">The fighter as shown.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <returns>The pose.</returns>
    public Pose Animate(ShownFighter shown, float delta)
    {
        FighterState state = shown.State;
        float elapsed = shown.Elapsed;
        Pose ready = Ready(state.Weapon);

        return state.Action switch
        {
            FighterAction.Move => AnimateMove(content.Moves[Math.Clamp(state.MoveId, 0, content.Moves.Count - 1)], elapsed, Walk(state, ready, delta), state.Weapon),
            FighterAction.Block => (state.Weapon == WeaponKind.SwordAndShield ? book.ShieldBlock : book.Block).OnLegsOf(Walk(state, ready, delta)),
            FighterAction.Dodge => AnimateDodge(shown, ready, elapsed),
            FighterAction.Stagger => book.Stagger.Blend(ready, Ease((elapsed - 8) / 20)),
            FighterAction.Parried => book.Parried,
            FighterAction.GuardBroken => book.Broken,
            FighterAction.Launched => book.Airborne,
            FighterAction.Knockdown => book.Lying,
            FighterAction.GetUp => book.Lying.Blend(book.Rising, Ease(elapsed / 10)).Blend(ready, Ease((elapsed - 10) / 10)),
            FighterAction.Grabbing => book.Grabbing,
            FighterAction.Grabbed => state.Grounded ? book.Grabbed : Inverted(book.Grabbed, elapsed),
            FighterAction.Dropping => Inverted(book.Grabbing, elapsed),
            FighterAction.WallRun => AnimateWallRun(shown, elapsed),
            FighterAction.Dead => book.Lying,
            _ => state.Grounded ? Walk(state, ready, delta) : book.Jump
        };
    }

    /// <summary>Gets whether the weapon should leave a trail.</summary>
    /// <param name="shown">The fighter as shown.</param>
    /// <returns>Whether a strike is live or about to be.</returns>
    public bool IsSwinging(ShownFighter shown)
        => shown.State.Action == FighterAction.Move
            && shown.State.MoveId < content.Moves.Count
            && content.Moves[shown.State.MoveId].Hits.Any(hit => shown.Elapsed >= hit.Start - 4 && shown.Elapsed <= hit.End + 2);

    private Pose Ready(WeaponKind weapon)
        => weapon switch
        {
            WeaponKind.Longsword or WeaponKind.Greataxe or WeaponKind.Naginata or WeaponKind.BoStaff or WeaponKind.Katana => book.TwoHanded,
            WeaponKind.Fists => book.Unarmed,
            WeaponKind.Longbow => book.Archer,
            _ => book.Guard
        };

    private Pose AnimateMove(MoveDefinition move, float elapsed, Pose stance, WeaponKind weapon)
    {
        (float Start, float End)[] beats = Beats(move);
        int beat = Array.FindIndex(beats, candidate => elapsed <= candidate.End);
        SwingStyle style = Vary(move.Style, beat < 0 ? beats.Length - 1 : beat, beats.Length, weapon);
        (Pose windup, Pose strike) = book.Swing(style);
        Pose pose;

        if (beat < 0)
        {
            float last = beats[^1].End;
            pose = strike.Blend(stance, Ease((elapsed - last - 4) / MathF.Max(4, move.Duration - last - 6)));
        }
        else
        {
            float from = beat == 0 ? 0 : beats[beat - 1].End;
            float swing = MathF.Max(from, beats[beat].Start - 4);
            Pose begin = beat == 0 ? stance : strike;
            pose = elapsed < swing
                ? begin.Blend(windup, Ease((elapsed - from) / MathF.Max(1, (swing - from) * 0.75f)))
                : windup.Blend(strike, Ease((elapsed - swing) / MathF.Max(1, beats[beat].Start + 1 - swing)));
        }

        if (move.Style == SwingStyle.Spin)
        {
            float turns = beats.Sum(range => Ease((elapsed - range.Start + 6) / (range.End - range.Start + 10)));
            pose = pose with { Hips = new Vector3(pose.Hips.X, pose.Hips.Y + (turns * 360), pose.Hips.Z) };
        }

        return move.Control > 0 && move.Style != SwingStyle.Spin ? pose.OnLegsOf(stance) : pose;
    }

    // Moments a move builds up to: its strikes, or without any whatever else it does.
    private (float Start, float End)[] Beats(MoveDefinition move)
    {
        if (move.Hits.Count > 0)
        {
            return [.. move.Hits.Select(hit => ((float)hit.Start, (float)Math.Min(hit.End, hit.Start + 6)))];
        }

        float release = move.Projectiles.Select(projectile => projectile.Tick)
            .Concat(move.Zones.Select(zone => zone.Tick))
            .Concat(move.Boons.Select(boon => boon.Tick))
            .DefaultIfEmpty(Math.Min(8, move.Duration / 2))
            .First();
        return [(release, release + 5)];
    }

    private SwingStyle Vary(SwingStyle style, int beat, int beats, WeaponKind weapon)
        => style switch
        {
            SwingStyle.PunchRight when beats > 1 && beat % 2 == 1 => SwingStyle.PunchLeft,
            SwingStyle.Shoot when weapon != WeaponKind.Longbow => SwingStyle.Cast,
            _ => style
        };

    private Pose AnimateDodge(ShownFighter shown, Pose ready, float elapsed)
    {
        // Lean into the direction of travel, seen from the body.
        float angle = Heading.Wrap(shown.State.MotionYaw - shown.Yaw);
        Pose dodge = book.Dodge with { Hips = new Vector3(-22 * MathF.Cos(angle), 0, 28 * MathF.Sin(angle)) };
        return ready.Blend(dodge, Ease(elapsed / 4)).Blend(ready, Ease((elapsed - 16) / 9));
    }

    // Turns over and spins on the way down, as both do in an aerial grab.
    private Pose Inverted(Pose pose, float elapsed)
    {
        float over = Ease((elapsed - 6) / 10);
        return pose with { Offset = new Vector3(0, over * 0.1f, 0), Hips = new Vector3(0, MathF.Max(0, elapsed - 14) * 30, over * 180) };
    }

    private Pose AnimateWallRun(ShownFighter shown, float elapsed)
    {
        // The body leans out from the wall, so that the feet are on it.
        Vector3 wall = Heading.Forward(shown.State.MotionYaw);
        float ahead = wall.Dot(Heading.Forward(shown.Yaw));
        float aside = wall.Dot(Heading.Right(shown.Yaw));
        float swing = MathF.Sin(elapsed * 0.55f);
        return book.Jump with
        {
            Hips = new Vector3(-ahead * 55, 0, -aside * 40),
            LegRight = new Vector3(35 + (swing * 45), 0, 0),
            KneeRight = -45,
            LegLeft = new Vector3(35 - (swing * 45), 0, 0),
            KneeLeft = -45,
            ArmRight = new Vector3(-swing * 50, 0, 20),
            ArmLeft = new Vector3(swing * 50, 0, -20)
        };
    }

    private Pose Walk(FighterState state, Pose ready, float delta)
    {
        Vector3 velocity = Heading.Flat(state.Velocity);
        float speed = velocity.Length();

        if (speed < 0.4f)
        {
            stride *= MathF.Exp(-8 * delta);
            float breath = MathF.Sin(Time.GetTicksMsec() * 0.0025f);
            return ready with { Torso = ready.Torso + new Vector3(breath, 0, 0), Offset = ready.Offset + new Vector3(0, breath * 0.008f, 0) };
        }

        stride += speed * delta * 2.3f;
        float ahead = velocity.Dot(Heading.Forward(state.Yaw)) / speed;
        float aside = velocity.Dot(Heading.Right(state.Yaw)) / speed;
        float reach = Math.Clamp(speed * 6.5f, 10, 48);
        float swing = MathF.Sin(stride);
        float lift = MathF.Cos(stride);
        Pose legs = ready with
        {
            Offset = new Vector3(0, -0.05f + (MathF.Abs(lift) * 0.05f), 0),
            LegRight = new Vector3(swing * reach * ahead, 0, swing * reach * 0.7f * aside),
            KneeRight = -12 - (MathF.Max(0, lift) * reach * 1.3f),
            LegLeft = new Vector3(-swing * reach * ahead, 0, -swing * reach * 0.7f * aside),
            KneeLeft = -12 - (MathF.Max(0, -lift) * reach * 1.3f)
        };

        if (!state.Sprinting)
        {
            return legs with { Torso = ready.Torso + new Vector3(-4 * ahead, swing * 5, -4 * aside) };
        }

        return legs with
        {
            Torso = new Vector3(-24, swing * 12, 0),
            Head = new Vector3(14, 0, 0),
            ArmRight = new Vector3(-swing * 45, 0, 10),
            ElbowRight = 70,
            ArmLeft = new Vector3(swing * 45, 0, -10),
            ElbowLeft = 70
        };
    }

    private float Ease(float value)
    {
        float clamped = Math.Clamp(value, 0, 1);
        return clamped * clamped * (3 - (2 * clamped));
    }
}
