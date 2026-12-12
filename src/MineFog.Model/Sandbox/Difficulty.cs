namespace MineFog.Model;

public enum Difficulty
{
    Novice,
    Sapper,
    Veteran
}

/// <summary>Параметры песочницы для сложности (таблица из спецификации).</summary>
public sealed record DifficultySettings(
    Difficulty Difficulty,
    string Title,
    int Width,
    int Height,
    int MineCount,
    int TripwireCount,
    int ProximityMineCount,
    int ProbeCharges,
    int Armor,
    int BeamLength)
{
    public static DifficultySettings For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Novice => new(difficulty, "Новичок", 12, 12, 15, 0, 0, ProbeCharges: 5, Armor: 3, BeamLength: 5),
        Difficulty.Sapper => new(difficulty, "Сапёр", 16, 16, 35, 4, 0, ProbeCharges: 3, Armor: 3, BeamLength: 4),
        Difficulty.Veteran => new(difficulty, "Ветеран", 20, 20, 60, 4, 8, ProbeCharges: 1, Armor: 1, BeamLength: 3),
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
    };

    public static IReadOnlyList<DifficultySettings> All { get; } =
        Enum.GetValues<Difficulty>().Select(For).ToList();

    public int LandMineCount => MineCount - TripwireCount - ProximityMineCount;

    public SessionOptions ToOptions() => new(Armor, ProbeCharges, BeamLength, ParTimeSeconds: double.MaxValue);
}
