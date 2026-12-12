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

    /// <summary>Возвращает true, если мина должна взорваться, когда сапёр вошёл в клетку.</summary>
    public abstract bool ShouldExplodeOnEnter(GridPos sapperCell);

    public void Defuse()
    {
        if (!IsActive)
            throw new InvalidOperationException("Обезвредить можно только взведённую мину.");
        State = MineState.Defused;
    }

    public void Explode()
    {
        if (!IsActive)
            throw new InvalidOperationException("Взорваться может только взведённая мина.");
        State = MineState.Exploded;
    }
}
