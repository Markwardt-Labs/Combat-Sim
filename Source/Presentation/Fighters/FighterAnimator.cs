namespace Markwardt.CombatSim;

/// <summary>
/// Chooses the pose of a fighter from its state. Strikes are parts of stored animations whose moment of the hit is laid on the
/// tick the move hits at, so what players see before a strike is exactly how long they have to answer it. The pose is a function
/// of the state and the time alone, apart from a short blend from whatever was shown when the action changed.
/// </summary>
/// <param name="content">The game content.</param>
/// <param name="clips">The animations.</param>
/// <param name="book">How strikes are played.</param>
/// <param name="rack">How weapons are carried.</param>
internal sealed class FighterAnimator(IGameContent content, IClipLibrary clips, SwingBook book, WeaponRack rack)
{
    private readonly BodyPose pose = new();
    private readonly BodyPose before = new();
    private readonly BodyPose mix = new();
    private readonly BodyPose gait = new();
    private readonly BodyPose pace = new();
    private readonly BodyBone[] arms =
    [
        BodyBone.LeftShoulder, BodyBone.LeftUpperArm, BodyBone.LeftLowerArm, BodyBone.LeftHand,
        BodyBone.RightShoulder, BodyBone.RightUpperArm, BodyBone.RightLowerArm, BodyBone.RightHand
    ];

    private readonly BodyBone[] upper =
    [
        BodyBone.Spine, BodyBone.Chest, BodyBone.UpperChest, BodyBone.Neck, BodyBone.Head,
        BodyBone.LeftShoulder, BodyBone.LeftUpperArm, BodyBone.LeftLowerArm, BodyBone.LeftHand,
        BodyBone.RightShoulder, BodyBone.RightUpperArm, BodyBone.RightLowerArm, BodyBone.RightHand
    ];

    private readonly BodyBone[] trunk = [BodyBone.Spine, BodyBone.Chest, BodyBone.UpperChest, BodyBone.Neck, BodyBone.Head];

    private readonly BodyBone[] lower =
    [
        BodyBone.Hips, BodyBone.LeftUpperLeg, BodyBone.LeftLowerLeg, BodyBone.LeftFoot, BodyBone.LeftToes,
        BodyBone.RightUpperLeg, BodyBone.RightLowerLeg, BodyBone.RightFoot, BodyBone.RightToes
    ];

    private readonly float walkSpeed = 1.1f;
    private readonly float jogSpeed = 4.2f;
    private readonly float sprintSpeed = 7;
    private (FighterAction Action, int Tick, int Move, int Beat, bool Grounded) key;
    private float sinceChange;
    private float fade;
    private float stride;
    private float clock;
    private float twist;
    private bool hasPose;

    /// <summary>Gets the pose for a moment.</summary>
    /// <param name="shown">The fighter as shown.</param>
    /// <param name="delta">The seconds since the last call.</param>
    /// <param name="frame">How the body rests.</param>
    /// <returns>The pose, which stays this animator's and changes with the next call.</returns>
    public BodyPose Animate(ShownFighter shown, float delta, BodyFrame frame)
    {
        FighterState state = shown.State;
        HeldWeapon held = rack.Find(state.Weapon);
        MoveDefinition? move = state.Action == FighterAction.Move ? content.Moves[Math.Clamp(state.MoveId, 0, content.Moves.Count - 1)] : null;
        (float Start, float End)[] beats = move is null ? [] : Beats(move);
        int beat = BeatAt(beats, shown.Elapsed);
        (FighterAction Action, int Tick, int Move, int Beat, bool Grounded) next = (state.Action, state.ActionTick, move?.Id ?? -1, beat, state.Grounded || state.Action != FighterAction.None);

        if (hasPose && next != key)
        {
            before.Copy(pose);
            sinceChange = 0;
            fade = Fade(key.Action, next.Action, key.Tick == next.Tick && key.Move == next.Move);
        }

        key = next;
        clock += delta;
        sinceChange += delta;
        float elapsed = shown.Elapsed;
        float seconds = elapsed / SimTime.TicksPerSecond;
        float length = MathF.Max(1, state.ActionEnd - state.ActionTick);
        float progress = Math.Clamp(elapsed / length, 0, 1);
        pose.Clear();
        pose.Grip = held.Grip;

        switch (state.Action)
        {
            case FighterAction.Move:
                Swing(shown, move!, beats, beat, held, frame, delta);
                break;
            case FighterAction.Block:
                Block(shown, held, delta);
                break;
            case FighterAction.Dodge:
                clips.Clip("UAL1/Roll").Sample(0.1f + (Math.Clamp(elapsed / FighterMotor.DodgeTicks, 0, 1) * 0.98f), pose);
                pose.Turn = Heading.Wrap(state.MotionYaw - shown.Yaw) * Ease(elapsed / 3) * (1 - Ease((elapsed - (FighterMotor.DodgeTicks - 7)) / 7));
                break;
            case FighterAction.Stagger:
                BodyClip hit = clips.Clip(length > 34 ? "UAL2/Idle_Shield_Break" : state.ActionTick % 2 == 0 ? "UAL1/Hit_Chest" : "UAL1/Hit_Head");
                hit.Sample(progress * hit.Length * (length > 34 ? 0.85f : 1), pose);
                pose.Tilt = new Quaternion(Vector3.Right, 0.2f * (1 - progress) * (1 - progress));
                break;
            case FighterAction.Parried:
                clips.Clip("UAL2/Idle_Shield_Break").Sample(0.05f + (progress * 0.75f), pose);
                pose.Tilt = new Quaternion(Vector3.Right, 0.16f * (1 - progress));
                break;
            case FighterAction.GuardBroken:
                clips.Clip("UAL2/Idle_Shield_Break").Sample(0.08f + (progress * 0.6f), pose);
                pose.Tilt = new Quaternion(Vector3.Right, 0.24f * MathF.Sin(progress * MathF.PI));
                pose.Hold = 0;
                break;
            case FighterAction.Launched:
                clips.Clip("UAL2/Hit_Knockback").Sample(0.1f + (0.1f * Ease(elapsed / 12)), pose);
                pose.Hold = 0;
                pose.Grip = 0.3f;
                break;
            case FighterAction.Knockdown:
                clips.Clip("UAL2/Hit_Knockback").Sample(0.2f + (seconds * 1.3f), pose);
                pose.Hold = 0;
                pose.Grip = 0.3f;
                break;
            case FighterAction.GetUp:
                clips.Clip("UAL2/LayToIdle").Sample(Mathf.Lerp(0.5f, 1.5f, Math.Clamp(elapsed / FighterMotor.GetUpTicks, 0, 1)), pose);
                pose.Hold = Ease((elapsed - 12) / 6);
                break;
            case FighterAction.Grabbing:
                Clutch(held, frame);
                break;
            case FighterAction.Grabbed:
                clips.Clip("UAL1/Hit_Chest").Sample(0.02f, pose);
                pose.Hold = 0;
                pose.Grip = 0.2f;

                if (!state.Grounded)
                {
                    Invert(elapsed);
                }

                break;
            case FighterAction.Dropping:
                Clutch(held, frame);
                Invert(elapsed);
                break;
            case FighterAction.WallRun:
                RunWall(shown, delta);
                break;
            case FighterAction.Dead:
                clips.Clip("UAL1/Death01").Sample(seconds * 1.3f, pose);
                pose.Hold = 0;
                pose.Grip = 0.25f;
                break;
            default:
                Locomote(shown, held, delta, pose);
                break;
        }

        if (hasPose && sinceChange < fade)
        {
            mix.Copy(before);
            mix.Blend(pose, Ease(sinceChange / fade));
            pose.Copy(mix);
        }

        hasPose = true;
        return pose;
    }

    /// <summary>Gets whether the weapon should leave a trail.</summary>
    /// <param name="shown">The fighter as shown.</param>
    /// <returns>Whether a strike is live or about to be.</returns>
    public bool IsSwinging(ShownFighter shown)
        => shown.State.Action == FighterAction.Move
            && shown.State.MoveId < content.Moves.Count
            && content.Moves[shown.State.MoveId].Hits.Any(hit => shown.Elapsed >= hit.Start - 4 && shown.Elapsed <= hit.End + 2);

    private float Fade(FighterAction from, FighterAction to, bool isSameMove)
        => to switch
        {
            FighterAction.Move => isSameMove ? 0.09f : 0.07f,
            FighterAction.Stagger or FighterAction.Parried or FighterAction.GuardBroken or FighterAction.Launched or FighterAction.Dodge => 0.05f,
            FighterAction.Knockdown or FighterAction.Grabbed or FighterAction.Grabbing => 0.08f,
            FighterAction.Block or FighterAction.GetUp or FighterAction.Dead => 0.1f,
            _ => from switch
            {
                FighterAction.Move => 0.24f,
                FighterAction.Dodge or FighterAction.GetUp => 0.14f,
                _ => 0.16f
            }
        };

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

    // A strike is followed through for a moment before the next one is wound up.
    private float Handover(IReadOnlyList<(float Start, float End)> beats, int beat)
        => beats[beat].Start + MathF.Min(7, (beats[beat + 1].Start - beats[beat].Start) * 0.4f);

    private int BeatAt(IReadOnlyList<(float Start, float End)> beats, float elapsed)
    {
        int beat = 0;

        while (beat < beats.Count - 1 && elapsed >= Handover(beats, beat))
        {
            beat++;
        }

        return beat;
    }

    private void Swing(ShownFighter shown, MoveDefinition move, (float Start, float End)[] beats, int beat, HeldWeapon held, BodyFrame frame, float delta)
    {
        SwingClip swing = book.Find(move.Style, shown.State.Weapon, beat, beats.Length);
        BodyClip clip = clips.Clip(swing.Clip);
        float begin = beat == 0 ? 0 : Handover(beats, beat - 1);
        float wait = MathF.Max(1, beats[beat].Start - begin) / SimTime.TicksPerSecond;
        float since = (shown.Elapsed - begin) / SimTime.TicksPerSecond;
        float end = swing.End ?? clip.Length;
        float way = end >= swing.Impact ? 1 : -1;
        float span = MathF.Abs(swing.Impact - swing.Start);
        float snap = MathF.Min(swing.Snap, MathF.Min(span, wait));
        float left = wait - since;

        if (left <= snap)
        {
            float time = swing.Impact - (way * left);

            if (way * (time - end) <= 0 || swing.Recover is null)
            {
                clip.Sample(way > 0 ? MathF.Min(time, end) : MathF.Max(time, end), pose);
            }
            else
            {
                clips.Clip(swing.Recover).Sample(MathF.Abs(time - end), pose);
            }
        }
        else
        {
            // Whatever comes before the quick part fills the time there is: stretched when there is more of it, cut short when less.
            float room = wait - snap;
            float early = span - snap;

            if (swing.Lead is not null && room > early + 0.04f && since < room - early)
            {
                BodyClip lead = clips.Clip(swing.Lead);
                lead.Sample(since / (room - early) * lead.Length, pose);
            }
            else if (swing.Lead is not null && room > early + 0.04f)
            {
                clip.Sample(swing.Start + (way * (since - (room - early))), pose);
            }
            else if (room >= early)
            {
                float done = since / room;
                clip.Sample(swing.Start + (way * early * (1 - MathF.Pow(1 - done, 1.7f))), pose);
            }
            else
            {
                clip.Sample(swing.Impact - (way * left), pose);
            }
        }

        pose.Grip = swing.Grip;
        pose.Hold = swing.KeepsHold ? 1 : 0;
        Overlay(swing.Overlay, since, wait, beat % 2 == 1, frame);

        if (move.Style == SwingStyle.Spin && beats.Length > 1)
        {
            pose.Turn = beats.Sum(range => Ease((shown.Elapsed - range.Start + 6) / (range.End - range.Start + 10))) * MathF.Tau;
        }

        float speed = Heading.Flat(shown.State.Velocity).Length();

        if (move.Control > 0 && move.Style != SwingStyle.Spin && speed > 0.5f)
        {
            float share = Ease((speed - 0.5f) / 1.5f);
            Locomote(shown, held, delta, pace);
            pose.Blend(pace, share, lower);
            pose.Hips = pose.Hips.Lerp(pace.Hips, share);
        }
    }

    // Poses what no animation has, over the body of one that comes close.
    private void Overlay(SwingOverlay overlay, float since, float wait, bool isMirrored, BodyFrame frame)
    {
        float after = since - wait;
        float quick = 0.09f;
        float coil = Ease(since / MathF.Max(0.05f, wait - quick));
        float strike = Ease((since - (wait - quick)) / quick);
        float side = isMirrored ? -1 : 1;

        switch (overlay)
        {
            case SwingOverlay.Thrust:
                float thrust = Ease(since / 0.1f) * (1 - Ease((after - 0.14f) / 0.22f));
                pose.Reach = new Vector3(-0.3f, 1.2f, -0.1f).Lerp(new Vector3(-0.1f, 1.22f, 0.74f), strike);
                pose.Reaching = thrust;
                pose.Point = new Vector3(0.12f * (1 - strike), 0.03f, 1);
                pose.Facing = Vector3.Down;
                pose.Pointing = thrust;
                break;
            case SwingOverlay.Plunge:
                float plunge = Ease(since / 0.12f) * (1 - Ease((after - 0.3f) / 0.25f));
                pose.Reach = new Vector3(-0.16f, 1.42f, 0.3f).Lerp(new Vector3(-0.1f, 0.72f, 0.42f), strike);
                pose.Reaching = plunge;
                pose.Point = new Vector3(0, -1, 0.12f);
                pose.Facing = Vector3.Back;
                pose.Pointing = plunge;
                break;
            case SwingOverlay.Kick:
                float kick = coil * (1 - Ease((after - 0.08f) / 0.2f));
                BodyBone thigh = isMirrored ? BodyBone.LeftUpperLeg : BodyBone.RightUpperLeg;
                BodyBone shin = isMirrored ? BodyBone.LeftLowerLeg : BodyBone.RightLowerLeg;
                BodyBone foot = isMirrored ? BodyBone.LeftFoot : BodyBone.RightFoot;
                pose.Aim(frame, thigh, shin, new Vector3(-0.1f * side, -0.3f - (0.1f * strike), 0.95f), kick);
                pose.Aim(frame, shin, foot, new Vector3(0, -0.95f, -0.3f).Lerp(new Vector3(-0.04f * side, -0.02f, 1), strike), kick);
                pose.Tilt = new Quaternion(Vector3.Right, 0.2f * strike * kick);
                break;
            case SwingOverlay.FlyingKick:
                pose.Aim(frame, BodyBone.RightUpperLeg, BodyBone.RightLowerLeg, new Vector3(-0.05f, -0.42f, 0.9f));
                pose.Aim(frame, BodyBone.RightLowerLeg, BodyBone.RightFoot, new Vector3(-0.03f, -0.38f, 0.92f));
                pose.Aim(frame, BodyBone.LeftUpperLeg, BodyBone.LeftLowerLeg, new Vector3(0.12f, -0.45f, 0.7f));
                pose.Aim(frame, BodyBone.LeftLowerLeg, BodyBone.LeftFoot, new Vector3(0.05f, -0.55f, -0.8f));
                pose.Tilt = new Quaternion(Vector3.Right, 0.32f);
                break;
            case SwingOverlay.Raise:
                float raise = Ease(since / MathF.Max(0.1f, wait)) * (1 - Ease((after - 0.3f) / 0.3f));
                pose.Aim(frame, BodyBone.LeftUpperArm, BodyBone.LeftLowerArm, new Vector3(0.5f, 0.82f, 0.25f), raise);
                pose.Aim(frame, BodyBone.LeftLowerArm, BodyBone.LeftHand, new Vector3(0.12f, 0.95f, 0.28f), raise);
                pose.Aim(frame, BodyBone.RightUpperArm, BodyBone.RightLowerArm, new Vector3(-0.5f, 0.82f, 0.25f), raise);
                pose.Aim(frame, BodyBone.RightLowerArm, BodyBone.RightHand, new Vector3(-0.12f, 0.95f, 0.28f), raise);
                break;
            default:
                break;
        }
    }

    private void Ready(HeldWeapon held, BodyPose target)
    {
        clips.Clip(held.Stance).Sample(held.Still ?? clock, target);

        if (held.Rise > 0)
        {
            clips.Clip("UAL1/Idle").Sample(clock, mix);
            target.Blend(mix, held.Rise, lower);
            target.Blend(mix, held.Rise * 0.75f, trunk);
            target.Hips = target.Hips.Lerp(mix.Hips, held.Rise);
        }

        if (held.Guard is Vector3 guard)
        {
            target.Reach = guard;
            target.Reaching = 1;
            target.Point = held.GuardPoint;
            target.Facing = held.GuardEdge;
            target.Pointing = 1;
        }
    }

    // Standing, walking, running and being in the air, with the arms kept where the weapon is at the ready.
    private void Locomote(ShownFighter shown, HeldWeapon held, float delta, BodyPose target)
    {
        FighterState state = shown.State;
        Ready(held, target);

        if (!state.Grounded)
        {
            clips.Clip("UAL1/Jump").Sample(clock, gait);
            gait.Blend(target, held.Carry * 0.6f, arms);
            target.Blend(gait, 1, lower);
            target.Blend(gait, 1, upper);
            target.Hips = gait.Hips;
            return;
        }

        Vector3 velocity = Heading.Flat(state.Velocity);
        float speed = velocity.Length();

        if (speed < 0.15f)
        {
            twist *= MathF.Exp(-10 * delta);
            return;
        }

        float ahead = velocity.Dot(Heading.Forward(shown.Yaw)) / speed;
        float aside = velocity.Dot(Heading.Right(shown.Yaw)) / speed;
        float angle = MathF.Atan2(aside, ahead);
        bool isBackward = MathF.Abs(angle) > 1.9f;
        float wanted = Math.Clamp(isBackward ? angle - (MathF.Sign(angle) * MathF.PI) : angle, -1.25f, 1.25f);
        twist = Mathf.Lerp(twist, wanted, 1 - MathF.Exp(-14 * delta));

        BodyClip walk = clips.Clip("UAL1/Walk");
        BodyClip jog = clips.Clip("UAL1/Jog_Fwd");
        BodyClip sprint = clips.Clip("UAL1/Sprint");
        bool isSlow = speed < jogSpeed;
        BodyClip first = isSlow ? walk : jog;
        BodyClip second = isSlow ? jog : sprint;
        float share = isSlow ? Math.Clamp((speed - walkSpeed) / (jogSpeed - walkSpeed), 0, 1) : Math.Clamp((speed - jogSpeed) / (sprintSpeed - jogSpeed), 0, 1);
        float natural = isSlow ? Mathf.Lerp(walkSpeed, jogSpeed, share) : Mathf.Lerp(jogSpeed, sprintSpeed, share);
        float cadence = Mathf.Lerp(1 / first.Length, 1 / second.Length, share) * Math.Clamp(speed / natural, 0.55f, 1.3f);
        stride = Mathf.PosMod(stride + ((isBackward ? -1 : 1) * cadence * delta), 1);

        // The walk puts its feet down a little later in its cycle than the runs do.
        first.Sample((stride + (isSlow ? 0.14f : 0)) * first.Length, gait);
        second.Sample(stride * second.Length, mix);
        gait.Blend(mix, share);
        gait.Hips = gait.Hips.Lerp(mix.Hips, share);
        gait.Twist(-twist, 0.9f);
        gait.Blend(target, held.Carry * (state.Sprinting ? 0.45f : 1), arms);

        // At a run the arms pump, and the guard gives way to them.
        float rush = 1 - (0.7f * Ease((speed - jogSpeed) / (sprintSpeed - jogSpeed)));
        target.Reaching *= rush;
        target.Pointing *= rush;

        float moving = Ease((speed - 0.15f) / 0.9f);
        target.Blend(gait, moving, lower);
        target.Blend(gait, moving, upper);
        target.Hips = target.Hips.Lerp(gait.Hips, moving);
    }

    private void Block(ShownFighter shown, HeldWeapon held, float delta)
    {
        Locomote(shown, held, delta, pose);
        pose.Reaching = 0;
        pose.Pointing = 0;

        if (held.HasShield)
        {
            clips.Clip("UAL2/Idle_Shield").Sample(clock, gait);
        }
        else
        {
            clips.Clip("UAL2/Sword_Block").Sample(0.4f, gait);
        }

        float still = 1 - Ease((Heading.Flat(shown.State.Velocity).Length() - 0.2f) / 0.8f);
        pose.Blend(gait, still, lower);
        pose.Hips = pose.Hips.Lerp(gait.Hips, still);
        pose.Blend(gait, 1, upper);

        if (held.HasShield)
        {
            // The guard of the animation is a loose one: bring the shield up in front of the face.
            pose.Rotations[(int)BodyBone.Spine] = new Quaternion(Vector3.Right, 0.12f) * pose.Rotations[(int)BodyBone.Spine];
        }
    }

    // Both arms out ahead with a hold on someone.
    private void Clutch(HeldWeapon held, BodyFrame frame)
    {
        Ready(held, pose);
        pose.Reaching = 0;
        pose.Pointing = 0;
        pose.Aim(frame, BodyBone.LeftUpperArm, BodyBone.LeftLowerArm, new Vector3(0.22f, -0.12f, 0.95f));
        pose.Aim(frame, BodyBone.LeftLowerArm, BodyBone.LeftHand, new Vector3(-0.2f, 0.12f, 0.95f));
        pose.Aim(frame, BodyBone.RightUpperArm, BodyBone.RightLowerArm, new Vector3(-0.22f, -0.12f, 0.95f));
        pose.Aim(frame, BodyBone.RightLowerArm, BodyBone.RightHand, new Vector3(0.2f, 0.12f, 0.95f));
        pose.Hold = 0;
        pose.Grip = 0.7f;
    }

    // Turns over and spins on the way down, as both do in an aerial grab.
    private void Invert(float elapsed)
    {
        float over = Ease((elapsed - 6) / 10);
        pose.Tilt = new Quaternion(Vector3.Back, over * MathF.PI);
        pose.Turn = Mathf.DegToRad(MathF.Max(0, elapsed - 14) * 30);
        pose.Lift = over * 0.1f;
    }

    private void RunWall(ShownFighter shown, float delta)
    {
        // The body leans out from the wall, so that the feet are on it.
        Vector3 wall = Heading.Forward(shown.State.MotionYaw);
        float ahead = wall.Dot(Heading.Forward(shown.Yaw));
        float aside = wall.Dot(Heading.Right(shown.Yaw));
        BodyClip sprint = clips.Clip("UAL1/Sprint");
        stride = Mathf.PosMod(stride + (delta * 1.6f / sprint.Length), 1);
        sprint.Sample(stride * sprint.Length, pose);
        pose.Tilt = Quaternion.FromEuler(new Vector3(Mathf.DegToRad(-ahead * 55), 0, Mathf.DegToRad(-aside * 40)));
    }

    private float Ease(float value)
    {
        float clamped = Math.Clamp(value, 0, 1);
        return clamped * clamped * (3 - (2 * clamped));
    }
}
