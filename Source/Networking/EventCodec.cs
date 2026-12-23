namespace Markwardt.CombatSim;

/// <summary>Converts events to and from their messages.</summary>
internal sealed class EventCodec
{
    private readonly float steps = 32;

    /// <summary>Converts an event to a message.</summary>
    /// <param name="happening">The event.</param>
    /// <param name="tick">The tick of the snapshot that carries it.</param>
    /// <returns>The message.</returns>
    public EventMessage Encode(GameEvent happening, int tick)
        => new()
        {
            Id = (uint)happening.Id,
            Age = (uint)Math.Max(0, tick - happening.Tick),
            Kind = (uint)happening.Kind,
            Source = (uint)happening.Source,
            Target = (uint)happening.Target,
            Value = happening.Value,
            X = (int)MathF.Round(happening.Position.X * steps),
            Y = (int)MathF.Round(happening.Position.Y * steps),
            Z = (int)MathF.Round(happening.Position.Z * steps),
            Text = happening.Text
        };

    /// <summary>Converts a message to an event.</summary>
    /// <param name="message">The message.</param>
    /// <param name="tick">The tick of the snapshot that carried it.</param>
    /// <returns>The event.</returns>
    public GameEvent Decode(EventMessage message, int tick)
        => new()
        {
            Id = (int)message.Id,
            Tick = tick - (int)message.Age,
            Kind = (GameEventKind)message.Kind,
            Source = (int)message.Source,
            Target = (int)message.Target,
            Value = message.Value,
            Position = new Vector3(message.X, message.Y, message.Z) / steps,
            Text = message.Text
        };
}
