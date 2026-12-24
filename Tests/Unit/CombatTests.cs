namespace Markwardt.CombatSim;

/// <summary>The rules of a fight between two.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class CombatTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A light attack hurts and staggers, and chains into the next.</summary>
    [Test]
    public void LightAttacksChainAndHurt()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light);
        duel.Move().ShouldBe("longsword.light1");
        duel.Run(16);
        duel.Count(GameEventKind.Hit).ShouldBe(1);
        duel.Victim.State.Health.ShouldBeLessThan(125);
        duel.Victim.State.Action.ShouldBe(FighterAction.Stagger);
        duel.Run(1, InputButtons.Light);
        duel.Run(10);
        duel.Move().ShouldBe("longsword.light2");
        duel.Run(1, InputButtons.Heavy);
        duel.Run(18);
        duel.Move().ShouldBe("longsword.finisher");
        duel.Run(24);
        duel.Count(GameEventKind.Hit).ShouldBe(3);
        duel.Victim.State.Action.ShouldBeOneOf(FighterAction.Launched, FighterAction.Knockdown);
    }

    /// <summary>A heavy after the first light throws the victim into the air.</summary>
    [Test]
    public void LauncherLifts()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light);
        duel.Run(18);
        duel.Run(1, InputButtons.Heavy);
        duel.Run(22);
        duel.Victim.State.Action.ShouldBe(FighterAction.Launched);
        duel.Victim.State.Position.Y.ShouldBeGreaterThan(0.5f);
    }

    /// <summary>A launched enemy can be followed into the air, struck there and driven into the ground.</summary>
    [Test]
    public void AirCombosEndInADrop()
    {
        Duel duel = new(new Loadout(ClassKind.Samurai, WeaponKind.Katana, WeaponKind.Naginata));
        duel.Run(1, InputButtons.Light);
        duel.Run(14);
        duel.Run(1, InputButtons.Heavy);
        duel.Run(20);
        duel.Run(1, InputButtons.Jump);
        duel.Run(5);
        duel.Attacker.State.Grounded.ShouldBeFalse();
        duel.Run(1, InputButtons.Light);
        duel.Run(12);
        duel.Run(1, InputButtons.Light);
        duel.Run(10);
        duel.Move().ShouldBe("katana.air2");
        duel.Run(1, InputButtons.Grab);
        duel.Run(14);
        duel.Attacker.State.Action.ShouldBe(FighterAction.Dropping);
        duel.Victim.State.Action.ShouldBe(FighterAction.Grabbed);
        duel.Run(40);
        duel.Count(GameEventKind.Hit).ShouldBe(4);
        duel.Count(GameEventKind.Throw).ShouldBe(1);
        duel.Attacker.State.Grounded.ShouldBeTrue();
    }

    /// <summary>A weakened enemy who reels can be executed.</summary>
    [Test]
    public void TheWeakAreExecuted()
    {
        Duel duel = new();
        duel.Victim.State.Health = 30;
        duel.Run(1, InputButtons.Light);
        duel.Run(14);
        duel.Run(1, InputButtons.Heavy);
        duel.Run(8);
        duel.Move().ShouldBe("execution");
        duel.Run(35);
        duel.Count(GameEventKind.Death).ShouldBe(1);
        duel.World.Pickups.States.Count(orb => orb.Value.IsEssence).ShouldBe(3);
    }

    /// <summary>A light attack out of a struck guard answers at once.</summary>
    [Test]
    public void GuardsCanStrikeBack()
    {
        Duel duel = new();
        duel.Run(20, victim: InputButtons.Block);
        duel.Run(1, InputButtons.Light, InputButtons.Block);

        while (duel.Count(GameEventKind.Block) == 0)
        {
            duel.Run(1, victim: InputButtons.Block);
        }

        duel.Run(2, victim: InputButtons.Block | InputButtons.Light);
        duel.Run(6);
        duel.World.Motor.CurrentMove(duel.Victim.State)!.Key.ShouldBe("longsword.dodge");
    }

    /// <summary>A held heavy hurts more than a quick one.</summary>
    [Test]
    public void ChargingAddsDamage()
    {
        Duel quick = new();
        quick.Run(1, InputButtons.Heavy);
        quick.Run(60);
        Duel held = new();
        held.Run(70, InputButtons.Heavy);
        held.Run(20);
        held.Count(GameEventKind.Hit).ShouldBe(1);
        held.Victim.State.Health.ShouldBeLessThan(quick.Victim.State.Health - 5);
    }

    /// <summary>A held block costs stamina instead of health.</summary>
    [Test]
    public void BlockingCostsStamina()
    {
        Duel duel = new(victim: new Loadout(ClassKind.Knight, WeaponKind.SwordAndShield, WeaponKind.Longsword));
        duel.Run(20, victim: InputButtons.Block);
        duel.Run(1, InputButtons.Light, InputButtons.Block);
        duel.Run(16, victim: InputButtons.Block);
        duel.Count(GameEventKind.Block).ShouldBe(1);
        duel.Victim.State.Health.ShouldBe(125);
        duel.Victim.State.Stamina.ShouldBeLessThan(110);
        duel.Victim.State.Action.ShouldBe(FighterAction.Block);
    }

    /// <summary>A block without stamina left breaks.</summary>
    [Test]
    public void AnExhaustedGuardBreaks()
    {
        Duel duel = new();
        duel.Run(20, victim: InputButtons.Block);
        duel.Victim.State.Stamina = 3;
        duel.Run(1, InputButtons.Light, InputButtons.Block);
        duel.Run(16, victim: InputButtons.Block);
        duel.Count(GameEventKind.GuardBreak).ShouldBe(1);
        duel.Victim.State.Action.ShouldBe(FighterAction.GuardBroken);
    }

    /// <summary>A block raised just in time parries, and the next attack is a riposte.</summary>
    [Test]
    public void ParryLeadsToRiposte()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light);
        duel.Run(8);
        duel.Run(8, victim: InputButtons.Block);
        duel.Count(GameEventKind.Parry).ShouldBe(1);
        duel.Attacker.State.Action.ShouldBe(FighterAction.Parried);
        duel.Victim.State.Health.ShouldBe(125);
        duel.Run(1, victim: InputButtons.Light);
        duel.World.Motor.CurrentMove(duel.Victim.State)!.Key.ShouldBe("longsword.riposte");
        duel.Run(20);
        duel.Attacker.State.Health.ShouldBe(125 - 26);
    }

    /// <summary>A dodge at the last moment avoids the hit and readies a riposte.</summary>
    [Test]
    public void PerfectDodgeReadiesRiposte()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light);
        duel.Run(9);
        duel.Run(1, victim: InputButtons.Dodge);
        duel.Run(6);
        duel.Count(GameEventKind.Hit).ShouldBe(0);
        duel.Count(GameEventKind.PerfectDodge).ShouldBe(1);
        duel.Victim.State.RiposteUntil.ShouldBeGreaterThan(duel.World.Tick);
    }

    /// <summary>A grab goes through a block and ends in a throw.</summary>
    [Test]
    public void GrabBeatsBlock()
    {
        Duel duel = new();
        duel.Run(20, victim: InputButtons.Block);
        duel.Run(1, InputButtons.Grab, InputButtons.Block);
        duel.Run(18, victim: InputButtons.Block);
        duel.Victim.State.Action.ShouldBe(FighterAction.Grabbed);
        duel.Run(18);
        duel.Run(1, InputButtons.Light);
        duel.Victim.State.Health.ShouldBe(121);
        duel.Run(1);
        duel.Run(2, InputButtons.Heavy, wish: Vector3.Right);
        duel.Count(GameEventKind.Throw).ShouldBe(1);
        duel.Victim.State.Action.ShouldBe(FighterAction.Launched);
        duel.Victim.State.Velocity.X.ShouldBeGreaterThan(5);
    }

    /// <summary>The held one can break free at first.</summary>
    [Test]
    public void GrabCanBeBroken()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Grab);

        while (duel.Victim.State.Action != FighterAction.Grabbed)
        {
            duel.Run(1);
        }

        duel.Run(5);
        duel.Run(1, victim: InputButtons.Grab);
        duel.Count(GameEventKind.GrabBreak).ShouldBe(1);
        duel.Run(30);
        duel.Attacker.State.Action.ShouldBe(FighterAction.None);
        duel.Victim.State.Action.ShouldBe(FighterAction.None);
        duel.Victim.State.Health.ShouldBe(125);
    }

    /// <summary>The samurai's stance turns a melee attack into a counter.</summary>
    [Test]
    public void StanceCounters()
    {
        Duel duel = new(victim: new Loadout(ClassKind.Samurai, WeaponKind.Katana, WeaponKind.Naginata));
        duel.Run(1, InputButtons.Light, InputButtons.Skill2);
        duel.Run(30);
        duel.Count(GameEventKind.Counter).ShouldBe(1);
        duel.Attacker.State.Health.ShouldBeLessThan(125);
        duel.Victim.State.Health.ShouldBe(105);
    }

    /// <summary>A fireball hurts, burns and costs mana, and cannot be cast again at once.</summary>
    [Test]
    public void FireballBurns()
    {
        Duel duel = new(new Loadout(ClassKind.Mage, WeaponKind.ArcaneStaff, WeaponKind.Longsword), distance: 9);
        duel.Run(1, InputButtons.Skill1);
        duel.Run(60);
        duel.Count(GameEventKind.Impact).ShouldBe(1);
        duel.Attacker.State.Mana.ShouldBeLessThan(150);
        duel.Victim.State.BurnUntil.ShouldBeGreaterThan(duel.World.Tick);
        float health = duel.Victim.State.Health;
        health.ShouldBeLessThanOrEqualTo(105);
        duel.Run(1, InputButtons.Skill1);
        duel.Move().ShouldBeEmpty();
        duel.Run(100);
        duel.Victim.State.Health.ShouldBeLessThan(health);
    }

    /// <summary>A parried arrow flies back.</summary>
    [Test]
    public void ParriedArrowReturns()
    {
        Duel duel = new(new Loadout(ClassKind.Knight, WeaponKind.Longbow, WeaponKind.Longsword), distance: 8);
        duel.Run(1, InputButtons.Light);
        duel.Run(17);
        duel.Run(12, victim: InputButtons.Block);
        duel.Count(GameEventKind.Parry).ShouldBe(1);
        duel.Run(20);
        duel.Attacker.State.Health.ShouldBeLessThan(125);
        duel.Victim.State.Health.ShouldBe(125);
    }

    /// <summary>A zone warns, then strikes once.</summary>
    [Test]
    public void MeteorStrikesAfterItsWarning()
    {
        Duel duel = new(new Loadout(ClassKind.Mage, WeaponKind.ArcaneStaff, WeaponKind.Longsword), distance: 10);
        duel.Attacker.State.Fury = 100;
        duel.Run(1, InputButtons.Ultimate);
        duel.Attacker.State.Fury.ShouldBe(0);
        duel.Run(60);
        duel.Count(GameEventKind.Hit).ShouldBe(0);
        duel.World.Zones.States.Count().ShouldBe(1);
        duel.Run(90);
        duel.Count(GameEventKind.ZoneStrike).ShouldBe(1);
        duel.World.Zones.States.ShouldBeEmpty();
    }

    /// <summary>Switching weapons changes the moves, also in the middle of a string.</summary>
    [Test]
    public void SwitchingWeaponsMidCombo()
    {
        Duel duel = new();
        duel.Run(1, InputButtons.Light);
        duel.Run(20);
        duel.Run(1, InputButtons.Swap);
        duel.Attacker.State.Weapon.ShouldBe(WeaponKind.SwordAndShield);
        duel.Run(4);
        duel.Run(1, InputButtons.Light);
        duel.Run(8);
        duel.Move().ShouldBe("shield.light1");
    }

    /// <summary>The dead count for their killer, wait, and come back with their new loadout.</summary>
    [Test]
    public void DeathAndRespawn()
    {
        Duel duel = new();
        duel.Victim.State.Health = 1;
        duel.Victim.Loadout = new Loadout(ClassKind.Mage, WeaponKind.ArcaneStaff, WeaponKind.WarFans);
        duel.Run(1, InputButtons.Light);
        duel.Run(20);
        duel.Count(GameEventKind.Death).ShouldBe(1);
        duel.Attacker.State.Kills.ShouldBe(1);
        duel.Victim.State.Deaths.ShouldBe(1);
        duel.Victim.State.Action.ShouldBe(FighterAction.Dead);
        duel.Run(250);
        duel.Victim.State.IsAlive.ShouldBeTrue();
        duel.Victim.State.Class.ShouldBe(ClassKind.Mage);
        duel.Victim.State.Health.ShouldBe(90);
        duel.Victim.State.Position.DistanceTo(duel.Attacker.State.Position).ShouldBeGreaterThan(15);
    }

    /// <summary>Whoever arrives cannot be touched until a moment after they first stir, so that nobody falls behind a loading screen, but not forever.</summary>
    [Test]
    public void ArrivalsAreSafeUntilTheyStir()
    {
        World world = new(TestGame.Content, 1);
        Loadout loadout = new(ClassKind.Knight, WeaponKind.Longsword, WeaponKind.SwordAndShield);
        Fighter eager = world.Add("Eager", loadout);
        Fighter late = world.Add("Late", loadout);
        Fighter away = world.Add("Away", loadout);
        FighterInput walk = FighterInput.From(InputButtons.None, Vector3.Back, 0, 0);
        eager.Input = walk;

        for (int tick = 0; tick < SimTime.Ticks(5); tick++)
        {
            world.Step();
        }

        world.Motor.IsUntouchable(eager.State, world.Tick).ShouldBeFalse();
        world.Motor.IsUntouchable(late.State, world.Tick).ShouldBeTrue();
        late.Input = walk;
        world.Step();
        late.State.SafeUntil.ShouldBe(world.Tick + FighterMotor.ArrivalTicks);

        for (int tick = 0; tick < FighterMotor.WaitTicks; tick++)
        {
            world.Step();
        }

        world.Motor.IsUntouchable(late.State, world.Tick).ShouldBeFalse();
        world.Motor.IsUntouchable(away.State, world.Tick).ShouldBeFalse();
    }

    /// <summary>No string of hits holds a victim forever.</summary>
    [Test]
    public void JugglesEnd()
    {
        Duel duel = new(new Loadout(ClassKind.MartialArtist, WeaponKind.Fists, WeaponKind.BoStaff));
        duel.Victim.State.Health = 125;
        int longest = 0;
        int reeling = 0;

        for (int tick = 0; tick < 1200; tick++)
        {
            duel.Attacker.State.Stamina = 100;
            Vector3 toward = duel.Victim.State.Position - duel.Attacker.State.Position;
            duel.Attacker.Input = FighterInput.From(tick % 6 == 0 ? InputButtons.Light : InputButtons.None, toward, Heading.Of(toward), 0);
            duel.Victim.State.Health = 125;
            duel.World.Step();
            reeling = duel.Victim.State.IsReeling && duel.Victim.State.Action != FighterAction.Knockdown ? reeling + 1 : 0;
            longest = Math.Max(longest, reeling);
        }

        longest.ShouldBeLessThan(400);
    }

    /// <summary>Someone thrown at a wall is hurt by it.</summary>
    [Test]
    public void WallsHurtTheThrown()
    {
        Duel duel = new();
        Prop wall = duel.World.Arena.Props.First(prop => prop.Kind == PropKind.CastleWall && prop.HalfWidth > 5);
        Vector3 out_ = wall.ToWorld(new Vector3(0, 0, 1));
        duel.Attacker.State.Position = wall.Position + (out_ * 4) with { Y = 0 };
        duel.Attacker.State.Position = duel.Attacker.State.Position with { Y = duel.World.Arena.Floor(duel.Attacker.State.Position with { Y = 50 }) };
        duel.Attacker.State.Yaw = Heading.Of(-out_);
        duel.World.Grabs.TryGrab(duel.Attacker, duel.Victim).ShouldBeTrue();

        for (int tick = 0; tick < 130; tick++)
        {
            duel.Attacker.Input = FighterInput.From(InputButtons.None, -out_, Heading.Of(-out_), 0);
            duel.Victim.Input = default;
            duel.World.Step();
            duel.Events.AddRange(duel.World.TakeEvents());
        }

        duel.Count(GameEventKind.Throw).ShouldBe(1);
        duel.Count(GameEventKind.WallSplat).ShouldBe(1);
    }
}
