namespace MineFog.Model;

/// <summary>
/// Генератор полей для песочницы: расставляет мины, камни и рыхлую землю случайно,
/// а решатель проверяет, что поле разминируется без угадывания. Если нет — поле создаётся заново.
/// Random передаётся снаружи: с одним зерном получается одно и то же поле.
/// </summary>
public sealed class SandboxGenerator(Random random, Solver solver)
{
    public const int MaxAttempts = 2000;
    private const double StoneShare = 0.07;
    private const double LooseGroundShare = 0.25;

    public SandboxGenerator(int seed) : this(new Random(seed), new Solver())
    {
    }

    /// <summary>Сколько попыток понадобилось в последний раз (для тестов и отладки).</summary>
    public int LastAttempts { get; private set; }

    public Minefield Generate(DifficultySettings settings)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var field = TryBuild(settings);
            if (field == null || !solver.CanClearWithoutGuessing(field))
                continue;
            LastAttempts = attempt;
            return field;
        }

        throw new InvalidOperationException($"Не удалось создать честное поле за {MaxAttempts} попыток.");
    }

    private Minefield? TryBuild(DifficultySettings settings)
    {
        var start = new GridPos(settings.Width / 2, settings.Height / 2);
        var free = AllCells(settings).Where(p => p.ChebyshevDistance(start) > 1).ToList();
        Shuffle(free);

        var landMines = free.Take(settings.LandMineCount).ToHashSet();
        var proximity = free.Skip(settings.LandMineCount).Take(settings.ProximityMineCount).ToHashSet();
        var rest = free.Skip(settings.LandMineCount + settings.ProximityMineCount).ToList();
        var loose = landMines.Where(_ => random.NextDouble() < LooseGroundShare).ToHashSet();

        var wires = new List<Tripwire>();
        var wireCells = new HashSet<GridPos>();
        foreach (var anchor in rest)
        {
            if (wires.Count == settings.TripwireCount)
                break;
            var wire = TryWire(anchor, settings, start, cell => landMines.Contains(cell) || proximity.Contains(cell) || wireCells.Contains(cell));
            if (wire == null)
                continue;
            wires.Add(wire);
            wireCells.UnionWith(wire.CoveredCells());
        }

        if (wires.Count < settings.TripwireCount)
            return null;

        var stones = rest.Where(p => !wireCells.Contains(p) && random.NextDouble() < StoneShare).ToHashSet();
        var field = new Minefield(settings.Width, settings.Height, start, start, pos =>
            loose.Contains(pos) ? TerrainType.LooseGround
            : stones.Contains(pos) ? TerrainType.Stone
            : TerrainType.Ground);
        foreach (var pos in landMines)
            field.AddMine(new LandMine(pos));
        foreach (var pos in proximity)
            field.AddMine(new ProximityMine(pos));
        foreach (var wire in wires)
            field.AddMine(wire);
        return field;
    }

    private Tripwire? TryWire(GridPos anchor, DifficultySettings settings, GridPos start, Func<GridPos, bool> occupied)
    {
        var length = random.Next(2, 4); // 2–3 клетки
        var horizontal = random.Next(2) == 0;
        var end = horizontal ? new GridPos(anchor.X + length - 1, anchor.Y) : new GridPos(anchor.X, anchor.Y + length - 1);
        if (end.X >= settings.Width || end.Y >= settings.Height)
            return null;
        var wire = new Tripwire(anchor, end);
        return wire.CoveredCells().Any(c => occupied(c) || c.ChebyshevDistance(start) <= 1) ? null : wire;
    }

    private static IEnumerable<GridPos> AllCells(DifficultySettings settings)
    {
        for (var y = 0; y < settings.Height; y++)
            for (var x = 0; x < settings.Width; x++)
                yield return new GridPos(x, y);
    }

    private void Shuffle(List<GridPos> cells)
    {
        for (var i = cells.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }
    }
}
