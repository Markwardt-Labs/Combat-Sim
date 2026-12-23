namespace Markwardt.CombatSim;

/// <summary>What goes onto the wire comes back off it.</summary>
/// <param name="testScene">The scene of the test run.</param>
internal sealed class CodecTests(Node testScene) : TestClass(testScene)
{
    /// <summary>A snapshot rebuilds the frame, without telling anyone the private fields of others.</summary>
    [Test]
    public void SnapshotsRebuildFrames()
    {
        Duel duel = new(new Loadout(ClassKind.Mage, WeaponKind.ArcaneStaff, WeaponKind.Longsword), distance: 9);
        SnapshotCodec codec = new();
        WorldFrame known = WorldFrame.Empty;
        WorldFrame old = WorldFrame.Empty;

        for (int round = 0; round < 60; round++)
        {
            duel.Run(3, round % 9 == 0 ? InputButtons.Skill1 : InputButtons.None, wish: Vector3.Right);
            WorldFrame frame = duel.World.Capture();
            Snapshot snapshot = new() { Tick = (uint)frame.Tick };
            codec.Encode(snapshot, frame, old, duel.Attacker.Id);
            Snapshot received = Snapshot.Parser.ParseFrom(snapshot.ToByteArray());
            known = codec.Decode(received, known).ShouldNotBeNull();
            old = frame;

            known.Entities.Keys.Order().ShouldBe(frame.Entities.Keys.Order());
            known.Entities[duel.Attacker.Id].Values.ShouldBe(frame.Entities[duel.Attacker.Id].Values);
            int shared = FighterState.PublicFieldCount;
            known.Entities[duel.Victim.Id].Values[..shared].ShouldBe(frame.Entities[duel.Victim.Id].Values[..shared]);
            known.Entities[duel.Victim.Id].Values[shared..].ShouldAllBe(value => value == 0);
        }
    }

    /// <summary>A malformed snapshot is refused instead of crashing.</summary>
    [Test]
    public void NonsenseIsRefused()
    {
        SnapshotCodec codec = new();
        Snapshot wrongCount = new() { Entities = { new EntityDelta { Id = 1, Type = 0, Changed = 7, Values = { 1 } } } };
        Snapshot wrongField = new() { Entities = { new EntityDelta { Id = 1, Type = 3, Changed = 1UL << 40, Values = { 1 } } } };
        Snapshot wrongType = new() { Entities = { new EntityDelta { Id = 1, Type = 77 } } };
        codec.Decode(wrongCount, WorldFrame.Empty).ShouldBeNull();
        codec.Decode(wrongField, WorldFrame.Empty).ShouldBeNull();
        codec.Decode(wrongType, WorldFrame.Empty).ShouldBeNull();
        new InputCodec().Decode(new InputBatch { Buttons = { 1, 2 }, Yaw = { 1 } }).ShouldBeEmpty();
    }

    /// <summary>Inputs come back in order, and illegal ones are made legal.</summary>
    [Test]
    public void InputsSurviveTheWire()
    {
        FighterInput[] sent = [.. Enumerable.Range(0, 10).Select(index => FighterInput.From((InputButtons)(index * 37), Vector3.Right.Rotated(Vector3.Up, index), index * 0.7f, 0.1f * index))];
        InputBatch batch = new();
        new InputCodec().Encode(batch, 50, sent);
        new InputCodec().Decode(InputBatch.Parser.ParseFrom(batch.ToByteArray())).ShouldBe(sent);
        batch.MoveX[0] = 100000;
        new InputCodec().Decode(batch)[0].MoveX.ShouldBe(127);
    }

    /// <summary>Parts are put together in any order, and a lost part only loses its own packet.</summary>
    [Test]
    public void FragmentsAreJoined()
    {
        FragmentAssembler sender = new();
        FragmentAssembler receiver = new();
        byte[] data = [.. Enumerable.Range(0, 5000).Select(index => (byte)(index * 7))];
        Fragment[] lost = [.. sender.Split(data)];
        Fragment[] whole = [.. sender.Split(data).Reverse()];
        receiver.Join(lost[0]).ShouldBeNull();
        whole[..^1].ShouldAllBe(part => receiver.Join(part) == null);
        receiver.Join(whole[^1]).ShouldBe(data);
        receiver.Join(lost[1]).ShouldBeNull();
    }
}
