namespace Markwardt.CombatSim;

/// <summary>
/// What the bots know of the map: on a grid, where a body can stand, and the way around whatever is in between. It is found once
/// by walking the map from the places where fighters enter with the rules that move them, so it can never promise a step that
/// the game would refuse.
/// </summary>
internal sealed class NavGrid
{
    /// <summary>Walks the map.</summary>
    /// <param name="arena">The map.</param>
    public NavGrid(Arena arena)
    {
        this.arena = arena;
        size = (int)MathF.Ceiling(Arena.Radius * 2 / cellSize) + 4;
        heights = new float[size * size];
        isRaised = new bool[size * size];
        costs = new float[size * size];
        origins = new int[size * size];
        stamps = new int[size * size];
        steps = [1, -1, size, -size, size + 1, size - 1, 1 - size, -1 - size];
        Array.Fill(heights, float.NaN);
        Explore();
    }

    private readonly Arena arena;
    private readonly float cellSize = 0.75f;
    private readonly float diagonal = MathF.Sqrt(2);
    private readonly int snapRings = 3;
    private readonly int size;
    private readonly float[] heights;
    private readonly bool[] isRaised;
    private readonly float[] costs;
    private readonly int[] origins;
    private readonly int[] stamps;
    private readonly int[] steps;
    private readonly PriorityQueue<int, float> frontier = new();
    private int search;

    /// <summary>Finds the cell of a place.</summary>
    /// <param name="position">The place.</param>
    /// <returns>The cell a body there stands in, the nearest one it could stand in when it is not quite in one, or -1 when there is none around.</returns>
    public int Cell(Vector3 position)
    {
        int column = Math.Clamp((int)MathF.Floor((position.X / cellSize) + (size / 2f)), snapRings, size - snapRings - 1);
        int row = Math.Clamp((int)MathF.Floor((position.Z / cellSize) + (size / 2f)), snapRings, size - snapRings - 1);
        int cell = (row * size) + column;

        if (!float.IsNaN(heights[cell]))
        {
            return cell;
        }

        int best = -1;
        float nearest = float.MaxValue;

        for (int z = -snapRings; z <= snapRings; z++)
        {
            for (int x = -snapRings; x <= snapRings; x++)
            {
                int other = cell + (z * size) + x;
                float distance = Heading.Flat(Place(other) - position).LengthSquared();

                if (!float.IsNaN(heights[other]) && distance < nearest)
                {
                    best = other;
                    nearest = distance;
                }
            }
        }

        return best;
    }

    /// <summary>Gets the middle of a cell.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The place, at the height a body stands at there.</returns>
    public Vector3 Place(int cell)
        => new(((cell % size) + 0.5f - (size / 2f)) * cellSize, float.IsNaN(heights[cell]) ? 0 : heights[cell], ((cell / size) + 0.5f - (size / 2f)) * cellSize);

    /// <summary>Gets whether a body can walk from one cell to another in a straight line.</summary>
    /// <param name="from">The cell it stands in.</param>
    /// <param name="to">The cell it wants to reach.</param>
    /// <returns>Whether nothing is in the way.</returns>
    public bool IsDirect(int from, int to)
    {
        int column = from % size;
        int row = from / size;
        int columns = (to % size) - column;
        int rows = (to / size) - row;
        int count = Math.Max(Math.Abs(columns), Math.Abs(rows));
        int cell = from;

        for (int step = 1; step <= count; step++)
        {
            int next = ((row + (int)MathF.Round(rows * (float)step / count)) * size) + column + (int)MathF.Round(columns * (float)step / count);

            if (!CanStep(cell, next))
            {
                return false;
            }

            cell = next;
        }

        return true;
    }

    /// <summary>Finds the shortest way between two cells.</summary>
    /// <param name="from">The cell to start in.</param>
    /// <param name="to">The cell to reach.</param>
    /// <param name="route">Receives the cells to pass in order, the last being <paramref name="to"/>, or nothing when there is no way.</param>
    /// <returns>Whether there is a way.</returns>
    public bool Plan(int from, int to, List<int> route)
    {
        route.Clear();
        frontier.Clear();
        search++;
        Reach(from, -1, 0, to);

        while (frontier.TryDequeue(out int cell, out float promised))
        {
            if (cell == to)
            {
                for (int step = to; step != from; step = origins[step])
                {
                    route.Add(step);
                }

                route.Reverse();
                return true;
            }

            // A cell reached again by a shorter way is still queued with what the longer way promised.
            if (promised > costs[cell] + Guess(cell, to) + 0.001f)
            {
                continue;
            }

            for (int index = 0; index < steps.Length; index++)
            {
                int next = cell + steps[index];
                float cost = costs[cell] + (index < 4 ? 1 : diagonal);

                if (CanStep(cell, next) && (stamps[next] != search || cost < costs[next]))
                {
                    Reach(next, cell, cost, to);
                }
            }
        }

        return false;
    }

    private void Reach(int cell, int origin, float cost, int goal)
    {
        stamps[cell] = search;
        costs[cell] = cost;
        origins[cell] = origin;
        frontier.Enqueue(cell, cost + Guess(cell, goal));
    }

    private float Guess(int from, int to)
    {
        int columns = Math.Abs((from % size) - (to % size));
        int rows = Math.Abs((from / size) - (to / size));
        return Math.Max(columns, rows) + ((diagonal - 1) * Math.Min(columns, rows));
    }

    // Stepping aslant needs both cells beside the way, or a body would be dragged along the corner between them.
    private bool CanStep(int from, int to)
    {
        int rows = (to / size) - (from / size);
        int columns = (to % size) - (from % size);
        return CanEnter(from, to) && (rows == 0 || columns == 0 || (CanEnter(from, from + columns) && CanEnter(from, from + (rows * size))));
    }

    private bool CanEnter(int from, int to)
        => !float.IsNaN(heights[to]) && (!isRaised[to] || heights[to] <= heights[from] + Arena.StepHeight);

    private void Explore()
    {
        Queue<int> open = new();

        foreach (Vector3 spawn in arena.Spawns)
        {
            int cell = (Math.Clamp((int)MathF.Floor((spawn.Z / cellSize) + (size / 2f)), 0, size - 1) * size) + Math.Clamp((int)MathF.Floor((spawn.X / cellSize) + (size / 2f)), 0, size - 1);
            Enter(cell, spawn.Y + 0.1f, open);
        }

        while (open.TryDequeue(out int cell))
        {
            for (int index = 0; index < 4; index++)
            {
                Enter(cell + steps[index], heights[cell], open);
            }
        }
    }

    private void Enter(int cell, float from, Queue<int> open)
    {
        if (!float.IsNaN(heights[cell]))
        {
            return;
        }

        Vector3 place = Place(cell) with { Y = from };
        float floor = arena.Floor(place);
        Vector3 body = place with { Y = floor };
        Vector3 velocity = Vector3.Zero;
        arena.Collide(ref body, ref velocity, out _);

        if (Heading.Flat(body - place).Length() < 0.05f)
        {
            heights[cell] = floor;
            isRaised[cell] = floor > arena.TerrainHeight(place.X, place.Z) + 0.01f;
            open.Enqueue(cell);
        }
    }
}
