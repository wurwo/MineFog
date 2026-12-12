namespace MineFog.Model;

/// <summary>Координаты клетки поля: X — столбец, Y — строка.</summary>
public readonly record struct GridPos(int X, int Y)
{
    public GridPos Offset(Direction direction) => direction switch
    {
        Direction.Up => new GridPos(X, Y - 1),
        Direction.Down => new GridPos(X, Y + 1),
        Direction.Left => new GridPos(X - 1, Y),
        Direction.Right => new GridPos(X + 1, Y),
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    /// <summary>Восемь соседних клеток (без проверки границ поля).</summary>
    public IEnumerable<GridPos> Neighbors8()
    {
        for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    yield return new GridPos(X + dx, Y + dy);
    }

    /// <summary>Четыре соседние клетки по сторонам: туда сапёр может шагнуть.</summary>
    public IEnumerable<GridPos> Neighbors4()
    {
        yield return Offset(Direction.Up);
        yield return Offset(Direction.Down);
        yield return Offset(Direction.Left);
        yield return Offset(Direction.Right);
    }

    public int ChebyshevDistance(GridPos other) =>
        Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));
}
