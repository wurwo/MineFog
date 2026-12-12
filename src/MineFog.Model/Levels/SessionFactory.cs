namespace MineFog.Model;

/// <summary>Собирает сессию из описания уровня.</summary>
public static class SessionFactory
{
    public static GameSession FromLevel(LevelDefinition level) =>
        new(LevelParser.BuildField(level), level.ToOptions(), new ReachExitGoal());
}
