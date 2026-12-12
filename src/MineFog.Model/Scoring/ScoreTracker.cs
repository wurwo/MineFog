namespace MineFog.Model;

/// <summary>Счёт уровня: время, обезвреженные мины, ошибки и звёзды.</summary>
public sealed class ScoreTracker
{
    public double ElapsedSeconds { get; private set; }
    public int MinesDefused { get; private set; }
    public int WrongFlags { get; private set; }
    public int Explosions { get; private set; }
    public int Mistakes => WrongFlags + Explosions;

    public void AddTime(double deltaSeconds)
    {
        if (deltaSeconds > 0)
            ElapsedSeconds += deltaSeconds;
    }

    public void RegisterDefused() => MinesDefused++;
    public void RegisterWrongFlag() => WrongFlags++;
    public void RegisterExplosion() => Explosions++;

    /// <summary>3 звезды — без ошибок и быстрее контрольного времени; каждое нарушение снимает звезду.</summary>
    public int CalculateStars(double parTimeSeconds)
    {
        var stars = 3;
        if (Mistakes > 0)
            stars--;
        if (ElapsedSeconds > parTimeSeconds)
            stars--;
        return stars;
    }

    public LevelResult ToResult(string levelId, double parTimeSeconds) =>
        new(levelId, ElapsedSeconds, MinesDefused, Mistakes, CalculateStars(parTimeSeconds));
}
