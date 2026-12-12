using MineFog.Model;

namespace MineFog.Tests;

/// <summary>Помогает собрать поле или сессию из нескольких строк карты прямо в тесте.</summary>
internal static class TestFields
{
    public static LevelDefinition Level(params string[] rows) =>
        LevelParser.Parse("id: test\ntitle: Тест\nmap:\n" + string.Join("\n", rows));

    public static Minefield Field(params string[] rows) => LevelParser.BuildField(Level(rows));

    public static GameSession Session(params string[] rows) => SessionFactory.FromLevel(Level(rows));

    public static GameSession Session(SessionOptions options, params string[] rows) =>
        new(Field(rows), options, new ReachExitGoal());

    /// <summary>Шагнуть и дождаться, пока сапёр дойдёт до клетки.</summary>
    public static void Step(this GameSession session, Direction direction)
    {
        session.Move(direction);
        session.Update(1.0);
    }

    /// <summary>Повернуться на месте, не сходя с клетки.</summary>
    public static void Face(this GameSession session, Direction direction) => session.Turn(direction);
}
