namespace Markwardt.CombatSim;

/// <summary>Runs grabs from the moment they connect: holding, striking the held, breaking free and throwing.</summary>
/// <param name="world">The world the fight happens in.</param>
internal sealed class GrabResolver(World world)
{
    private readonly int breakTicks = 16;
    private readonly int holdTicks = 80;
    private readonly int strikeTicks = 16;
    private readonly int maxStrikes = 3;

    /// <summary>Tries to seize someone.</summary>
    /// <param name="attacker">Who grabs.</param>
    /// <param name="victim">Who would be held.</param>
    /// <returns>Whether the grab connected.</returns>
    public bool TryGrab(Fighter attacker, Fighter victim)
    {
        FighterState held = victim.State;

        bool airborne = !attacker.State.Grounded;

        if (world.Motor.IsUntouchable(held, world.Tick) || held.Grounded == airborne || held.Action is FighterAction.Grabbed or FighterAction.Grabbing or FighterAction.Dropping || world.Motor.IsArmored(held, world.Tick))
        {
            return false;
        }

        world.Motor.Begin(attacker.State, airborne ? FighterAction.Dropping : FighterAction.Grabbing, world.Tick, world.Tick + strikeTicks);
        world.Motor.Begin(held, FighterAction.Grabbed, world.Tick);
        attacker.State.Partner = victim.Id;
        attacker.State.Buffered = InputButtons.None;
        held.Partner = attacker.Id;
        held.Buffered = InputButtons.None;
        held.ComboUntil = 0;
        Place(attacker.State, held);
        world.Emit(GameEventKind.Grab, attacker, victim);
        return true;
    }

    /// <summary>Advances the grab a fighter holds, if any.</summary>
    /// <param name="attacker">The fighter.</param>
    public void Step(Fighter attacker)
    {
        FighterState state = attacker.State;

        if (state.Action is not (FighterAction.Grabbing or FighterAction.Dropping))
        {
            return;
        }

        if (world.Find(state.Partner) is not { State.Action: FighterAction.Grabbed } victim)
        {
            world.Motor.Begin(state, FighterAction.None, world.Tick);
            return;
        }

        int elapsed = world.Tick - state.ActionTick;

        if (state.Action == FighterAction.Dropping)
        {
            Place(state, victim.State);

            if (elapsed > breakTicks && state.Grounded)
            {
                Slam(attacker, victim);
            }

            return;
        }

        if (elapsed <= breakTicks && victim.State.Pressed.HasFlag(InputButtons.Grab))
        {
            Break(attacker, victim);
            return;
        }

        Place(state, victim.State);

        if (state.Pressed.HasFlag(InputButtons.Light) && world.Tick >= state.ActionEnd && state.Charge < maxStrikes)
        {
            state.Charge++;
            state.ActionEnd = world.Tick + strikeTicks;
            world.Emit(GameEventKind.Hit, attacker, victim, 4);
            world.Combat.Hurt(victim, attacker, 4);
        }
        else if (elapsed >= holdTicks || (elapsed > breakTicks && (state.Pressed & (InputButtons.Heavy | InputButtons.Grab)) != 0))
        {
            Throw(attacker, victim);
        }
    }

    /// <summary>Ends whatever grab a fighter is part of.</summary>
    /// <param name="fighter">The fighter on either side of it.</param>
    public void Release(Fighter fighter)
    {
        if (!IsHolding(fighter.State) && fighter.State.Action != FighterAction.Grabbed)
        {
            return;
        }

        if (world.Find(fighter.State.Partner) is { } partner && partner.State.Partner == fighter.Id && (IsHolding(partner.State) || partner.State.Action == FighterAction.Grabbed))
        {
            world.Motor.Begin(partner.State, FighterAction.None, world.Tick);
        }

        world.Motor.Begin(fighter.State, FighterAction.None, world.Tick);
    }

    private bool IsHolding(FighterState state)
        => state.Action is FighterAction.Grabbing or FighterAction.Dropping;

    private void Slam(Fighter attacker, Fighter victim)
    {
        FighterState state = attacker.State;
        int damage = (int)(24 * world.Content.Classes[(int)state.Class].ThrowPower);
        world.Motor.Perform(state, world.Content.Throw, world.Tick);
        state.Buffered = InputButtons.None;
        world.Motor.Begin(victim.State, FighterAction.Launched, world.Tick);
        victim.State.Velocity = (Heading.Forward(state.Yaw) * 4) + new Vector3(0, 5, 0);
        victim.State.Grounded = false;
        victim.ComboHits++;
        world.Emit(GameEventKind.Throw, attacker, victim, damage);
        world.Combat.Hurt(victim, attacker, damage);
    }

    private void Break(Fighter attacker, Fighter victim)
    {
        foreach ((Fighter fighter, Fighter other) in ((Fighter, Fighter)[])[(attacker, victim), (victim, attacker)])
        {
            world.Motor.Begin(fighter.State, FighterAction.Stagger, world.Tick, world.Tick + 18);
            fighter.State.Velocity = Heading.Flat(fighter.State.Position - other.State.Position).Normalized() * 7;
            fighter.State.Buffered = InputButtons.None;
        }

        world.Emit(GameEventKind.GrabBreak, victim, attacker);
    }

    private void Throw(Fighter attacker, Fighter victim)
    {
        FighterState state = attacker.State;
        Vector3 wish = attacker.Input.Wish;
        Vector3 direction = wish.LengthSquared() > 0.02f ? wish.Normalized() : Heading.Forward(state.Yaw);
        float power = world.Content.Classes[(int)state.Class].ThrowPower;
        world.Motor.Perform(state, world.Content.Throw, world.Tick);
        state.Yaw = Heading.Of(direction);
        state.Buffered = InputButtons.None;
        world.Motor.Begin(victim.State, FighterAction.Launched, world.Tick);
        victim.State.Velocity = (direction * 11) + new Vector3(0, 5, 0);
        victim.State.Yaw = Heading.Of(-direction);
        victim.State.Grounded = false;
        victim.Hurled = true;
        victim.ComboHits++;
        int damage = (int)(14 * power);
        world.Emit(GameEventKind.Throw, attacker, victim, damage);
        world.Combat.Hurt(victim, attacker, damage);
    }

    private void Place(FighterState holder, FighterState held)
    {
        Vector3 place = holder.Position + (Heading.Forward(holder.Yaw) * 0.95f);
        Vector3 stopped = Vector3.Zero;
        world.Arena.Collide(ref place, ref stopped, out _);
        held.Grounded = holder.Grounded;
        held.Position = place with { Y = holder.Action == FighterAction.Dropping ? holder.Position.Y : world.Arena.Floor(place) };
        held.Yaw = Heading.Wrap(holder.Yaw + MathF.PI);
        held.Velocity = Vector3.Zero;
    }
}
