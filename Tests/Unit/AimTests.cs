namespace Markwardt.CombatSim;

/// <summary>A lock moves on the way the picture suggests, and only when the player means it.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class AimTests(Node testScene) : TestClass(testScene)
{
    private readonly Vector3 eye = new(0, 2, 5);

    /// <summary>A lock moves on to whoever comes next on the side asked for, as the camera sees them.</summary>
    [Test]
    public void ALockMovesOnToTheNextOneOnThatSide()
    {
        TargetFinder finder = new();
        ShownFighter[] all = [Fighter(1, Vector3.Zero, true), Fighter(2, new Vector3(0, 0, -6)), Fighter(3, new Vector3(3, 0, -6)), Fighter(4, new Vector3(8, 0, -6)), Fighter(5, new Vector3(-4, 0, -5))];

        (finder.Beside(eye, all[1].Position, Vector3.Zero, 1, 30, all)?.Id).ShouldBe(3);
        (finder.Beside(eye, all[2].Position, Vector3.Zero, 1, 30, all)?.Id).ShouldBe(4);
        (finder.Beside(eye, all[1].Position, Vector3.Zero, -1, 30, all)?.Id).ShouldBe(5);
        (finder.Beside(eye, all[3].Position, Vector3.Zero, -1, 30, all)?.Id).ShouldBe(3);
    }

    /// <summary>Nobody on that side, nobody alive there or nobody near enough leaves the lock where it is.</summary>
    [Test]
    public void ALockStaysWithoutAnyoneToMoveTo()
    {
        TargetFinder finder = new();
        ShownFighter[] all = [Fighter(1, Vector3.Zero, true), Fighter(2, new Vector3(0, 0, -6)), Fighter(3, new Vector3(3, 0, -6), isAlive: false), Fighter(4, new Vector3(40, 0, -30))];

        finder.Beside(eye, all[1].Position, Vector3.Zero, 1, 30, all).ShouldBeNull();
        finder.Beside(eye, all[1].Position, Vector3.Zero, -1, 30, all).ShouldBeNull();
        (finder.Beside(eye, all[1].Position, Vector3.Zero, 1, 60, all)?.Id).ShouldBe(4);
    }

    /// <summary>A quick pull of the mouse is a flick, the same way made slowly is looking around, and one flick is not read twice.</summary>
    [Test]
    public void OnlyAQuickPullIsAFlick()
    {
        FlickReader slow = new();
        int flicks = 0;

        for (int frame = 0; frame < 120; frame++)
        {
            slow.Pull(0.05f);
            flicks += Math.Abs(slow.Read(0, 1 / 60f));
        }

        flicks.ShouldBe(0);

        FlickReader quick = new();
        int side = 0;

        for (int frame = 0; frame < 4; frame++)
        {
            quick.Pull(-0.5f);
            side += quick.Read(0, 1 / 60f);
        }

        side.ShouldBe(-1);
        quick.Pull(-2);
        quick.Read(0, 1 / 60f).ShouldBe(0);
    }

    /// <summary>A stick pushed aside is one flick for as long as it is held, and another once it was let go.</summary>
    [Test]
    public void AStickFlicksOncePerPush()
    {
        FlickReader reader = new();
        reader.Read(0.6f, 1 / 60f).ShouldBe(0);
        reader.Read(0.95f, 1 / 60f).ShouldBe(1);
        reader.Read(1, 1 / 60f).ShouldBe(0);
        reader.Read(0.7f, 1 / 60f).ShouldBe(0);
        reader.Read(0.9f, 1 / 60f).ShouldBe(0);
        reader.Read(0.1f, 1 / 60f).ShouldBe(0);
        reader.Read(-0.9f, 1 / 60f).ShouldBe(-1);
    }

    private ShownFighter Fighter(int id, Vector3 position, bool isOwn = false, bool isAlive = true)
        => new(id, new FighterState { Health = 100, Action = isAlive ? FighterAction.None : FighterAction.Dead }, position, 0, 0, isOwn);
}
