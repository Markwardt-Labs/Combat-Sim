namespace Markwardt.CombatSim;

/// <summary>A few lights without shadows that take turns: a blow or a blast lights up what is around it for an instant.</summary>
internal sealed partial class LightPool : Node3D
{
    /// <summary>Makes the lights, all dark.</summary>
    /// <param name="size">How many can shine at once.</param>
    public LightPool(int size)
    {
        lights = new OmniLight3D[size];
        ages = new float[size];
        lives = new float[size];
        energies = new float[size];

        for (int index = 0; index < size; index++)
        {
            lights[index] = new OmniLight3D
            {
                Visible = false,
                ShadowEnabled = false,
                OmniAttenuation = 1.3f,
                LightSpecular = 0.7f,
                LightVolumetricFogEnergy = 1.4f
            };
            AddChild(lights[index]);
        }
    }

    private readonly OmniLight3D[] lights;
    private readonly float[] ages;
    private readonly float[] lives;
    private readonly float[] energies;
    private int next;
    private int busy;

    /// <summary>Lets a light flare up and die down.</summary>
    /// <param name="place">Where it shines from.</param>
    /// <param name="color">Its color.</param>
    /// <param name="energy">How bright it starts.</param>
    /// <param name="range">How far it reaches in meters.</param>
    /// <param name="seconds">How long it takes to go out.</param>
    public void Flare(Vector3 place, Color color, float energy, float range, float seconds)
    {
        int index = next;
        next = (next + 1) % lights.Length;
        OmniLight3D light = lights[index];

        if (lives[index] <= 0)
        {
            busy++;
            light.Visible = true;
        }

        light.Position = place;
        light.LightColor = color;
        light.LightEnergy = energy;
        light.OmniRange = range;
        ages[index] = 0;
        lives[index] = MathF.Max(seconds, 0.01f);
        energies[index] = energy;
    }

    /// <summary>Lets the lights that shine die down, and puts out those whose time is over.</summary>
    /// <param name="delta">The seconds since the last call.</param>
    public void Advance(float delta)
    {
        if (busy == 0)
        {
            return;
        }

        for (int index = 0; index < lights.Length; index++)
        {
            if (lives[index] <= 0)
            {
                continue;
            }

            ages[index] += delta;
            float left = 1 - (ages[index] / lives[index]);

            if (left <= 0)
            {
                lives[index] = 0;
                busy--;
                lights[index].Visible = false;
                continue;
            }

            lights[index].LightEnergy = energies[index] * left * left;
        }
    }
}
