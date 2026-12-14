namespace MineFog.Model;

/// <summary>
/// Общая часть всех мин. Каждый тип мины сам решает, когда сработать:
/// новый тип добавляется подклассом, без switch по типам.
/// </summary>
public abstract class Mine
{
    protected Mine(GridPos position)
    {
        Position = position;
    }

    public GridPos Position { get; }
    public MineState State { get; private set; } = MineState.Armed;

    /// <summary>Считает ли эту мину миноискатель.</summary>
    public abstract bool IsDetectable { get; }

    public bool IsActive => State == MineState.Armed;

    /// <summary>Клетки, которые занимает мина. Обычно одна, у растяжки — вся проволока.</summary>
    public virtual IEnumerable<GridPos> CoveredCells()
    {
        yield return Position;
    }

    public bool Covers(GridPos cell) => CoveredCells().Contains(cell);

    /// <summary>Возвращает true, если мина должна взорваться, когда сапёр вошёл в клетку.</summary>
    public virtual bool ShouldExplodeOnEnter(GridPos sapperCell) => IsActive && Covers(sapperCell);

    /// <summary>
    /// Шаг времени для мин, которые живут сами по себе (мина с датчиком).
    /// Возвращает true, если мина должна взорваться в этот кадр.
    /// </summary>
    public virtual bool Update(double deltaSeconds, GridPos sapperCell) => false;

    public void Defuse()
    {
        if (!IsActive)
            throw new InvalidOperationException("Обезвредить можно только взведённую мину.");
        State = MineState.Defused;
        OnStateChanged();
    }

    public void Explode()
    {
        if (!IsActive)
            throw new InvalidOperationException("Взорваться может только взведённая мина.");
        State = MineState.Exploded;
        OnStateChanged();
    }

    protected virtual void OnStateChanged()
    {
    }
}
