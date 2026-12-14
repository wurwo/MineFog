namespace MineFog.Model;

/// <summary>
/// Мина с датчиком приближения. Когда сапёр подходит на соседнюю клетку, начинает тикать:
/// есть FuseSeconds, чтобы отойти (отсчёт сбрасывается) или обезвредить. Наступить — взрыв сразу.
/// </summary>
public sealed class ProximityMine : Mine
{
    public const double DefaultFuseSeconds = 3.0;

    public ProximityMine(GridPos position, double fuseSeconds = DefaultFuseSeconds, int triggerRadius = 1) : base(position)
    {
        if (fuseSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(fuseSeconds));
        if (triggerRadius < 1)
            throw new ArgumentOutOfRangeException(nameof(triggerRadius));
        FuseSeconds = fuseSeconds;
        TriggerRadius = triggerRadius;
        TimeLeft = fuseSeconds;
    }

    public double FuseSeconds { get; }
    public int TriggerRadius { get; }
    public double TimeLeft { get; private set; }
    public bool IsTicking { get; private set; }
    public override bool IsDetectable => true;

    public bool IsInRange(GridPos sapperCell) => Position.ChebyshevDistance(sapperCell) <= TriggerRadius;

    /// <summary>Начинает отсчёт, если сапёр рядом. Возвращает true, если отсчёт только что начался.</summary>
    public bool TryArm(GridPos sapperCell)
    {
        if (!IsActive || IsTicking || !IsInRange(sapperCell))
            return false;
        IsTicking = true;
        TimeLeft = FuseSeconds;
        return true;
    }

    public override bool Update(double deltaSeconds, GridPos sapperCell)
    {
        if (!IsActive || !IsTicking)
            return false;
        if (!IsInRange(sapperCell))
        {
            ResetFuse();
            return false;
        }

        TimeLeft -= deltaSeconds;
        return TimeLeft <= 0;
    }

    protected override void OnStateChanged() => ResetFuse();

    private void ResetFuse()
    {
        IsTicking = false;
        TimeLeft = FuseSeconds;
    }
}
