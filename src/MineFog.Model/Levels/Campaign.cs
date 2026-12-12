namespace MineFog.Model;

/// <summary>Сюжетный режим: список уровней, текущий уровень и результаты.</summary>
public sealed class Campaign
{
    private readonly List<LevelDefinition> levels;
    private readonly Dictionary<string, LevelResult> results = new();

    public Campaign(IEnumerable<LevelDefinition> levels)
    {
        this.levels = levels.ToList();
        if (this.levels.Count == 0)
            throw new ArgumentException("В кампании должен быть хотя бы один уровень.", nameof(levels));
    }

    public IReadOnlyList<LevelDefinition> Levels => levels;
    public IReadOnlyDictionary<string, LevelResult> Results => results;
    public int CurrentIndex { get; private set; }
    public LevelDefinition Current => levels[CurrentIndex];
    public bool IsLastLevel => CurrentIndex == levels.Count - 1;

    public void SelectLevel(int index)
    {
        if (index < 0 || index >= levels.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        CurrentIndex = index;
    }

    /// <summary>Запоминает результат; лучший по звёздам сохраняется.</summary>
    public void Complete(LevelResult result)
    {
        if (!results.TryGetValue(result.LevelId, out var old) || result.Stars >= old.Stars)
            results[result.LevelId] = result;
    }

    /// <summary>Переходит к следующему уровню. Возвращает false, если уровни кончились.</summary>
    public bool MoveNext()
    {
        if (IsLastLevel)
            return false;
        CurrentIndex++;
        return true;
    }

    public GameSession StartCurrent() => SessionFactory.FromLevel(Current);
}
