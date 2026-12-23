namespace Markwardt.CombatSim;

/// <summary>Builds the zones.</summary>
internal sealed class ZoneCatalog
{
    /// <summary>Builds every zone in the order of their kinds.</summary>
    /// <returns>The zones.</returns>
    public IReadOnlyList<ZoneDefinition> Build()
        =>
        [
            new ZoneDefinition
            {
                Kind = ZoneKind.Judgement,
                Delay = 42,
                Radius = 3,
                Color = new Color(1, 0.92f, 0.55f),
                Hit = new HitDefinition { Damage = 24, GuardDamage = 45, Reaction = Reaction.Launch, Lift = 8, Knockback = 3, BreaksArmor = true }
            },
            new ZoneDefinition
            {
                Kind = ZoneKind.Meteor,
                Delay = 80,
                Radius = 6,
                Color = new Color(1, 0.35f, 0.1f),
                Hit = new HitDefinition { Damage = 55, GuardDamage = 90, Reaction = Reaction.Launch, Lift = 9, Knockback = 9, Height = 4, BreaksArmor = true, Status = StatusKind.Burn, StatusTicks = SimTime.Ticks(5) }
            },
            new ZoneDefinition
            {
                Kind = ZoneKind.ThunderSeal,
                Delay = 40,
                Duration = 60,
                Interval = 30,
                Radius = 3,
                Color = new Color(0.55f, 0.8f, 1),
                Hit = new HitDefinition { Damage = 9, GuardDamage = 16, Stun = 34, Knockback = 0.5f, Height = 5 }
            },
            new ZoneDefinition
            {
                Kind = ZoneKind.DragonStorm,
                Delay = 12,
                Duration = 240,
                Interval = 16,
                Radius = 3.4f,
                Speed = 5,
                Color = new Color(0.35f, 0.95f, 0.85f),
                Hit = new HitDefinition { Damage = 6, GuardDamage = 10, Stun = 20, Knockback = 1.5f, Height = 5, BreaksArmor = true }
            },
            new ZoneDefinition
            {
                Kind = ZoneKind.Upheaval,
                Delay = 6,
                Radius = 2.4f,
                Color = new Color(0.8f, 0.5f, 0.25f),
                Hit = new HitDefinition { Damage = 22, GuardDamage = 40, Reaction = Reaction.Launch, Lift = 9, Knockback = 2, BreaksArmor = true }
            }
        ];
}
