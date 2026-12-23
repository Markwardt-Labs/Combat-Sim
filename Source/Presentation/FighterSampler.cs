namespace Markwardt.CombatSim;

/// <summary>Works out how every fighter looks in a frame: the own one as predicted, the others between the host's snapshots.</summary>
/// <param name="client">The client.</param>
internal sealed class FighterSampler(GameClient client)
{
    private readonly float jumpDistance = 3;

    /// <summary>Gets every fighter.</summary>
    /// <returns>The fighters.</returns>
    public IReadOnlyList<ShownFighter> Sample()
    {
        List<ShownFighter> shown = [];

        if (client.Prediction is { } prediction)
        {
            shown.Add(SampleOwn(prediction));
        }

        double tick = client.Timeline.RenderTick;
        (WorldFrame from, WorldFrame to, float weight) = client.Frames.Around(tick);

        foreach ((int id, EntityRecord record) in from.Entities)
        {
            if (record.Type == EntityType.Fighter && id != client.FighterId)
            {
                FighterState before = FighterState.Read(record.Values);
                FighterState after = to.Entities.TryGetValue(id, out EntityRecord? next) && next.Type == EntityType.Fighter ? FighterState.Read(next.Values) : before;
                shown.Add(Blend(id, before, after, weight, tick));
            }
        }

        return shown;
    }

    private ShownFighter SampleOwn(ClientPrediction prediction)
    {
        float weight = (float)Math.Clamp(client.PredictedTick - (prediction.Tick - 1), 0, 1);
        FighterState before = prediction.Previous;
        FighterState after = prediction.State;
        bool jumped = before.Position.DistanceTo(after.Position) > jumpDistance;
        Vector3 place = jumped ? after.Position : before.Position.Lerp(after.Position, weight);
        return new ShownFighter(client.FighterId, after, place + prediction.Error, Mathf.LerpAngle(before.Yaw, after.Yaw, weight), client.PredictedTick, true);
    }

    private ShownFighter Blend(int id, FighterState before, FighterState after, float weight, double tick)
    {
        bool jumped = before.Position.DistanceTo(after.Position) > jumpDistance;
        Vector3 place = jumped ? (weight < 0.5f ? before.Position : after.Position) : before.Position.Lerp(after.Position, weight);

        // An action begun between the two snapshots is shown from the very tick it began.
        FighterState current = after.ActionTick <= tick ? after : before;
        return new ShownFighter(id, current, place, Mathf.LerpAngle(before.Yaw, after.Yaw, weight), tick, false);
    }
}
