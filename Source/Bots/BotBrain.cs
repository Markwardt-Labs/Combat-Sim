namespace Markwardt.CombatSim;

/// <summary>Plays one fighter for the computer, through the same input a player sends.</summary>
/// <param name="world">The world it plays in.</param>
/// <param name="self">Its fighter.</param>
/// <param name="skill">How well it plays.</param>
/// <param name="random">Its source of chance.</param>
internal sealed class BotBrain(World world, Fighter self, BotSkill skill, Random random)
{
    private InputButtons held;
    private int heldUntil;
    private int nextDecision;
    private int nextDefence;
    private float strafe = 1;
    private Vector3 lastPlace;
    private int stuckTicks;
    private int detourUntil;
    private float detour;

    /// <summary>Decides the input for the next tick.</summary>
    /// <returns>The input.</returns>
    public FighterInput Think()
    {
        FighterState state = self.State;
        Fighter? enemy = FindEnemy();

        if (!state.IsAlive || enemy is null)
        {
            return FighterInput.From(InputButtons.None, enemy is null && state.IsAlive ? -state.Position / 40 : Vector3.Zero, state.AimYaw, 0);
        }

        Vector3 offset = enemy.State.Position - state.Position;
        float distance = Heading.Flat(offset).Length();
        float yaw = Heading.Of(offset);
        float pitch = MathF.Atan2(offset.Y, MathF.Max(distance, 0.5f));
        bool ranged = world.Content.Weapons[(int)state.Weapon].Ranged;
        InputButtons buttons = world.Tick < heldUntil ? held : InputButtons.None;

        if (world.Tick >= heldUntil)
        {
            held = InputButtons.None;

            if (!Defend(enemy, distance) && !Juggle(enemy, distance) && world.Tick >= nextDecision)
            {
                Decide(state, distance, ranged);
            }
        }

        Vector3 wish = Move(offset, distance, ranged ? 9 : 1.9f, yaw);

        if (distance < 12)
        {
            buttons |= InputButtons.Focus;
        }
        else if (state.Stamina > 40)
        {
            buttons |= InputButtons.Sprint;
        }

        return FighterInput.From(buttons, wish, yaw, pitch);
    }

    private Fighter? FindEnemy()
        => world.Fighters
            .Where(other => other != self && other.State.IsAlive)
            .MinBy(other => other.State.Position.DistanceTo(self.State.Position) + (world.Tick < other.State.SafeUntil ? 20 : 0));

    private bool Defend(Fighter enemy, float distance)
    {
        FighterState state = self.State;

        if (state.Action == FighterAction.Grabbed && world.Tick - state.ActionTick >= skill.Reaction / 2)
        {
            Press(random.NextSingle() < 0.12f ? InputButtons.Grab : InputButtons.None, 1);
            return true;
        }

        if (world.Tick < nextDefence || distance > 5 || world.Motor.CurrentMove(enemy.State) is not { Hits.Count: > 0 } move)
        {
            return false;
        }

        int untilHit = move.Hits[0].Start - (world.Tick - enemy.State.ActionTick);

        if (world.Tick - enemy.State.ActionTick < skill.Reaction || untilHit is < 0 or > 10)
        {
            return false;
        }

        nextDefence = world.Tick + 40;

        if (random.NextSingle() > skill.Defence)
        {
            return false;
        }

        if (move.Hits[0].Unblockable || random.NextSingle() < 0.4f)
        {
            Press(InputButtons.Dodge, 2);
        }
        else
        {
            Press(InputButtons.Block, 20 + random.Next(20));
        }

        return true;
    }

    // Follows a launched enemy into the air, strikes there and ends with an aerial grab.
    private bool Juggle(Fighter enemy, float distance)
    {
        FighterState state = self.State;

        if (!state.Grounded && state.IsAlive && !state.IsReeling)
        {
            bool canCatch = !enemy.State.Grounded && distance < 2.5f;
            Press(canCatch ? (state.AirActions < 2 ? InputButtons.Light : InputButtons.Grab) : distance is > 4 and < 10 && random.NextSingle() < 0.1f ? InputButtons.Special : InputButtons.None, 1);
            return canCatch;
        }

        if (enemy.State.Action != FighterAction.Launched || distance > 3 || enemy.State.Velocity.Y < 2 || !state.Grounded || random.NextSingle() > skill.Aggression)
        {
            return false;
        }

        Press(InputButtons.Jump, 2);
        return true;
    }

    private void Decide(FighterState state, float distance, bool ranged)
    {
        nextDecision = world.Tick + 6 + random.Next(16);

        if (random.NextSingle() < 0.2f)
        {
            strafe = -strafe;
        }

        if (random.NextSingle() > skill.Aggression || state.Stamina < 15)
        {
            return;
        }

        if (state.Fury >= FighterMotor.FullFury && distance < 6)
        {
            Press(InputButtons.Ultimate, 2);
            return;
        }

        float roll = random.NextSingle();
        InputButtons skillButton = ((InputButtons[])[InputButtons.Skill1, InputButtons.Skill2, InputButtons.Skill3])[random.Next(3)];

        if (distance < 3)
        {
            Press(roll < 0.52f ? InputButtons.Light : roll < 0.7f ? InputButtons.Heavy : roll < 0.8f ? InputButtons.Grab : roll < 0.88f ? InputButtons.Special : skillButton, roll is > 0.52f and < 0.7f ? 4 + random.Next(30) : 2);
        }
        else if (distance < 14)
        {
            bool shoots = ranged && roll < 0.6f;
            Press(shoots ? InputButtons.Light : roll < 0.65f ? skillButton : roll < 0.75f ? InputButtons.Blade : roll < 0.85f ? InputButtons.Jump : roll < 0.9f ? InputButtons.Swap : InputButtons.None, 2);
        }
        else if (ranged && distance < 30 && roll < 0.4f)
        {
            Press(InputButtons.Heavy, 25);
        }
    }

    private void Press(InputButtons button, int ticks)
    {
        held = button;
        heldUntil = world.Tick + ticks;
    }

    private Vector3 Move(Vector3 offset, float distance, float preferred, float yaw)
    {
        if (world.Tick % 30 == 0)
        {
            stuckTicks = distance > preferred + 1 && self.State.Position.DistanceTo(lastPlace) < 0.7f ? stuckTicks + 30 : 0;
            lastPlace = self.State.Position;

            if (stuckTicks >= 30)
            {
                detour = random.NextSingle() < 0.5f ? 1.5f : -1.5f;
                detourUntil = world.Tick + 50 + random.Next(60);
                stuckTicks = 0;
            }
        }

        if (world.Tick < detourUntil)
        {
            return Heading.Forward(yaw + detour);
        }

        Vector3 toward = Heading.Flat(offset).Normalized();
        Vector3 side = Heading.Right(yaw) * strafe * (distance < preferred + 4 ? 0.5f : 0);
        float approach = distance > preferred + 0.4f ? 1 : distance < preferred - 0.8f ? -0.7f : 0;
        return (toward * approach) + side;
    }
}
