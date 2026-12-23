namespace Markwardt.CombatSim;

/// <summary>The game content makes sense.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class ContentTests(Node testScene) : TestClass(testScene)
{
    private readonly GameContent content = new();

    /// <summary>Lists indexed by kind are in the order of their kinds.</summary>
    [Test]
    public void KindsMatchTheirPlaces()
    {
        content.Weapons.Select(weapon => weapon.Kind).ShouldBe(Enum.GetValues<WeaponKind>());
        content.Classes.Select(kind => kind.Kind).ShouldBe(Enum.GetValues<ClassKind>());
        content.Projectiles.Select(projectile => projectile.Kind).ShouldBe(Enum.GetValues<ProjectileKind>());
        content.Zones.Select(zone => zone.Kind).ShouldBe(Enum.GetValues<ZoneKind>());
        content.Classes.ShouldAllBe(kind => kind.Skills.Count == 3 && kind.Weapons.Count == 2);
        content.Moves.Select(move => move.Id).ShouldBe(Enumerable.Range(0, content.Moves.Count));
    }

    /// <summary>Every move ends after everything it does, and every follow up exists.</summary>
    [Test]
    public void MovesAreWhole()
    {
        foreach (MoveDefinition move in content.Moves)
        {
            move.Cancel.ShouldBeLessThanOrEqualTo(move.Duration, move.Key);
            move.Hits.ShouldAllBe(hit => hit.Start <= hit.End && hit.End < move.Duration, move.Key);
            move.Projectiles.ShouldAllBe(projectile => projectile.Tick < move.Cancel, move.Key);
            move.Zones.ShouldAllBe(zone => zone.Tick < move.Cancel, move.Key);
            move.Boons.ShouldAllBe(boon => boon.Tick < move.Cancel, move.Key);

            foreach (string next in new[] { move.NextLight, move.NextHeavy, move.CounterMove }.OfType<string>())
            {
                content.Move(next).ShouldNotBeNull();
            }
        }
    }

    /// <summary>Nothing happens on a tick that a charge or a fall holds, where it would happen again and again.</summary>
    [Test]
    public void HeldTicksAreEmpty()
    {
        foreach (MoveDefinition move in content.Moves)
        {
            foreach (int held in new[] { move.ChargeTick, move.LandTick }.Where(tick => tick > 0))
            {
                move.Projectiles.ShouldAllBe(projectile => projectile.Tick > held, move.Key);
                move.Zones.ShouldAllBe(zone => zone.Tick > held, move.Key);
                move.Boons.ShouldAllBe(boon => boon.Tick != held, move.Key);
                move.Hits.ShouldAllBe(hit => hit.Start > held, move.Key);
            }
        }
    }
}
