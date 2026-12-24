namespace Markwardt.CombatSim;

/// <summary>Works out where the player's attacks go: along the push of the stick for strikes, into the picture for shots.</summary>
/// <param name="content">The game content.</param>
/// <param name="input">The input to aim.</param>
/// <param name="camera">The camera.</param>
internal sealed class AimDirector(IGameContent content, PlayerInput input, CameraRig camera)
{
    private readonly TargetFinder finder = new();
    private readonly float lockRange = 30;
    private readonly Vector3 eye = new(0, 1.35f, 0);
    private int? lockedId;

    /// <summary>Who is locked on, or null.</summary>
    public ShownFighter? Locked { get; private set; }

    /// <summary>Who the next attack goes for, or null.</summary>
    public ShownFighter? Target { get; private set; }

    /// <summary>Locks onto whoever is most in the picture, or lets go.</summary>
    /// <param name="own">The player's fighter.</param>
    /// <param name="arena">The map.</param>
    /// <param name="fighters">All fighters.</param>
    public void ToggleLock(ShownFighter own, Arena arena, IReadOnlyList<ShownFighter> fighters)
        => lockedId = lockedId is null ? (finder.ForShot(own.Position, camera.Look, arena, fighters) ?? finder.ForStrike(own.Position, Vector3.Zero, camera.Yaw, fighters))?.Id : null;

    /// <summary>Moves the lock on to the next enemy on one side of the locked one, as the picture shows them.</summary>
    /// <param name="own">The player's fighter.</param>
    /// <param name="fighters">All fighters.</param>
    /// <param name="side">The side: 1 for the right, -1 for the left.</param>
    public void ShiftLock(ShownFighter own, IReadOnlyList<ShownFighter> fighters, int side)
    {
        if (Locked is { } locked && finder.Beside(camera.Position, locked.Position, own.Position, side, lockRange, fighters) is { } next)
        {
            lockedId = next.Id;
        }
    }

    /// <summary>Aims for the coming ticks.</summary>
    /// <param name="own">The player's fighter.</param>
    /// <param name="arena">The map.</param>
    /// <param name="fighters">All fighters.</param>
    public void Aim(ShownFighter own, Arena arena, IReadOnlyList<ShownFighter> fighters)
    {
        FindLocked(own, fighters);
        input.Focus = Locked is not null;

        if (WantedShot(own.State) is { } shot)
        {
            Target = Locked ?? finder.ForShot(own.Position, camera.Look, arena, fighters);
            AimShot(own, arena, shot);
            return;
        }

        Target = Locked ?? finder.ForStrike(own.Position, input.Wish, own.Yaw, fighters);
        input.AimPitch = 0;
        input.AimYaw = Target is { } target ? Heading.Of(target.Position - own.Position)
            : input.Wish.LengthSquared() > 0.05f ? Heading.Of(input.Wish)
            : own.Yaw;
    }

    private void FindLocked(ShownFighter own, IReadOnlyList<ShownFighter> fighters)
    {
        Locked = null;

        foreach (ShownFighter fighter in fighters)
        {
            if (fighter.Id == lockedId && fighter.State.IsAlive && fighter.Position.DistanceTo(own.Position) < lockRange)
            {
                Locked = fighter;
            }
        }

        // The next enemy at hand is taken when the locked one is gone, so that a chain of kills keeps its flow.
        if (lockedId is not null && Locked is null)
        {
            Locked = finder.ForStrike(own.Position, Vector3.Zero, camera.Yaw, fighters);
            lockedId = Locked?.Id;
        }
    }

    // The move that will need a free aim: the one going on, or the one whose button is down.
    private MoveDefinition? WantedShot(FighterState state)
    {
        WeaponDefinition weapon = content.Weapons[(int)state.Weapon];
        ClassDefinition kind = content.Classes[(int)state.Class];
        MoveDefinition? wanted = input.Wanted switch
        {
            InputButtons buttons when buttons.HasFlag(InputButtons.Blade) => content.Blade,
            InputButtons buttons when buttons.HasFlag(InputButtons.Skill1) => kind.Skills[0],
            InputButtons buttons when buttons.HasFlag(InputButtons.Skill2) => kind.Skills[1],
            InputButtons buttons when buttons.HasFlag(InputButtons.Skill3) => kind.Skills[2],
            InputButtons buttons when buttons.HasFlag(InputButtons.Ultimate) => kind.Ultimate,
            InputButtons buttons when buttons.HasFlag(InputButtons.Special) => weapon.Special,
            InputButtons buttons when buttons.HasFlag(InputButtons.Heavy) => weapon.Heavy,
            InputButtons buttons when buttons.HasFlag(InputButtons.Light) => weapon.Light,
            _ => null
        };

        if (IsShot(wanted))
        {
            return wanted;
        }

        MoveDefinition? current = state.Action == FighterAction.Move && state.MoveId < content.Moves.Count ? content.Moves[state.MoveId] : null;
        return IsShot(current) ? current : null;
    }

    private bool IsShot(MoveDefinition? move)
        => move is not null && (move.Projectiles.Count > 0 || move.Zones.Any(zone => zone.Aimed));

    private void AimShot(ShownFighter own, Arena arena, MoveDefinition move)
    {
        Vector3 from = own.Position + eye;
        Vector3 goal;

        if (Target is { } target)
        {
            goal = target.Position + new Vector3(0, move.Projectiles.Count > 0 ? 1.05f : 0.1f, 0);

            if (move.Projectiles.Count > 0)
            {
                ProjectileDefinition projectile = content.Projectiles[(int)move.Projectiles[0].Kind];
                float flight = from.DistanceTo(goal) / projectile.Speed;
                goal += Heading.Flat(target.State.Velocity) * (flight * 0.7f);
                goal.Y += projectile.Gravity * flight * flight / 2;
            }
        }
        else
        {
            // Past the own fighter, so that something between it and the camera does not turn the shot around.
            float near = camera.Position.DistanceTo(from);
            Vector3 start = camera.Position + (camera.Look * near);
            goal = start + (camera.Look * arena.Cast(start, camera.Look, 60));
        }

        Vector3 offset = goal - from;
        input.AimYaw = offset.Length() > 0.5f ? Heading.Of(offset) : own.Yaw;
        input.AimPitch = MathF.Atan2(offset.Y, MathF.Max(0.5f, Heading.Flat(offset).Length()));
    }
}
