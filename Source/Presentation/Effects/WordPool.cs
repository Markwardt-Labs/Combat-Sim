namespace Markwardt.CombatSim;

/// <summary>A few labels that take turns: a number or a word jumps up where something happened, floats upward and fades.</summary>
internal sealed partial class WordPool : Node3D
{
    /// <summary>Makes the labels, all hidden.</summary>
    /// <param name="size">How many can show at once.</param>
    public WordPool(int size)
    {
        labels = new Label3D[size];
        ages = new float[size];
        starts = new Vector3[size];
        colors = new Color[size];
        shown = new bool[size];

        for (int index = 0; index < size; index++)
        {
            labels[index] = new Label3D
            {
                Visible = false,
                OutlineSize = 10,
                PixelSize = pixel,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                RenderPriority = 8,
                OutlineRenderPriority = 7
            };
            AddChild(labels[index]);
        }
    }

    private readonly Label3D[] labels;
    private readonly float[] ages;
    private readonly Vector3[] starts;
    private readonly Color[] colors;
    private readonly bool[] shown;
    private readonly float life = 0.85f;
    private readonly float climb = 1.1f;
    private readonly float pixel = 0.006f;
    private int next;
    private int busy;

    /// <summary>Lets words jump up.</summary>
    /// <param name="place">Where they start.</param>
    /// <param name="words">The words.</param>
    /// <param name="color">Their color.</param>
    /// <param name="size">Their size.</param>
    public void Say(Vector3 place, string words, Color color, int size)
    {
        int index = next;
        next = (next + 1) % labels.Length;
        Label3D label = labels[index];

        if (!shown[index])
        {
            shown[index] = true;
            busy++;
            label.Visible = true;
        }

        ages[index] = 0;
        starts[index] = place + new Vector3((GD.Randf() - 0.5f) * 0.6f, 0, (GD.Randf() - 0.5f) * 0.6f);
        colors[index] = color;
        label.Text = words;
        label.FontSize = size;
        label.Position = starts[index];
        label.Modulate = color;
        label.OutlineModulate = Colors.Black;
        label.PixelSize = pixel * 1.5f;
    }

    /// <summary>Lets the words that show float up and fade, and hides those whose time is over.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(float delta)
    {
        if (busy == 0)
        {
            return;
        }

        for (int index = 0; index < labels.Length; index++)
        {
            if (!shown[index])
            {
                continue;
            }

            ages[index] += delta;
            float share = ages[index] / life;

            if (share >= 1)
            {
                shown[index] = false;
                busy--;
                labels[index].Visible = false;
                continue;
            }

            // They land large and settle at once, which is what makes a number hit, then drift up and thin out.
            float fade = 1 - Math.Clamp((share - 0.5f) / 0.5f, 0, 1);
            Label3D label = labels[index];
            label.Position = starts[index] + new Vector3(0, climb * (1 - ((1 - share) * (1 - share))), 0);
            label.PixelSize = pixel * (1 + (0.5f * MathF.Pow(1 - Math.Clamp(share / 0.14f, 0, 1), 2)));
            label.Modulate = colors[index] with { A = colors[index].A * fade };
            label.OutlineModulate = new Color(0, 0, 0, fade);
        }
    }
}
