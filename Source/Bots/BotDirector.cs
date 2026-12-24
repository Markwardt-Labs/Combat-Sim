namespace Markwardt.CombatSim;

/// <summary>Keeps the wanted number of bots in a world and plays them.</summary>
/// <param name="world">The world.</param>
/// <param name="count">How many bots to keep.</param>
internal sealed class BotDirector(World world, int count)
{
    private readonly Dictionary<int, BotBrain> brains = [];
    private readonly Random random = new((int)world.Arena.Seed + 7);
    private readonly string[] names =
    [
        "Aldric", "Hanzo", "Brunhild", "Mei Lin", "Godfrey", "Kaede", "Ragnar", "Xiao Long",
        "Rowena", "Musashi", "Isolde", "Jin", "Osric", "Tomoe", "Sigurd", "Yue"
    ];
    private NavGrid? nav;

    /// <summary>How often the bots had to free themselves from scenery they were stuck at.</summary>
    public int Detours => brains.Values.Sum(brain => brain.Detours);

    /// <summary>Adds or removes bots so that the fight stays within its limit, and gives every bot its input.</summary>
    public void Step()
    {
        int players = world.Fighters.Count(fighter => !fighter.IsBot);
        int wanted = Math.Min(count, World.MaxFighters - players);

        while (brains.Count < wanted)
        {
            Add();
        }

        while (brains.Count > Math.Max(0, wanted))
        {
            int last = brains.Keys.Max();
            brains.Remove(last);
            world.Remove(last);
        }

        foreach ((int id, BotBrain brain) in brains)
        {
            if (world.Find(id) is { } fighter)
            {
                fighter.Input = brain.Think();
            }
        }
    }

    private void Add()
    {
        ClassDefinition kind = world.Content.Classes[(brains.Count + random.Next(world.Content.Classes.Count)) % world.Content.Classes.Count];
        string name = names.FirstOrDefault(name => world.Fighters.All(fighter => fighter.Name != name)) ?? "Wanderer";
        Fighter fighter = world.Add(name, new Loadout(kind.Kind, kind.Weapons[0], kind.Weapons[1]), true);
        BotSkill skill = new(8 + random.Next(8), 0.3f + (random.NextSingle() * 0.35f), 0.5f + (random.NextSingle() * 0.3f));
        brains.Add(fighter.Id, new BotBrain(world, fighter, skill, nav ??= new NavGrid(world.Arena), random));
    }
}
