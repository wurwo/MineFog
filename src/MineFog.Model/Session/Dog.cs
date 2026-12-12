using System.Numerics;

namespace MineFog.Model;

/// <summary>
/// Потерявшийся пёс. Сидит на месте, пока сапёр не подойдёт вплотную, потом идёт следом
/// по клеткам, где сапёр уже прошёл, — поэтому на мину не наступает.
/// </summary>
public sealed class Dog
{
    public const float DefaultSpeed = 4.5f;

    private readonly Queue<GridPos> trail = new();

    public Dog(GridPos start, float speed = DefaultSpeed)
    {
        Cell = start;
        Position = new Vector2(start.X, start.Y);
        Speed = speed;
    }

    public Vector2 Position { get; private set; }
    public GridPos Cell { get; private set; }
    public float Speed { get; }
    public bool IsFollowing { get; private set; }
    public bool IsMoving => Position != new Vector2(Cell.X, Cell.Y) || trail.Count > 0;

    /// <summary>Смотрит ли пёс влево (для спрайта).</summary>
    public bool FacesLeft { get; private set; }

    /// <summary>Пёс присоединяется, когда сапёр на соседней клетке. Возвращает true в момент присоединения.</summary>
    public bool TryJoin(GridPos sapperCell)
    {
        if (IsFollowing || Cell.ChebyshevDistance(sapperCell) > 1)
            return false;
        IsFollowing = true;
        return true;
    }

    /// <summary>Сапёр ушёл из клетки — пёс пойдёт туда же.</summary>
    public void OnSapperLeft(GridPos cell)
    {
        if (IsFollowing && cell != Cell)
            trail.Enqueue(cell);
    }

    public void Update(double deltaSeconds)
    {
        var step = Speed * (float)deltaSeconds;
        while (step > 0)
        {
            var goal = new Vector2(Cell.X, Cell.Y);
            var toGoal = goal - Position;
            if (toGoal.Length() > step)
            {
                Position += Vector2.Normalize(toGoal) * step;
                return;
            }

            Position = goal;
            step -= toGoal.Length();
            if (trail.Count == 0)
                return;
            var next = trail.Dequeue();
            if (next.X != Cell.X)
                FacesLeft = next.X < Cell.X;
            Cell = next;
        }
    }
}
