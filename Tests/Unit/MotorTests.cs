namespace Markwardt.CombatSim;

/// <summary>How a single fighter moves and acts.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class MotorTests(Node testScene) : TestClass(testScene)
{
    /// <summary>Walking, sprinting and jumping do what they say.</summary>
    [Test]
    public void MovesAndJumps()
    {
        Duel duel = new(distance: 9);
        duel.Run(60, wish: Vector3.Back);
        float walked = duel.Attacker.State.Position.Z - 4;
        walked.ShouldBeInRange(6, 7.5f);
        duel.Run(60, InputButtons.Sprint, wish: Vector3.Forward);
        (4 + walked - duel.Attacker.State.Position.Z).ShouldBeGreaterThan(6);
        duel.Attacker.State.Stamina.ShouldBeLessThan(110);
        duel.Run(1, InputButtons.Jump);
        duel.Run(15);
        duel.Attacker.State.Position.Y.ShouldBeGreaterThan(1);
        duel.Run(40);
        duel.Attacker.State.Grounded.ShouldBeTrue();
    }

    /// <summary>A press made too early is remembered until it can happen.</summary>
    [Test]
    public void EarlyPressesAreBuffered()
    {
        Duel duel = new(distance: 9);
        duel.Run(1, InputButtons.Light);
        duel.Run(12);
        duel.Run(1, InputButtons.Light);
        duel.Move().ShouldBe("longsword.light1");
        duel.Run(12);
        duel.Move().ShouldBe("longsword.light2");
    }

    /// <summary>The same button does something else out of a sprint, a dodge and the air.</summary>
    [Test]
    public void SituationsChooseTheAttack()
    {
        Duel sprint = new(distance: 9);
        sprint.Run(20, InputButtons.Sprint, wish: Vector3.Back);
        sprint.Run(1, InputButtons.Sprint | InputButtons.Light, wish: Vector3.Back);
        sprint.Move().ShouldBe("longsword.sprint");

        Duel dodge = new(distance: 9);
        dodge.Run(1, InputButtons.Dodge, wish: Vector3.Back);
        dodge.Run(8);
        dodge.Run(1, InputButtons.Light);
        dodge.Run(10);
        dodge.Move().ShouldBe("longsword.dodge");

        Duel air = new(distance: 9);
        air.Run(1, InputButtons.Jump);
        air.Run(10);
        air.Run(1, InputButtons.Heavy);
        air.Move().ShouldBe("longsword.plunge");
        air.Run(80);
        air.Attacker.State.Action.ShouldBe(FighterAction.None);
    }

    /// <summary>Blocking early in a heavy feints it.</summary>
    [Test]
    public void HeaviesCanBeFeinted()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Heavy);
        duel.Run(5);
        duel.Run(3, InputButtons.Block);
        duel.Attacker.State.Action.ShouldBe(FighterAction.Block);
        duel.Run(60);
        duel.Count(GameEventKind.Hit).ShouldBe(0);
    }

    /// <summary>A blink moves at once but not through walls.</summary>
    [Test]
    public void BlinkStopsAtWalls()
    {
        Duel duel = new(new Loadout(ClassKind.Mage, WeaponKind.ArcaneStaff, WeaponKind.Longsword), distance: 9);
        duel.Run(1, InputButtons.Skill3, wish: Vector3.Back);
        duel.Run(4, wish: Vector3.Back);
        duel.Attacker.State.Position.Z.ShouldBeGreaterThan(11);

        Prop wall = duel.World.Arena.Props.First(prop => prop.Kind == PropKind.CastleWall && prop.HalfWidth > 5);
        Vector3 outside = wall.ToWorld(new Vector3(0, 0, 1));
        Vector3 place = wall.Position + (outside * 3);
        duel.Attacker.State.Position = place with { Y = duel.World.Arena.Floor(place with { Y = 30 }) };
        duel.Attacker.State.Skill3Ready = 0;
        duel.Run(20);
        duel.Run(1, InputButtons.Skill3, wish: -outside);
        duel.Run(4, wish: -outside);
        wall.ToLocal(duel.Attacker.State.Position).Z.ShouldBeGreaterThan(wall.HalfDepth);
    }

    /// <summary>A run at a wall goes up it, and a jump off it flies higher and away.</summary>
    [Test]
    public void WallsCanBeRunAndLeaptFrom()
    {
        Duel duel = new(distance: 9);
        Prop wall = duel.World.Arena.Props.First(prop => prop.Kind == PropKind.CastleWall && prop.HalfWidth > 5);
        Vector3 outside = wall.ToWorld(new Vector3(0, 0, 1));
        Vector3 place = wall.Position + (outside * 3);
        float ground = duel.World.Arena.Floor(place with { Y = 30 });
        duel.Attacker.State.Position = place with { Y = ground };
        duel.Run(6, wish: -outside);
        duel.Run(1, InputButtons.Jump, wish: -outside);

        for (int tick = 0; tick < 30 && duel.Attacker.State.Action != FighterAction.WallRun; tick++)
        {
            duel.Run(1, wish: -outside);
        }

        duel.Attacker.State.Action.ShouldBe(FighterAction.WallRun);
        duel.Run(14, wish: -outside);
        float height = duel.Attacker.State.Position.Y;
        height.ShouldBeGreaterThan(ground + 1.5f);
        duel.Run(1, InputButtons.Jump, wish: -outside);
        duel.Run(6);
        duel.Attacker.State.Position.Y.ShouldBeGreaterThan(height + 0.4f);
        wall.ToLocal(duel.Attacker.State.Position).Z.ShouldBeGreaterThan(1.7f);
    }

    /// <summary>Strikes close a gap to the enemy they are aimed at.</summary>
    [Test]
    public void LungesReachTheirTarget()
    {
        Duel duel = new(distance: 4);
        duel.Run(1, InputButtons.Light);
        duel.Run(20);
        duel.Count(GameEventKind.Hit).ShouldBe(1);
    }

    /// <summary>Reading what was written gives the same fighter.</summary>
    [Test]
    public void StateSurvivesTheWire()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light, InputButtons.Skill1, Vector3.Left);
        duel.Run(17, wish: Vector3.Left);
        int[] values = duel.Victim.State.Write();
        FighterState.Read(values).Write().ShouldBe(values);
        FighterState.FieldCount.ShouldBeLessThanOrEqualTo(64);
        FighterState.PublicFieldCount.ShouldBeLessThan(FighterState.FieldCount);
    }
}
