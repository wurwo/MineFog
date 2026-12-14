namespace MineFog.Model;

/// <summary>Минное поле: сетка клеток, мины, старт и выход.</summary>
public sealed class Minefield
{
    private readonly Tile[,] tiles;
    private readonly List<Mine> mines = new();

    public Minefield(int width, int height, GridPos start, GridPos exit, Func<GridPos, TerrainType> terrainAt)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Размер поля должен быть положительным.");
        Width = width;
        Height = height;
        tiles = new Tile[width, height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var pos = new GridPos(x, y);
                tiles[x, y] = new Tile(pos, terrainAt(pos));
            }

        if (!Contains(start) || !Contains(exit))
            throw new ArgumentException("Старт и выход должны быть внутри поля.");
        Start = start;
        Exit = exit;
    }

    public int Width { get; }
    public int Height { get; }
    public GridPos Start { get; }
    public GridPos Exit { get; }

    /// <summary>У поля песочницы выхода нет: тогда Exit совпадает со стартом.</summary>
    public bool HasExit => Exit != Start;
    public IReadOnlyList<Mine> Mines => mines;

    public Tile this[GridPos pos] => Contains(pos)
        ? tiles[pos.X, pos.Y]
        : throw new ArgumentOutOfRangeException(nameof(pos), $"Клетка {pos} вне поля.");

    public bool Contains(GridPos pos) => pos.X >= 0 && pos.Y >= 0 && pos.X < Width && pos.Y < Height;

    public IEnumerable<Tile> AllTiles()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                yield return tiles[x, y];
    }

    public IEnumerable<GridPos> NeighborsInside(GridPos pos) => pos.Neighbors8().Where(Contains);

    /// <summary>Стартовая зона 3×3 вокруг старта всегда без мин.</summary>
    public bool IsInStartZone(GridPos pos) => pos.ChebyshevDistance(Start) <= 1;

    public void AddMine(Mine mine)
    {
        var cells = mine.CoveredCells().ToList();
        foreach (var cell in cells)
        {
            var tile = this[cell];
            if (tile.Mine != null)
                throw new InvalidOperationException($"В клетке {cell} уже есть мина.");
            if (tile.Terrain.IsSafe())
                throw new InvalidOperationException($"В клетку {cell} с рельефом {tile.Terrain} мину не поставить.");
            if (IsInStartZone(cell) || cell == Exit)
                throw new InvalidOperationException($"Мина {cell} в стартовой зоне или на выходе.");
        }

        foreach (var cell in cells)
            this[cell].Mine = mine;
        mines.Add(mine);
    }

    public Mine? GetMineAt(GridPos pos) => Contains(pos) ? this[pos].Mine : null;

    /// <summary>
    /// Сколько мин, которые видит детектор, лежит в 8 клетках вокруг.
    /// Обезвреженные и взорванные мины тоже считаются: так цифры следа не устаревают.
    /// </summary>
    public int CountDetectableMinesAround(GridPos pos) =>
        NeighborsInside(pos).Select(p => this[p].Mine).OfType<Mine>().Where(m => m.IsDetectable).Distinct().Count();

    public int ActiveMinesLeft() => mines.Count(m => m.IsActive);
}
