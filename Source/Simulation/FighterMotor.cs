namespace Markwardt.CombatSim;

/// <summary>
/// Advances one fighter by one tick from its own input: movement, action changes, costs and timers. The host runs it for everyone
/// and each client runs it ahead of the host for its own fighter, so it must depend on nothing but its arguments. Whatever needs
/// a second fighter's consent, such as hits, is left to <see cref="World"/>.
/// </summary>
/// <param name="content">The game content.</param>
/// <param name="arena">The map.</param>
internal sealed class FighterMotor(IGameContent content, Arena arena)
{
    /// <summary>Length of a dodge in ticks.</summary>
    public static readonly int DodgeTicks = 23;

    /// <summary>How long a blocked hit holds the guard in place.</summary>
    public static readonly int GuardStunTicks = 14;

    /// <summary>How long a new block parries.</summary>
    public static readonly int ParryTicks = 10;

    /// <summary>How long a knocked down fighter lies.</summary>
    public static readonly int KnockdownTicks = 46;

    /// <summary>How long getting up takes.</summary>
    public static readonly int GetUpTicks = 20;

    /// <summary>The longest a wall can be run.</summary>
    public static readonly int WallRunTicks = 28;

    /// <summary>How long a fighter that has arrived and does nothing stays untouchable, for a player who cannot act yet.</summary>
    public static readonly int WaitTicks = SimTime.Ticks(12);

    /// <summary>How long a fighter that has arrived stays untouchable once it stirs.</summary>
    public static readonly int ArrivalTicks = SimTime.Ticks(2.5f);

    /// <summary>Fury needed for an ultimate.</summary>
    public static readonly float FullFury = 100;

    private readonly int[] scratch = new int[FighterState.FieldCount];
    private readonly float gravity = 27;
    private readonly int bufferTicks = 14;
    private readonly int comboGrace = 20;
    private readonly int swapTicks = 8;
    private readonly int maxAirActions = 3;
    private readonly int guardCounterDelay = 5;
    private readonly int dodgeCancel = 13;
    private readonly InputButtons[] priorities =
    [
        InputButtons.Dodge, InputButtons.Ultimate, InputButtons.Skill1, InputButtons.Skill2, InputButtons.Skill3, InputButtons.Special,
        InputButtons.Grab, InputButtons.Heavy, InputButtons.Light, InputButtons.Jump, InputButtons.Swap, InputButtons.Blade
    ];

    /// <summary>Gets the move a fighter is performing.</summary>
    /// <param name="state">The fighter.</param>
    /// <returns>The move, or null when it is doing something else.</returns>
    public MoveDefinition? CurrentMove(FighterState state)
        => state.Action == FighterAction.Move && state.MoveId >= 0 && state.MoveId < content.Moves.Count ? content.Moves[state.MoveId] : null;

    /// <summary>Gets whether nothing can connect with a fighter.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="tick">The current tick.</param>
    /// <returns>Whether attacks pass through.</returns>
    public bool IsUntouchable(FighterState state, int tick)
    {
        int elapsed = tick - state.ActionTick;
        return tick < state.SafeUntil || state.Action switch
        {
            FighterAction.Dead or FighterAction.Knockdown or FighterAction.GetUp => true,
            FighterAction.Move when CurrentMove(state) is { } move => elapsed >= move.EvadeStart && elapsed < move.EvadeEnd,
            _ => IsEvading(state, tick)
        };
    }

    /// <summary>Gets whether a fighter is in the untouchable part of a dodge.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="tick">The current tick.</param>
    /// <returns>Whether it is.</returns>
    public bool IsEvading(FighterState state, int tick)
        => state.Action == FighterAction.Dodge && tick - state.ActionTick is >= 1 and <= 14;

    /// <summary>Gets whether a fighter would shrug off light hits.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="tick">The current tick.</param>
    /// <returns>Whether it is armored.</returns>
    public bool IsArmored(FighterState state, int tick)
        => tick < state.RageUntil || (CurrentMove(state) is { } move && tick - state.ActionTick >= move.ArmorStart && tick - state.ActionTick < move.ArmorEnd);

    /// <summary>Advances a fighter by one tick.</summary>
    /// <param name="state">The fighter, which is changed.</param>
    /// <param name="input">What its player asks for.</param>
    /// <param name="tick">The tick being simulated.</param>
    /// <param name="others">The other living fighters.</param>
    public void Step(FighterState state, FighterInput input, int tick, IReadOnlyList<BodyInfo> others)
    {
        state.Pressed = input.Buttons & ~state.Held;
        state.Held = input.Buttons;
        state.Impact = 0;

        if (state.IsAlive)
        {
            // Whoever arrives may still be looking at a loading screen, so the wait for the first sign of life is not taken from the protection.
            if (state.SafeUntil - tick > ArrivalTicks && (input.Buttons != InputButtons.None || input.MoveX != 0 || input.MoveY != 0))
            {
                state.SafeUntil = tick + ArrivalTicks;
            }

            state.AimYaw = input.YawAngle;
            state.AimPitch = input.PitchAngle;
            Recover(state, tick);
            Buffer(state, tick);
            Advance(state, input, tick, others);
        }
        else
        {
            Slow(state, 12);
        }

        Vector3 wall = Integrate(state, others);

        if (wall != Vector3.Zero)
        {
            TryWallRun(state, wall, input.Wish, tick);
        }
        else if (state.Action == FighterAction.WallRun)
        {
            Begin(state, FighterAction.None, tick);
        }

        state.Snap(scratch);
    }

    /// <summary>Puts a fighter into an action, dropping whatever it was doing.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="action">The new action.</param>
    /// <param name="tick">When it begins.</param>
    /// <param name="end">When it ends, for actions that need it.</param>
    public void Begin(FighterState state, FighterAction action, int tick, int end = 0)
    {
        state.Action = action;
        state.ActionTick = tick;
        state.ActionEnd = end;
        state.Sprinting = false;
        state.Charge = 0;
    }

    /// <summary>Starts a move without asking for its price.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="move">The move.</param>
    /// <param name="tick">When it begins.</param>
    public void Perform(FighterState state, MoveDefinition move, int tick)
    {
        Begin(state, FighterAction.Move, tick);
        state.MoveId = move.Id;
        state.MotionYaw = state.AimYaw;
        state.ComboUntil = tick + move.Duration + comboGrace;
        state.MoveSerial++;
    }

    private void Recover(FighterState state, int tick)
    {
        ClassDefinition kind = content.Classes[(int)state.Class];
        float haste = tick < state.HasteUntil ? 1.5f : 1;

        if (tick >= state.StaminaPause)
        {
            float rate = state.Action == FighterAction.Block ? 9 : 32;
            state.Stamina = MathF.Min(kind.Stamina, state.Stamina + (rate * haste * SimTime.Delta));
        }

        state.Mana = MathF.Min(kind.Mana, state.Mana + (4 * haste * SimTime.Delta));

        if (tick < state.RegenerationUntil)
        {
            state.Health = MathF.Min(kind.Health, state.Health + (4 * SimTime.Delta));
        }
    }

    private void Buffer(FighterState state, int tick)
    {
        foreach (InputButtons button in priorities)
        {
            if (state.Pressed.HasFlag(button))
            {
                state.Buffered = button;
                state.BufferedTick = tick;
                return;
            }
        }

        if (state.Buffered != InputButtons.None && tick - state.BufferedTick > bufferTicks)
        {
            state.Buffered = InputButtons.None;
        }
    }

    private void Advance(FighterState state, FighterInput input, int tick, IReadOnlyList<BodyInfo> others)
    {
        int elapsed = tick - state.ActionTick;

        switch (state.Action)
        {
            case FighterAction.None:
                if (!TryAct(state, input, tick, others))
                {
                    TryBlock(state, input, tick);
                }

                break;

            case FighterAction.Block:
                // A guard that was just struck can be left early, by dodging away or striking back.
                bool stunned = tick < state.ActionEnd;

                if ((!stunned || state.ActionEnd - tick <= GuardStunTicks - guardCounterDelay) && !TryAct(state, input, tick, others) && !stunned && !input.Buttons.HasFlag(InputButtons.Block))
                {
                    Begin(state, FighterAction.None, tick);
                }

                break;

            case FighterAction.Dodge:
                if (elapsed >= DodgeTicks)
                {
                    Begin(state, FighterAction.None, tick);
                }
                else if (elapsed >= dodgeCancel)
                {
                    TryAct(state, input, tick, others);
                }

                break;

            case FighterAction.WallRun:
                if (state.Buffered == InputButtons.Jump)
                {
                    LeapOffWall(state, tick);
                }
                else if (!TryAct(state, input, tick, others) && (elapsed >= WallRunTicks || input.Wish.LengthSquared() < 0.02f))
                {
                    Begin(state, FighterAction.None, tick);
                }

                break;

            case FighterAction.Swap:
                if (elapsed >= swapTicks)
                {
                    Begin(state, FighterAction.None, tick);
                    TryAct(state, input, tick, others);
                }

                break;

            case FighterAction.Stagger or FighterAction.Parried or FighterAction.GuardBroken:
                if (tick >= state.ActionEnd)
                {
                    Begin(state, FighterAction.None, tick);

                    if (!TryAct(state, input, tick, others))
                    {
                        TryBlock(state, input, tick);
                    }
                }

                break;

            case FighterAction.Launched:
                if (state.Grounded && elapsed > 2)
                {
                    Begin(state, FighterAction.Knockdown, tick);
                }

                break;

            case FighterAction.Knockdown:
                if (elapsed >= KnockdownTicks)
                {
                    Begin(state, FighterAction.GetUp, tick);
                }
                else if (elapsed >= 14 && state.Buffered == InputButtons.Dodge)
                {
                    TryAct(state, input, tick, others);
                }

                break;

            case FighterAction.GetUp:
                if (elapsed >= GetUpTicks)
                {
                    Begin(state, FighterAction.None, tick);
                    state.SafeUntil = Math.Max(state.SafeUntil, tick + 10);
                    TryAct(state, input, tick, others);
                }

                break;
        }

        if (CurrentMove(state) is { } move)
        {
            StepMove(state, move, input, tick, others);
        }
        else
        {
            Drive(state, input, tick);
        }
    }

    private void Drive(FighterState state, FighterInput input, int tick)
    {
        int elapsed = tick - state.ActionTick;

        switch (state.Action)
        {
            case FighterAction.None or FighterAction.Swap:
                Walk(state, input, tick, 1, true);
                break;

            case FighterAction.Block:
                Walk(state, input, tick, tick < state.ActionEnd ? 0 : 0.45f, false);
                break;

            case FighterAction.Dodge:
                Vector3 direction = Heading.Forward(state.MotionYaw);
                float speed = elapsed < 12 ? 15 : elapsed < 18 ? 7 : 4;
                state.Velocity = (direction * speed) + new Vector3(0, state.Grounded ? state.Velocity.Y : MathF.Max(state.Velocity.Y, -1), 0);
                break;

            case FighterAction.Launched:
                break;

            case FighterAction.WallRun:
                RunWall(state, input.Wish, elapsed);
                break;

            case FighterAction.Dropping:
                state.Velocity = new Vector3(0, elapsed < 16 ? 4 : -30, 0);
                state.Grounded &= elapsed >= 16;
                break;

            case FighterAction.Grabbing or FighterAction.Grabbed:
                state.Velocity = Vector3.Zero;
                break;

            default:
                Slow(state, 20);
                break;
        }
    }

    private void Walk(FighterState state, FighterInput input, int tick, float share, bool canSprint)
    {
        Vector3 wish = input.Wish;
        bool moving = wish.LengthSquared() > 0.02f;
        state.Sprinting = canSprint && moving && state.Grounded && input.Buttons.HasFlag(InputButtons.Sprint) && state.Stamina > (state.Sprinting ? 0 : 10);

        if (state.Sprinting)
        {
            state.Stamina = MathF.Max(0, state.Stamina - (9 * SimTime.Delta));
            state.StaminaPause = Math.Max(state.StaminaPause, tick + 12);
        }

        float speed = Pace(state, tick) * share * (state.Sprinting ? 1.4f : 1);
        Steer(state, wish * speed, state.Grounded ? 110 : 22);

        if (state.Action == FighterAction.Block || (input.Buttons.HasFlag(InputButtons.Focus) && !state.Sprinting))
        {
            state.Yaw = Heading.Turn(state.Yaw, state.AimYaw, 16 * SimTime.Delta);
        }
        else if (moving)
        {
            state.Yaw = Heading.Turn(state.Yaw, Heading.Of(wish), 24 * SimTime.Delta);
        }
    }

    private float Pace(FighterState state, int tick)
        => content.Classes[(int)state.Class].Speed * content.Weapons[(int)state.Weapon].Speed * (tick < state.HasteUntil ? 1.25f : 1) * (tick < state.ChillUntil ? 0.6f : 1);

    private void Steer(FighterState state, Vector3 wanted, float acceleration)
    {
        Vector3 flat = Heading.Flat(state.Velocity).MoveToward(wanted, acceleration * SimTime.Delta);
        state.Velocity = new Vector3(flat.X, state.Velocity.Y, flat.Z);
    }

    private void Slow(FighterState state, float friction)
        => Steer(state, Vector3.Zero, state.Grounded ? friction : friction * 0.15f);

    private void StepMove(FighterState state, MoveDefinition move, FighterInput input, int tick, IReadOnlyList<BodyInfo> others)
    {
        int elapsed = tick - state.ActionTick;

        if (elapsed >= move.Duration)
        {
            Begin(state, FighterAction.None, tick);

            if (!TryAct(state, input, tick, others))
            {
                TryBlock(state, input, tick);
            }

            Drive(state, input, tick);
            return;
        }

        if ((elapsed >= move.Cancel || (elapsed >= move.JumpCancel && state.Buffered == InputButtons.Jump)) && TryAct(state, input, tick, others))
        {
            return;
        }

        if (elapsed < move.Feint && state.Pressed.HasFlag(InputButtons.Block))
        {
            Begin(state, FighterAction.None, tick);
            TryBlock(state, input, tick);
            return;
        }

        bool charging = move.ChargeTick > 0 && elapsed == move.ChargeTick && state.Charge < move.MaxCharge && input.Buttons.HasFlag(InputButtons.Heavy);
        bool falling = move.LandTick > 0 && elapsed == move.LandTick && !state.Grounded;

        if (charging || falling)
        {
            state.Charge += charging ? 1 : 0;
            state.ActionTick++;
        }

        if (elapsed <= move.Track)
        {
            state.Yaw = Heading.Turn(state.Yaw, state.AimYaw, 32 * SimTime.Delta);
            state.MotionYaw = state.AimYaw;
        }

        Carry(state, move, input, tick, elapsed, others);
        Grant(state, move, tick, elapsed);

        if (move.Teleport is { } teleport && elapsed == teleport.Tick)
        {
            Teleport(state, teleport, input, others);
        }
    }

    private void Carry(FighterState state, MoveDefinition move, FighterInput input, int tick, int elapsed, IReadOnlyList<BodyInfo> others)
    {
        foreach (MotionDefinition motion in move.Motions)
        {
            if (elapsed >= motion.Start && elapsed < motion.End)
            {
                bool lifts = elapsed == motion.Start && motion.Up != 0;
                float speed = Reach(state, motion, elapsed, others);
                state.Velocity = (Heading.Forward(state.MotionYaw) * speed) + new Vector3(0, lifts ? motion.Up : motion.Hovers ? gravity * SimTime.Delta : state.Velocity.Y, 0);
                state.Grounded &= !lifts || motion.Up < 0;
                return;
            }
        }

        if (move.Control > 0)
        {
            Steer(state, input.Wish * Pace(state, tick) * move.Control, 40);
        }
        else
        {
            Slow(state, 45);
        }
    }

    // Strikes stretch or shorten their lunge to end within reach of whoever they are aimed at. Dashes keep their own pace.
    private float Reach(FighterState state, MotionDefinition motion, int elapsed, IReadOnlyList<BodyInfo> others)
    {
        if (motion.Forward is <= 0 or > 12 || FindTarget(state, others, 6, 0.6f) is not { } target)
        {
            return motion.Forward;
        }

        float gap = Heading.Flat(target.Position - state.Position).Length() - 1.15f;
        return Math.Clamp(gap / ((motion.End - elapsed) * SimTime.Delta), 0, motion.Forward + 9);
    }

    private void TryWallRun(FighterState state, Vector3 wall, Vector3 wish, int tick)
    {
        if (state.Action != FighterAction.None || state.Grounded || state.WallSpent || state.Velocity.Y < -9 || wish.Dot(wall) > -0.3f)
        {
            return;
        }

        Begin(state, FighterAction.WallRun, tick);
        state.WallSpent = true;
        state.MotionYaw = Heading.Of(wall);
    }

    private void RunWall(FighterState state, Vector3 wish, int elapsed)
    {
        Vector3 wall = Heading.Forward(state.MotionYaw);
        Vector3 along = wish - (wall * wish.Dot(wall));
        float left = 1 - ((float)elapsed / WallRunTicks);

        // Straight at the wall runs up it, at an angle runs along it. Leaning in keeps contact.
        bool sideways = along.Length() > 0.55f;
        Vector3 run = sideways ? (along.Normalized() * 9.5f) + new Vector3(0, (5 * left) - 1, 0) : new Vector3(0, 9.5f * left, 0);
        state.Velocity = run - (wall * 2);
        state.Yaw = Heading.Turn(state.Yaw, Heading.Of(sideways ? along : -wall), 24 * SimTime.Delta);
    }

    private void LeapOffWall(FighterState state, int tick)
    {
        Vector3 wall = Heading.Forward(state.MotionYaw);
        Begin(state, FighterAction.None, tick);
        state.Buffered = InputButtons.None;
        state.Velocity = (wall * 9) + new Vector3(0, 9.5f, 0);
        state.Yaw = state.MotionYaw;
        state.WallSpent = false;
        state.AirActions = 0;
    }

    private void Grant(FighterState state, MoveDefinition move, int tick, int elapsed)
    {
        ClassDefinition kind = content.Classes[(int)state.Class];

        foreach (BoonDefinition boon in move.Boons)
        {
            if (elapsed == boon.Tick)
            {
                state.Health = MathF.Min(kind.Health, state.Health + boon.Heal);
                state.Stamina = MathF.Min(kind.Stamina, state.Stamina + boon.Stamina);
                Afflict(state, boon.Status, tick + boon.Ticks);
            }
        }
    }

    /// <summary>Gives a fighter a timed effect, never shortening one it has.</summary>
    /// <param name="state">The fighter.</param>
    /// <param name="status">The effect.</param>
    /// <param name="until">When it ends.</param>
    public void Afflict(FighterState state, StatusKind status, int until)
    {
        switch (status)
        {
            case StatusKind.Rage:
                state.RageUntil = Math.Max(state.RageUntil, until);
                break;

            case StatusKind.Haste:
                state.HasteUntil = Math.Max(state.HasteUntil, until);
                break;

            case StatusKind.Aegis:
                state.AegisUntil = Math.Max(state.AegisUntil, until);
                break;

            case StatusKind.Regeneration:
                state.RegenerationUntil = Math.Max(state.RegenerationUntil, until);
                break;

            case StatusKind.Burn:
                state.BurnUntil = Math.Max(state.BurnUntil, until);
                break;

            case StatusKind.Chill:
                state.ChillUntil = Math.Max(state.ChillUntil, until);
                break;
        }
    }

    private void Teleport(FighterState state, TeleportDefinition teleport, FighterInput input, IReadOnlyList<BodyInfo> others)
    {
        if (teleport.BehindTarget && FindTarget(state, others, 14, 0.5f) is { } target)
        {
            Vector3 behind = target.Position - (Heading.Forward(target.Yaw) * 1.3f) + new Vector3(0, 0.1f, 0);
            Vector3 stopped = Vector3.Zero;
            arena.Collide(ref behind, ref stopped, out _);
            state.Position = behind with { Y = MathF.Max(behind.Y, arena.Floor(behind)) };
            state.Yaw = Heading.Of(target.Position - state.Position);
            state.MotionYaw = state.Yaw;
            state.Velocity = Vector3.Zero;
            return;
        }

        Vector3 direction = input.Wish.LengthSquared() > 0.02f ? input.Wish.Normalized() : Heading.Forward(state.AimYaw);
        Vector3 eye = state.Position + new Vector3(0, 0.9f, 0);
        float distance = MathF.Max(0, arena.Cast(eye, direction, teleport.Distance + Arena.BodyRadius) - Arena.BodyRadius);
        Vector3 place = state.Position + (direction * distance);
        place.Y = MathF.Max(place.Y, arena.Floor(place + new Vector3(0, 0.6f, 0)));
        state.Position = place;
        state.Velocity = direction * 3;
    }

    private BodyInfo? FindTarget(FighterState state, IReadOnlyList<BodyInfo> others, float range, float cone)
    {
        BodyInfo? found = null;
        float best = range;

        foreach (BodyInfo other in others)
        {
            Vector3 offset = Heading.Flat(other.Position - state.Position);
            float distance = offset.Length();

            if (distance < best && MathF.Abs(Heading.Wrap(Heading.Of(offset) - state.AimYaw)) < cone)
            {
                best = distance;
                found = other;
            }
        }

        return found;
    }

    private void TryBlock(FighterState state, FighterInput input, int tick)
    {
        if (!input.Buttons.HasFlag(InputButtons.Block) || !state.Grounded || state.Stamina <= 0)
        {
            return;
        }

        Begin(state, FighterAction.Block, tick);
        state.ParryArmed = tick >= state.ParryReady;
        state.ParryReady = tick + 36;
    }

    private bool TryAct(FighterState state, FighterInput input, int tick, IReadOnlyList<BodyInfo> others)
    {
        InputButtons wanted = state.Buffered;

        if (wanted == InputButtons.None)
        {
            return false;
        }

        bool acted = wanted switch
        {
            InputButtons.Dodge => TryDodge(state, input, tick),
            InputButtons.Jump => TryJump(state, tick),
            InputButtons.Swap => TrySwap(state, tick),
            InputButtons.Light or InputButtons.Heavy => TryAttack(state, wanted, tick, others),
            InputButtons.Grab => TryPay(state, state.Grounded ? content.Grab : content.AirGrab, tick),
            InputButtons.Blade => TryPay(state, content.Blade, tick),
            InputButtons.Ultimate => TryUltimate(state, tick),
            _ => TrySkill(state, wanted, tick)
        };

        if (acted)
        {
            state.Buffered = InputButtons.None;
        }

        return acted;
    }

    private bool TryDodge(FighterState state, FighterInput input, int tick)
    {
        if (state.Stamina < 5 || (!state.Grounded && state.AirActions >= maxAirActions))
        {
            return false;
        }

        Vector3 wish = input.Wish;
        state.AirActions = state.Grounded ? 0 : maxAirActions;
        state.Stamina = MathF.Max(0, state.Stamina - 14);
        state.StaminaPause = tick + 30;
        Begin(state, FighterAction.Dodge, tick);
        state.MotionYaw = wish.LengthSquared() > 0.02f ? Heading.Of(wish) : Heading.Wrap(state.Yaw + MathF.PI);

        if (wish.LengthSquared() > 0.02f && !input.Buttons.HasFlag(InputButtons.Focus))
        {
            state.Yaw = state.MotionYaw;
        }

        return true;
    }

    private bool TryJump(FighterState state, int tick)
    {
        if (!state.Grounded)
        {
            return false;
        }

        Begin(state, FighterAction.None, tick);
        state.Velocity = Heading.Flat(state.Velocity) + new Vector3(0, 10.5f, 0);
        state.Grounded = false;
        return true;
    }

    private bool TrySwap(FighterState state, int tick)
    {
        Begin(state, FighterAction.Swap, tick);
        state.Slot = 1 - state.Slot;
        state.ComboUntil = 0;
        return true;
    }

    private bool TryAttack(FighterState state, InputButtons button, int tick, IReadOnlyList<BodyInfo> others)
    {
        MoveDefinition move = ChooseAttack(state, button, tick, others);

        if (!state.Grounded && state.AirActions >= maxAirActions && button == InputButtons.Light)
        {
            return false;
        }

        if (!TryPay(state, move, tick))
        {
            return false;
        }

        state.AirActions += state.Grounded ? 0 : 1;
        state.RiposteUntil = 0;
        return true;
    }

    private MoveDefinition ChooseAttack(FighterState state, InputButtons button, int tick, IReadOnlyList<BodyInfo> others)
    {
        WeaponDefinition weapon = content.Weapons[(int)state.Weapon];
        bool light = button == InputButtons.Light;
        MoveDefinition last = content.Moves[Math.Clamp(state.MoveId, 0, content.Moves.Count - 1)];
        string? next = tick < state.ComboUntil ? (light ? last.NextLight : last.NextHeavy) : null;

        if (!light && state.Grounded && FindTarget(state, others, 3.6f, 0.9f) is { IsExposed: true })
        {
            return content.Execution;
        }

        if (tick < state.RiposteUntil && state.Grounded)
        {
            return weapon.Riposte;
        }

        if (!state.Grounded)
        {
            return !light ? weapon.Plunge : next is not null && state.AirActions > 0 ? content.Move(next) : weapon.Air;
        }

        if (light && (state.Action == FighterAction.Dodge || (state.Action == FighterAction.Block && tick < state.ActionEnd)))
        {
            return weapon.Dodge;
        }

        if (light && state.Sprinting)
        {
            return weapon.Sprint;
        }

        return next is not null ? content.Move(next) : light ? weapon.Light : weapon.Heavy;
    }

    private bool TrySkill(FighterState state, InputButtons button, int tick)
    {
        ClassDefinition kind = content.Classes[(int)state.Class];

        switch (button)
        {
            case InputButtons.Skill1 when tick >= state.Skill1Ready && TryPay(state, kind.Skills[0], tick):
                state.Skill1Ready = tick + kind.Skills[0].Cooldown;
                return true;

            case InputButtons.Skill2 when tick >= state.Skill2Ready && TryPay(state, kind.Skills[1], tick):
                state.Skill2Ready = tick + kind.Skills[1].Cooldown;
                return true;

            case InputButtons.Skill3 when tick >= state.Skill3Ready && TryPay(state, kind.Skills[2], tick):
                state.Skill3Ready = tick + kind.Skills[2].Cooldown;
                return true;

            case InputButtons.Special when !state.Grounded:
                if (state.AirActions >= maxAirActions || !TryPay(state, content.Weapons[(int)state.Weapon].Flying, tick))
                {
                    return false;
                }

                state.AirActions = maxAirActions;
                return true;

            case InputButtons.Special:
                MoveDefinition special = content.Weapons[(int)state.Weapon].Special;

                if (tick < (state.Slot == 0 ? state.Special1Ready : state.Special2Ready) || !TryPay(state, special, tick))
                {
                    return false;
                }

                state.Special1Ready = state.Slot == 0 ? tick + special.Cooldown : state.Special1Ready;
                state.Special2Ready = state.Slot == 1 ? tick + special.Cooldown : state.Special2Ready;
                return true;

            default:
                return false;
        }
    }

    private bool TryUltimate(FighterState state, int tick)
    {
        if (state.Fury < FullFury || !state.Grounded || !TryPay(state, content.Classes[(int)state.Class].Ultimate, tick))
        {
            return false;
        }

        state.Fury = 0;
        return true;
    }

    private bool TryPay(FighterState state, MoveDefinition move, int tick)
    {
        if ((move.Stamina > 0 && state.Stamina < 1) || state.Mana < move.Mana)
        {
            return false;
        }

        if (move.Stamina > 0)
        {
            state.Stamina = MathF.Max(0, state.Stamina - move.Stamina);
            state.StaminaPause = tick + 40;
        }

        state.Mana -= move.Mana;
        state.SafeUntil = Math.Min(state.SafeUntil, tick);
        Perform(state, move, tick);
        return true;
    }

    private Vector3 Integrate(FighterState state, IReadOnlyList<BodyInfo> others)
    {
        if (state.Action is FighterAction.Grabbing or FighterAction.Grabbed)
        {
            return Vector3.Zero;
        }

        Vector3 velocity = state.Velocity;
        Vector3 position = state.Position;

        if (!state.Grounded)
        {
            velocity.Y = MathF.Max(velocity.Y - (gravity * SimTime.Delta), -40);
        }

        position += velocity * SimTime.Delta;

        if (state.IsAlive && state.Action is not (FighterAction.Knockdown or FighterAction.Dodge or FighterAction.Dropping))
        {
            foreach (BodyInfo other in others)
            {
                KeepApart(ref position, other.Position);
            }
        }

        state.Impact = arena.Collide(ref position, ref velocity, out Vector3 wall);
        float floor = arena.Floor(position);

        if (velocity.Y <= 0 && position.Y <= floor + (state.Grounded ? 0.45f : 0))
        {
            position.Y = floor;
            velocity.Y = 0;
            state.Grounded = true;
            state.AirActions = 0;
            state.WallSpent = false;
        }
        else
        {
            // Rising ground can overtake someone who is still going up.
            position.Y = MathF.Max(position.Y, floor);
            state.Grounded = false;
        }

        state.Position = position;
        state.Velocity = velocity;
        return wall;
    }

    private void KeepApart(ref Vector3 position, Vector3 other)
    {
        Vector3 offset = Heading.Flat(position - other);
        float distance = offset.Length();
        float room = Arena.BodyRadius * 2;

        if (distance >= room || MathF.Abs(position.Y - other.Y) > Arena.BodyHeight * 0.8f)
        {
            return;
        }

        position += distance > 0.01f ? offset / distance * (room - distance) : new Vector3(0.05f, 0, 0);
    }
}
