namespace MineFog.Model;

/// <summary>Собирает сессию из описания уровня или из поля песочницы.</summary>
public static class SessionFactory
{
    public static GameSession FromLevel(LevelDefinition level)
    {
        var dogStart = LevelParser.FindDog(level);
        return new GameSession(LevelParser.BuildField(level), level.ToOptions(),
            new ReachExitGoal(requireDog: dogStart != null), dogStart);
    }

    public static GameSession FromSandbox(DifficultySettings settings, Minefield field) =>
        new(field, settings.ToOptions(), new ClearAllMinesGoal());
}
