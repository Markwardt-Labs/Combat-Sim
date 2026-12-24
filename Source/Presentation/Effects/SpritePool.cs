namespace Markwardt.CombatSim;

/// <summary>A number of things drawn with one effect shader that take turns: a flash, a ring or a mark is shown for a moment and then waits for its next use. Nothing is made or freed while the game runs.</summary>
internal sealed partial class SpritePool : Node3D
{
    /// <summary>Makes the sprites, all hidden.</summary>
    /// <param name="kit">What the effects are built from.</param>
    /// <param name="mesh">The mesh of each.</param>
    /// <param name="shader">The name of the effect shader.</param>
    /// <param name="size">How many can show at once.</param>
    /// <param name="margin">How far the shader may move the mesh out of its own bounds, in meters.</param>
    public SpritePool(EffectKit kit, Mesh mesh, string shader, int size, float margin = 1.5f)
    {
        this.kit = kit;
        sprites = new MeshInstance3D[size];
        ages = new float[size];
        lives = new float[size];
        shown = new bool[size];

        for (int index = 0; index < size; index++)
        {
            sprites[index] = kit.Sprite(mesh, shader, margin);
            sprites[index].Visible = false;
            AddChild(sprites[index]);
        }
    }

    private readonly EffectKit kit;
    private readonly MeshInstance3D[] sprites;
    private readonly float[] ages;
    private readonly float[] lives;
    private readonly bool[] shown;
    private int next;
    private int busy;

    /// <summary>Shows a sprite for a while.</summary>
    /// <param name="place">Where it is and how it lies, with its size.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="tint">Its tint.</param>
    /// <param name="look">The four numbers by which its shader varies the picture.</param>
    public void Start(Transform3D place, float seconds, Vector4 tint, Vector4 look)
    {
        int index = next;
        next = (next + 1) % sprites.Length;
        MeshInstance3D sprite = sprites[index];

        if (!shown[index])
        {
            shown[index] = true;
            busy++;
            sprite.Visible = true;
        }

        sprite.Transform = place;
        ages[index] = 0;
        lives[index] = MathF.Max(seconds, 0.01f);
        kit.Paint(sprite, tint);
        kit.Shape(sprite, look);
        kit.Age(sprite, 0);
    }

    /// <summary>Lets the sprites that show grow older, and hides those whose time is over.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(float delta)
    {
        if (busy == 0)
        {
            return;
        }

        for (int index = 0; index < sprites.Length; index++)
        {
            if (!shown[index])
            {
                continue;
            }

            ages[index] += delta;

            if (ages[index] >= lives[index])
            {
                shown[index] = false;
                busy--;
                sprites[index].Visible = false;
                continue;
            }

            kit.Age(sprites[index], ages[index] / lives[index]);
        }
    }
}
