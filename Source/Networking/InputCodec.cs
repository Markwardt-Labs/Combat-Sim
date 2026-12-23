namespace Markwardt.CombatSim;

/// <summary>Packs the inputs of consecutive ticks into columns of small differences, and back.</summary>
internal sealed class InputCodec
{
    /// <summary>Writes inputs into a batch.</summary>
    /// <param name="batch">The batch to fill.</param>
    /// <param name="firstTick">The tick of the first input.</param>
    /// <param name="inputs">The inputs in order.</param>
    public void Encode(InputBatch batch, int firstTick, IReadOnlyList<FighterInput> inputs)
    {
        batch.FirstTick = (uint)firstTick;
        FighterInput last = default;

        foreach (FighterInput input in inputs)
        {
            batch.Buttons.Add(input.Buttons - last.Buttons);
            batch.MoveX.Add(input.MoveX - last.MoveX);
            batch.MoveY.Add(input.MoveY - last.MoveY);
            batch.Yaw.Add(input.Yaw - last.Yaw);
            batch.Pitch.Add(input.Pitch - last.Pitch);
            last = input;
        }
    }

    /// <summary>Reads the inputs of a batch.</summary>
    /// <param name="batch">The batch, which may be malformed.</param>
    /// <returns>The legal inputs in order, or nothing when the batch makes no sense.</returns>
    public IReadOnlyList<FighterInput> Decode(InputBatch batch)
    {
        int count = batch.Buttons.Count;

        if (count > NetConfig.MaxInputs || batch.MoveX.Count != count || batch.MoveY.Count != count || batch.Yaw.Count != count || batch.Pitch.Count != count)
        {
            return [];
        }

        List<FighterInput> inputs = new(count);
        FighterInput last = default;

        for (int index = 0; index < count; index++)
        {
            last = unchecked(new FighterInput
            {
                Buttons = (InputButtons)((int)last.Buttons + batch.Buttons[index]),
                MoveX = last.MoveX + batch.MoveX[index],
                MoveY = last.MoveY + batch.MoveY[index],
                Yaw = last.Yaw + batch.Yaw[index],
                Pitch = last.Pitch + batch.Pitch[index]
            });
            inputs.Add(last.Sanitize());
        }

        return inputs;
    }
}
