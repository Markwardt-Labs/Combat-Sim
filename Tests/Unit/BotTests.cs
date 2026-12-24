namespace Markwardt.CombatSim;

/// <summary>Bots keep a fight going.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class BotTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Over a few minutes bots use the whole game, find their way around the scenery, and nobody leaves the map or gets stuck in an action.</summary>
    [Test]
    public void BotsFight()
    {
        World world = new(TestGame.Content, 4);
        BotDirector bots = new(world, 10);
        Dictionary<GameEventKind, int> counts = [];
        int wanting = 0;
        int blocked = 0;

        for (int tick = 0; tick < 60 * 150; tick++)
        {
            bots.Step();
            world.Step();

            foreach (GameEvent happening in world.TakeEvents())
            {
                counts[happening.Kind] = counts.GetValueOrDefault(happening.Kind) + 1;
            }

            foreach (Fighter fighter in world.Fighters)
            {
                FighterState state = fighter.State;

                // Whoever is free to walk and wants to, but stands, has run into something.
                if (state.IsAlive && state.Action == FighterAction.None && state.Grounded && fighter.Input.Wish.Length() > 0.5f)
                {
                    wanting++;
                    blocked += Heading.Flat(state.Velocity).Length() < 1 ? 1 : 0;
                }
                Heading.Flat(state.Position).Length().ShouldBeLessThan(Arena.Radius + 1);
                state.Position.Y.ShouldBeGreaterThan(world.Arena.TerrainHeight(state.Position.X, state.Position.Z) - 0.1f);
                (world.Tick - state.ActionTick < 400 || state.Action is FighterAction.None or FighterAction.Block).ShouldBeTrue($"{fighter.Name} is stuck in {state.Action}");
            }
        }

        GD.Print(string.Join(", ", counts.Select(pair => $"{pair.Key} {pair.Value}")));
        GD.Print($"Stuck {bots.Detours} times, held up for {blocked} of {wanting} ticks");
        bots.Detours.ShouldBeLessThan(6);
        (blocked / (float)wanting).ShouldBeLessThan(0.012f);

        foreach (GameEventKind kind in (GameEventKind[])[GameEventKind.Hit, GameEventKind.Block, GameEventKind.Parry, GameEventKind.PerfectDodge, GameEventKind.Grab, GameEventKind.Throw, GameEventKind.Impact, GameEventKind.ZoneStrike, GameEventKind.Death, GameEventKind.Pickup])
        {
            counts.GetValueOrDefault(kind).ShouldBeGreaterThan(0, kind.ToString());
        }
    }

    /// <summary>The way between the two sides of a wall leads around it, and every step of it can be walked.</summary>
    [Test]
    public void WaysLeadAroundWalls()
    {
        Arena arena = new(1);
        NavGrid nav = new(arena);
        Prop wall = arena.Props.First(prop => prop.Kind == PropKind.CastleWall && prop.HalfWidth > 5);
        Vector3 across = wall.ToWorld(new Vector3(0, 0, 1));
        int near = nav.Cell(wall.Position + (across * 3));
        int far = nav.Cell(wall.Position - (across * 3));
        near.ShouldBeGreaterThanOrEqualTo(0);
        far.ShouldBeGreaterThanOrEqualTo(0);
        nav.IsDirect(near, far).ShouldBeFalse();
        List<int> route = [];
        nav.Plan(near, far, route).ShouldBeTrue();
        route[^1].ShouldBe(far);
        (route.Count * 0.75f).ShouldBeGreaterThan(wall.HalfWidth);
        int cell = near;

        foreach (int next in route)
        {
            nav.IsDirect(cell, next).ShouldBeTrue();
            Heading.Flat(nav.Place(next) - nav.Place(cell)).Length().ShouldBeLessThan(1.1f);
            arena.IsClear(nav.Place(cell) + Vector3.Up, nav.Place(next) + Vector3.Up).ShouldBeTrue();
            cell = next;
        }
    }
}
