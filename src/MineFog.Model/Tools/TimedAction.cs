namespace MineFog.Model;

/// <summary>Действие с длительностью над клеткой перед сапёром: щуп, разминирование.</summary>
public abstract class TimedAction
{
    protected TimedAction(double duration)
    {
        if (duration <= 0)
            throw new ArgumentOutOfRangeException(nameof(duration));
        Duration = duration;
    }

    public double Duration { get; }
    public double Elapsed { get; private set; }
    public bool IsRunning { get; private set; }
    public GridPos Target { get; private set; }
    public double Progress => IsRunning ? Math.Clamp(Elapsed / Duration, 0, 1) : 0;

    protected void Start(GridPos target)
    {
        if (IsRunning)
            throw new InvalidOperationException("Действие уже идёт.");
        Target = target;
        Elapsed = 0;
        IsRunning = true;
    }

    public void Cancel()
    {
        IsRunning = false;
        Elapsed = 0;
    }

    /// <summary>Двигает действие на шаг. Возвращает true в тот кадр, когда действие завершилось.</summary>
    public bool Update(double deltaSeconds)
    {
        if (!IsRunning)
            return false;
        Elapsed += deltaSeconds;
        if (Elapsed < Duration)
            return false;
        IsRunning = false;
        return true;
    }
}
