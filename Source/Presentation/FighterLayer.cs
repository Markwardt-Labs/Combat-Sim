namespace Markwardt.CombatSim;

/// <summary>Keeps a view for every fighter and plays the sounds of what they do.</summary>
/// <param name="kit">The shapes.</param>
/// <param name="content">The game content.</param>
/// <param name="art">What the bodies are built from.</param>
/// <param name="effects">The effects.</param>
/// <param name="sounds">The sounds.</param>
internal sealed partial class FighterLayer(ModelKit kit, IGameContent content, FighterArt art, EffectLayer effects, SoundLayer sounds) : Node3D
{
    private readonly Dictionary<int, FighterView> views = [];
    private readonly Dictionary<int, (FighterAction Action, int Tick, int Beat)> last = [];
    private readonly FighterEffects marks = new(content, effects);

    /// <summary>Shows a moment.</summary>
    /// <param name="fighters">All fighters.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Show(IReadOnlyList<ShownFighter> fighters, float delta)
    {
        foreach (int gone in views.Keys.Except(fighters.Select(fighter => fighter.Id)).ToArray())
        {
            views[gone].QueueFree();
            views.Remove(gone);
            last.Remove(gone);
            marks.Forget(gone);
        }

        foreach (ShownFighter fighter in fighters)
        {
            if (!views.TryGetValue(fighter.Id, out FighterView? view))
            {
                view = new FighterView(kit, content, art);
                views.Add(fighter.Id, view);
                AddChild(view);
            }

            view.Show(fighter, delta);
            Sound(fighter);
            marks.Watch(fighter);
        }
    }

    /// <summary>Hides whoever stands right in front of the camera and would fill the picture.</summary>
    /// <param name="eye">Where the camera is.</param>
    public void ClearAround(Vector3 eye)
    {
        foreach (FighterView view in views.Values)
        {
            view.Visible = (view.Position + new Vector3(0, 1.2f, 0)).DistanceTo(eye) > 1.5f;
        }
    }

    /// <summary>Finds the view of a fighter.</summary>
    /// <param name="id">The entity id.</param>
    /// <returns>The view, or null.</returns>
    public FighterView? Find(int id)
        => views.GetValueOrDefault(id);

    private void Sound(ShownFighter fighter)
    {
        FighterState state = fighter.State;
        MoveDefinition? move = state.Action == FighterAction.Move && state.MoveId < content.Moves.Count ? content.Moves[state.MoveId] : null;

        // The number of strikes begun so far tells when the next one is due for a sound.
        int beat = move?.Hits.Count(hit => fighter.Elapsed >= hit.Start - 3) ?? 0;
        (FighterAction Action, int Tick, int Beat) before = last.GetValueOrDefault(fighter.Id);
        last[fighter.Id] = (state.Action, state.ActionTick, beat);

        if (move is not null && beat > (before.Action == FighterAction.Move ? before.Beat : 0) && !move.Hits[beat - 1].Grabs)
        {
            sounds.Play(move.Hits[beat - 1].Damage >= 15 ? SoundKind.HeavySwing : SoundKind.Swing, fighter.Position);
        }

        if (state.Action == before.Action)
        {
            return;
        }

        if (state.Action is FighterAction.Dodge or FighterAction.WallRun)
        {
            sounds.Play(SoundKind.Dodge, fighter.Position);
        }
    }
}
