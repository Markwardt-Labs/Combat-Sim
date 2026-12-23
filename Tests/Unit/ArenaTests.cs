namespace Markwardt.CombatSim;

/// <summary>The map.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class ArenaTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A seed always gives the same map, and another seed another.</summary>
    [Test]
    public void SeedsDecideTheMap()
    {
        new Arena(7).Props.ShouldBe(new Arena(7).Props);
        new Arena(7).Props.ShouldNotBe(new Arena(8).Props);
    }

    /// <summary>Nobody enters inside a wall, and every orb can be reached.</summary>
    [Test]
    public void PlacesAreClear()
    {
        foreach (uint seed in (uint[])[1, 2, 3, 99])
        {
            Arena arena = new(seed);
            arena.Spawns.Count.ShouldBe(16);

            foreach (Vector3 spawn in arena.Spawns.Concat(arena.Pickups.Select(pickup => pickup.Position)))
            {
                Vector3 place = spawn;
                Vector3 velocity = Vector3.Zero;
                arena.Collide(ref place, ref velocity, out _);
                place.DistanceTo(spawn).ShouldBeLessThan(0.01f);
                arena.Floor(spawn).ShouldBe(spawn.Y, 0.02);
            }
        }
    }

    /// <summary>Rays stop at walls and at the ground.</summary>
    [Test]
    public void RaysMeetSolidThings()
    {
        Arena arena = new(1);
        arena.Cast(new Vector3(0, 10, 0), Vector3.Down, 50).ShouldBe(10, 0.05);
        Prop tower = arena.Props.First(prop => prop.Kind == PropKind.CastleTower);
        Vector3 from = tower.Position + new Vector3(20, 6, 0);
        arena.Cast(from, Vector3.Left, 40).ShouldBe(20 - tower.HalfWidth, 0.05);
    }
}
