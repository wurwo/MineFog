namespace MineFog.Model;

/// <summary>Щуп: точно проверяет клетку перед сапёром за 1 секунду. Заряды ограничены.</summary>
public sealed class Probe : TimedAction
{
    public const double DefaultDuration = 1.0;

    public Probe(int charges) : base(DefaultDuration)
    {
        if (charges < 0)
            throw new ArgumentOutOfRangeException(nameof(charges));
        Charges = charges;
    }

    public int Charges { get; private set; }

    public bool CanUse() => Charges > 0 && !IsRunning;

    public void Begin(GridPos target)
    {
        if (!CanUse())
            throw new InvalidOperationException("Щуп нельзя использовать: нет зарядов или проверка уже идёт.");
        Charges--;
        Start(target);
    }
}
