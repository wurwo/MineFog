namespace MineFog.Model;

/// <summary>
/// Растяжка: проволока по прямой от Position до End. Детектор её не видит,
/// заметить её можно только в луче фонаря. Замеченная растяжка преграждает путь,
/// пока её не перережут (та же клавиша, что и разминирование).
/// </summary>
public sealed class Tripwire : Mine
{
    public Tripwire(GridPos start, GridPos end) : base(start)
    {
        if (start.X != end.X && start.Y != end.Y)
            throw new ArgumentException("Растяжка натягивается только по прямой.", nameof(end));
        if (start == end)
            throw new ArgumentException("Растяжка занимает хотя бы две клетки.", nameof(end));
        End = end;
    }

    public GridPos End { get; }
    public bool IsHorizontal => Position.Y == End.Y;
    public override bool IsDetectable => false;

    public override IEnumerable<GridPos> CoveredCells()
    {
        var dx = Math.Sign(End.X - Position.X);
        var dy = Math.Sign(End.Y - Position.Y);
        for (var cell = Position; ; cell = new GridPos(cell.X + dx, cell.Y + dy))
        {
            yield return cell;
            if (cell == End)
                yield break;
        }
    }
}
