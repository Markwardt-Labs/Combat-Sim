namespace Markwardt.CombatSim;

/// <summary>
/// Builds the weapons. All melee weapons share one combo grammar so that it only has to be learned once: light attacks chain,
/// a heavy after the first light launches, a heavy after a later light is the finisher, and heavies chain into a second one.
/// </summary>
/// <param name="book">Where the moves are collected.</param>
internal sealed class WeaponCatalog(MoveBook book)
{
    /// <summary>Builds every weapon in the order of their kinds.</summary>
    /// <returns>The weapons.</returns>
    public IReadOnlyList<WeaponDefinition> Build()
        =>
        [
            BuildLongsword(),
            BuildSwordAndShield(),
            BuildGreataxe(),
            BuildLongbow(),
            BuildArcaneStaff(),
            BuildKatana(),
            BuildNaginata(),
            BuildFists(),
            BuildBoStaff(),
            BuildWarFans()
        ];

    private WeaponDefinition BuildLongsword()
        => Assemble(
            WeaponKind.Longsword,
            "Longsword",
            "Balanced reach and speed. Special: Zornhau, an armored lunge that breaks armor.",
            new WeaponProfile("longsword", 9, 2.5f, 12),
            [
                Strike("Oberhau", SwingStyle.SlashLeft, 12, 4, 34, 9, 2.5f, 120),
                Strike("Unterhau", SwingStyle.SlashRight, 11, 4, 34, 9, 2.5f, 120),
                Strike("Stich", SwingStyle.Thrust, 13, 4, 40, 12, 3, 40, 8)
            ],
            Launcher("Rising Cut", 15, 11, 2.4f),
            Finisher("Scheitelhau", SwingStyle.Overhead, 20, 20, 2.7f, 90),
            [
                Heavy("Cleave", SwingStyle.Overhead, 24, 20, 2.7f, 100),
                Heavy("Backswing", SwingStyle.Spin, 22, 20, 2.7f, 360)
            ],
            Strike("Zornhau", SwingStyle.Overhead, 22, 5, 52, 24, 2.8f, 110, 11) with
            {
                Stamina = 20,
                Cooldown = SimTime.Ticks(7),
                ArmorStart = 6,
                ArmorEnd = 27,
                Hits = [new HitDefinition { Start = 22, End = 27, Range = 2.8f, Arc = 110, Damage = 24, GuardDamage = 45, Reaction = Reaction.Knockdown, Knockback = 7, BreaksArmor = true }]
            });

    private WeaponDefinition BuildSwordAndShield()
        => Assemble(
            WeaponKind.SwordAndShield,
            "Sword and Shield",
            "The best guard in the game. Special: Shield Bash, a quick guard crushing shove.",
            new WeaponProfile("shield", 8, 2.1f, 10),
            [
                Strike("Cut", SwingStyle.SlashLeft, 10, 4, 30, 8, 2.1f, 110),
                Strike("Back Cut", SwingStyle.SlashRight, 10, 4, 30, 8, 2.1f, 110),
                Strike("Shield Punch", SwingStyle.Bash, 12, 4, 36, 9, 1.9f, 90, 6)
            ],
            Launcher("Shield Lift", 14, 10, 2),
            Finisher("Skewer", SwingStyle.Thrust, 18, 18, 2.6f, 50),
            [
                Heavy("Chop", SwingStyle.Overhead, 21, 17, 2.2f, 90),
                Heavy("Pommel Drive", SwingStyle.Bash, 18, 15, 2, 90)
            ],
            Strike("Shield Bash", SwingStyle.Bash, 11, 5, 38, 10, 2, 100, 10) with
            {
                Stamina = 16,
                Cooldown = SimTime.Ticks(6),
                ArmorStart = 0,
                ArmorEnd = 16,
                Hits = [new HitDefinition { Start = 11, End = 16, Range = 2, Arc = 100, Damage = 10, GuardDamage = 60, Stun = 44, Knockback = 6, BreaksArmor = true }]
            }) with
        { Chip = 0, GuardCost = 0.55f, Speed = 0.96f };

    private WeaponDefinition BuildGreataxe()
        => Assemble(
            WeaponKind.Greataxe,
            "Greataxe",
            "Slow, wide and brutal, with armor on every heavy. Special: Whirling Axe, two full turns.",
            new WeaponProfile("greataxe", 13, 2.6f, 16),
            [
                Strike("Hew", SwingStyle.SlashLeft, 16, 5, 44, 13, 2.6f, 140, 3),
                Strike("Reverse Hew", SwingStyle.SlashRight, 15, 5, 46, 14, 2.6f, 140, 3)
            ],
            Launcher("Uprooter", 20, 15, 2.5f),
            Finisher("Executioner", SwingStyle.Overhead, 28, 28, 2.8f, 80),
            [
                Heavy("Splitter", SwingStyle.Overhead, 32, 27, 2.8f, 100) with { ArmorStart = 12, ArmorEnd = 38, Duration = 64, Cancel = 52 },
                Heavy("Tree Feller", SwingStyle.Spin, 28, 26, 2.8f, 360) with { ArmorStart = 10, ArmorEnd = 34, Duration = 64, Cancel = 52 }
            ],
            Strike("Whirling Axe", SwingStyle.Spin, 14, 4, 66, 11, 2.8f, 360) with
            {
                Stamina = 26,
                Cooldown = SimTime.Ticks(8),
                Control = 0.6f,
                ArmorStart = 8,
                ArmorEnd = 46,
                Motions = [],
                Hits =
                [
                    new HitDefinition { Start = 14, End = 18, Range = 2.8f, Damage = 11, GuardDamage = 22, Stun = 26, Knockback = 1 },
                    new HitDefinition { Start = 30, End = 34, Range = 2.8f, Damage = 11, GuardDamage = 22, Stun = 26, Knockback = 1 },
                    new HitDefinition { Start = 44, End = 48, Range = 2.9f, Damage = 15, GuardDamage = 30, Reaction = Reaction.Knockdown, Knockback = 7 }
                ]
            }) with
        { Chip = 0.25f, GuardCost = 1.1f, Speed = 0.94f };

    private WeaponDefinition BuildLongbow()
        => Assemble(
            WeaponKind.Longbow,
            "Longbow",
            "Quick arrows, or hold heavy to draw a piercing one. Special: Arrow Fan, five arrows at once.",
            new WeaponProfile("longbow", 6, 1.8f, 11),
            [
                Shot("Quick Shot", SwingStyle.Shoot, 12, 28, [new ProjectileSpawn(12, ProjectileKind.Arrow)]),
                Shot("Second Shot", SwingStyle.Shoot, 12, 28, [new ProjectileSpawn(12, ProjectileKind.Arrow)]),
                Shot("Twin Shot", SwingStyle.Shoot, 16, 40, [new ProjectileSpawn(16, ProjectileKind.Arrow, 2), new ProjectileSpawn(16, ProjectileKind.Arrow, -2)])
            ],
            Launcher("Rising Limb", 13, 8, 1.8f),
            Finisher("Parting Kick", SwingStyle.Kick, 15, 14, 1.8f, 80),
            [
                Shot("Drawn Shot", SwingStyle.Shoot, 30, 52, [new ProjectileSpawn(30, ProjectileKind.PowerArrow)]) with { ChargeTick = 26, MaxCharge = 50, Stamina = 18, Control = 0.3f, Feint = 24, Track = 80 }
            ],
            Shot("Arrow Fan", SwingStyle.Shoot, 20, 46, Fan(20, ProjectileKind.Arrow, 5, 8)) with
            {
                Stamina = 20,
                Cooldown = SimTime.Ticks(7),
                Motions = [new MotionDefinition(4, 14, -7, 4)]
            }) with
        { Chip = 0.4f, GuardCost = 1.4f, Ranged = true };

    private WeaponDefinition BuildArcaneStaff()
        => Assemble(
            WeaponKind.ArcaneStaff,
            "Arcane Staff",
            "Bolts that cost no mana, and a slow orb. Special: Repulse, a blast that clears space.",
            new WeaponProfile("staff", 6, 2, 12),
            [
                Shot("Arcane Bolt", SwingStyle.Cast, 12, 30, [new ProjectileSpawn(12, ProjectileKind.ArcaneBolt)]),
                Shot("Arcane Bolt", SwingStyle.Cast, 12, 30, [new ProjectileSpawn(12, ProjectileKind.ArcaneBolt)]),
                Shot("Arcane Spread", SwingStyle.Cast, 16, 42, Fan(16, ProjectileKind.ArcaneBolt, 3, 7))
            ],
            Launcher("Staff Lift", 14, 9, 2.1f),
            Finisher("Force Palm", SwingStyle.Cast, 17, 15, 2.2f, 110),
            [
                Shot("Arcane Orb", SwingStyle.Raise, 28, 54, [new ProjectileSpawn(28, ProjectileKind.ArcaneOrb)]) with { ChargeTick = 24, MaxCharge = 40, Stamina = 18, Feint = 20, Track = 70 }
            ],
            Strike("Repulse", SwingStyle.Raise, 14, 4, 44, 12, 3.8f, 360) with
            {
                Stamina = 20,
                Cooldown = SimTime.Ticks(8),
                Motions = [],
                Hits = [new HitDefinition { Start = 14, End = 18, Range = 3.8f, Damage = 12, GuardDamage = 35, Reaction = Reaction.Launch, Lift = 5, Knockback = 10, BreaksArmor = true }]
            }) with
        { Chip = 0.35f, GuardCost = 1.3f, Ranged = true };

    private WeaponDefinition BuildKatana()
        => Assemble(
            WeaponKind.Katana,
            "Katana",
            "Fast cuts and the strongest ripostes. Special: Crescent Step, a slash through the enemy.",
            new WeaponProfile("katana", 8, 2.4f, 9),
            [
                Strike("Kesa Giri", SwingStyle.SlashLeft, 9, 3, 28, 8, 2.4f, 120),
                Strike("Gyaku Kesa", SwingStyle.SlashRight, 9, 3, 28, 8, 2.4f, 120),
                Strike("Yoko Giri", SwingStyle.SlashLeft, 10, 3, 30, 9, 2.5f, 140),
                Strike("Tsuki", SwingStyle.Thrust, 12, 4, 38, 11, 2.9f, 40, 8)
            ],
            Launcher("Rising Moon", 13, 10, 2.4f),
            Finisher("Kiri Oroshi", SwingStyle.Overhead, 18, 19, 2.6f, 90),
            [
                Heavy("Shomen Uchi", SwingStyle.Overhead, 22, 18, 2.6f, 90),
                Heavy("Tsubame Gaeshi", SwingStyle.Uppercut, 14, 17, 2.6f, 100)
            ],
            Strike("Crescent Step", SwingStyle.SlashLeft, 12, 8, 42, 18, 2.4f, 200, 17) with
            {
                Stamina = 18,
                Cooldown = SimTime.Ticks(6),
                EvadeStart = 6,
                EvadeEnd = 18
            },
            1.25f) with
        { GuardCost = 0.95f, Speed = 1.02f };

    private WeaponDefinition BuildNaginata()
        => Assemble(
            WeaponKind.Naginata,
            "Naginata",
            "The longest reach, weak up close. Special: Heron Vault, a leaping plunge.",
            new WeaponProfile("naginata", 9, 3.3f, 14),
            [
                Strike("Thrust", SwingStyle.Thrust, 13, 4, 36, 9, 3.6f, 30, 3),
                Strike("Sweep", SwingStyle.SlashRight, 14, 5, 38, 9, 3.2f, 150, 2),
                Strike("Long Thrust", SwingStyle.Thrust, 15, 4, 42, 13, 4, 30, 6)
            ],
            Launcher("Scoop", 17, 11, 3),
            Finisher("Leg Reaper", SwingStyle.Spin, 21, 18, 3.4f, 360),
            [
                Heavy("Falling Blade", SwingStyle.Overhead, 26, 21, 3.4f, 70),
                Heavy("Great Circle", SwingStyle.Spin, 24, 19, 3.4f, 360)
            ],
            Strike("Heron Vault", SwingStyle.Plunge, 26, 5, 56, 24, 2.8f, 360) with
            {
                Stamina = 22,
                Cooldown = SimTime.Ticks(8),
                Motions = [new MotionDefinition(6, 25, 9, 9)],
                LandTick = 25,
                Hits = [new HitDefinition { Start = 26, End = 31, Range = 2.8f, Offset = 0.8f, Damage = 24, GuardDamage = 40, Reaction = Reaction.Knockdown, Knockback = 5 }]
            }) with
        { Chip = 0.2f, Speed = 0.97f };

    private WeaponDefinition BuildFists()
        => Assemble(
            WeaponKind.Fists,
            "Iron Fists",
            "The fastest strings and juggles, but short. Special: Hundred Hands, a barrage of blows.",
            new WeaponProfile("fists", 6, 1.7f, 7, true),
            [
                Strike("Jab", SwingStyle.PunchRight, 6, 3, 22, 5, 1.7f, 80, 5),
                Strike("Cross", SwingStyle.PunchLeft, 7, 3, 22, 6, 1.7f, 80, 5),
                Strike("Elbow", SwingStyle.PunchRight, 8, 3, 24, 7, 1.7f, 90, 6),
                Strike("Roundhouse", SwingStyle.Kick, 11, 4, 34, 11, 2, 140, 5)
            ],
            Launcher("Rising Dragon", 10, 9, 1.8f),
            Finisher("Iron Mountain", SwingStyle.Bash, 15, 18, 1.8f, 100),
            [
                Heavy("Axe Kick", SwingStyle.Kick, 18, 15, 1.9f, 90),
                Heavy("Spinning Backfist", SwingStyle.Spin, 16, 15, 1.9f, 360)
            ],
            Strike("Hundred Hands", SwingStyle.PunchRight, 8, 3, 62, 4, 1.9f, 90) with
            {
                Stamina = 22,
                Cooldown = SimTime.Ticks(7),
                Motions = [new MotionDefinition(4, 46, 2.5f)],
                Hits =
                [
                    .. Enumerable.Range(0, 6).Select(index => new HitDefinition { Start = 8 + (index * 6), End = 10 + (index * 6), Range = 1.9f, Arc = 90, Damage = 3.5f, GuardDamage = 7, Stun = 16, Knockback = 1 }),
                    new HitDefinition { Start = 46, End = 49, Range = 2.1f, Arc = 90, Damage = 10, GuardDamage = 16, Reaction = Reaction.Launch, Lift = 6, Knockback = 6 }
                ]
            }) with
        { Chip = 0.3f, GuardCost = 1.15f, Speed = 1.08f };

    private WeaponDefinition BuildBoStaff()
        => Assemble(
            WeaponKind.BoStaff,
            "Bo Staff",
            "Wide flowing sweeps that hit crowds. Special: Mountain Spin, a deflecting whirl.",
            new WeaponProfile("bo", 7, 2.7f, 10),
            [
                Strike("Side Strike", SwingStyle.SlashLeft, 10, 4, 28, 7, 2.7f, 160, 3),
                Strike("Return Strike", SwingStyle.SlashRight, 9, 4, 28, 7, 2.7f, 160, 3),
                Strike("Jab", SwingStyle.Thrust, 10, 3, 28, 7, 3, 40, 5),
                Strike("Full Sweep", SwingStyle.Spin, 13, 5, 40, 10, 2.9f, 360, 2)
            ],
            Launcher("Pole Lift", 13, 9, 2.7f),
            Finisher("Monkey Smash", SwingStyle.Overhead, 19, 18, 2.9f, 80),
            [
                Heavy("Heaven Strike", SwingStyle.Overhead, 21, 17, 2.8f, 80),
                Heavy("Earth Sweep", SwingStyle.Spin, 19, 15, 2.8f, 360) with { NextHeavy = null }
            ],
            Strike("Mountain Spin", SwingStyle.Spin, 10, 4, 56, 7, 2.9f, 360) with
            {
                Stamina = 20,
                Cooldown = SimTime.Ticks(7),
                Control = 0.7f,
                Motions = [],
                CounterStart = 4,
                CounterEnd = 24,
                CounterMove = "bo.riposte",
                Hits =
                [
                    .. Enumerable.Range(0, 3).Select(index => new HitDefinition { Start = 10 + (index * 10), End = 13 + (index * 10), Range = 2.9f, Damage = 6, GuardDamage = 12, Stun = 20, Knockback = 2 }),
                    new HitDefinition { Start = 40, End = 43, Range = 3, Damage = 9, GuardDamage = 18, Reaction = Reaction.Knockdown, Knockback = 6 }
                ]
            }) with
        { Chip = 0.12f, GuardCost = 0.9f, Speed = 1.03f };

    private WeaponDefinition BuildWarFans()
        => Assemble(
            WeaponKind.WarFans,
            "War Fans",
            "Melee flourishes that end in cutting winds. Special: Gale Dance, a retreating gust.",
            new WeaponProfile("fans", 6, 1.9f, 8),
            [
                Strike("Open Fan", SwingStyle.SlashLeft, 8, 3, 26, 6, 1.9f, 130),
                Strike("Closing Fan", SwingStyle.SlashRight, 8, 3, 26, 6, 1.9f, 130),
                Strike("Scattered Petals", SwingStyle.Spin, 12, 4, 38, 7, 2, 360) with { Projectiles = Fan(14, ProjectileKind.WindCutter, 3, 12) }
            ],
            Launcher("Updraft", 12, 8, 2),
            Finisher("Crosswind", SwingStyle.Cast, 16, 15, 2.4f, 140),
            [
                Shot("Wind Cutter", SwingStyle.SlashRight, 20, 40, [new ProjectileSpawn(20, ProjectileKind.WindCutter)]) with { ChargeTick = 16, MaxCharge = 36, Stamina = 15, Feint = 14, Track = 56, NextHeavy = "fans.heavy2" },
                Shot("Twin Cutters", SwingStyle.SlashLeft, 16, 42, [new ProjectileSpawn(16, ProjectileKind.WindCutter, 6), new ProjectileSpawn(16, ProjectileKind.WindCutter, -6)]) with { Stamina = 15 }
            ],
            Strike("Gale Dance", SwingStyle.Spin, 8, 4, 40, 8, 2.6f, 360) with
            {
                Cancel = 30,
                Stamina = 18,
                Cooldown = SimTime.Ticks(6),
                EvadeStart = 8,
                EvadeEnd = 22,
                Motions = [new MotionDefinition(12, 24, -10)],
                Projectiles = Fan(24, ProjectileKind.WindCutter, 3, 10),
                Hits = [new HitDefinition { Start = 8, End = 12, Range = 2.6f, Damage = 8, GuardDamage = 16, Knockback = 8, Stun = 28 }]
            }) with
        { Chip = 0.3f, GuardCost = 1.2f, Speed = 1.05f };

    private WeaponDefinition Assemble(
        WeaponKind kind,
        string name,
        string description,
        WeaponProfile profile,
        IReadOnlyList<MoveDefinition> lights,
        MoveDefinition launcher,
        MoveDefinition finisher,
        IReadOnlyList<MoveDefinition> heavies,
        MoveDefinition special,
        float ripostePower = 1)
    {
        string key = profile.Key;
        List<MoveDefinition> lightMoves = [];

        for (int index = 0; index < lights.Count; index++)
        {
            lightMoves.Add(book.Add($"{key}.light{index + 1}", lights[index] with
            {
                NextLight = index + 1 < lights.Count ? $"{key}.light{index + 2}" : null,
                NextHeavy = index == 0 ? $"{key}.launcher" : $"{key}.finisher"
            }));
        }

        book.Add($"{key}.launcher", launcher);
        book.Add($"{key}.finisher", finisher);
        List<MoveDefinition> heavyMoves = [];

        for (int index = 0; index < heavies.Count; index++)
        {
            heavyMoves.Add(book.Add($"{key}.heavy{index + 1}", heavies[index] with
            {
                NextHeavy = index + 1 < heavies.Count ? $"{key}.heavy{index + 2}" : null,
                NextLight = $"{key}.light1"
            }));
        }

        SwingStyle cut = profile.Blunt ? SwingStyle.PunchRight : SwingStyle.SlashRight;
        return new WeaponDefinition
        {
            Kind = kind,
            Name = name,
            Description = description,
            Light = lightMoves[0],
            Heavy = heavyMoves[0],
            Sprint = book.Add($"{key}.sprint", Strike("Running Strike", profile.Blunt ? SwingStyle.FlyingKick : SwingStyle.Thrust, profile.Windup + 2, 6, profile.Windup + 32, profile.Damage * 1.4f, profile.Range, 90, 11) with { NextLight = $"{key}.light2", NextHeavy = $"{key}.launcher" }),
            Dodge = book.Add($"{key}.dodge", Strike("Slipping Strike", cut, profile.Windup - 2, 4, profile.Windup + 22, profile.Damage, profile.Range, 130, 8) with { NextLight = $"{key}.light2", NextHeavy = $"{key}.launcher" }),
            Air = BuildAir(profile),
            Flying = book.Add($"{key}.flying", new MoveDefinition
            {
                Name = "Flying Strike",
                Style = profile.Blunt ? SwingStyle.FlyingKick : SwingStyle.Thrust,
                Duration = 40,
                Cancel = 32,
                Track = 6,
                Stamina = 16,
                Motions = [new MotionDefinition(5, 24, 19, 0, true)],
                Hits = [new HitDefinition { Start = 7, End = 24, Range = profile.Range, Arc = 110, Height = 2.6f, Damage = profile.Damage * 1.8f, GuardDamage = profile.Damage * 3, Reaction = Reaction.Knockdown, Knockback = 8 }]
            }),
            Plunge = book.Add($"{key}.plunge", new MoveDefinition
            {
                Name = "Plunging Strike",
                Style = SwingStyle.Plunge,
                Duration = 46,
                Cancel = 38,
                Stamina = 14,
                Motions = [new MotionDefinition(8, 13, 3, -20)],
                LandTick = 13,
                Hits = [new HitDefinition { Start = 14, End = 18, Range = profile.Range, Damage = profile.Damage * 2, GuardDamage = profile.Damage * 3, Reaction = Reaction.Knockdown, Knockback = 5 }]
            }),
            Riposte = book.Add($"{key}.riposte", Strike("Riposte", profile.Blunt ? SwingStyle.Kick : SwingStyle.Thrust, 8, 5, 40, 26 * ripostePower, profile.Range + 0.6f, 100, 12) with
            {
                Stamina = 0,
                EvadeStart = 0,
                EvadeEnd = 10,
                Hits = [new HitDefinition { Start = 8, End = 13, Range = profile.Range + 0.6f, Arc = 100, Damage = 26 * ripostePower, GuardDamage = 50, Reaction = Reaction.Knockdown, Knockback = 6, BreaksArmor = true }]
            }),
            Special = book.Add($"{key}.special", special)
        };
    }

    // Three strikes that keep both fighters in the air, each lifting a little less than the last.
    private MoveDefinition BuildAir(WeaponProfile profile)
    {
        SwingStyle[] styles = profile.Blunt ? [SwingStyle.PunchRight, SwingStyle.PunchLeft, SwingStyle.Kick] : [SwingStyle.SlashLeft, SwingStyle.SlashRight, SwingStyle.Spin];
        int start = Math.Min(profile.Windup, 10);
        MoveDefinition[] moves =
        [
            .. Enumerable.Range(1, 3).Select(index => book.Add($"{profile.Key}.air{index}", Strike("Aerial Strike", styles[index - 1], start, 5, start + 22, profile.Damage * 0.8f, profile.Range + 0.3f, 180) with
            {
                Stamina = 5,
                Cancel = start + 8,
                NextLight = index < 3 ? $"{profile.Key}.air{index + 1}" : null,
                Motions = [new MotionDefinition(1, start + 4, 4, 3.6f)],
                Hits = [new HitDefinition { Start = start, End = start + 5, Range = profile.Range + 0.3f, Arc = 180, Height = 2.8f, Damage = profile.Damage * 0.8f, GuardDamage = profile.Damage * 1.4f, Stun = 26, Lift = 6.5f, Knockback = 1.5f }]
            }))
        ];
        return moves[0];
    }

    private MoveDefinition Strike(string name, SwingStyle style, int start, int active, int duration, float damage, float range, float arc, float lunge = 4.5f)
        => new()
        {
            Name = name,
            Style = style,
            Duration = duration,
            Cancel = Math.Min(duration, start + active + 5),
            Track = start,
            Stamina = 8,
            Motions = [new MotionDefinition(Math.Max(0, start - 6), start + active, lunge)],
            Hits = [new HitDefinition { Start = start, End = start + active, Range = range, Arc = arc, Damage = damage, GuardDamage = damage * 1.6f, Stun = 24, Knockback = 3 }]
        };

    private MoveDefinition Heavy(string name, SwingStyle style, int start, float damage, float range, float arc)
        => Strike(name, style, start, 5, start + 32, damage, range, arc, 6) with
        {
            Stamina = 17,
            ChargeTick = start - 6,
            MaxCharge = 40,
            Feint = start - 6,
            Track = start + 40,
            Cancel = start + 18,
            Hits = [new HitDefinition { Start = start, End = start + 5, Range = range, Arc = arc, Damage = damage, GuardDamage = damage * 2, Stun = 36, Knockback = 6, BreaksArmor = damage > 19 }]
        };

    private MoveDefinition Launcher(string name, int start, float damage, float range)
        => Strike(name, SwingStyle.Uppercut, start, 4, start + 30, damage, range, 110) with
        {
            Stamina = 13,
            Cancel = start + 12,
            JumpCancel = start + 5,
            Hits = [new HitDefinition { Start = start, End = start + 4, Range = range, Arc = 110, Height = 2.6f, Damage = damage, GuardDamage = damage * 1.8f, Reaction = Reaction.Launch, Lift = 9.5f, Knockback = 1.5f }]
        };

    private MoveDefinition Finisher(string name, SwingStyle style, int start, float damage, float range, float arc)
        => Strike(name, style, start, 5, start + 34, damage, range, arc, 7) with
        {
            Stamina = 16,
            Cancel = start + 22,
            Hits = [new HitDefinition { Start = start, End = start + 5, Range = range, Arc = arc, Damage = damage, GuardDamage = damage * 2, Reaction = Reaction.Knockdown, Knockback = 7 }]
        };

    private MoveDefinition Shot(string name, SwingStyle style, int release, int duration, IReadOnlyList<ProjectileSpawn> projectiles)
        => new()
        {
            Name = name,
            Style = style,
            Duration = duration,
            Cancel = Math.Min(duration, release + 8),
            Track = release,
            Stamina = 9,
            Control = 0.5f,
            Projectiles = projectiles
        };

    private IReadOnlyList<ProjectileSpawn> Fan(int tick, ProjectileKind kind, int count, float spacing)
        => [.. Enumerable.Range(0, count).Select(index => new ProjectileSpawn(tick, kind, (index - ((count - 1) / 2f)) * spacing))];
}
