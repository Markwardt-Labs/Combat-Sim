namespace Markwardt.CombatSim;

/// <summary>A stage in the middle of the map on which every effect can be played by name, for the scripted scenario that takes pictures of them. Fighters stand in for the two sides of a blow, missiles fly and land, zones strike and pickups are taken, all by the clock of the stage and with no fight behind them.</summary>
/// <param name="effects">The effects of the game that is shown.</param>
/// <param name="content">The game content.</param>
/// <param name="art">What the bodies are built from.</param>
/// <param name="arena">The map.</param>
/// <param name="blows">What reads how a blow looked.</param>
internal sealed partial class EffectStage(EffectLayer effects, IGameContent content, FighterArt art, Arena arena, BlowReader blows) : Node3D
{
    private readonly ModelKit kit = new();
    private readonly Camera3D camera = new() { Fov = 62, Far = 900 };
    private readonly List<(double At, Action Do)> cues = [];
    private readonly List<Action> steady = [];
    private readonly List<(FighterView View, FighterState State)> cast = [];
    private readonly List<(EntityView View, EntityRecord Record)> props = [];
    private readonly List<(string Name, double Moment)> moments = [];
    private readonly Vector3 chest = new(0, 1.1f, 0);
    private readonly Color gold = new(1, 0.9f, 0.4f);
    private readonly int forever = 100000000;
    private readonly double opening = 0.35;

    /// <summary>The names of everything that can be played, in the order it is worth seeing.</summary>
    public IReadOnlyList<string> Acts { get; } =
    [
        "hit", "heavy", "blunt", "block", "parry", "counter", "guardbreak", "evade", "grab", "grabbreak", "throw", "crash", "splash", "death", "spawn", "pickup", "boon", "status", "auras", "trails", "tints", "blink", "nova", "warcry", "aegis",
        .. content.Projectiles.Select(projectile => $"shot{projectile.Kind}"),
        .. content.Zones.Select(zone => $"zone{zone.Kind}"),
        "pickups"
    ];

    /// <summary>The seconds since the act that plays began.</summary>
    public double Clock { get; private set; }

    private double Tick => Clock * 60;

    /// <inheritdoc />
    public override void _Ready()
    {
        kit.Effects(art.Assets);
        AddChild(camera);
        camera.MakeCurrent();
        Look(new Vector3(0, 2.1f, 6.6f), new Vector3(0, 1.05f, 0));
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        Clock += delta;

        for (int index = 0; index < cues.Count; index++)
        {
            if (cues[index].At <= Clock)
            {
                Action due = cues[index].Do;
                cues.RemoveAt(index--);
                due();
            }
        }

        foreach (Action each in steady)
        {
            each();
        }

        for (int index = 0; index < cast.Count; index++)
        {
            cast[index].View.Show(Shown(cast[index].State, index), (float)delta);
        }

        foreach ((EntityView view, EntityRecord record) in props)
        {
            view.Show(record, Tick);
        }
    }

    /// <summary>Clears the stage and begins an act.</summary>
    /// <param name="act">One of <see cref="Acts" />.</param>
    /// <returns>The moments at which the act is worth a picture, in seconds by <see cref="Clock" />, each with what it adds to the name of the picture.</returns>
    public IReadOnlyList<(string Name, double Moment)> Play(string act)
    {
        Clear();
        Look(new Vector3(0, 2.1f, 6.6f), new Vector3(0, 1.05f, 0));

        if (act.StartsWith("shot") && Enum.TryParse(act[4..], out ProjectileKind shot))
        {
            Fly(content.Projectiles[(int)shot]);
            return moments;
        }

        if (act.StartsWith("zone") && Enum.TryParse(act[4..], out ZoneKind zone))
        {
            Call(content.Zones[(int)zone]);
            return moments;
        }

        switch (act)
        {
            case "hit":
                Hit(ClassKind.Samurai, WeaponKind.Katana, false, 11, false);
                break;

            case "heavy":
                Hit(ClassKind.Barbarian, WeaponKind.Greataxe, true, 28, false);
                break;

            case "blunt":
                Hit(ClassKind.MartialArtist, WeaponKind.Fists, false, 9, true);
                break;

            case "block" or "parry" or "counter" or "guardbreak" or "evade":
                Guard(act);
                break;

            case "grab" or "grabbreak" or "throw":
                Grapple(act);
                break;

            case "crash":
                Crash();
                break;

            case "splash":
                Splash();
                break;

            case "death":
                Death();
                break;

            case "spawn":
                Spawn();
                break;

            case "pickup":
                Take();
                break;

            case "boon":
                Statuses([StatusKind.Regeneration, StatusKind.Aegis, StatusKind.Rage, StatusKind.Haste], true);
                break;

            case "status":
                Statuses([StatusKind.Aegis, StatusKind.None, StatusKind.Burn, StatusKind.Chill, StatusKind.Regeneration], false);
                break;

            case "auras":
                Auras();
                break;

            case "trails":
                Trails(false);
                break;

            case "tints":
                Trails(true);
                break;

            case "blink":
                Blink();
                break;

            case "nova":
                Pulse(ClassKind.Mage, WeaponKind.ArcaneStaff, "mage.nova", 5, StatusKind.Chill);
                break;

            case "warcry":
                Pulse(ClassKind.Barbarian, WeaponKind.Greataxe, "barbarian.rage", 6, StatusKind.Rage);
                break;

            case "aegis":
                Pulse(ClassKind.Knight, WeaponKind.Longsword, "knight.ultimate", 5, StatusKind.Aegis);
                break;

            case "pickups":
                Pickups();
                break;
        }

        return moments;
    }

    /// <summary>Takes away whatever the last act put up.</summary>
    public void Clear()
    {
        foreach ((FighterView view, FighterState _) in cast)
        {
            view.QueueFree();
        }

        foreach ((EntityView view, EntityRecord _) in props)
        {
            view.QueueFree();
        }

        cast.Clear();
        props.Clear();
        cues.Clear();
        steady.Clear();
        moments.Clear();
        Clock = 0;
    }

    private void Hit(ClassKind kind, WeaponKind weapon, bool isHeavy, int damage, bool isHurt)
    {
        WeaponDefinition held = content.Weapons[(int)weapon];
        (FighterState striker, FighterState struck, FighterView target, double landing) = Duel(kind, weapon, isHeavy ? held.Heavy : held.Light, ClassKind.Knight, WeaponKind.Longsword, FighterAction.None);
        Cue(landing, () =>
        {
            effects.Hit(blows.Read(Shown(striker, 0), struck.Position, damage), isHurt);
            effects.Words(struck.Position + chest + new Vector3(0, 0.9f, 0), damage.ToString(), isHurt ? new Color(1, 0.4f, 0.35f) : Colors.White, 34 + Math.Min(40, damage));
            target.Flash(isHurt ? new Color(1, 0.25f, 0.2f) : Colors.White, 0.07f);
            React(struck, FighterAction.Stagger);
        });
        Picture("", landing + 0.05);
        Picture("_after", landing + 0.25);
    }

    private void Guard(string act)
    {
        (FighterState striker, FighterState struck, FighterView target, double landing) = Duel(ClassKind.Samurai, WeaponKind.Katana, content.Weapons[(int)WeaponKind.Katana].Light, ClassKind.Knight, WeaponKind.SwordAndShield, act == "evade" ? FighterAction.None : FighterAction.Block);

        if (act == "evade")
        {
            Cue(landing - 0.08, () =>
            {
                React(struck, FighterAction.Dodge);
                struck.Velocity = new Vector3(0, 0, -9);
                struck.MotionYaw = Heading.Of(Vector3.Forward);
            });
        }

        Cue(landing, () =>
        {
            Blow clash = blows.Clash(Shown(striker, 0), struck.Position, 4);
            Vector3 above = struck.Position + (chest * 2);

            switch (act)
            {
                case "block":
                    effects.Block(clash);
                    target.Flash(Colors.White, 0.05f);
                    break;

                case "parry" or "counter":
                    effects.Parry(clash, act == "counter");
                    effects.Words(above, act == "parry" ? "PARRY" : "COUNTER", gold, 48);
                    React(striker, FighterAction.Parried);
                    break;

                case "guardbreak":
                    effects.GuardBreak(clash);
                    effects.Words(above, "GUARD BREAK", new Color(1, 0.5f, 0.25f), 48);
                    React(struck, FighterAction.GuardBroken);
                    break;

                default:
                    effects.Evade(struck.Position);
                    effects.Words(above, "EVADED", new Color(0.6f, 0.9f, 1), 40);
                    break;
            }
        });
        Picture("", landing + 0.05);
        Picture("_after", landing + 0.25);
    }

    private void Grapple(string act)
    {
        (FighterState striker, FighterState struck, FighterView _, double landing) = Duel(ClassKind.Barbarian, WeaponKind.Greataxe, content.Grab, ClassKind.Samurai, WeaponKind.Katana, FighterAction.None);
        Vector3 between = ((striker.Position + struck.Position) / 2) + chest;
        double moment = act == "grab" ? landing : landing + 0.4;
        Cue(landing, () =>
        {
            effects.Grab(between, struck.Position.Y);
            React(striker, FighterAction.Grabbing);
            React(struck, FighterAction.Grabbed);
        });

        if (act == "grabbreak")
        {
            Cue(moment, () =>
            {
                effects.GrabBreak(between, struck.Position.Y);
                effects.Words(between + chest, "BROKE FREE", new Color(0.8f, 1, 0.7f), 40);
                React(striker, FighterAction.Stagger);
                React(struck, FighterAction.Stagger);
            });
        }
        else if (act == "throw")
        {
            Cue(moment, () =>
            {
                effects.Slam(struck.Position, 0.8f);
                effects.Words(struck.Position + chest + new Vector3(0, 0.9f, 0), "24", Colors.White, 58);
                React(striker, FighterAction.None);
                React(struck, FighterAction.Knockdown);
            });
        }

        Picture("", moment + 0.05);
        Picture("_after", moment + 0.3);
    }

    private void Crash()
    {
        (FighterView _, FighterState hurled) = Fighter(ClassKind.Samurai, WeaponKind.Katana, 0.6f, 0, Vector3.Left);
        Cue(opening, () =>
        {
            Vector3 away = Vector3.Right;
            effects.Crash(new Blow(hurled.Position + chest + (away * 0.35f), away, away, 1, false, hurled.Position.Y));
            React(hurled, FighterAction.Knockdown);
        });
        Picture("", opening + 0.05);
        Picture("_after", opening + 0.3);
    }

    // From the left: someone lands from a fall, someone dodges away, a runner's foot comes down, and a body goes to the ground.
    private void Splash()
    {
        Cue(opening, () =>
        {
            effects.Splash(At(-3, 0), Vector3.Zero, 0.9f);
            effects.Splash(At(-1, 0), Vector3.Right, 0.35f);
            effects.Step(At(1, 0), Vector3.Right);
            effects.Slam(At(3, 0), 0.55f);
        });
        Picture("", opening + 0.06);
        Picture("_after", opening + 0.3);
    }

    private void Death()
    {
        WeaponDefinition held = content.Weapons[(int)WeaponKind.Greataxe];
        (FighterState striker, FighterState struck, FighterView _, double landing) = Duel(ClassKind.Barbarian, WeaponKind.Greataxe, held.Heavy, ClassKind.Mage, WeaponKind.ArcaneStaff, FighterAction.None);
        Cue(landing, () =>
        {
            effects.Death(blows.Read(Shown(striker, 0), struck.Position, 30));
            struck.Health = 0;
            React(struck, FighterAction.Dead);
        });
        Picture("", landing + 0.06);
        Picture("_after", landing + 0.45);
    }

    private void Spawn()
    {
        Cue(opening, () =>
        {
            (FighterView _, FighterState arrived) = Fighter(ClassKind.Knight, WeaponKind.Longsword, 0, 0, Vector3.Back);
            arrived.SafeUntil = (int)Tick + 150;
            effects.Spawn(arrived.Position);
        });
        Picture("", opening + 0.12);
        Picture("_after", opening + 0.5);
    }

    private void Take()
    {
        Cue(opening, () =>
        {
            effects.Pickup(At(-2.2f, 0) + chest, PickupKind.Health);
            effects.Pickup(At(0, 0) + chest, PickupKind.Mana);
            effects.Pickup(At(2.2f, 0) + chest, PickupKind.Fury);
        });
        Picture("", opening + 0.08);
        Picture("_after", opening + 0.35);
    }

    private void Statuses(StatusKind[] statuses, bool isGiven)
    {
        ClassKind[] kinds = [ClassKind.Knight, ClassKind.Samurai, ClassKind.Barbarian, ClassKind.MartialArtist, ClassKind.Sorcerer];
        FighterView? first = null;

        for (int index = 0; index < statuses.Length; index++)
        {
            ClassKind kind = kinds[index % kinds.Length];
            (FighterView view, FighterState state) = Fighter(kind, content.Classes[(int)kind].Weapons[0], (index - ((statuses.Length - 1) / 2f)) * 1.55f, 0, Vector3.Back);
            first ??= view;
            StatusKind status = statuses[index];

            if (isGiven)
            {
                Cue(opening, () =>
                {
                    Give(state, status);
                    effects.Boon(state.Position, status);
                });
            }
            else
            {
                Give(state, status);
            }
        }

        if (isGiven)
        {
            Picture("", opening + 0.12);
            Picture("_after", opening + 0.7);
            return;
        }

        // The first one is struck, which sends a ripple over its ward.
        Picture("", 1.3);
        Cue(1.4, () => first?.Flash(Colors.White, 0.2f));
        Picture("_struck", 1.52);
    }

    // From the left: rage, haste on a runner, the moment after a perfect dodge, and a blow that is held back.
    private void Auras()
    {
        (FighterView _, FighterState raging) = Fighter(ClassKind.Barbarian, WeaponKind.Greataxe, -2.4f, 0, Vector3.Back);
        raging.RageUntil = forever;
        (FighterView _, FighterState hasty) = Fighter(ClassKind.MartialArtist, WeaponKind.Fists, -0.8f, 0, Vector3.Right);
        hasty.HasteUntil = forever;
        hasty.Sprinting = true;
        hasty.Velocity = Vector3.Right * 7;
        hasty.MotionYaw = hasty.Yaw;
        (FighterView _, FighterState ready) = Fighter(ClassKind.Samurai, WeaponKind.Katana, 0.8f, 0, Vector3.Back);
        ready.RiposteUntil = forever;

        if (content.Moves.FirstOrDefault(move => move.MaxCharge > 0) is { } charged)
        {
            WeaponKind weapon = content.Weapons.FirstOrDefault(candidate => candidate.Light.Key.Split('.')[0] == charged.Key.Split('.')[0])?.Kind ?? WeaponKind.Greataxe;
            ClassKind kind = content.Classes.FirstOrDefault(candidate => candidate.Weapons.Contains(weapon))?.Kind ?? ClassKind.Barbarian;
            (FighterView _, FighterState holding) = Fighter(kind, weapon, 2.4f, 0, Vector3.Back);
            holding.Action = FighterAction.Move;
            holding.MoveId = charged.Id;
            holding.Charge = (int)(charged.MaxCharge * 0.8f);
            steady.Add(() => holding.ActionTick = (int)Tick - charged.ChargeTick);
        }

        Picture("", 1.3);
    }

    // Four strikes that land in the same moment, plain or in the light of whatever their bearers carry.
    private void Trails(bool isTinted)
    {
        (ClassKind Kind, WeaponKind Weapon)[] bearers = isTinted
            ? [(ClassKind.Barbarian, WeaponKind.Greataxe), (ClassKind.Samurai, WeaponKind.Katana), (ClassKind.Mage, WeaponKind.ArcaneStaff), (ClassKind.Knight, WeaponKind.Longsword)]
            : [(ClassKind.Samurai, WeaponKind.Katana), (ClassKind.Knight, WeaponKind.Longsword), (ClassKind.Barbarian, WeaponKind.Greataxe), (ClassKind.Samurai, WeaponKind.Naginata)];
        double landing = 1;

        for (int index = 0; index < bearers.Length; index++)
        {
            (ClassKind kind, WeaponKind weapon) = bearers[index];
            WeaponDefinition held = content.Weapons[(int)weapon];
            MoveDefinition move = !isTinted && index == 2 ? held.Heavy : isTinted && index == 3 ? content.Classes[(int)kind].Skills[0] : held.Light;
            (FighterView _, FighterState state) = Fighter(kind, weapon, (index - 1.5f) * 2.1f, 0, Vector3.Back);
            int first = move.Hits.Count > 0 ? move.Hits[0].Start : move.Duration / 3;
            Perform(state, move, landing - (first / 60.0));

            if (isTinted && index == 0)
            {
                state.RageUntil = forever;
            }
            else if (isTinted && index == 1)
            {
                state.RiposteUntil = forever;
            }
        }

        Picture("", landing + 0.03);
        Picture("_after", landing + 0.1);
    }

    private void Blink()
    {
        (FighterView _, FighterState mage) = Fighter(ClassKind.Mage, WeaponKind.ArcaneStaff, -2.2f, 0, Vector3.Right);
        Cue(opening, () =>
        {
            Vector3 from = mage.Position;
            mage.Position = At(2.2f, 0);
            effects.Blink(from, mage.Position, content.Classes[(int)ClassKind.Mage].Accent);
        });
        Picture("", opening + 0.06);
        Picture("_after", opening + 0.2);
    }

    private void Pulse(ClassKind kind, WeaponKind weapon, string key, float reach, StatusKind status)
    {
        Look(new Vector3(0, 3.3f, 10.5f), new Vector3(0, 0.9f, 0));
        (FighterView _, FighterState caster) = Fighter(kind, weapon, 0, 0, Vector3.Back);
        (FighterView _, FighterState near) = Fighter(ClassKind.Samurai, WeaponKind.Katana, reach * 0.55f, -0.8f, Vector3.Left);
        MoveDefinition? move = content.Moves.FirstOrDefault(candidate => candidate.Key == key);
        double landing = move is null ? opening + 0.3 : Perform(caster, move, opening);
        float range = move is { Hits.Count: > 0 } ? move.Hits[0].Range : reach;
        Cue(landing, () =>
        {
            effects.Spells.Pulse(caster.Position, range, content.Classes[(int)kind].Accent, status);

            if (status == StatusKind.Chill)
            {
                near.ChillUntil = forever;
                React(near, FighterAction.Stagger);
            }
            else
            {
                Give(caster, status);
                effects.Boon(caster.Position, status);
            }
        });
        Picture("", landing + 0.1);
        Picture("_after", landing + 0.4);
    }

    // A missile flies across the stage and lands on someone who stands there.
    private void Fly(ProjectileDefinition definition)
    {
        (FighterView _, FighterState target) = Fighter(ClassKind.Knight, WeaponKind.Longsword, 3.2f, -1, Vector3.Left);
        Vector3 from = At(-9, 2.5f) + new Vector3(0, 1.4f, 0);
        Vector3 to = target.Position + (definition.Blast > 0 ? new Vector3(-0.5f, 0.2f, 0) : new Vector3(-0.3f, 1.15f, 0));
        float seconds = from.DistanceTo(to) / definition.Speed;
        ProjectileState state = new() { Kind = definition.Kind, Tick = (int)Math.Round(opening * 60), Origin = from, Velocity = ((to - from) / seconds) + new Vector3(0, definition.Gravity * seconds / 2, 0) };
        EntityRecord record = new(EntityType.Projectile, state.Write());
        ProjectileView? view = null;
        Cue(opening, () =>
        {
            view = new ProjectileView(kit, definition, state);
            AddChild(view);
            props.Add((view, record));
        });
        Cue(opening + seconds, () =>
        {
            if (view is not null)
            {
                props.Remove((view, record));
                view.Leave();
            }

            effects.Spells.Impact(definition, to, target.Position.Y);
            React(target, FighterAction.Stagger);
        });
        Picture("", opening + (seconds * 0.62));
        Picture("_impact", opening + seconds + 0.06);
        Picture("_after", opening + seconds + 0.3);
    }

    // A zone is laid down, warns, strikes as often as its kind does and goes out.
    private void Call(ZoneDefinition definition)
    {
        float reach = definition.Radius;
        Look(definition.Kind == ZoneKind.Meteor ? new Vector3(0, 3.6f, 17) : new Vector3(0, 2.6f + (reach * 0.4f), 6.5f + (reach * 1.5f)), new Vector3(0, definition.Kind == ZoneKind.Meteor ? 3.2f : 1, 0));
        Fighter(ClassKind.Knight, WeaponKind.Longsword, reach * 0.45f, 0.7f, Vector3.Left);
        double begun = opening;
        double struck = begun + (definition.Delay / 60.0);
        double ended = struck + (definition.Duration / 60.0);
        ZoneState state = new() { Kind = definition.Kind, Tick = (int)Math.Round(begun * 60), Origin = definition.Speed > 0 ? At(-7, -1) : At(0, 0), Yaw = Heading.Of(Vector3.Right) };
        EntityRecord record = new(EntityType.Zone, state.Write());
        ZoneView? view = null;
        Cue(begun, () =>
        {
            view = new ZoneView(kit, definition, arena);
            AddChild(view);
            props.Add((view, record));
        });

        for (double at = struck; at <= ended + 0.001; at += definition.Interval / 60.0)
        {
            Cue(at, () =>
            {
                Vector3 place = state.At((float)Tick, definition.Speed);
                effects.Spells.Strike(definition, place with { Y = arena.Floor(place + new Vector3(0, 1, 0)) });
            });
        }

        Cue(ended + (20 / 60.0), () =>
        {
            if (view is not null)
            {
                props.Remove((view, record));
                view.Leave();
            }
        });

        if (definition.Delay >= 12)
        {
            Picture("_warning", begun + ((struck - begun) * 0.8));
        }

        Picture("_strike", struck + 0.06);
        Picture("_after", struck + 0.35);

        if (definition.Duration > 0)
        {
            Picture("_lasting", struck + Math.Min(definition.Duration / 120.0, 1.3));
            Picture("_end", ended + 0.1);
        }
    }

    // The three pickups on their plinths with what the fallen leave in front of them; the middle one is taken, waits and comes back.
    private void Pickups()
    {
        Look(new Vector3(0, 1.9f, 5.2f), new Vector3(0, 0.6f, 0));
        PickupKind[] kinds = [PickupKind.Health, PickupKind.Mana, PickupKind.Fury];
        int wait = 150;
        double taken = 1.5;

        for (int index = 0; index < kinds.Length * 2; index++)
        {
            bool isEssence = index >= kinds.Length;
            PickupState state = new() { Kind = kinds[index % kinds.Length], Position = isEssence ? At(((index % kinds.Length) - 1) * 1.1f, 1.6f) : At(((index % kinds.Length) - 1) * 2.3f, -0.4f), IsEssence = isEssence };
            PickupView view = new(kit, state);
            AddChild(view);
            props.Add((view, new EntityRecord(EntityType.Pickup, state.Write())));
        }

        Cue(taken, () =>
        {
            PickupState spent = PickupState.Read(props[1].Record.Values);
            spent.ReadyTick = (int)Tick + wait;
            props[1] = (props[1].View, new EntityRecord(EntityType.Pickup, spent.Write()));
            effects.Pickup(spent.Position + chest, spent.Kind);
        });
        Picture("", taken - 0.15);
        Picture("_taken", taken + 0.1);
        Picture("_waiting", taken + (wait / 120.0));
        Picture("_back", taken + (wait / 60.0) + 0.12);
    }

    private (FighterState Striker, FighterState Struck, FighterView Target, double Landing) Duel(ClassKind strikerKind, WeaponKind weapon, MoveDefinition move, ClassKind struckKind, WeaponKind guard, FighterAction stance)
    {
        (FighterView _, FighterState striker) = Fighter(strikerKind, weapon, -0.95f, 0, Vector3.Right);
        (FighterView target, FighterState struck) = Fighter(struckKind, guard, 0.95f, 0, Vector3.Left);
        struck.Action = stance;
        return (striker, struck, target, Perform(striker, move, opening));
    }

    private (FighterView View, FighterState State) Fighter(ClassKind kind, WeaponKind weapon, float x, float z, Vector3 facing)
    {
        FighterState state = new() { Class = kind, Primary = weapon, Health = 100, Position = At(x, z), Yaw = Heading.Of(facing), ActionEnd = forever };
        FighterView view = new(kit, content, art);
        AddChild(view);
        cast.Add((view, state));
        view.Show(Shown(state, cast.Count - 1), 0.016f);
        return (view, state);
    }

    // Begins a move at a time and tells when its first strike lands.
    private double Perform(FighterState state, MoveDefinition move, double at)
    {
        Cue(at, () =>
        {
            state.Action = FighterAction.Move;
            state.MoveId = move.Id;
            state.ActionTick = (int)Math.Round(at * 60);
            state.ActionEnd = state.ActionTick + move.Duration;
        });
        Cue(at + (move.Duration / 60.0), () =>
        {
            if (state.Action == FighterAction.Move && state.MoveId == move.Id)
            {
                React(state, FighterAction.None);
            }
        });
        return at + ((move.Hits.Count > 0 ? move.Hits[0].Start : move.Duration / 3) / 60.0);
    }

    private void React(FighterState state, FighterAction action)
    {
        state.Action = action;
        state.ActionTick = (int)Tick;
        state.ActionEnd = state.ActionTick + 40;
    }

    private void Give(FighterState state, StatusKind status)
    {
        switch (status)
        {
            case StatusKind.Rage:
                state.RageUntil = forever;
                break;

            case StatusKind.Haste:
                state.HasteUntil = forever;
                break;

            case StatusKind.Aegis:
                state.AegisUntil = forever;
                break;

            case StatusKind.Regeneration:
                state.RegenerationUntil = forever;
                break;

            case StatusKind.Burn:
                state.BurnUntil = forever;
                break;

            case StatusKind.Chill:
                state.ChillUntil = forever;
                break;

            default:
                state.SafeUntil = forever;
                break;
        }
    }

    private ShownFighter Shown(FighterState state, int index)
        => new(100 + index, state, state.Position, state.Yaw, Tick, false);

    // The stage lies in front of the pickup that hovers in the very middle of the map.
    private Vector3 At(float x, float z)
        => new(x, arena.Floor(new Vector3(x, 30, z + 5.5f)), z + 5.5f);

    private void Look(Vector3 eye, Vector3 target)
    {
        Vector3 ground = At(0, 0);
        camera.LookAtFromPosition(ground + eye, ground + target);
    }

    private void Cue(double at, Action what)
        => cues.Add((at, what));

    private void Picture(string name, double moment)
        => moments.Add((name, moment));
}
