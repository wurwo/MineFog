using System.Numerics;

namespace MineFog.Model;

/// <summary>
/// Сапёр. Двигается плавно между клетками (Position в клетках, дробная),
/// а правила игры работают с целой клеткой Cell.
/// </summary>
public sealed class Sapper
{
    public const float DefaultSpeed = 4f;
    private const float KnockbackSpeedFactor = 2.5f;

    private GridPos target;
    private float currentSpeed;

    public Sapper(GridPos start, int maxArmor, float speed = DefaultSpeed)
    {
        if (maxArmor <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxArmor));
        Cell = start;
        PreviousCell = start;
        target = start;
        Position = new Vector2(start.X, start.Y);
        MaxArmor = maxArmor;
        Armor = maxArmor;
        Speed = speed;
    }

    /// <summary>Положение в клетках: (2.5, 3) — посередине между клетками (2,3) и (3,3).</summary>
    public Vector2 Position { get; private set; }

    /// <summary>Клетка, в которой сапёр стоит или из которой выходит.</summary>
    public GridPos Cell { get; private set; }

    /// <summary>Клетка, из которой сапёр пришёл в текущую: туда его отбрасывает взрыв.</summary>
    public GridPos PreviousCell { get; private set; }

    public Direction Facing { get; private set; } = Direction.Right;
    public float Speed { get; }
    public int Armor { get; private set; }
    public int MaxArmor { get; }
    public bool IsMoving { get; private set; }
    public bool IsKnockedBack { get; private set; }
    public bool IsIdle => !IsMoving;

    public GridPos FacingCell() => Cell.Offset(Facing);

    public void TurnTo(Direction direction) => Facing = direction;

    public void StartStep(GridPos next)
    {
        if (IsMoving)
            throw new InvalidOperationException("Сапёр уже идёт.");
        if (next.ChebyshevDistance(Cell) != 1 || (next.X != Cell.X && next.Y != Cell.Y))
            throw new ArgumentException("Шагнуть можно только в соседнюю по стороне клетку.", nameof(next));
        BeginMove(next, Speed);
    }

    /// <summary>Взрыв отбрасывает сапёра в клетку, из которой он пришёл.</summary>
    public void StartKnockback()
    {
        IsKnockedBack = true;
        BeginMove(PreviousCell, Speed * KnockbackSpeedFactor);
    }

    public void TakeHit()
    {
        if (Armor > 0)
            Armor--;
    }

    /// <summary>Двигает сапёра. Возвращает true в тот кадр, когда он дошёл до новой клетки.</summary>
    public bool Update(double deltaSeconds)
    {
        if (!IsMoving)
            return false;
        var goal = new Vector2(target.X, target.Y);
        var toGoal = goal - Position;
        var step = currentSpeed * (float)deltaSeconds;
        if (toGoal.Length() > step)
        {
            Position += Vector2.Normalize(toGoal) * step;
            return false;
        }

        Position = goal;
        PreviousCell = Cell;
        Cell = target;
        IsMoving = false;
        return true;
    }

    /// <summary>Сбрасывает признак отброса после того, как сапёр долетел.</summary>
    public void FinishKnockback() => IsKnockedBack = false;

    private void BeginMove(GridPos next, float speed)
    {
        target = next;
        currentSpeed = speed;
        IsMoving = true;
    }
}
