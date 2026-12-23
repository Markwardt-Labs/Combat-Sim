namespace Markwardt.CombatSim;

/// <summary>Bots keep a fight going.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class BotTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Over a few minutes bots use the whole game, and nobody leaves the map or gets stuck in an action.</summary>
    [Test]
    public void BotsFight()
    {
        World world = new(TestGame.Content, 4);
        BotDirector bots = new(world, 10);
        Dictionary<GameEventKind, int> counts = [];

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
                Heading.Flat(state.Position).Length().ShouldBeLessThan(Arena.Radius + 1);
                state.Position.Y.ShouldBeGreaterThan(world.Arena.TerrainHeight(state.Position.X, state.Position.Z) - 0.1f);
                (world.Tick - state.ActionTick < 400 || state.Action is FighterAction.None or FighterAction.Block).ShouldBeTrue($"{fighter.Name} is stuck in {state.Action}");
            }
        }

        GD.Print(string.Join(", ", counts.Select(pair => $"{pair.Key} {pair.Value}")));

        foreach (GameEventKind kind in (GameEventKind[])[GameEventKind.Hit, GameEventKind.Block, GameEventKind.Parry, GameEventKind.PerfectDodge, GameEventKind.Grab, GameEventKind.Throw, GameEventKind.Impact, GameEventKind.ZoneStrike, GameEventKind.Death, GameEventKind.Pickup])
        {
            counts.GetValueOrDefault(kind).ShouldBeGreaterThan(0, kind.ToString());
        }
    }
}
