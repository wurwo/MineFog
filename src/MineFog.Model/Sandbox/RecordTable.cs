namespace MineFog.Model;

/// <summary>Лучшее время песочницы для каждой сложности.</summary>
public sealed class RecordTable
{
    private readonly Dictionary<Difficulty, double> best = new();

    public IReadOnlyDictionary<Difficulty, double> BestTimes => best;

    public double? GetBestTime(Difficulty difficulty) =>
        best.TryGetValue(difficulty, out var seconds) ? seconds : null;

    /// <summary>Возвращает true, если время — новый рекорд.</summary>
    public bool TrySetRecord(Difficulty difficulty, double seconds)
    {
        if (seconds <= 0 || (best.TryGetValue(difficulty, out var old) && old <= seconds))
            return false;
        best[difficulty] = seconds;
        return true;
    }
}

/// <summary>Где хранятся рекорды. Реализация (файл на диске) — в представлении: это не правила игры.</summary>
public interface IRecordStorage
{
    RecordTable Load();
    void Save(RecordTable table);
}
