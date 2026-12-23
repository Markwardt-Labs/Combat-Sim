namespace Markwardt.CombatSim;

/// <summary>Builds the classes and their skills.</summary>
/// <param name="book">Where the moves are collected.</param>
internal sealed class ClassCatalog(MoveBook book)
{
    /// <summary>Builds every class in the order of their kinds.</summary>
    /// <returns>The classes.</returns>
    public IReadOnlyList<ClassDefinition> Build()
        => [BuildKnight(), BuildBarbarian(), BuildMage(), BuildSamurai(), BuildMartialArtist(), BuildSorcerer()];

    private ClassDefinition BuildKnight()
        => new()
        {
            Kind = ClassKind.Knight,
            Name = "Knight",
            Description = "A stalwart of the western kingdoms. Blocking costs a third less, and holy magic mends wounds.",
            Health = 125,
            Stamina = 110,
            Mana = 80,
            Speed = 6.9f,
            GuardCost = 0.67f,
            Weapons = [WeaponKind.SwordAndShield, WeaponKind.Longsword],
            Color = new Color(0.62f, 0.66f, 0.74f),
            Accent = new Color(0.2f, 0.35f, 0.8f),
            Skills =
            [
                book.Add("knight.charge", new MoveDefinition
                {
                    Name = "Shield Charge",
                    Style = SwingStyle.Bash,
                    Duration = 52,
                    Cancel = 42,
                    Track = 10,
                    Stamina = 15,
                    Cooldown = SimTime.Ticks(9),
                    ArmorStart = 4,
                    ArmorEnd = 34,
                    Motions = [new MotionDefinition(8, 32, 13)],
                    Hits = [new HitDefinition { Start = 10, End = 32, Range = 1.7f, Arc = 140, Damage = 18, GuardDamage = 45, Reaction = Reaction.Knockdown, Knockback = 9 }]
                }),
                book.Add("knight.heal", new MoveDefinition
                {
                    Name = "Holy Light",
                    Style = SwingStyle.Raise,
                    Duration = 50,
                    Cancel = 40,
                    Mana = 45,
                    Cooldown = SimTime.Ticks(18),
                    Boons = [new BoonDefinition { Tick = 30, Heal = 22, Status = StatusKind.Regeneration, Ticks = SimTime.Ticks(5) }]
                }),
                book.Add("knight.judgement", new MoveDefinition
                {
                    Name = "Judgement",
                    Style = SwingStyle.Raise,
                    Duration = 46,
                    Cancel = 36,
                    Mana = 35,
                    Cooldown = SimTime.Ticks(12),
                    Track = 20,
                    Zones = [new ZoneSpawn(20, ZoneKind.Judgement, 14, true)]
                })
            ],
            Ultimate = book.Add("knight.ultimate", new MoveDefinition
            {
                Name = "Divine Aegis",
                Style = SwingStyle.Raise,
                Duration = 60,
                Cancel = 48,
                ArmorStart = 0,
                ArmorEnd = 40,
                Hits = [new HitDefinition { Start = 26, End = 30, Range = 5, Damage = 25, GuardDamage = 60, Reaction = Reaction.Launch, Lift = 7, Knockback = 8, BreaksArmor = true }],
                Boons = [new BoonDefinition { Tick = 26, Heal = 20, Status = StatusKind.Aegis, Ticks = SimTime.Ticks(7) }]
            })
        };

    private ClassDefinition BuildBarbarian()
        => new()
        {
            Kind = ClassKind.Barbarian,
            Name = "Barbarian",
            Description = "A raider of the frozen north. Leaps, rages and throws people half again as hard.",
            Health = 135,
            Stamina = 120,
            Mana = 50,
            Speed = 7.1f,
            ThrowPower = 1.5f,
            Weapons = [WeaponKind.Greataxe, WeaponKind.Longsword],
            Color = new Color(0.55f, 0.36f, 0.22f),
            Accent = new Color(0.75f, 0.15f, 0.1f),
            Skills =
            [
                book.Add("barbarian.leap", new MoveDefinition
                {
                    Name = "Leap Slam",
                    Style = SwingStyle.Plunge,
                    Duration = 58,
                    Cancel = 48,
                    Track = 8,
                    Stamina = 18,
                    Cooldown = SimTime.Ticks(9),
                    ArmorStart = 8,
                    ArmorEnd = 32,
                    Motions = [new MotionDefinition(8, 27, 11, 10)],
                    LandTick = 27,
                    Hits = [new HitDefinition { Start = 28, End = 32, Range = 3.4f, Damage = 24, GuardDamage = 40, Reaction = Reaction.Knockdown, Knockback = 6, BreaksArmor = true }]
                }),
                book.Add("barbarian.rage", new MoveDefinition
                {
                    Name = "War Cry",
                    Style = SwingStyle.Raise,
                    Duration = 40,
                    Cancel = 30,
                    Mana = 20,
                    Cooldown = SimTime.Ticks(18),
                    ArmorStart = 0,
                    ArmorEnd = 40,
                    Hits = [new HitDefinition { Start = 18, End = 20, Range = 6, Damage = 2, Stun = 20, Knockback = 4, Unblockable = true, Status = StatusKind.Chill, StatusTicks = SimTime.Ticks(3) }],
                    Boons = [new BoonDefinition { Tick = 18, Stamina = 40, Status = StatusKind.Rage, Ticks = SimTime.Ticks(8) }]
                }),
                book.Add("barbarian.whirlwind", new MoveDefinition
                {
                    Name = "Whirlwind",
                    Style = SwingStyle.Spin,
                    Duration = 96,
                    Cancel = 84,
                    Track = 90,
                    Stamina = 25,
                    Cooldown = SimTime.Ticks(12),
                    Control = 1,
                    ArmorStart = 8,
                    ArmorEnd = 80,
                    Hits =
                    [
                        .. Enumerable.Range(0, 5).Select(index => new HitDefinition { Start = 12 + (index * 14), End = 16 + (index * 14), Range = 2.9f, Damage = 7, GuardDamage = 14, Stun = 18, Knockback = 1 }),
                        new HitDefinition { Start = 80, End = 84, Range = 3, Damage = 12, GuardDamage = 24, Reaction = Reaction.Knockdown, Knockback = 8 }
                    ]
                })
            ],
            Ultimate = book.Add("barbarian.ultimate", new MoveDefinition
            {
                Name = "Earthshatter",
                Style = SwingStyle.Overhead,
                Duration = 76,
                Cancel = 62,
                Track = 24,
                ArmorStart = 0,
                ArmorEnd = 50,
                Hits = [new HitDefinition { Start = 28, End = 32, Range = 3, Damage = 25, GuardDamage = 60, Reaction = Reaction.Launch, Lift = 9, Knockback = 3, BreaksArmor = true }],
                Zones = [.. Enumerable.Range(1, 5).Select(index => new ZoneSpawn(28 + (index * 5), ZoneKind.Upheaval, index * 3))]
            })
        };

    private ClassDefinition BuildMage()
        => new()
        {
            Kind = ClassKind.Mage,
            Name = "Mage",
            Description = "A scholar of the western towers. Fire, frost and sudden absence, with little to hide behind.",
            Health = 90,
            Stamina = 90,
            Mana = 150,
            Speed = 7f,
            Weapons = [WeaponKind.ArcaneStaff, WeaponKind.Longsword],
            Color = new Color(0.25f, 0.2f, 0.55f),
            Accent = new Color(0.9f, 0.75f, 0.25f),
            Skills =
            [
                book.Add("mage.fireball", new MoveDefinition
                {
                    Name = "Fireball",
                    Style = SwingStyle.Cast,
                    Duration = 44,
                    Cancel = 32,
                    Track = 20,
                    Mana = 28,
                    Cooldown = SimTime.Ticks(4),
                    Control = 0.4f,
                    Projectiles = [new ProjectileSpawn(20, ProjectileKind.Fireball)]
                }),
                book.Add("mage.nova", new MoveDefinition
                {
                    Name = "Frost Nova",
                    Style = SwingStyle.Raise,
                    Duration = 44,
                    Cancel = 32,
                    Mana = 32,
                    Cooldown = SimTime.Ticks(10),
                    Hits = [new HitDefinition { Start = 16, End = 20, Range = 5, Damage = 14, GuardDamage = 25, Stun = 48, Knockback = 1, Status = StatusKind.Chill, StatusTicks = SimTime.Ticks(4) }]
                }),
                book.Add("mage.blink", new MoveDefinition
                {
                    Name = "Blink",
                    Style = SwingStyle.Stance,
                    Duration = 16,
                    Cancel = 8,
                    Mana = 18,
                    Cooldown = SimTime.Ticks(6),
                    EvadeStart = 0,
                    EvadeEnd = 10,
                    Teleport = new TeleportDefinition(3, 8)
                })
            ],
            Ultimate = book.Add("mage.ultimate", new MoveDefinition
            {
                Name = "Meteor",
                Style = SwingStyle.Raise,
                Duration = 70,
                Cancel = 56,
                Track = 40,
                ArmorStart = 0,
                ArmorEnd = 45,
                Zones = [new ZoneSpawn(40, ZoneKind.Meteor, 28, true)]
            })
        };

    private ClassDefinition BuildSamurai()
    {
        book.Add("samurai.reflection", new MoveDefinition
        {
            Name = "Reflection",
            Style = SwingStyle.SlashRight,
            Duration = 40,
            Cancel = 28,
            Track = 6,
            EvadeStart = 0,
            EvadeEnd = 20,
            Motions = [new MotionDefinition(2, 8, 10)],
            Hits = [new HitDefinition { Start = 6, End = 12, Range = 3.4f, Arc = 200, Damage = 30, GuardDamage = 60, Reaction = Reaction.Knockdown, Knockback = 6, BreaksArmor = true }]
        });
        return new ClassDefinition
        {
            Kind = ClassKind.Samurai,
            Name = "Samurai",
            Description = "A duelist of the eastern isles. Waits for the enemy to err, then ends it in one stroke.",
            Health = 105,
            Stamina = 105,
            Mana = 90,
            Speed = 7.2f,
            Weapons = [WeaponKind.Katana, WeaponKind.Naginata],
            Color = new Color(0.6f, 0.12f, 0.14f),
            Accent = new Color(0.12f, 0.12f, 0.14f),
            Skills =
            [
                book.Add("samurai.iaijutsu", new MoveDefinition
                {
                    Name = "Iaijutsu",
                    Style = SwingStyle.SlashLeft,
                    Duration = 50,
                    Cancel = 40,
                    Track = 16,
                    Stamina = 14,
                    Mana = 15,
                    Cooldown = SimTime.Ticks(8),
                    EvadeStart = 16,
                    EvadeEnd = 26,
                    Motions = [new MotionDefinition(16, 26, 30)],
                    Hits = [new HitDefinition { Start = 16, End = 27, Range = 2.4f, Arc = 220, Damage = 24, GuardDamage = 35, Stun = 40, Knockback = 1 }]
                }),
                book.Add("samurai.mirror", new MoveDefinition
                {
                    Name = "Still Water",
                    Style = SwingStyle.Stance,
                    Duration = 48,
                    Cancel = 42,
                    Track = 40,
                    Mana = 15,
                    Cooldown = SimTime.Ticks(10),
                    CounterStart = 3,
                    CounterEnd = 38,
                    CounterMove = "samurai.reflection"
                }),
                book.Add("samurai.windblade", new MoveDefinition
                {
                    Name = "Wind Blade",
                    Style = SwingStyle.SlashRight,
                    Duration = 40,
                    Cancel = 30,
                    Track = 16,
                    Mana = 25,
                    Cooldown = SimTime.Ticks(6),
                    Projectiles = [new ProjectileSpawn(16, ProjectileKind.WindBlade)]
                })
            ],
            Ultimate = book.Add("samurai.ultimate", new MoveDefinition
            {
                Name = "Thousand Cuts",
                Style = SwingStyle.Spin,
                Duration = 92,
                Cancel = 80,
                Track = 14,
                EvadeStart = 10,
                EvadeEnd = 66,
                Motions = [new MotionDefinition(10, 18, 16)],
                Hits =
                [
                    .. Enumerable.Range(0, 7).Select(index => new HitDefinition { Start = 14 + (index * 7), End = 16 + (index * 7), Range = 4, Height = 3, Damage = 5, GuardDamage = 9, Stun = 24, Knockback = 0, BreaksArmor = true }),
                    new HitDefinition { Start = 68, End = 71, Range = 4.5f, Height = 3, Damage = 18, GuardDamage = 30, Reaction = Reaction.Launch, Lift = 8, Knockback = 6, BreaksArmor = true }
                ]
            })
        };
    }

    private ClassDefinition BuildMartialArtist()
        => new()
        {
            Kind = ClassKind.MartialArtist,
            Name = "Martial Artist",
            Description = "A disciple of the mountain temples. The quickest feet, long juggles and hard throws.",
            Health = 105,
            Stamina = 130,
            Mana = 80,
            Speed = 7.6f,
            ThrowPower = 1.35f,
            Weapons = [WeaponKind.Fists, WeaponKind.BoStaff],
            Color = new Color(0.9f, 0.55f, 0.15f),
            Accent = new Color(0.55f, 0.1f, 0.1f),
            Skills =
            [
                book.Add("monk.kick", new MoveDefinition
                {
                    Name = "Flying Kick",
                    Style = SwingStyle.FlyingKick,
                    Duration = 44,
                    Cancel = 32,
                    Track = 6,
                    Stamina = 15,
                    Cooldown = SimTime.Ticks(6),
                    Motions = [new MotionDefinition(6, 26, 15, 4)],
                    Hits = [new HitDefinition { Start = 8, End = 26, Range = 1.8f, Arc = 100, Damage = 17, GuardDamage = 28, Reaction = Reaction.Launch, Lift = 7, Knockback = 5 }]
                }),
                book.Add("monk.palm", new MoveDefinition
                {
                    Name = "Chi Wave",
                    Style = SwingStyle.Cast,
                    Duration = 42,
                    Cancel = 30,
                    Track = 16,
                    Mana = 24,
                    Cooldown = SimTime.Ticks(7),
                    Projectiles = [new ProjectileSpawn(16, ProjectileKind.ChiWave)]
                }),
                book.Add("monk.peace", new MoveDefinition
                {
                    Name = "Inner Peace",
                    Style = SwingStyle.Stance,
                    Duration = 36,
                    Cancel = 26,
                    Mana = 30,
                    Cooldown = SimTime.Ticks(18),
                    Boons = [new BoonDefinition { Tick = 20, Heal = 8, Stamina = 130, Status = StatusKind.Haste, Ticks = SimTime.Ticks(8) }]
                })
            ],
            Ultimate = book.Add("monk.ultimate", new MoveDefinition
            {
                Name = "Dragon Fist",
                Style = SwingStyle.Uppercut,
                Duration = 80,
                Cancel = 66,
                Track = 20,
                ArmorStart = 0,
                ArmorEnd = 46,
                Motions = [new MotionDefinition(16, 28, 14)],
                Hits =
                [
                    new HitDefinition { Start = 18, End = 28, Range = 2.2f, Arc = 120, Damage = 14, GuardDamage = 30, Stun = 40, Knockback = 2, BreaksArmor = true },
                    new HitDefinition { Start = 36, End = 42, Range = 2.6f, Arc = 140, Height = 3, Damage = 24, GuardDamage = 50, Reaction = Reaction.Launch, Lift = 11, Knockback = 4, BreaksArmor = true }
                ],
                Projectiles = [new ProjectileSpawn(42, ProjectileKind.SpiritDragon)]
            })
        };

    private ClassDefinition BuildSorcerer()
        => new()
        {
            Kind = ClassKind.Sorcerer,
            Name = "Sorcerer",
            Description = "An eastern master of seals and spirits. Seeking talismans, lightning and a dragon made of storm.",
            Health = 90,
            Stamina = 95,
            Mana = 150,
            Speed = 7.1f,
            Weapons = [WeaponKind.WarFans, WeaponKind.ArcaneStaff],
            Color = new Color(0.12f, 0.42f, 0.38f),
            Accent = new Color(0.92f, 0.9f, 0.8f),
            Skills =
            [
                book.Add("sorcerer.talismans", new MoveDefinition
                {
                    Name = "Spirit Talismans",
                    Style = SwingStyle.Cast,
                    Duration = 46,
                    Cancel = 34,
                    Track = 24,
                    Mana = 26,
                    Cooldown = SimTime.Ticks(5),
                    Control = 0.5f,
                    Projectiles =
                    [
                        new ProjectileSpawn(14, ProjectileKind.Talisman, 30),
                        new ProjectileSpawn(19, ProjectileKind.Talisman),
                        new ProjectileSpawn(24, ProjectileKind.Talisman, -30)
                    ]
                }),
                book.Add("sorcerer.seal", new MoveDefinition
                {
                    Name = "Thunder Seal",
                    Style = SwingStyle.Raise,
                    Duration = 42,
                    Cancel = 30,
                    Track = 18,
                    Mana = 32,
                    Cooldown = SimTime.Ticks(9),
                    Zones = [new ZoneSpawn(18, ZoneKind.ThunderSeal, 18, true)]
                }),
                book.Add("sorcerer.step", new MoveDefinition
                {
                    Name = "Shadow Step",
                    Style = SwingStyle.Stance,
                    Duration = 20,
                    Cancel = 10,
                    Mana = 22,
                    Cooldown = SimTime.Ticks(8),
                    EvadeStart = 0,
                    EvadeEnd = 12,
                    Teleport = new TeleportDefinition(6, 7, true)
                })
            ],
            Ultimate = book.Add("sorcerer.ultimate", new MoveDefinition
            {
                Name = "Dragon Storm",
                Style = SwingStyle.Raise,
                Duration = 70,
                Cancel = 56,
                Track = 34,
                ArmorStart = 0,
                ArmorEnd = 40,
                Zones = [new ZoneSpawn(34, ZoneKind.DragonStorm, 4)]
            })
        };
}
