namespace Markwardt.CombatSim;

/// <summary>Builds the projectiles.</summary>
internal sealed class ProjectileCatalog
{
    /// <summary>Builds every projectile in the order of their kinds.</summary>
    /// <returns>The projectiles.</returns>
    public IReadOnlyList<ProjectileDefinition> Build()
        =>
        [
            Simple(ProjectileKind.Arrow, 42, 0.12f, 9, 18, new Color(0.85f, 0.75f, 0.55f)) with { Gravity = 7 },
            Simple(ProjectileKind.PowerArrow, 58, 0.16f, 22, 34, new Color(1, 0.9f, 0.5f)) with { Gravity = 4, Pierces = true },
            Simple(ProjectileKind.ArcaneBolt, 26, 0.25f, 9, 16, new Color(0.6f, 0.45f, 1)),
            Simple(ProjectileKind.ArcaneOrb, 14, 0.55f, 20, 34, new Color(0.75f, 0.4f, 1)) with { Blast = 2.2f, Lifetime = SimTime.Ticks(3) },
            Simple(ProjectileKind.WindCutter, 24, 0.4f, 8, 16, new Color(0.7f, 1, 0.9f)) with { Lifetime = SimTime.Ticks(1) },
            new ProjectileDefinition
            {
                Kind = ProjectileKind.Fireball,
                Speed = 22,
                Radius = 0.4f,
                Lifetime = SimTime.Ticks(3),
                Blast = 3,
                Color = new Color(1, 0.45f, 0.1f),
                Hit = new HitDefinition { Damage = 20, GuardDamage = 34, Stun = 30, Knockback = 6, Status = StatusKind.Burn, StatusTicks = SimTime.Ticks(4) }
            },
            Simple(ProjectileKind.WindBlade, 20, 0.9f, 18, 30, new Color(0.75f, 0.95f, 1)) with { Pierces = true, Lifetime = SimTime.Ticks(1.4f) },
            new ProjectileDefinition
            {
                Kind = ProjectileKind.ChiWave,
                Speed = 18,
                Radius = 0.7f,
                Lifetime = SimTime.Ticks(0.8f),
                Color = new Color(1, 0.85f, 0.35f),
                Hit = new HitDefinition { Damage = 16, GuardDamage = 70, Reaction = Reaction.Knockdown, Knockback = 9 }
            },
            Simple(ProjectileKind.Talisman, 13, 0.3f, 8, 14, new Color(1, 0.95f, 0.6f)) with { Homing = 3.4f, Lifetime = SimTime.Ticks(3) },
            new ProjectileDefinition
            {
                Kind = ProjectileKind.SpiritDragon,
                Speed = 20,
                Radius = 1.2f,
                Lifetime = SimTime.Ticks(1.6f),
                Pierces = true,
                Color = new Color(1, 0.6f, 0.15f),
                Hit = new HitDefinition { Damage = 26, GuardDamage = 50, Reaction = Reaction.Launch, Lift = 8, Knockback = 6, BreaksArmor = true }
            },
            new ProjectileDefinition
            {
                Kind = ProjectileKind.ThrowingBlade,
                Speed = 40,
                Radius = 0.18f,
                Lifetime = SimTime.Ticks(0.8f),
                Color = new Color(0.85f, 0.9f, 1),
                Hit = new HitDefinition { Damage = 3, GuardDamage = 4, Stun = 12, Knockback = 0.5f }
            }
        ];

    private ProjectileDefinition Simple(ProjectileKind kind, float speed, float radius, float damage, float guard, Color color)
        => new()
        {
            Kind = kind,
            Speed = speed,
            Radius = radius,
            Lifetime = SimTime.Ticks(2),
            Color = color,
            Hit = new HitDefinition { Damage = damage, GuardDamage = guard, Stun = 22, Knockback = 3 }
        };
}
