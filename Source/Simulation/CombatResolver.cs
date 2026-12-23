namespace Markwardt.CombatSim;

/// <summary>Decides what happens when a strike reaches someone: evasion, counters, parries, blocks, damage and death.</summary>
/// <param name="world">The world the fight happens in.</param>
internal sealed class CombatResolver(World world)
{
    /// <summary>The most ticks a target is moved back in time to where the attacker saw it.</summary>
    public static readonly int MaxRewind = 15;

    private readonly int parriedTicks = 56;
    private readonly int guardBreakTicks = 72;
    private readonly int comboLimit = 14;
    private readonly float blockAngle = Mathf.DegToRad(80);

    /// <summary>Runs the live strikes, projectiles and zones of a fighter's current move.</summary>
    /// <param name="attacker">The fighter.</param>
    public void StepMove(Fighter attacker)
    {
        FighterState state = attacker.State;

        if (world.Motor.CurrentMove(state) is not { } move)
        {
            return;
        }

        int elapsed = world.Tick - state.ActionTick;
        float power = 1 + (move.MaxCharge > 0 ? 0.7f * state.Charge / move.MaxCharge : 0);

        foreach (ProjectileSpawn spawn in move.Projectiles)
        {
            if (elapsed == spawn.Tick)
            {
                Loose(attacker, spawn, power);
            }
        }

        foreach (ZoneSpawn spawn in move.Zones)
        {
            if (elapsed == spawn.Tick)
            {
                world.Zones.Add(attacker, spawn.Kind, PlaceZone(state, spawn), state.Yaw);
            }
        }

        for (int index = 0; index < move.Hits.Count; index++)
        {
            HitDefinition hit = move.Hits[index];

            if (elapsed >= hit.Start && elapsed <= hit.End)
            {
                Swing(attacker, hit, index, power);
            }

            // Whoever was hit may have countered, which ends this move.
            if (world.Motor.CurrentMove(state) != move)
            {
                return;
            }
        }
    }

    /// <summary>Lets a strike reach a victim.</summary>
    /// <param name="strike">The strike.</param>
    /// <param name="victim">The victim.</param>
    /// <returns>How it ended.</returns>
    public StrikeOutcome Resolve(Strike strike, Fighter victim)
    {
        FighterState state = victim.State;

        if (world.Motor.IsUntouchable(state, world.Tick))
        {
            if (world.Motor.IsEvading(state, world.Tick) && world.Tick >= state.RiposteUntil)
            {
                state.RiposteUntil = world.Tick + 50;
                state.Stamina += 12;
                world.Emit(GameEventKind.PerfectDodge, strike.Attacker, victim);
            }

            return StrikeOutcome.Evaded;
        }

        if (strike.IsMelee && TryCounter(strike, victim))
        {
            return StrikeOutcome.Turned;
        }

        if (state.Action == FighterAction.Block && !strike.Hit.Unblockable && IsFacing(state, strike.Origin))
        {
            return Guard(strike, victim);
        }

        Land(strike, victim);
        return StrikeOutcome.Landed;
    }

    /// <summary>Takes health, and life with the last of it.</summary>
    /// <param name="victim">Who is hurt.</param>
    /// <param name="attacker">Who gets the credit, or null.</param>
    /// <param name="damage">The health lost.</param>
    public void Hurt(Fighter victim, Fighter? attacker, float damage)
    {
        if (!victim.State.IsAlive)
        {
            return;
        }

        if (attacker is not null && attacker != victim)
        {
            victim.LastAttacker = attacker.Id;
            victim.LastHurtTick = world.Tick;
        }

        victim.State.Health -= damage;

        if (victim.State.Health <= 0)
        {
            world.Kill(victim);
        }
    }

    private void Swing(Fighter attacker, HitDefinition hit, int index, float power)
    {
        FighterState state = attacker.State;
        Vector3 center = state.Position + (Heading.Forward(state.Yaw) * hit.Offset);
        int seen = world.Tick - Math.Clamp(attacker.ViewDelay, 0, MaxRewind);

        foreach (Fighter victim in world.Fighters)
        {
            if (victim == attacker || !victim.State.IsAlive || !(Reaches(state, hit, center, victim.PositionAt(Math.Max(0, seen))) || Reaches(state, hit, center, victim.State.Position)))
            {
                continue;
            }

            if (!world.Arena.IsClear(state.Position + new Vector3(0, 1.2f, 0), victim.State.Position + new Vector3(0, 1.2f, 0)))
            {
                continue;
            }

            if (hit.Grabs)
            {
                if (world.Grabs.TryGrab(attacker, victim))
                {
                    return;
                }
            }
            else if (attacker.TryStrike(index, victim.Id))
            {
                Resolve(new Strike(attacker, hit, state.Position, power * (world.Tick < state.RageUntil ? 1.25f : 1), true), victim);

                if (state.Action != FighterAction.Move)
                {
                    return;
                }
            }
        }
    }

    private bool Reaches(FighterState attacker, HitDefinition hit, Vector3 center, Vector3 target)
    {
        Vector3 offset = Heading.Flat(target - center);
        float distance = offset.Length();

        if (distance > hit.Range + Arena.BodyRadius || MathF.Abs(target.Y - attacker.Position.Y) > hit.Height)
        {
            return false;
        }

        // Someone pressed against the attacker is hit whatever the angle, unless they are behind.
        float slack = MathF.Atan2(Arena.BodyRadius, MathF.Max(distance, 0.1f));
        return hit.Arc >= 360 || MathF.Abs(Heading.Wrap(Heading.Of(offset) - attacker.Yaw)) <= (Mathf.DegToRad(hit.Arc) / 2) + slack;
    }

    private bool IsFacing(FighterState state, Vector3 origin)
        => MathF.Abs(Heading.Wrap(Heading.Of(origin - state.Position) - state.Yaw)) <= blockAngle;

    private bool TryCounter(Strike strike, Fighter victim)
    {
        FighterState state = victim.State;
        int elapsed = world.Tick - state.ActionTick;

        if (world.Motor.CurrentMove(state) is not { CounterMove: { } counter } move || elapsed < move.CounterStart || elapsed >= move.CounterEnd)
        {
            return false;
        }

        if (strike.Attacker is { } attacker)
        {
            Daze(attacker, FighterAction.Parried, parriedTicks, state.Position, 0);
            state.AimYaw = Heading.Of(attacker.State.Position - state.Position);
            state.Yaw = state.AimYaw;
        }

        world.Motor.Perform(state, world.Content.Move(counter), world.Tick);
        AddFury(victim, 12);
        world.Emit(GameEventKind.Counter, victim, strike.Attacker);
        return true;
    }

    private StrikeOutcome Guard(Strike strike, Fighter victim)
    {
        FighterState state = victim.State;

        if (state.ParryArmed && world.Tick - state.ActionTick <= FighterMotor.ParryTicks)
        {
            if (strike is { IsMelee: true, Attacker: { } attacker })
            {
                Daze(attacker, FighterAction.Parried, parriedTicks, state.Position, 3);
            }

            state.RiposteUntil = world.Tick + parriedTicks;
            state.Stamina += 20;
            state.ActionEnd = 0;
            state.ParryReady = world.Tick;
            AddFury(victim, 10);
            world.Emit(GameEventKind.Parry, victim, strike.Attacker);
            return StrikeOutcome.Turned;
        }

        WeaponDefinition weapon = world.Content.Weapons[(int)state.Weapon];
        ClassDefinition kind = world.Content.Classes[(int)state.Class];
        float chip = strike.Hit.Damage * strike.Power * weapon.Chip * AegisFactor(state);
        state.Stamina -= strike.Hit.GuardDamage * strike.Power * weapon.GuardCost * kind.GuardCost;
        state.StaminaPause = Math.Max(state.StaminaPause, world.Tick + 40);
        Push(state, strike.Origin, strike.Hit.Knockback * 0.6f);

        if (state.Stamina <= 0)
        {
            state.Stamina = 0;
            Daze(victim, FighterAction.GuardBroken, guardBreakTicks, strike.Origin, 4);
            world.Emit(GameEventKind.GuardBreak, strike.Attacker, victim);
        }
        else
        {
            state.ActionEnd = world.Tick + FighterMotor.GuardStunTicks;
            world.Emit(GameEventKind.Block, strike.Attacker, victim, (int)MathF.Round(chip));
        }

        AddFury(strike.Attacker, 2);
        Hurt(victim, strike.Attacker, chip);
        return StrikeOutcome.Blocked;
    }

    private void Land(Strike strike, Fighter victim)
    {
        FighterState state = victim.State;
        HitDefinition hit = strike.Hit;
        bool fromBehind = strike.IsMelee && state.IsAlive && !state.IsReeling && MathF.Abs(Heading.Wrap(Heading.Of(strike.Origin - state.Position) - state.Yaw)) > 2.2f;
        float scaling = hit.Executes ? 1 : MathF.Max(0.35f, 1 - (0.09f * victim.ComboHits));
        float damage = hit.Damage * strike.Power * scaling * AegisFactor(state) * (fromBehind ? 1.2f : 1);

        AddFury(strike.Attacker, damage * 0.7f);
        AddFury(victim, damage * 0.4f);

        if (hit.Status != StatusKind.None)
        {
            world.Motor.Afflict(state, hit.Status, world.Tick + hit.StatusTicks);
        }

        bool wasArmored = world.Motor.IsArmored(state, world.Tick) && !hit.BreaksArmor;

        if (!wasArmored)
        {
            victim.ComboHits++;
        }

        world.Emit(GameEventKind.Hit, strike.Attacker, victim, (int)MathF.Round(damage));
        Hurt(victim, strike.Attacker, damage);

        if (state.IsAlive && !wasArmored)
        {
            React(victim, hit, strike.Origin);
        }
    }

    private void React(Fighter victim, HitDefinition hit, Vector3 origin)
    {
        FighterState state = victim.State;

        if (hit.Reaction == Reaction.None || state.Action == FighterAction.Grabbed)
        {
            return;
        }

        world.Grabs.Release(victim);
        state.ComboUntil = 0;
        state.Buffered = InputButtons.None;
        bool airborne = !state.Grounded || state.Action == FighterAction.Launched;

        if (hit.Reaction == Reaction.Knockdown || victim.ComboHits >= comboLimit)
        {
            Toss(victim, origin, hit.Knockback, airborne ? -4 : 3.5f);
        }
        else if (hit.Reaction == Reaction.Launch || airborne)
        {
            // Every further hit in the air lifts less, so that a juggle comes to an end.
            float lift = hit.Reaction == Reaction.Launch ? hit.Lift : MathF.Max(hit.Lift, 4);
            Toss(victim, origin, hit.Knockback, lift * MathF.Max(0.4f, 1 - (0.07f * victim.ComboHits)));
        }
        else
        {
            int stun = (int)(hit.Stun * MathF.Max(0.5f, 1 - (0.05f * victim.ComboHits)));
            Daze(victim, FighterAction.Stagger, stun, origin, hit.Knockback);
        }
    }

    private void Toss(Fighter victim, Vector3 origin, float speed, float lift)
    {
        FighterState state = victim.State;
        world.Motor.Begin(state, FighterAction.Launched, world.Tick);
        state.Velocity = (Away(state, origin) * speed) + new Vector3(0, lift, 0);
        state.Yaw = Heading.Of(origin - state.Position);
        state.Grounded = false;
        victim.Hurled = speed >= 6;
    }

    private void Daze(Fighter victim, FighterAction action, int ticks, Vector3 origin, float knockback)
    {
        world.Grabs.Release(victim);
        world.Motor.Begin(victim.State, action, world.Tick, world.Tick + ticks);
        victim.State.ComboUntil = 0;
        victim.State.Buffered = InputButtons.None;
        Push(victim.State, origin, knockback);
    }

    private void Push(FighterState state, Vector3 origin, float speed)
        => state.Velocity = (Away(state, origin) * speed) + new Vector3(0, state.Velocity.Y, 0);

    private Vector3 Away(FighterState state, Vector3 origin)
    {
        Vector3 offset = Heading.Flat(state.Position - origin);
        return offset.LengthSquared() > 0.0001f ? offset.Normalized() : -Heading.Forward(state.Yaw);
    }

    private float AegisFactor(FighterState state)
        => world.Tick < state.AegisUntil ? 0.4f : 1;

    private void AddFury(Fighter? fighter, float amount)
    {
        if (fighter is not null)
        {
            fighter.State.Fury = MathF.Min(FighterMotor.FullFury, fighter.State.Fury + amount);
        }
    }

    private void Loose(Fighter attacker, ProjectileSpawn spawn, float power)
    {
        FighterState state = attacker.State;
        Vector3 direction = Heading.Aim(state.AimYaw + Mathf.DegToRad(spawn.Angle), state.AimPitch);
        Vector3 origin = state.Position + new Vector3(0, 1.35f, 0);
        world.Projectiles.Add(attacker, spawn.Kind, origin, direction, power);
    }

    private Vector3 PlaceZone(FighterState state, ZoneSpawn spawn)
    {
        Vector3 eye = state.Position + new Vector3(0, 1.35f, 0);
        Vector3 direction = spawn.Aimed ? Heading.Aim(state.AimYaw, state.AimPitch) : Heading.Forward(state.Yaw);
        Vector3 spot = eye + (direction * MathF.Max(0, world.Arena.Cast(eye, direction, spawn.Forward) - 0.1f));
        return spot with { Y = world.Arena.Floor(spot) };
    }
}
